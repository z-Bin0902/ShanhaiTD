using UnityEngine;
using UnityEngine.Rendering;

namespace ShanhaiTD.Presentation
{
    /// <summary>Eight authored poses, sampled only by the battle clock (including pause / 2x).</summary>
    public sealed class PaintedGuardAnimator : MonoBehaviour
    {
        // Pixel rectangles and foot pivots are calibrated to guard_spear_p8, not guessed
        // from an equal grid: the extended spear deliberately uses a wider attack cell.
        private static readonly Rect[] Cells = {
            new Rect(0, 0, 443, 443), new Rect(443, 0, 444, 443),
            new Rect(887, 0, 444, 443), new Rect(1331, 0, 443, 443),
            new Rect(0, 443, 460, 444), new Rect(460, 443, 480, 444),
            new Rect(940, 443, 404, 444), new Rect(1344, 443, 430, 444)
        };
        private static readonly Vector2[] Feet = {
            new Vector2(190, 395), new Vector2(634, 395),
            new Vector2(1070, 396), new Vector2(1525, 397),
            new Vector2(201, 790), new Vector2(597, 790),
            new Vector2(1082, 790), new Vector2(1545, 800)
        };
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
            var color = Color.Lerp(Color.white, new Color(1f, 0.64f, 0.46f), recoil);
            if (dying)
            {
                var progress = Mathf.Clamp01(deathAge / deathDuration);
                color = new Color(0.82f, 0.78f, 0.68f,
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
            var cell = Cells[pose];
            var feet = Feet[pose];
            var pixelsPerUnit = pose < 4 ? 286f : 258f;
            var left = (cell.xMin - feet.x) / pixelsPerUnit;
            var right = (cell.xMax - feet.x) / pixelsPerUnit;
            var bottom = (feet.y - cell.yMax) / pixelsPerUnit;
            var top = (feet.y - cell.yMin) / pixelsPerUnit;
            _vertices[0] = new Vector3(left, bottom, 0);
            _vertices[1] = new Vector3(right, bottom, 0);
            _vertices[2] = new Vector3(left, top, 0);
            _vertices[3] = new Vector3(right, top, 0);
            // Source rectangles use a top-left origin; Unity UVs use bottom-left.
            _uv[0] = new Vector2(cell.xMin / 1774f, 1f - cell.yMax / 887f);
            _uv[1] = new Vector2(cell.xMax / 1774f, 1f - cell.yMax / 887f);
            _uv[2] = new Vector2(cell.xMin / 1774f, 1f - cell.yMin / 887f);
            _uv[3] = new Vector2(cell.xMax / 1774f, 1f - cell.yMin / 887f);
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
