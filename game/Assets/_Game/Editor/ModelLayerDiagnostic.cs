using System.IO;
using UnityEditor;
using UnityEngine;

namespace ShanhaiTD.Editor
{
    /// <summary>
    /// Diagnostic: renders a control cube (built-in renderer path) next to the tower
    /// prefab using the exact camera configuration from FirstBattleController
    /// (ortho camera at y=60 looking down, near=50 far=70, Paper background, 1024x576
    /// RT) and saves a PNG. The cube tells us whether the render path works at all;
    /// the tower tells us whether the model assets render.
    /// </summary>
    public static class ModelLayerDiagnostic
    {
        [MenuItem("ShanhaiTD/Model Workshop/Diagnose Model Layer Camera")]
        public static void DiagnoseModelLayerCamera()
        {
            const int width = 1024;
            const int height = 576;
            const float worldWidth = 16f;
            const float worldHeight = 9f;

            var cameraObject = new GameObject("Diag Camera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.transform.position = new Vector3(0f, 60f, 0f);
            camera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            camera.nearClipPlane = 50f;
            camera.farClipPlane = 70f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.906f, 0.839f, 0.690f, 1f); // Paper
            camera.orthographicSize = worldHeight * 0.5f;
            camera.aspect = worldWidth / worldHeight;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            Debug.Log($"[ModelLayerDiag] camera pos={camera.transform.position} fwd={camera.transform.forward} up={camera.transform.up} " +
                      $"near={camera.nearClipPlane} far={camera.farClipPlane}");

            var lightObject = new GameObject("Diag Light", typeof(Light));
            var light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            light.intensity = 1.1f;

            // Control cube: guaranteed-renderable built-in primitive with Standard material.
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.position = new Vector3(3f, 0.5f, 0f);
            cube.transform.localScale = new Vector3(1f, 1f, 1f);
            var cubeRenderer = cube.GetComponent<MeshRenderer>();
            var cubeMat = new Material(Shader.Find("Standard"));
            cubeMat.color = new Color(0.2f, 0.5f, 0.8f, 1f);
            cubeRenderer.sharedMaterial = cubeMat;

            // Tower prefab from Resources (same load path the game uses).
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Resources/Models/Prefabs/Tower_JiNu_L1.prefab");
            if (prefab == null)
            {
                Debug.LogError("[ModelLayerDiag] Missing Tower_JiNu_L1 prefab");
                return;
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position = new Vector3(0f, 0f, 0f);

            var towerRenderers = instance.GetComponentsInChildren<Renderer>();
            Debug.Log($"[ModelLayerDiag] tower active={instance.activeInHierarchy} pos={instance.transform.position} " +
                      $"renderers={towerRenderers.Length}");
            foreach (var r in towerRenderers)
            {
                var mats = r.sharedMaterials;
                var names = new System.Collections.Generic.List<string>();
                foreach (var m in mats)
                {
                    names.Add(m == null ? "null" : (m.shader == null ? "noShader" : m.shader.name));
                }
                Debug.Log($"[ModelLayerDiag]   renderer enabled={r.enabled} type={r.GetType().Name} " +
                          $"mesh={(r is MeshRenderer mr && mr.GetComponent<MeshFilter>() != null ? mr.GetComponent<MeshFilter>().sharedMesh?.vertexCount : -1)} " +
                          $"materials=[{string.Join(" | ", names)}]");
            }

            // Detailed state before rendering
            Debug.Log($"[ModelLayerDiag] stdShader={(Shader.Find("Standard") == null ? "NULL" : Shader.Find("Standard").name)} " +
                      $"ambient={RenderSettings.ambientLight} ambientMode={RenderSettings.ambientMode}");
            var wp = cube.transform.position;
            var vp = camera.WorldToViewportPoint(wp);
            Debug.Log($"[ModelLayerDiag] cube world={wp} viewport={vp} inView={(vp.x >= 0f && vp.x <= 1f && vp.y >= 0f && vp.y <= 1f && vp.z > 0f)}");
            var wp2 = instance.transform.position;
            var vp2 = camera.WorldToViewportPoint(wp2);
            Debug.Log($"[ModelLayerDiag] tower world={wp2} viewport={vp2}");

            var rt = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32);
            camera.targetTexture = rt;
            camera.Render();
            GL.Flush();
            System.Threading.Thread.Sleep(200);
            GL.Flush();

            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            camera.targetTexture = null;

            var bytes = texture.EncodeToPNG();
            var projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? ".";
            var outputPath = Path.Combine(projectRoot, "artifacts", "model-layer-diag.png");
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            File.WriteAllBytes(outputPath, bytes);

            // Analyze: fraction of non-background pixels (should be > 0 if anything rendered)
            var bg = new Color(0.906f, 0.839f, 0.690f, 1f);
            var nonBg = 0;
            var total = 0;
            var samples = texture.GetPixels32();
            var bgR = (byte)Mathf.RoundToInt(bg.r * 255f);
            var bgG = (byte)Mathf.RoundToInt(bg.g * 255f);
            var bgB = (byte)Mathf.RoundToInt(bg.b * 255f);
            foreach (var px in samples)
            {
                var delta = Mathf.Abs((int)px.r - bgR) + Mathf.Abs((int)px.g - bgG) + Mathf.Abs((int)px.b - bgB);
                if (delta > 8)
                {
                    nonBg++;
                }
                total++;
            }

            Object.DestroyImmediate(cube);
            Object.DestroyImmediate(instance);
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(cameraObject);
            Object.DestroyImmediate(lightObject);

            Debug.Log($"[ModelLayerDiag] Saved {outputPath}; nonBackgroundPct={(nonBg * 100f / total):F2}%");
        }
    }
}
