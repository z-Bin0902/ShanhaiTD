using UnityEngine;

namespace ShanhaiTD.Presentation
{
    /// <summary>Authored ink-puppet poses. No Animator/Update clock and no rules mutation.</summary>
    public sealed class PaintedEnemyAnimator : MonoBehaviour
    {
        public const string ResourcePath = "Art/Production/enemy_mokui_p10";
        // Source-pixel calibration, top-left origin. The outstretched swipe needs a
        // slightly wider cell; every pose uses the same density, including the ink remains.
        private static readonly int[] Columns = { 0, 360, 758, 1090, 1448 };
        private static readonly int[] Rows = { 0, 374, 748, 1086 };
        private static readonly Vector2[] Feet = {
            new Vector2(178, 355), new Vector2(550, 355), new Vector2(916, 355), new Vector2(1278, 355),
            new Vector2(176, 706), new Vector2(535, 706), new Vector2(916, 706), new Vector2(1290, 706),
            new Vector2(178, 1048), new Vector2(550, 1048), new Vector2(912, 1048), new Vector2(1278, 1048)
        };
        private static readonly int[] Walk = { 1, 2, 3, 2 };
        private Mesh _mesh;
        private MeshRenderer _renderer;
        private Vector3[] _vertices;
        private Vector2[] _uv;
        private MaterialPropertyBlock _tint;
        public int CurrentPose { get; private set; } = -1;
        public float DisplayedAlpha { get; private set; } = 1f;

        // The existing portrait owner releases this mesh and caches the shared material.
        public void Initialize(Mesh ownedPortraitMesh, MeshRenderer renderer)
        {
            _mesh = ownedPortraitMesh;
            _renderer = renderer;
            _mesh.MarkDynamic();
            _vertices = _mesh.vertices;
            _uv = new Vector2[_vertices.Length];
            var colors = new Color[_vertices.Length];
            for (var i = 0; i < colors.Length; i++) colors[i] = Color.white;
            _mesh.colors = colors;
            _tint = new MaterialPropertyBlock();
            ApplyPose(0);
        }

        public void Sample(float clock, float attackAge, bool moving, float hitRemaining,
            bool dying, float deathAge, float deathDuration)
        {
            var attacking = attackAge >= 0f && attackAge < 0.30f;
            var pose = moving ? Walk[Mathf.FloorToInt(Mathf.Max(0f, clock) * 8f) % Walk.Length] : 0;
            if (hitRemaining > 0f) pose = 7;
            // Do not interrupt the swipe with a hit pose before its committed contact.
            if (attacking)
                pose = attackAge < (float)CombatVisualTimeline.EnemyContactDelay ? 4 : attackAge < 0.21f ? 5 : 6;
            DisplayedAlpha = 1f;
            if (dying)
            {
                var progress = Mathf.Clamp01(deathAge / Mathf.Max(0.001f, deathDuration));
                pose = progress < 0.22f ? 8 : progress < 0.48f ? 9 : progress < 0.74f ? 10 : 11;
                DisplayedAlpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.70f, 1f, progress));
            }
            ApplyPose(pose);
            // Each frame is genuinely drawn; do not rotate/shrink a walking card to fake death.
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            var flash = !dying ? Mathf.Clamp01(hitRemaining / 0.16f) : 0f;
            var color = Color.Lerp(Color.white, new Color(1f, 0.90f, 0.69f), flash * 0.65f);
            color.a = DisplayedAlpha;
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
            var left = Columns[col]; var right = Columns[col + 1];
            var top = Rows[row]; var bottom = Rows[row + 1];
            var feet = Feet[pose];
            for (var i = 0; i < 8; i++)
            {
                var column = i % 4;
                var u = column == 0 ? 0f : column == 1 ? 0.32f : column == 2 ? 0.68f : 1f;
                var x = Mathf.Lerp(left, right, u);
                var y = i < 4 ? bottom : top;
                _vertices[i] = new Vector3((x - feet.x) / 350f, (feet.y - y) / 350f, 0f);
                _uv[i] = new Vector2(x / 1448f, 1f - y / 1086f);
            }
            _mesh.vertices = _vertices;
            _mesh.uv = _uv;
            _mesh.RecalculateBounds();
        }
    }
}
