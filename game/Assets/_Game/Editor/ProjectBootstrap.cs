using System;
using System.ComponentModel;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using ShanhaiTD.Runtime;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ShanhaiTD.Editor
{
    /// <summary>
    /// Idempotent command-line entry points for the P0 project and Android build.
    /// Invoke these methods through Unity's -executeMethod argument.
    /// </summary>
    public static class ProjectBootstrap
    {
        public const string CompanyName = "Shanhai Tower Defense";
        public const string ProductName = "山海·正名";
        public const string BundleIdentifier = "com.shanhaitd.prototype";
        public const string BundleVersion = "1.0.0";
        public const int BundleVersionCode = 100;
        public const string BootScenePath = "Assets/_Game/Scenes/Boot.unity";

        // This is the single source of truth for both Editor Build Settings and
        // automated Android builds. Add future production scenes here explicitly.
        private static readonly string[] AndroidBuildSceneWhitelist =
        {
            BootScenePath
        };

        private const string ProjectSettingsAssetPath = "ProjectSettings/ProjectSettings.asset";
        private const string AppIconAssetPath = "Assets/_Game/Content/Art/app_icon_shanhai.png";
        private const string BuildFileName = "ShanhaiTD-v1.0.0.apk";
        private const string EmulatorBuildFileName = "ShanhaiTD-v1.0.0-Emulator-ARM64.apk";
        private const string AndroidPlayerRoot =
            @"C:\Program Files\Unity\Hub\Editor\6000.3.21f1\Editor\Data\PlaybackEngines\AndroidPlayer";
        private const string AndroidSdkLongRoot = AndroidPlayerRoot + @"\SDK";

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint GetShortPathNameW(
            string longPath,
            StringBuilder shortPath,
            uint bufferLength);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint GetLongPathNameW(
            string shortPath,
            StringBuilder longPath,
            uint bufferLength);

        /// <summary>
        /// Applies all deterministic P0 editor and Android player settings.
        /// </summary>
        /// <summary>
        /// Imports every PNG under Assets/_Game/Resources/Art as a single-sprite 2D/UI
        /// texture so it can be loaded at runtime with Resources.Load&lt;Sprite&gt;. Keeps the
        /// default import otherwise (sRGB, no mipmaps for UI sprites, texture compression).
        /// </summary>
        public static void ConfigureArtTextureImports()
        {
            var artRoot = "Assets/_Game/Resources/Art";
            if (!AssetDatabase.IsValidFolder(artRoot))
            {
                return;
            }

            var changed = false;
            foreach (var path in AssetDatabase.FindAssets("t:Texture2D", new[] { artRoot }))
            {
                var assetPath = AssetDatabase.GUIDToAssetPath(path);
                // Offline production imports own their fixed pivots, alpha and compression.
                if (assetPath.Contains("/Art/Production/")) continue;
                if (!assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                // Walk frames are sampled directly as Texture2D materials. Enforce a
                // single, uncompressed texture for them; stale multi-sprite slicing and
                // platform compression can otherwise make frame swaps flash or show
                // partial atlas rectangles on Android.
                var isWalkFrame = assetPath.IndexOf("_walk_", StringComparison.OrdinalIgnoreCase) >= 0;
                var importChanged = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importChanged = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importChanged = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    importChanged = true;
                }
                var targetCompression = isWalkFrame
                    ? TextureImporterCompression.Uncompressed
                    : TextureImporterCompression.Compressed;
                if (importer.textureCompression != targetCompression)
                {
                    importer.textureCompression = targetCompression;
                    importChanged = true;
                }
                if (isWalkFrame)
                {
                    var androidSettings = importer.GetPlatformTextureSettings("Android");
                    if (!androidSettings.overridden ||
                        androidSettings.textureCompression != TextureImporterCompression.Uncompressed)
                    {
                        androidSettings.overridden = true;
                        androidSettings.textureCompression = TextureImporterCompression.Uncompressed;
                        importer.SetPlatformTextureSettings(androidSettings);
                        importChanged = true;
                    }
                }
                if (importChanged)
                {
                    importer.SaveAndReimport();
                    changed = true;
                    Debug.Log($"[Bootstrap] Art texture import normalized: {assetPath}");
                }
            }

            if (changed)
            {
                AssetDatabase.SaveAssets();
            }
        }

        public static void ConfigureProject()
        {
            ConfigureAndroidSdkPath();
            EditorSettings.serializationMode = SerializationMode.ForceText;
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
            SetVisibleMetaFiles();

            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = BundleVersion;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleIdentifier);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);

            PlayerSettings.Android.bundleVersionCode = BundleVersionCode;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidApiLevel("AndroidApiLevel26", 26);
            PlayerSettings.Android.targetSdkVersion = AndroidApiLevel("AndroidApiLevel36", 36);

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(
                BuildTarget.Android,
                new[] { GraphicsDeviceType.OpenGLES3 });

            SetPlayerSettingsBoolean("gcIncremental", true);
            SetInputSystemOnly();
            ConfigureDefaultAppIcon();

            AssetDatabase.SaveAssets();
            Debug.Log(
                $"[Bootstrap] Project configured: {BundleIdentifier} {BundleVersion} " +
                "(Android API 26-36, IL2CPP, ARM64, OpenGLES3).");
        }

        /// <summary>
        /// Ensures that the Boot scene exists and satisfies its contract. An
        /// existing scene is validated through a read-only preview and is never
        /// regenerated or saved by this method.
        /// </summary>
        public static void CreateBootScene()
        {
            if (!BootSceneFileExists())
            {
                CreateMissingBootScene();
            }

            ValidateBootSceneContract();
            ApplyBuildSceneWhitelist();
            ValidateEditorBuildSettingsContract();
            Debug.Log($"[Bootstrap] Boot scene contract is valid: {BootScenePath}.");
        }

        /// <summary>
        /// Convenience entry point for preparing the project without building it.
        /// </summary>
        public static void ConfigureAndCreateBootScene()
        {
            ConfigureProject();
            CreateBootScene();
        }

        public static void PrepareAndroidBuild()
        {
            ConfigureProject();
            ConfigureArtTextureImports();
            CreateBootScene();
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Read-only command-line entry point for checking the scene and build
        /// contracts. Intended for Unity's -executeMethod argument.
        /// </summary>
        public static void ValidateProject()
        {
            try
            {
                ValidateBuildSceneWhitelistDefinition();
                ValidateBootSceneContract();
                ValidateEditorBuildSettingsContract();
                Debug.Log("[Validation] Project scene and build contracts are valid.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                throw;
            }
        }

        /// <summary>
        /// Produces the Android P0 development APK. A failed build always throws so
        /// command-line automation receives a non-successful Unity process result.
        /// </summary>
        [MenuItem("ShanhaiTD/Build Android Development APK")]
        public static void BuildAndroidDevelopment()
        {
            try
            {
                ConfigureProject();
                ConfigureArtTextureImports();
                CreateBootScene();
                BuildAndroidDevelopmentApk(BuildFileName);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                throw;
            }
        }

        /// <summary>
        /// Produces a separate ARM64 development APK for the Android emulator used by
        /// this workspace. Unity 6.3 no longer supports general Android x86_64 players;
        /// the API 36.1 AVD runs this ARM64 build through its native translation layer.
        /// </summary>
        public static void BuildAndroidEmulatorDevelopment()
        {
            try
            {
                ConfigureProject();
                CreateBootScene();
                BuildAndroidDevelopmentApk(EmulatorBuildFileName);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                throw;
            }
        }

        private static void BuildAndroidDevelopmentApk(string buildFileName)
        {
            EnsureAndroidBuildTargetIsActive();
            EditorUserBuildSettings.buildAppBundle = false;

            var outputPath = GetAndroidBuildOutputPath(buildFileName);
            var outputDirectory = Path.GetDirectoryName(outputPath);
            if (string.IsNullOrWhiteSpace(outputDirectory))
            {
                throw new InvalidOperationException($"Invalid Android output path: '{outputPath}'.");
            }

            Directory.CreateDirectory(outputDirectory);

            var buildOptions = new BuildPlayerOptions
            {
                scenes = GetAndroidBuildScenePaths(),
                locationPathName = outputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.Development | BuildOptions.CompressWithLz4
            };

            var report = BuildPipeline.BuildPlayer(buildOptions);
            if (report == null)
            {
                throw new InvalidOperationException("Unity returned no Android build report.");
            }

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Android build failed: {report.summary.result}; " +
                    $"errors={report.summary.totalErrors}; warnings={report.summary.totalWarnings}.");
            }

            if (!File.Exists(outputPath) || new FileInfo(outputPath).Length == 0)
            {
                throw new FileNotFoundException(
                    "Unity reported success but the APK was missing or empty.",
                    outputPath);
            }

            Debug.Log(
                $"[Build] Android development APK created: {outputPath} " +
                $"({report.summary.totalSize} bytes, {report.summary.totalTime}).");
        }

        private static void EnsureAndroidBuildTargetIsActive()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                throw new InvalidOperationException(
                    "Android is not the active build target. Start Unity with '-buildTarget Android'.");
            }
        }

        private static void CreateMissingBootScene()
        {
            EnsureSceneDirectory();
            if (BootSceneFileExists())
            {
                throw new InvalidOperationException(
                    $"Refusing to overwrite the existing Boot scene at '{BootScenePath}'.");
            }

            var previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = default;
            try
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                scene.name = "Boot";
                SceneManager.SetActiveScene(scene);

                CreateCamera(scene);

                var bootObject = new GameObject("BootMarker", typeof(BootMarker));
                if (bootObject.scene != scene)
                {
                    SceneManager.MoveGameObjectToScene(bootObject, scene);
                }
                bootObject.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

                if (BootSceneFileExists())
                {
                    throw new InvalidOperationException(
                        $"Refusing to overwrite the existing Boot scene at '{BootScenePath}'.");
                }
                if (!EditorSceneManager.SaveScene(scene, BootScenePath, false))
                {
                    throw new InvalidOperationException($"Could not save Boot scene to '{BootScenePath}'.");
                }
            }
            finally
            {
                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                {
                    SceneManager.SetActiveScene(previousActiveScene);
                }
                if (scene.IsValid() && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }

            AssetDatabase.Refresh();
            Debug.Log($"[Bootstrap] Missing Boot scene created at {BootScenePath}.");
        }

        private static void CreateCamera(Scene targetScene)
        {
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            if (cameraObject.scene != targetScene)
            {
                SceneManager.MoveGameObjectToScene(cameraObject, targetScene);
            }
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 0f, -10f), Quaternion.identity);

            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.035f, 0.18f, 0.19f, 1f);
        }

        private static void ConfigureAndroidSdkPath()
        {
            if (Application.platform != RuntimePlatform.WindowsEditor)
            {
                throw new PlatformNotSupportedException(
                    "This locked Android toolchain configuration requires the Windows editor.");
            }
            if (!Directory.Exists(AndroidSdkLongRoot))
            {
                throw new DirectoryNotFoundException(
                    $"The locked Unity Android SDK is missing: '{AndroidSdkLongRoot}'.");
            }

            EnsureNoReparsePoints(AndroidSdkLongRoot, AndroidPlayerRoot);
            var shortSdkRoot = GetNativePath(
                AndroidSdkLongRoot,
                GetShortPathNameW,
                "GetShortPathNameW");
            var expandedSdkRoot = GetNativePath(
                shortSdkRoot,
                GetLongPathNameW,
                "GetLongPathNameW");
            if (!string.Equals(
                    NormalizeDirectoryPath(expandedSdkRoot),
                    NormalizeDirectoryPath(AndroidSdkLongRoot),
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"The SDK short path does not resolve to the locked directory: '{shortSdkRoot}'.");
            }

            var sdkManager = Path.Combine(shortSdkRoot, "cmdline-tools", "16.0", "bin", "sdkmanager.bat");
            if (!File.Exists(sdkManager))
            {
                throw new FileNotFoundException(
                    "The verified SDK short path does not expose sdkmanager.bat.",
                    sdkManager);
            }

            AndroidExternalToolsSettings.sdkRootPath = shortSdkRoot;
            var configuredRoot = AndroidExternalToolsSettings.sdkRootPath;
            if (!string.Equals(
                    NormalizePreservedIoPath(configuredRoot),
                    NormalizePreservedIoPath(shortSdkRoot),
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Unity did not retain the verified short SDK path: '{configuredRoot}'.");
            }
            var configuredLongRoot = GetNativePath(
                configuredRoot,
                GetLongPathNameW,
                "GetLongPathNameW");
            if (!string.Equals(
                    NormalizeDirectoryPath(configuredLongRoot),
                    NormalizeDirectoryPath(AndroidSdkLongRoot),
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Unity did not retain the verified SDK short path: '{configuredRoot}'.");
            }

            Debug.Log($"[Bootstrap] Android SDK uses verified short path: {configuredRoot}");
        }

        private static string GetNativePath(
            string input,
            Func<string, StringBuilder, uint, uint> nativeMethod,
            string methodName)
        {
            var buffer = new StringBuilder(32768);
            var written = nativeMethod(input, buffer, (uint)buffer.Capacity);
            if (written == 0)
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    $"{methodName} failed for '{input}'.");
            }
            if (written >= buffer.Capacity)
            {
                throw new InvalidOperationException($"{methodName} exceeded its fixed native buffer.");
            }
            return NormalizePreservedIoPath(buffer.ToString());
        }

        private static string NormalizePreservedIoPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A non-empty I/O path is required.", nameof(path));
            }

            // Path.GetFullPath expands existing 8.3 segments on the Windows
            // .NET Framework used by Unity. Preserve the native spelling so
            // Unity actually stores and later uses the verified short SDK root.
            var candidate = path.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar)
                .TrimEnd(Path.DirectorySeparatorChar);
            if (candidate.Length < 3 ||
                !char.IsLetter(candidate[0]) ||
                candidate[1] != Path.VolumeSeparatorChar ||
                candidate[2] != Path.DirectorySeparatorChar)
            {
                throw new InvalidOperationException($"Expected an absolute DOS drive path: '{path}'.");
            }

            var segments = candidate.Substring(3).Split(Path.DirectorySeparatorChar);
            foreach (var segment in segments)
            {
                if (string.IsNullOrWhiteSpace(segment) || segment == "." || segment == "..")
                {
                    throw new InvalidOperationException($"Unsafe I/O path segment in '{path}'.");
                }
            }
            return candidate;
        }

        private static string NormalizeDirectoryPath(string path)
        {
            return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        private static void EnsureNoReparsePoints(string path, string lockedRoot)
        {
            var current = NormalizeDirectoryPath(path);
            var stop = NormalizeDirectoryPath(lockedRoot);
            var prefix = stop + Path.DirectorySeparatorChar;
            if (!current.Equals(stop, StringComparison.OrdinalIgnoreCase) &&
                !current.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"SDK path is outside the locked AndroidPlayer root: '{current}'.");
            }

            while (true)
            {
                var attributes = File.GetAttributes(current);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                {
                    throw new InvalidOperationException(
                        $"Reparse points are not allowed in the Android SDK path: '{current}'.");
                }
                if (current.Equals(stop, StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }

                current = Path.GetDirectoryName(current);
                if (string.IsNullOrWhiteSpace(current))
                {
                    throw new InvalidOperationException(
                        $"Could not reach the locked AndroidPlayer root from '{path}'.");
                }
                current = NormalizeDirectoryPath(current);
            }
        }

        private static void EnsureSceneDirectory()
        {
            const string gameRoot = "Assets/_Game";
            const string scenesFolder = "Assets/_Game/Scenes";
            if (!AssetDatabase.IsValidFolder(gameRoot))
            {
                throw new DirectoryNotFoundException($"Expected game asset root is missing: {gameRoot}");
            }

            if (!AssetDatabase.IsValidFolder(scenesFolder))
            {
                var folderGuid = AssetDatabase.CreateFolder(gameRoot, "Scenes");
                if (string.IsNullOrWhiteSpace(folderGuid))
                {
                    throw new InvalidOperationException($"Could not create scene folder: {scenesFolder}");
                }
            }
        }

        private static bool BootSceneFileExists()
        {
            return File.Exists(GetProjectAbsolutePath(BootScenePath));
        }

        private static string GetProjectAbsolutePath(string assetPath)
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            return Path.GetFullPath(
                Path.Combine(projectRoot, assetPath.Replace('/', Path.DirectorySeparatorChar)));
        }

        private static void ValidateBootSceneContract()
        {
            if (!BootSceneFileExists())
            {
                throw new FileNotFoundException("The required Boot scene is missing.", BootScenePath);
            }

            Scene previewScene = default;
            try
            {
                previewScene = EditorSceneManager.OpenPreviewScene(BootScenePath);
                if (!previewScene.IsValid() || !previewScene.isLoaded)
                {
                    throw new InvalidOperationException(
                        $"Could not open '{BootScenePath}' for read-only validation.");
                }

                var roots = previewScene.GetRootGameObjects();
                if (roots.Length < 2)
                {
                    throw new InvalidOperationException(
                        $"Boot scene must contain root objects for BootMarker and Main Camera; found {roots.Length}.");
                }

                var bootMarkerCount = 0;
                BootMarker bootMarker = null;
                var taggedMainCameraObjectCount = 0;
                Camera mainCamera = null;
                var audioListenerCount = 0;

                foreach (var root in roots)
                {
                    foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                    {
                        var gameObject = transform.gameObject;
                        var missingScriptCount =
                            GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(gameObject);
                        if (missingScriptCount != 0)
                        {
                            throw new InvalidOperationException(
                                $"Boot scene object '{gameObject.name}' has {missingScriptCount} Missing Script component(s).");
                        }

                        foreach (var marker in gameObject.GetComponents<BootMarker>())
                        {
                            bootMarkerCount++;
                            bootMarker = marker;
                        }

                        if (gameObject.CompareTag("MainCamera"))
                        {
                            taggedMainCameraObjectCount++;
                            mainCamera = gameObject.GetComponent<Camera>();
                        }

                        audioListenerCount += gameObject.GetComponents<AudioListener>().Length;
                    }
                }

                if (bootMarkerCount != 1 || bootMarker == null)
                {
                    throw new InvalidOperationException(
                        $"Boot scene must contain exactly one BootMarker component; found {bootMarkerCount}.");
                }
                if (bootMarker.gameObject.name != "BootMarker" ||
                    bootMarker.transform.parent != null ||
                    !bootMarker.gameObject.activeSelf ||
                    !bootMarker.enabled)
                {
                    throw new InvalidOperationException(
                        "BootMarker must be enabled on an active root object named 'BootMarker'.");
                }

                if (taggedMainCameraObjectCount != 1 || mainCamera == null)
                {
                    throw new InvalidOperationException(
                        "Boot scene must contain exactly one MainCamera-tagged object with a Camera component.");
                }
                if (mainCamera.gameObject.name != "Main Camera" ||
                    mainCamera.transform.parent != null ||
                    !mainCamera.gameObject.activeSelf ||
                    !mainCamera.enabled)
                {
                    throw new InvalidOperationException(
                        "The enabled main camera must be on an active root object named 'Main Camera'.");
                }

                var audioListener = mainCamera.GetComponent<AudioListener>();
                if (audioListenerCount != 1 || audioListener == null || !audioListener.enabled)
                {
                    throw new InvalidOperationException(
                        "Boot scene must contain exactly one enabled AudioListener on Main Camera.");
                }
            }
            finally
            {
                if (previewScene.IsValid() && previewScene.isLoaded &&
                    !EditorSceneManager.ClosePreviewScene(previewScene))
                {
                    Debug.LogWarning("[Validation] Unity could not close the Boot preview scene.");
                }
            }
        }

        private static void ValidateBuildSceneWhitelistDefinition()
        {
            if (AndroidBuildSceneWhitelist.Length == 0 ||
                !string.Equals(
                    AndroidBuildSceneWhitelist[0],
                    BootScenePath,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "The Android build scene whitelist must start with the Boot scene.");
            }

            for (var index = 0; index < AndroidBuildSceneWhitelist.Length; index++)
            {
                var scenePath = AndroidBuildSceneWhitelist[index];
                if (string.IsNullOrWhiteSpace(scenePath) ||
                    !scenePath.StartsWith("Assets/", StringComparison.Ordinal) ||
                    !scenePath.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        $"Invalid Android build scene whitelist entry at index {index}: '{scenePath}'.");
                }

                for (var priorIndex = 0; priorIndex < index; priorIndex++)
                {
                    if (string.Equals(
                            AndroidBuildSceneWhitelist[priorIndex],
                            scenePath,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException(
                            $"Duplicate Android build scene whitelist entry: '{scenePath}'.");
                    }
                }
            }
        }

        private static string[] GetAndroidBuildScenePaths()
        {
            ValidateBuildSceneWhitelistDefinition();
            var scenes = new string[AndroidBuildSceneWhitelist.Length];
            Array.Copy(AndroidBuildSceneWhitelist, scenes, scenes.Length);
            return scenes;
        }

        private static void ApplyBuildSceneWhitelist()
        {
            var scenePaths = GetAndroidBuildScenePaths();
            var existingScenes = EditorBuildSettings.scenes;
            var alreadyMatches = existingScenes.Length == scenePaths.Length;
            for (var index = 0; alreadyMatches && index < scenePaths.Length; index++)
            {
                alreadyMatches = existingScenes[index].enabled &&
                    string.Equals(existingScenes[index].path, scenePaths[index], StringComparison.Ordinal);
            }

            if (alreadyMatches)
            {
                return;
            }

            var whitelistedScenes = new EditorBuildSettingsScene[scenePaths.Length];
            for (var index = 0; index < scenePaths.Length; index++)
            {
                whitelistedScenes[index] = new EditorBuildSettingsScene(scenePaths[index], true);
            }
            EditorBuildSettings.scenes = whitelistedScenes;
        }

        private static void ValidateEditorBuildSettingsContract()
        {
            var scenePaths = GetAndroidBuildScenePaths();
            var configuredScenes = EditorBuildSettings.scenes;
            if (configuredScenes.Length != scenePaths.Length)
            {
                throw new InvalidOperationException(
                    $"Editor Build Settings must exactly match the Android scene whitelist; " +
                    $"expected {scenePaths.Length} scene(s), found {configuredScenes.Length}.");
            }

            for (var index = 0; index < scenePaths.Length; index++)
            {
                if (!configuredScenes[index].enabled ||
                    !string.Equals(configuredScenes[index].path, scenePaths[index], StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        $"Editor Build Settings entry {index} must be enabled scene '{scenePaths[index]}'.");
                }
            }
        }

        private static AndroidSdkVersions AndroidApiLevel(string name, int numericValue)
        {
            if (Enum.TryParse(name, out AndroidSdkVersions namedValue))
            {
                return namedValue;
            }

            return (AndroidSdkVersions)numericValue;
        }

        private static string GetAndroidBuildOutputPath(string buildFileName)
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var workspaceRoot = Directory.GetParent(projectRoot)?.FullName;
            if (string.IsNullOrWhiteSpace(workspaceRoot))
            {
                throw new InvalidOperationException(
                    $"Could not resolve the workspace root from project path '{projectRoot}'.");
            }

            return Path.GetFullPath(
                Path.Combine(workspaceRoot, "artifacts", "android", buildFileName));
        }

        private static void SetVisibleMetaFiles()
        {
            var versionControlSettings = FindLoadedType(
                "UnityEditor.VersionControl.VersionControlSettings");

            if (TrySetStaticProperty(versionControlSettings, "mode", "Visible Meta Files"))
            {
                return;
            }

            // Kept as a reflection fallback because the older EditorSettings API
            // has moved between Unity versions while the underlying intent has not.
            if (TrySetStaticProperty(typeof(EditorSettings), "externalVersionControl", "Visible Meta Files"))
            {
                return;
            }

            throw new InvalidOperationException("Unity did not expose the Visible Meta Files setting.");
        }

        private static void SetInputSystemOnly()
        {
            var property = typeof(PlayerSettings).GetProperty(
                "activeInputHandler",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);

            if (property != null && property.CanWrite)
            {
                try
                {
                    object value = property.PropertyType.IsEnum
                        ? Enum.Parse(property.PropertyType, "InputSystemPackage")
                        : Convert.ChangeType(1, property.PropertyType);
                    property.SetValue(null, value);
                    return;
                }
                catch (Exception exception)
                {
                    Debug.LogWarning(
                        $"[Bootstrap] Public Input System setting failed; using serialized fallback. {exception.Message}");
                }
            }

            SetSerializedPlayerSetting("activeInputHandler", property => property.intValue = 1);
        }

        private static void ConfigureDefaultAppIcon()
        {
            var iconTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconAssetPath);
            if (iconTexture == null)
            {
                return;
            }

            SetSerializedPlayerSetting("m_BuildTargetIcons", iconsProp =>
            {
                iconsProp.arraySize = 1;
                var entry = iconsProp.GetArrayElementAtIndex(0);
                entry.FindPropertyRelative("m_BuildTarget").stringValue = string.Empty;
                var subIcons = entry.FindPropertyRelative("m_Icons");
                subIcons.arraySize = 1;
                var iconSlot = subIcons.GetArrayElementAtIndex(0);
                var textures = iconSlot.FindPropertyRelative("m_Textures");
                textures.arraySize = 1;
                textures.GetArrayElementAtIndex(0).objectReferenceValue = iconTexture;
                iconSlot.FindPropertyRelative("m_Width").intValue = 0;
                iconSlot.FindPropertyRelative("m_Height").intValue = 0;
                iconSlot.FindPropertyRelative("m_Kind").intValue = 0;
                iconSlot.FindPropertyRelative("m_SubKind").stringValue = string.Empty;
            });
        }

        private static void SetPlayerSettingsBoolean(string propertyName, bool value)
        {
            if (TrySetStaticProperty(typeof(PlayerSettings), propertyName, value))
            {
                return;
            }

            SetSerializedPlayerSetting(propertyName, property => property.boolValue = value);
        }

        private static void SetSerializedPlayerSetting(
            string propertyName,
            Action<SerializedProperty> setter)
        {
            var settingsAssets = AssetDatabase.LoadAllAssetsAtPath(ProjectSettingsAssetPath);
            if (settingsAssets == null || settingsAssets.Length == 0)
            {
                throw new InvalidOperationException(
                    $"Could not load '{ProjectSettingsAssetPath}' through Unity's AssetDatabase.");
            }

            var serializedSettings = new SerializedObject(settingsAssets[0]);
            var property = serializedSettings.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException(
                    $"Player setting '{propertyName}' is unavailable in this Unity editor.");
            }

            setter(property);
            serializedSettings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Type FindLoadedType(string fullName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var type = assembly.GetType(fullName, false);
                if (type != null)
                {
                    return type;
                }
            }

            return null;
        }

        private static bool TrySetStaticProperty(Type type, string propertyName, object value)
        {
            if (type == null)
            {
                return false;
            }

            var property = type.GetProperty(
                propertyName,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (property == null || !property.CanWrite)
            {
                return false;
            }

            try
            {
                property.SetValue(null, value);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"[Bootstrap] Could not set {type.FullName}.{propertyName}: {exception.Message}");
                return false;
            }
        }
    }
}
