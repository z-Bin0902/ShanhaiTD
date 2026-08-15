using UnityEngine;

namespace ShanhaiTD.Runtime
{
    /// <summary>
    /// Minimal runtime proof that the expected project and build reached the device.
    /// Keep this dependency-free so the P0 boot scene remains easy to diagnose.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BootMarker : MonoBehaviour
    {
        public const int TargetFrameRate = 60;
        public const string ProductLabel = "SHANHAI TD";

        private const float HorizontalMargin = 24f;
        private const float LabelHeight = 44f;
        private const float VersionOverlaySeconds = 4f;

        private GUIStyle _versionStyle;
        private string _versionLabel;
        private float _hideVersionAtRealtime;

        public static string VersionLabel => $"{ProductLabel}  |  {Application.version}";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyFrameRateBeforeSceneLoad()
        {
            // Mobile targets can otherwise inherit a device-dependent frame cap.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFrameRate;
        }

        private void Awake()
        {
            ApplyFrameRateBeforeSceneLoad();
            _versionLabel = VersionLabel;
            _hideVersionAtRealtime = Time.realtimeSinceStartup + VersionOverlaySeconds;

            Debug.Log(
                $"[Boot] {_versionLabel}; Unity {Application.unityVersion}; " +
                $"platform {Application.platform}; target {Application.targetFrameRate} FPS.",
                this);
        }

        private void OnGUI()
        {
            // This is a boot diagnostic, not permanent game UI. Keeping it briefly visible
            // makes screenshots and interactive HUD controls free of an overlapping label.
            if (Time.realtimeSinceStartup >= _hideVersionAtRealtime)
            {
                return;
            }

            _versionLabel ??= VersionLabel;

            if (_versionStyle == null)
            {
                _versionStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleRight,
                    fontSize = Mathf.Clamp(Screen.height / 38, 16, 32),
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(0.94f, 0.89f, 0.73f, 0.92f) }
                };
            }

            var safeArea = Screen.safeArea;
            // Screen.safeArea uses a bottom-left origin while IMGUI uses top-left.
            var labelRect = new Rect(
                safeArea.x + HorizontalMargin,
                Screen.height - safeArea.yMin - LabelHeight,
                Mathf.Max(0f, safeArea.width - HorizontalMargin * 2f),
                LabelHeight);

            GUI.Label(labelRect, _versionLabel, _versionStyle);
        }
    }
}
