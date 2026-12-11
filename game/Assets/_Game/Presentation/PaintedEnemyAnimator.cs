using ShanhaiTD.Content;
using UnityEngine;

namespace ShanhaiTD.Presentation
{
    /// <summary>
    /// Authored multi-pose enemy sprite animator. Supports both the 12-pose MoKui sheet
    /// (<see cref="ResourcePath"/>) and the unified 8-pose-per-species Shanhai creature atlas
    /// (<see cref="ShanhaiAtlasResourcePath"/>) covering ShanZao, JiYuan, JiaXiao and MoYa.
    /// Includes facing-aware lunges/recoils, foot-anchored squash-and-stretch, MoYa outer-wing
    /// mesh flex, and ferocious engaged melee duel poise without mutating transform.localScale.
    /// </summary>
    public sealed class PaintedEnemyAnimator : MonoBehaviour
    {
        public const string ResourcePath = "Art/Production/enemy_mokui_p10";
        public const string ShanhaiAtlasResourcePath = "Art/Production/enemies_shanhai_p16";
        public const string BossResourcePath = "Art/Production/enemy_jiuwei_boss";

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
        private Vector3[] _baseVertices;
        private Vector3[] _vertices;
        private Vector2[] _uv;
        private MaterialPropertyBlock _tint;
        private bool _useSpeciesAtlas;
        private bool _isBoss;
        private bool _isBossEnraged;
        private EnemyArchetype _archetype = EnemyArchetype.MoKui;
        private int _speciesRow;
        private bool _verticesDeformed;

        public int CurrentPose { get; private set; } = -1;
        public float DisplayedAlpha { get; private set; } = 1f;

        /// <summary>Initializes the 12-pose MoKui ink-puppet sheet.</summary>
        public void Initialize(Mesh ownedPortraitMesh, MeshRenderer renderer)
        {
            _useSpeciesAtlas = false;
            _isBoss = false;
            _isBossEnraged = false;
            _archetype = EnemyArchetype.MoKui;
            BindMeshAndRenderer(ownedPortraitMesh, renderer);
            ApplyPose(0);
        }

        /// <summary>Initializes the 12-pose 1536x1152 Nine-Tailed Fox Boss sheet (讹火九尾).</summary>
        public void InitializeBoss(Mesh ownedPortraitMesh, MeshRenderer renderer)
        {
            _useSpeciesAtlas = false;
            _isBoss = true;
            _isBossEnraged = false;
            _archetype = EnemyArchetype.JiuWei;
            BindMeshAndRenderer(ownedPortraitMesh, renderer);
            ApplyPose(0);
        }

        public void SetBossEnraged(bool enraged)
        {
            _isBossEnraged = enraged;
        }

        /// <summary>
        /// Initializes an 8-pose Shanhai species row (ShanZao, JiYuan, JiaXiao, or MoYa)
        /// from the unified 2048x1024 creature action atlas.
        /// </summary>
        public void InitializeSpecies(Mesh ownedPortraitMesh, MeshRenderer renderer, EnemyArchetype archetype)
        {
            _useSpeciesAtlas = true;
            _isBoss = false;
            _isBossEnraged = false;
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
            var src = _mesh.vertices;
            _baseVertices = new Vector3[src.Length];
            _vertices = new Vector3[src.Length];
            for (var i = 0; i < src.Length; i++)
            {
                _baseVertices[i] = src[i];
                _vertices[i] = src[i];
            }
            _uv = new Vector2[_vertices.Length];
            var colors = new Color[_vertices.Length];
            for (var i = 0; i < colors.Length; i++) colors[i] = Color.white;
            _mesh.colors = colors;
            _tint = new MaterialPropertyBlock();
            _verticesDeformed = false;
            CurrentPose = -1;
        }

        public void Sample(
            float clock,
            float attackAge,
            bool moving,
            float hitRemaining,
            bool dying,
            float deathAge,
            float deathDuration,
            bool engaged = false)
        {
            if (!_useSpeciesAtlas)
            {
                SampleMoKui12(clock, attackAge, moving, hitRemaining, dying, deathAge, deathDuration, engaged);
                return;
            }

            SampleSpecies8(clock, attackAge, moving, hitRemaining, dying, deathAge, deathDuration, engaged);
        }

        private void SampleMoKui12(
            float clock,
            float attackAge,
            bool moving,
            float hitRemaining,
            bool dying,
            float deathAge,
            float deathDuration,
            bool engaged)
        {
            var safeClock = Mathf.Max(0f, clock);
            var attacking = attackAge >= 0f && attackAge < 0.30f;
            var walkPhase = safeClock * (_isBoss ? (_isBossEnraged ? 6.8f : 5.4f) : 8f);
            var pose = moving ? GroundWalk[Mathf.FloorToInt(walkPhase) % GroundWalk.Length] : 0;
            if (hitRemaining > 0f && !moving && !attacking) pose = 7;
            if (attacking)
            {
                pose = attackAge < (float)CombatVisualTimeline.EnemyContactDelay ? 4 : attackAge < 0.21f ? 5 : 6;
            }

            DisplayedAlpha = 1f;
            if (dying)
            {
                var progress = Mathf.Clamp01(deathAge / Mathf.Max(0.001f, deathDuration));
                pose = progress < 0.22f ? 8 : progress < 0.48f ? 9 : progress < 0.74f ? 10 : 11;
                DisplayedAlpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.70f, 1f, progress));
            }

            ApplyPose(pose);

            var facingSign = transform.localScale.x < 0f ? -1f : 1f;
            var forwardOffset = 0f;
            var offsetY = 0f;
            var forwardTiltZ = 0f;
            var squashX = 1f;
            var stretchY = 1f;
            var topShearX = 0f;
            var shouldDeform = false;

            if (!dying && !ExperienceSettings.ReducedMotion)
            {
                var recoil = hitRemaining > 0f ? Mathf.Sin(Mathf.Clamp01(hitRemaining / 0.16f) * Mathf.PI) : 0f;
                if (recoil > 0.001f)
                {
                    shouldDeform = true;
                    forwardOffset -= (moving ? 0.024f : 0.044f) * recoil;
                    forwardTiltZ += 4.6f * recoil;
                    squashX += 0.080f * recoil;
                    stretchY -= 0.080f * recoil;
                    topShearX -= 0.065f * recoil;
                }

                if (attacking)
                {
                    shouldDeform = true;
                    var contact = (float)CombatVisualTimeline.EnemyContactDelay;
                    if (attackAge < contact)
                    {
                        var windup = Mathf.Sin((attackAge / Mathf.Max(0.01f, contact)) * Mathf.PI * 0.5f);
                        forwardOffset -= 0.024f * windup;
                        forwardTiltZ += 3.8f * windup;
                        squashX += 0.065f * windup;
                        stretchY -= 0.068f * windup;
                        topShearX -= 0.048f * windup;
                    }
                    else
                    {
                        var swipe = Mathf.Sin(Mathf.Clamp01((attackAge - contact) / (0.30f - contact)) * Mathf.PI);
                        forwardOffset += 0.060f * swipe;
                        offsetY += 0.013f * swipe;
                        forwardTiltZ -= 5.4f * swipe;
                        squashX += 0.042f * swipe;
                        stretchY -= 0.025f * swipe;
                        topShearX += 0.085f * swipe;
                    }
                }
                else if (moving)
                {
                    shouldDeform = true;
                    var stepSin = Mathf.Sin(walkPhase * Mathf.PI);
                    offsetY += Mathf.Abs(Mathf.Sin(walkPhase * Mathf.PI * 0.5f)) * 0.026f;
                    forwardTiltZ += -2.8f + stepSin * 1.8f;
                    squashX -= 0.036f * stepSin;
                    stretchY += 0.040f * stepSin;
                    topShearX += 0.042f;
                }
                else if (engaged)
                {
                    // Ferocious blocked duel stance: pose stays 0 while body snarls & weaves.
                    shouldDeform = true;
                    var snarl = Mathf.Sin(safeClock * 5.8f);
                    var prowl = Mathf.Sin(safeClock * 2.9f + 1.4f);
                    forwardOffset += 0.016f * prowl;
                    offsetY += Mathf.Abs(snarl) * 0.011f;
                    forwardTiltZ += -2.4f + snarl * 2.2f;
                    squashX += 0.032f * snarl;
                    stretchY -= 0.030f * snarl;
                    topShearX += 0.032f + 0.022f * prowl;
                }
                else
                {
                    offsetY += Mathf.Sin(safeClock * 3.2f) * 0.006f;
                }
            }

            ApplyDynamicVertices(shouldDeform, squashX, stretchY, topShearX, wingFlapLift: 0f);

            transform.localPosition = dying
                ? Vector3.zero
                : new Vector3(forwardOffset * facingSign, offsetY, 0f);
            transform.localRotation = dying
                ? Quaternion.identity
                : Quaternion.Euler(0f, 0f, forwardTiltZ * facingSign);
            ApplyTint(dying, hitRemaining);
        }

        private void SampleSpecies8(
            float clock,
            float attackAge,
            bool moving,
            float hitRemaining,
            bool dying,
            float deathAge,
            float deathDuration,
            bool engaged)
        {
            var safeClock = Mathf.Max(0f, clock);
            var attacking = attackAge >= 0f && attackAge < 0.38f;
            int pose;
            var strideLift = 0f;
            var walkPhase = 0f;

            if (_archetype == EnemyArchetype.MoYa)
            {
                walkPhase = safeClock * 6.8f;
                pose = moving
                    ? AirFlap[Mathf.FloorToInt(walkPhase) % AirFlap.Length]
                    : 0;
            }
            else
            {
                var fps = _archetype == EnemyArchetype.JiYuan ? 7.8f :
                          _archetype == EnemyArchetype.JiaXiao ? 5.0f : 6.5f;
                walkPhase = safeClock * fps;
                var combatCrouch = (_archetype == EnemyArchetype.JiYuan && (engaged || (attackAge >= 0f && attackAge < 1.8f))) ? 1 : 0;
                pose = moving
                    ? GroundWalk[Mathf.FloorToInt(walkPhase) % GroundWalk.Length]
                    : combatCrouch;
                if (moving && !dying && !attacking && !ExperienceSettings.ReducedMotion)
                {
                    strideLift = Mathf.Abs(Mathf.Sin(walkPhase * Mathf.PI * 0.5f)) * 0.019f;
                }
            }

            if (hitRemaining > 0f && !moving && !attacking) pose = 6;
            if (attacking)
            {
                var recoverPose = _archetype == EnemyArchetype.JiYuan ? 1 : 0;
                pose = attackAge < (float)CombatVisualTimeline.EnemyContactDelay ? 4 : attackAge < 0.28f ? 5 : recoverPose;
            }

            DisplayedAlpha = 1f;
            if (dying)
            {
                var progress = Mathf.Clamp01(deathAge / Mathf.Max(0.001f, deathDuration));
                pose = progress < 0.28f ? 6 : 7;
                DisplayedAlpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 1f, progress));
            }

            ApplyPose(pose);

            var facingSign = transform.localScale.x < 0f ? -1f : 1f;
            var recoil = !dying && hitRemaining > 0f
                ? Mathf.Sin(Mathf.Clamp01(hitRemaining / 0.16f) * Mathf.PI)
                : 0f;

            var recoilDist = _archetype == EnemyArchetype.JiaXiao ? 0.026f : (moving ? 0.026f : 0.044f);
            var forwardOffset = -recoilDist * recoil;
            var offsetY = strideLift;
            var forwardTiltZ = recoil * (_archetype == EnemyArchetype.JiaXiao ? 3.0f : 4.8f);
            var squashX = 1f + 0.075f * recoil;
            var stretchY = 1f - 0.075f * recoil;
            var topShearX = -0.060f * recoil;
            var wingFlapLift = 0f;
            var shouldDeform = recoil > 0.001f;

            if (!dying && !ExperienceSettings.ReducedMotion)
            {
                if (_archetype == EnemyArchetype.MoYa)
                {
                    shouldDeform = true;
                    var flapSin = Mathf.Sin(safeClock * 6.8f * Mathf.PI * 0.66f);
                    offsetY = Mathf.Sin(safeClock * 4.8f) * 0.042f + Mathf.Cos(safeClock * 2.4f) * 0.014f;
                    forwardTiltZ += moving ? (-3.2f + flapSin * 3.4f) : (flapSin * 1.6f);
                    wingFlapLift = flapSin * 0.075f;
                    topShearX += moving ? 0.036f : 0f;
                }
                else if (attacking)
                {
                    shouldDeform = true;
                    var contact = (float)CombatVisualTimeline.EnemyContactDelay;
                    if (attackAge < contact)
                    {
                        var windup = Mathf.Sin((attackAge / Mathf.Max(0.01f, contact)) * Mathf.PI * 0.5f);
                        var backPull = _archetype == EnemyArchetype.JiaXiao ? 0.032f : 0.025f;
                        forwardOffset -= backPull * windup;
                        forwardTiltZ += 4.2f * windup;
                        squashX += (_archetype == EnemyArchetype.JiaXiao ? 0.085f : 0.065f) * windup;
                        stretchY -= (_archetype == EnemyArchetype.JiaXiao ? 0.082f : 0.068f) * windup;
                        topShearX -= 0.052f * windup;
                    }
                    else
                    {
                        var lunge = Mathf.Sin(Mathf.Clamp01((attackAge - contact) / (0.38f - contact)) * Mathf.PI);
                        var lungeDist = _archetype == EnemyArchetype.JiaXiao ? 0.074f : 0.060f;
                        forwardOffset += lungeDist * lunge;
                        offsetY += 0.014f * lunge;
                        forwardTiltZ -= (_archetype == EnemyArchetype.JiaXiao ? 6.4f : 5.2f) * lunge;
                        squashX += 0.046f * lunge;
                        stretchY -= 0.026f * lunge;
                        topShearX += (_archetype == EnemyArchetype.JiaXiao ? 0.095f : 0.082f) * lunge;
                    }
                }
                else if (moving)
                {
                    shouldDeform = true;
                    var stepSin = Mathf.Sin(walkPhase * Mathf.PI);
                    if (_archetype == EnemyArchetype.JiYuan)
                    {
                        offsetY *= 1.75f;
                        forwardTiltZ += -4.6f + stepSin * 2.4f;
                        squashX -= 0.042f * stepSin;
                        stretchY += 0.046f * stepSin;
                        topShearX += 0.065f;
                    }
                    else if (_archetype == EnemyArchetype.ShanZao)
                    {
                        offsetY *= 1.45f;
                        forwardTiltZ += -2.8f + stepSin * 2.3f;
                        squashX -= 0.038f * stepSin;
                        stretchY += 0.042f * stepSin;
                        topShearX += 0.045f;
                    }
                    else if (_archetype == EnemyArchetype.JiaXiao)
                    {
                        var stomp = Mathf.Abs(Mathf.Cos(walkPhase * Mathf.PI * 0.5f));
                        forwardTiltZ += -2.2f + Mathf.Sin(walkPhase * Mathf.PI * 0.5f) * 3.0f;
                        squashX += 0.046f * (stomp - 0.5f);
                        stretchY -= 0.044f * (stomp - 0.5f);
                        topShearX += 0.036f;
                    }
                }
                else if (engaged)
                {
                    shouldDeform = true;
                    var cadence = _archetype == EnemyArchetype.JiaXiao ? 4.4f : 6.0f;
                    var snarl = Mathf.Sin(safeClock * cadence);
                    var heave = Mathf.Sin(safeClock * (cadence * 0.5f) + 1.1f);
                    forwardOffset += (_archetype == EnemyArchetype.JiaXiao ? 0.020f : 0.016f) * heave;
                    offsetY += Mathf.Abs(snarl) * 0.012f;
                    forwardTiltZ += -2.6f + snarl * 2.2f;
                    squashX += 0.034f * snarl;
                    stretchY -= 0.032f * snarl;
                    topShearX += 0.036f + 0.022f * heave;
                }
                else
                {
                    offsetY += Mathf.Sin(safeClock * 3.0f) * 0.006f;
                }
            }

            ApplyDynamicVertices(shouldDeform, squashX, stretchY, topShearX, wingFlapLift);

            transform.localPosition = dying
                ? Vector3.zero
                : new Vector3(forwardOffset * facingSign, offsetY, 0f);
            transform.localRotation = dying
                ? Quaternion.identity
                : Quaternion.Euler(0f, 0f, forwardTiltZ * facingSign);
            ApplyTint(dying, hitRemaining);
        }

        private void ApplyDynamicVertices(
            bool deform,
            float squashX,
            float stretchY,
            float topShearX,
            float wingFlapLift)
        {
            if (_mesh == null || _baseVertices == null) return;
            if (!deform)
            {
                if (_verticesDeformed)
                {
                    for (var i = 0; i < _baseVertices.Length; i++)
                    {
                        _vertices[i] = _baseVertices[i];
                    }
                    _mesh.vertices = _vertices;
                    _verticesDeformed = false;
                }
                return;
            }

            for (var i = 0; i < _baseVertices.Length; i++)
            {
                var b = _baseVertices[i];
                var heightAboveFoot = Mathf.Max(0f, b.y);
                var vx = b.x * squashX + heightAboveFoot * topShearX;
                var vy = b.y * stretchY;
                if (Mathf.Abs(wingFlapLift) > 0.0001f)
                {
                    var col = i % 4;
                    if (col == 0 || col == 3)
                    {
                        vy += (i >= 4 ? 1f : 0.35f) * wingFlapLift;
                        vx *= 1f - wingFlapLift * 0.32f;
                    }
                }
                _vertices[i] = new Vector3(vx, vy, 0f);
            }
            _mesh.vertices = _vertices;
            _verticesDeformed = true;
        }

        private void ApplyTint(bool dying, float hitRemaining)
        {
            var flash = !dying && hitRemaining > 0f
                ? Mathf.Sin(Mathf.Clamp01(hitRemaining / 0.16f) * Mathf.PI)
                : 0f;
            var baseCol = Color.white;
            if (_isBoss && _isBossEnraged && !dying)
            {
                var pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.2f);
                baseCol = Color.Lerp(Color.white, new Color(1f, 0.80f, 0.62f), 0.16f + 0.18f * pulse);
            }
            var color = Color.Lerp(baseCol, new Color(1f, 0.93f, 0.72f), flash * 0.88f);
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
                    var v = new Vector3((x - footX) / MoKuiPixelsPerUnit, (footY - y) / MoKuiPixelsPerUnit, 0f);
                    _baseVertices[i] = v;
                    _vertices[i] = v;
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
                    var v = new Vector3((x - footX) / pixelsPerUnit, (footY - y) / pixelsPerUnit, 0f);
                    _baseVertices[i] = v;
                    _vertices[i] = v;
                    _uv[i] = new Vector2(x / SpeciesAtlasWidth, 1f - y / SpeciesAtlasHeight);
                }
            }

            _verticesDeformed = false;
            _mesh.vertices = _vertices;
            _mesh.uv = _uv;
            _mesh.RecalculateBounds();
        }

        /// <summary>
        /// Returns the exact UV rect and Resources texture path for pose 0 of any Shanhai beast,
        /// used by the Shanhai True-Naming Compendium (《山海正名录》) to display crisp painted portraits.
        /// </summary>
        public static Rect GetPortraitUvRect(EnemyArchetype kind, out string resourcePath)
        {
            if (kind == EnemyArchetype.MoKui)
            {
                resourcePath = ResourcePath;
                return new Rect(0f, 2f / 3f, 0.25f, 1f / 3f);
            }

            if (kind == EnemyArchetype.JiuWei)
            {
                resourcePath = BossResourcePath;
                return new Rect(0f, 2f / 3f, 0.25f, 1f / 3f);
            }

            resourcePath = ShanhaiAtlasResourcePath;
            var row = kind switch
            {
                EnemyArchetype.ShanZao => 0,
                EnemyArchetype.JiYuan => 1,
                EnemyArchetype.JiaXiao => 2,
                EnemyArchetype.MoYa => 3,
                _ => 0
            };
            return new Rect(0f, 1f - ((row + 1) * 0.25f), 0.125f, 0.25f);
        }
    }
}
