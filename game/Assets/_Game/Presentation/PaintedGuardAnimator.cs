using UnityEngine;
using UnityEngine.Rendering;

namespace ShanhaiTD.Presentation
{
    /// <summary>
    /// Eight authored poses in unified 3.8-head-tall qinglv-shanshui style (1536x768, 4x2 grid
    /// of 384x384 cells), sampled strictly by the deterministic battle clock.
    /// </summary>
    public sealed class PaintedGuardAnimator : MonoBehaviour
    {
        private const float AtlasWidth = 1536f;
        private const float AtlasHeight = 768f;
        private const float CellSize = 384f;
        private const float FootMarginFromBottom = 24f;
        private const float PixelsPerUnit = 304f;

        private static readonly int[] Walk = { 1, 2, 3, 2 };
        private readonly Vector3[] _vertices = new Vector3[4];
        private readonly Vector2[] _uv = new Vector2[4];
        private MaterialPropertyBlock _tint;
        private Mesh _mesh;
        private MeshRenderer _renderer;

        public int CurrentPose { get; private set; } = -1;

        public void Initialize(Material material)
        {
            // Unity native objects cannot be created by a MonoBehaviour field initializer.
            _tint = new MaterialPropertyBlock();
            _mesh = new Mesh { name = "Guard P8 pose card" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            _mesh.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
            _mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = gameObject.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = material;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            ApplyPose(0);
        }

        public void Sample(float clock, float attackAge, bool moving, float hitRemaining,
            bool dying, float deathAge, float deathDuration)
        {
            var pose = moving ? Walk[Mathf.FloorToInt(clock * 9f) % Walk.Length] : 0;
            // Plant the feet during attacks; the authored thrust, rather than whole-body
            // sliding / spear rotation, provides the contact silhouette at 0.10 seconds.
            if (attackAge >= 0f && attackAge < 0.28f)
                pose = attackAge < 0.10f ? 4 : attackAge < 0.18f ? 5 : 6;
            if (dying) pose = 7;
            ApplyPose(pose);
            var recoil = !dying ? Mathf.Sin(Mathf.Clamp01(hitRemaining / 0.16f) * Mathf.PI) : 0f;
            transform.localPosition = new Vector3(-0.045f * recoil, 0f, 0f);
            transform.localRotation = Quaternion.Euler(0f, 0f, recoil * 4f);
            var color = Color.Lerp(Color.white, new Color(1f, 0.68f, 0.50f), recoil);
            if (dying)
            {
                var progress = Mathf.Clamp01(deathAge / deathDuration);
                color = new Color(0.84f, 0.80f, 0.70f,
                    1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 1f, progress)));
            }
            _tint.SetColor("_White", color);
            _tint.SetColor("_Color", color);
            _renderer.SetPropertyBlock(_tint);
        }

        private void ApplyPose(int pose)
        {
            if (CurrentPose == pose) return;
            CurrentPose = pose;

            var col = pose % 4;
            var row = pose / 4;
            var xMin = col * CellSize;
            var xMax = xMin + CellSize;
            var yMin = row * CellSize;
            var yMax = yMin + CellSize;
            var footX = xMin + CellSize * 0.5f;
            var footY = yMax - FootMarginFromBottom;

            var left = (xMin - footX) / PixelsPerUnit;
            var right = (xMax - footX) / PixelsPerUnit;
            var bottom = (footY - yMax) / PixelsPerUnit;
            var top = (footY - yMin) / PixelsPerUnit;

            _vertices[0] = new Vector3(left, bottom, 0f);
            _vertices[1] = new Vector3(right, bottom, 0f);
            _vertices[2] = new Vector3(left, top, 0f);
            _vertices[3] = new Vector3(right, top, 0f);
            _uv[0] = new Vector2(xMin / AtlasWidth, 1f - yMax / AtlasHeight);
            _uv[1] = new Vector2(xMax / AtlasWidth, 1f - yMax / AtlasHeight);
            _uv[2] = new Vector2(xMin / AtlasWidth, 1f - yMin / AtlasHeight);
            _uv[3] = new Vector2(xMax / AtlasWidth, 1f - yMin / AtlasHeight);
            _mesh.vertices = _vertices;
            _mesh.uv = _uv;
            _mesh.RecalculateBounds();
        }

        private void OnDestroy()
        {
            if (_mesh == null) return;
            if (Application.isPlaying) Destroy(_mesh); else DestroyImmediate(_mesh);
        }
    }
}
