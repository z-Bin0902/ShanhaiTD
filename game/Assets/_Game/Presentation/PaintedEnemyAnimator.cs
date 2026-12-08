using ShanhaiTD.Content;
using UnityEngine;

namespace ShanhaiTD.Presentation
{
    /// <summary>
    /// Authored multi-pose enemy sprite animator. Supports both the 12-pose MoKui sheet
    /// (<see cref="ResourcePath"/>) and the unified 8-pose-per-species Shanhai creature atlas
    /// (<see cref="ShanhaiAtlasResourcePath"/>) covering ShanZao, JiYuan, JiaXiao and MoYa.
    /// Never mutates authoritative combat rules or uses Unity's wall-clock Animator.
    /// </summary>
    public sealed class PaintedEnemyAnimator : MonoBehaviour
    {
        public const string ResourcePath = "Art/Production/enemy_mokui_p10";
        public const string ShanhaiAtlasResourcePath = "Art/Production/enemies_shanhai_p16";

        // 12-pose MoKui uniform grid (1536x1152, 4x3 of 384x384 cells, feet 22px above bottom)
        private const float MoKuiAtlasWidth = 1536f;
        private const float MoKuiAtlasHeight = 1152f;
        private const float MoKuiCellSize = 384f;
        private const float MoKuiFootMargin = 22f;
        private const float MoKuiPixelsPerUnit = 300f;

        // 8-pose Shanhai species atlas (2048x1024, 8 cols x 4 rows of 256x256 cells)
        private const float SpeciesAtlasWidth = 2048f;
        private const float SpeciesAtlasHeight = 1024f;
        private const float SpeciesCellSize = 256f;

        private static readonly int[] GroundWalk = { 1, 2, 3, 2 };
        private static readonly int[] AirFlap = { 0, 1, 2, 3, 2, 1 };

        private Mesh _mesh;
        private MeshRenderer _renderer;
        private Vector3[] _vertices;
        private Vector2[] _uv;
        private MaterialPropertyBlock _tint;
        private bool _useSpeciesAtlas;
        private EnemyArchetype _archetype = EnemyArchetype.MoKui;
        private int _speciesRow;

        public int CurrentPose { get; private set; } = -1;
        public float DisplayedAlpha { get; private set; } = 1f;

        /// <summary>Initializes the 12-pose MoKui ink-puppet sheet.</summary>
        public void Initialize(Mesh ownedPortraitMesh, MeshRenderer renderer)
        {
            _useSpeciesAtlas = false;
            _archetype = EnemyArchetype.MoKui;
            BindMeshAndRenderer(ownedPortraitMesh, renderer);
            ApplyPose(0);
        }

        /// <summary>
        /// Initializes an 8-pose Shanhai species row (ShanZao, JiYuan, JiaXiao, or MoYa)
        /// from the unified 2048x1024 creature action atlas.
        /// </summary>
        public void InitializeSpecies(Mesh ownedPortraitMesh, MeshRenderer renderer, EnemyArchetype archetype)
        {
            _useSpeciesAtlas = true;
            _archetype = archetype;
            _speciesRow = archetype switch
            {
                EnemyArchetype.ShanZao => 0,
                EnemyArchetype.JiYuan => 1,
                EnemyArchetype.JiaXiao => 2,
                EnemyArchetype.MoYa => 3,
                _ => 0
            };
            BindMeshAndRenderer(ownedPortraitMesh, renderer);
            ApplyPose(0);
        }

        private void BindMeshAndRenderer(Mesh ownedPortraitMesh, MeshRenderer renderer)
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
            CurrentPose = -1;
        }

        public void Sample(float clock, float attackAge, bool moving, float hitRemaining,
            bool dying, float deathAge, float deathDuration)
        {
            if (!_useSpeciesAtlas)
            {
                SampleMoKui12(clock, attackAge, moving, hitRemaining, dying, deathAge, deathDuration);
                return;
            }

            SampleSpecies8(clock, attackAge, moving, hitRemaining, dying, deathAge, deathDuration);
        }

        private void SampleMoKui12(float clock, float attackAge, bool moving, float hitRemaining,
            bool dying, float deathAge, float deathDuration)
        {
            var attacking = attackAge >= 0f && attackAge < 0.30f;
            var pose = moving ? GroundWalk[Mathf.FloorToInt(Mathf.Max(0f, clock) * 8f) % GroundWalk.Length] : 0;
            if (hitRemaining > 0f) pose = 7;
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
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            ApplyTint(dying, hitRemaining);
        }

        private void SampleSpecies8(float clock, float attackAge, bool moving, float hitRemaining,
            bool dying, float deathAge, float deathDuration)
        {
            var attacking = attackAge >= 0f && attackAge < 0.30f;
            int pose;
            if (_archetype == EnemyArchetype.MoYa)
            {
                // Flying crows continuously flap even if momentarily slowed, cycling 4 wing poses.
                pose = moving
                    ? AirFlap[Mathf.FloorToInt(Mathf.Max(0f, clock) * 9.5f) % AirFlap.Length]
                    : 0;
            }
            else
            {
                var fps = _archetype == EnemyArchetype.JiYuan ? 10.5f :
                          _archetype == EnemyArchetype.JiaXiao ? 6.5f : 8.5f;
                pose = moving
                    ? GroundWalk[Mathf.FloorToInt(Mathf.Max(0f, clock) * fps) % GroundWalk.Length]
                    : 0;
            }

            if (hitRemaining > 0f) pose = 6;
            if (attacking)
                pose = attackAge < (float)CombatVisualTimeline.EnemyContactDelay ? 4 : attackAge < 0.22f ? 5 : 0;

            DisplayedAlpha = 1f;
            if (dying)
            {
                var progress = Mathf.Clamp01(deathAge / Mathf.Max(0.001f, deathDuration));
                pose = progress < 0.24f ? 6 : 7;
                DisplayedAlpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 1f, progress));
            }

            ApplyPose(pose);
            var recoil = !dying && hitRemaining > 0f
                ? Mathf.Sin(Mathf.Clamp01(hitRemaining / 0.16f) * Mathf.PI)
                : 0f;
            var hover = !dying && _archetype == EnemyArchetype.MoYa && !ExperienceSettings.ReducedMotion
                ? Mathf.Sin(clock * 5.2f) * 0.025f
                : 0f;
            transform.localPosition = new Vector3(-0.03f * recoil, hover, 0f);
            transform.localRotation = Quaternion.identity;
            ApplyTint(dying, hitRemaining);
        }

        private void ApplyTint(bool dying, float hitRemaining)
        {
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

            if (!_useSpeciesAtlas)
            {
                var col = pose % 4;
                var row = pose / 4;
                var left = col * MoKuiCellSize;
                var right = left + MoKuiCellSize;
                var top = row * MoKuiCellSize;
                var bottom = top + MoKuiCellSize;
                var footX = left + MoKuiCellSize * 0.5f;
                var footY = bottom - MoKuiFootMargin;
                for (var i = 0; i < _vertices.Length; i++)
                {
                    var column = i % 4;
                    var u = column == 0 ? 0f : column == 1 ? 0.32f : column == 2 ? 0.68f : 1f;
                    var x = Mathf.Lerp(left, right, u);
                    var y = i < 4 ? bottom : top;
                    _vertices[i] = new Vector3((x - footX) / MoKuiPixelsPerUnit, (footY - y) / MoKuiPixelsPerUnit, 0f);
                    _uv[i] = new Vector2(x / MoKuiAtlasWidth, 1f - y / MoKuiAtlasHeight);
                }
            }
            else
            {
                var left = pose * SpeciesCellSize;
                var right = left + SpeciesCellSize;
                var top = _speciesRow * SpeciesCellSize;
                var bottom = top + SpeciesCellSize;
                var footX = left + SpeciesCellSize * 0.5f;
                // Ground beasts plant feet 18px above cell bottom; flying MoYa hovers above road shadow.
                var footMargin = _archetype == EnemyArchetype.MoYa ? 86f : 18f;
                var footY = bottom - footMargin;
                var pixelsPerUnit = _archetype == EnemyArchetype.JiaXiao ? 216f :
                                    _archetype == EnemyArchetype.MoYa ? 210f : 220f;
                for (var i = 0; i < _vertices.Length; i++)
                {
                    var column = i % 4;
                    var u = column == 0 ? 0f : column == 1 ? 0.32f : column == 2 ? 0.68f : 1f;
                    var x = Mathf.Lerp(left, right, u);
                    var y = i < 4 ? bottom : top;
                    _vertices[i] = new Vector3((x - footX) / pixelsPerUnit, (footY - y) / pixelsPerUnit, 0f);
                    _uv[i] = new Vector2(x / SpeciesAtlasWidth, 1f - y / SpeciesAtlasHeight);
                }
            }

            _mesh.vertices = _vertices;
            _mesh.uv = _uv;
            _mesh.RecalculateBounds();
        }
    }
}
