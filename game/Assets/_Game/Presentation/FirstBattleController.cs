using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ShanhaiTD.Battle;
using ShanhaiTD.Content;
using ShanhaiTD.Core;
using UnityEngine;
using EntityId = ShanhaiTD.Core.EntityId;

namespace ShanhaiTD.Presentation
{
    public sealed partial class FirstBattleController : MonoBehaviour
    {
        private const float TickSeconds = 1f / 30f;
        private const int MaxTicksPerFrame = 8;
        private const float FooterClearance = 58f;
        private const uint BattleSeed = 0x5A17u;
        private const string BattleBackgroundResource = "Art/Battle/bg_juanjiao_v3";


        private static readonly Color DeepTeal = Hex(0x0B3A3B);
        private static readonly Color DeepTealLight = Hex(0x165052);
        private static readonly Color Ink = Hex(0x17282A);
        private static readonly Color Paper = Hex(0xE7D6B0);
        private static readonly Color PaperShadow = Hex(0xC7B98F);
        private static readonly Color Cinnabar = Hex(0xB5402F);
        private static readonly Color Gold = Hex(0xC9A85D);
        private static readonly Color MutedInk = Hex(0x667170);

        private PrototypeLevelDefinition _level;
        private string _levelTitle;
        private string[] _waveBriefs;
        private PrototypeBattle _battle;
        private double _tickAccumulator;
        private bool _showStory = true;
        private bool _paused;
        private int _speedMultiplier = 1;
        private int _selectedSiteIndex = -1;
        private string _notice = string.Empty;
        private float _noticeUntil;

        private Texture2D _whiteTexture;
        private Texture2D _paperTexture;
        private Texture2D _paperShadowTexture;
        private Texture2D _inkTexture;
        private Texture2D _tealTexture;
        private Texture2D _tealLightTexture;
        private Texture2D _redTexture;
        private Texture2D _goldTexture;
        private Texture2D _dimTexture;
        private Texture2D _circleTexture;
        private Texture2D _ringTexture;
        private Texture2D _mountainTexture;
        private Texture2D _roundedPaperTexture;
        private Texture2D _roundedPaperShadowTexture;
        private Texture2D _roundedInkTexture;
        private Texture2D _roundedTealLightTexture;
        private Texture2D _roundedRedTexture;
        private Texture2D _roundedGoldTexture;
        private Texture2D[] _battleCornerMasks;
        private Texture2D _battleBgTexture;
        private bool _debugBgLogged;
        private bool _layoutLogged;

        private GUIStyle _titleStyle;
        private GUIStyle _inkTitleStyle;
        private GUIStyle _hudStyle;
        private GUIStyle _hudStrongStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _bodyCenteredStyle;
        private GUIStyle _storyStyle;
        private GUIStyle _smallStyle;
        private GUIStyle _smallLightStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _redButtonStyle;
        private GUIStyle _goldButtonStyle;
        private GUIStyle _ghostButtonStyle;
        private GUIStyle _panelStyle;
        private GUIStyle _paperPanelStyle;
        private GUIStyle _sealStyle;
        private GUIStyle _enemyStyle;
        private GUIStyle _towerGlyphStyle;
        private GUIStyle _noticeStyle;
        private Font _font;
        private float _styledScale = -1f;

        private int[] _lastTowerCooldowns;
        private double[] _attackFlashUntil;
        // Advances only when the deterministic battle executes a fixed tick. Presentation
        // animation therefore freezes while paused and naturally follows 1x / 2x speed.
        private double _visualSimulationTime;
        private float[][] _pathCumulativeLengths;
        private float[] _pathLengths;
        private Rect _activeTowerPanelRect;

        // 3D model layer: authored prefabs render into a RenderTexture behind the IMGUI battlefield.
        private const float ModelFieldWorldWidth = 16f;
        // RT is created at runtime to match the on-screen battlefield area's aspect ratio and
        // pixel count (see EnsureModelLayer), so it is never stretched or blurred.
        // The current Mesh prefabs are useful geometry prototypes, but their flat shaded
        // blockout silhouettes are not readable at battlefield scale. Gameplay therefore
        // uses the authored transparent cartoon sprites; the prefab path remains available
        // for a later production-quality 3D asset pass.
        private const bool PreferGameplaySprites = true;
        // Camera tilt from vertical (degrees). A straight top-down view (90) shows only the
        // tower roofs, which reads as flat icons; tilting reveals the tower height so the 3D
        // models are actually visible. The 2D overlay is drawn with the same affine mapping
        // (z axis foreshortened by cos(tilt)), so towers stay aligned with roads/sites.
        // Kingdom-Rush-style tilted camera: ~30deg gives towers and enemies real volume
        // (an upright billboard is visible at this angle instead of lying flat like a
        // sticker under a top-down camera). The background ground plane is a procedurally
        // authored map whose roads/platforms already match the game coordinates, so the
        // whole scene tilts together with no path misalignment.
        private const float ModelCameraTilt = 30f;
        private const float EnemyAttackAnimationDuration = 0.30f;
        private const float GuardAttackAnimationDuration = 0.28f;
        private const float UnitDeathAnimationDuration = 0.46f;
        private const float OutcomeCombatVisualGraceDuration = 1.6f;
        // Enemy prefabs are authored close to their desired on-map size. Tower prefabs vary
        // more by silhouette and are normalized per archetype when instantiated.
        private const float EnemyModelScale = 1f;
        private static readonly Dictionary<string, GameObject> ModelPrefabCache = new Dictionary<string, GameObject>();
        private static readonly Dictionary<string, Mesh> DiscMeshCache = new Dictionary<string, Mesh>();
        private static readonly Dictionary<string, Mesh> GuardMeshCache = new Dictionary<string, Mesh>();
        // AI-generated portrait art, loaded as billboards that face the tilted camera.
        private static readonly Dictionary<string, Texture2D> PortraitCache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Material> BillboardMaterialCache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Sprite[]> PortraitWalkFrameCache =
            new Dictionary<string, Sprite[]>();
        private static UnityEngine.U2D.SpriteAtlas EnemyAnimationAtlas;

        private sealed class ModelMotionState
        {
            public Vector3 BaseLocalPosition;
            public Quaternion BaseLocalRotation;
            public Vector3 BaseLocalScale;
            public Vector3 ShadowLocalPosition;
            public Transform Shadow;
            public Transform PortraitVisual;
            public Vector3 PortraitVisualBasePosition;
            public Vector3 PortraitVisualBaseScale;
            public Quaternion PortraitVisualBaseRotation;
            public MeshRenderer PortraitRenderer;
            public Mesh PortraitMesh;
            public Vector3[] PortraitBaseVertices;
            public Vector3[] PortraitDeformedVertices;
            public Sprite[] PortraitFrames;
            public int PortraitFrameIndex;
            public MaterialPropertyBlock PortraitPropertyBlock;
            public float Phase;
            public double AnimationStartTime;
            public double AttackAnimationStartTime = -10d;
            public double HitAnimationUntil = -10d;
            public double DeathAnimationStartTime = -10d;
            public double VisualRetainUntil = -10d;
            public float FacingSign = 1f;
            public bool IsEnemy;
            public bool IsPortrait;
            public bool IsWingedPortrait;
            public bool IsGuard;
            public bool IsDying;
            public TowerArchetype? TowerKind;
            public TowerActionRig TowerActionRig;
            public bool GuardIsEngaged;
            public double GuardMovingUntil;
            public PaintedGuardAnimator GuardSprite;
            public PaintedEnemyAnimator EnemySprite;
            public double EnemyMovingUntil;
            public EntityId CounterattackTarget;
            public Transform GuardVisual;
            public Quaternion GuardVisualBaseRotation;
            public Vector3 GuardVisualBaseScale;
            public Transform GuardBody;
            public Transform GuardHead;
            public Transform GuardShield;
            public Transform GuardSpear;
            public Transform GuardLeftLeg;
            public Transform GuardRightLeg;
            public Vector3 GuardBodyBasePosition;
            public Vector3 GuardHeadBasePosition;
            public Vector3 GuardShieldBasePosition;
            public Vector3 GuardSpearBasePosition;
            public Quaternion GuardShieldBaseRotation;
            public Quaternion GuardSpearBaseRotation;
            public Quaternion GuardLeftLegBaseRotation;
            public Quaternion GuardRightLegBaseRotation;
        }

        private GameObject _modelRoot;
        private Camera _modelCamera;
        private Light _modelLight;
        private GameObject _modelGround;
        private RenderTexture _modelRt;
        private CombatFeedbackLayer _combatFeedback;
        private readonly Dictionary<int, GameObject> _towerModels = new Dictionary<int, GameObject>();
        private readonly Dictionary<ShanhaiTD.Core.EntityId, GameObject> _enemyModels = new Dictionary<ShanhaiTD.Core.EntityId, GameObject>();
        private readonly Dictionary<ShanhaiTD.Core.EntityId, GameObject> _guardModels = new Dictionary<ShanhaiTD.Core.EntityId, GameObject>();
        private readonly Dictionary<GameObject, ModelMotionState> _modelMotions = new Dictionary<GameObject, ModelMotionState>();
        private readonly Dictionary<int, double> _pendingTowerAttackTimes = new Dictionary<int, double>();
        private readonly Dictionary<EntityId, double> _pendingUnitAttackTimes = new Dictionary<EntityId, double>();
        private readonly CombatVisualTimeline _combatTimeline = new CombatVisualTimeline();
        private double _outcomeCombatVisualUntil = -10d;

        /// <summary>Raised after the player confirms leaving the battle from the pause panel.</summary>
        public event Action ReturnToCampaignRequested;

        /// <summary>Raised once when the battle reaches a final outcome. The flow owns the result screen.</summary>
        public event Action<bool, int, int> BattleEnded;

        /// <summary>The active battle rules instance; null while no battle is running. Read-only for tests and diagnostics.</summary>
        public PrototypeBattle Battle => _battle;

        private bool _confirmLeaveBattle;
        private bool _battleReportedOutcome;

        private void Awake()
        {
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.LandscapeLeft;

            CreateRuntimeTextures();
        }

        /// <summary>
        /// Starts a fresh battle for the given level and makes this controller visible.
        /// Every call creates a brand-new battle instance with a clean economy and army.
        /// </summary>
        public void BeginBattle(PrototypeLevelDefinition level, string displayTitle = null)
        {
            _level = level ?? throw new ArgumentNullException(nameof(level));
            TeardownModelLayer();
            // The campaign title comes from the chapter asset, so presentation does not
            // need to know how the catalogue is stored.
            _levelTitle = string.IsNullOrWhiteSpace(displayTitle) ? level.DisplayName : displayTitle;
            _waveBriefs = level.Waves.Select(wave => BuildWaveBrief(level, wave)).ToArray();
            LoadBattleBackground(level.BackgroundResource);
            enabled = true;
            RestartBattle(true);
            InitializeExperience();
        }

        /// <summary>
        /// Stops ticking and hides this controller. No enemies, selection, notice or battle
        /// state survives, so the next BeginBattle always starts from scratch.
        /// </summary>
        public void StopBattle()
        {
            _confirmLeaveBattle = false;
            _battleReportedOutcome = false;
            _notice = string.Empty;
            _battle = null;
            _level = null;
            TeardownModelLayer();
            enabled = false;
        }

        private void Update()
        {
            if (_battle == null)
            {
                return;
            }

            var steps = 0;
            _soundscape?.Update(_paused || _showStory);
            var visualDeltaThisFrame = 0f;
            if (!_showStory && !_paused && _battle.Outcome == PrototypeBattleOutcome.InProgress)
            {
                _tickAccumulator += Math.Min(Time.unscaledDeltaTime, 0.25f) * _speedMultiplier;
                while (_tickAccumulator >= TickSeconds && steps < MaxTicksPerFrame)
                {
                    _battle.Tick();
                    _visualSimulationTime += TickSeconds;
                    ProcessCombatEvents();
                    _tickAccumulator -= TickSeconds;
                    steps++;
                }

                if (steps == MaxTicksPerFrame && _tickAccumulator >= TickSeconds)
                {
                    _tickAccumulator %= TickSeconds;
                }

                if (steps > 0)
                {
                    var simulationDelta = steps * TickSeconds;
                    TrackAttackFlashes();
                    visualDeltaThisFrame = simulationDelta;
                }
            }
            else if (!_paused && !_battleReportedOutcome &&
                     _battle.Outcome != PrototypeBattleOutcome.InProgress &&
                     _outcomeCombatVisualUntil > _visualSimulationTime)
            {
                // Let the final projectile land and the last unit finish its fall before the
                // flow tears down the battle layer for the result screen.
                var visualDelta = Math.Min(Time.unscaledDeltaTime, 0.10f) * _speedMultiplier;
                _visualSimulationTime += visualDelta;
                visualDeltaThisFrame = visualDelta;
            }

            // Synchronize after the fixed ticks. Updating before them left models one frame
            // behind the path/health overlays and was especially visible at 2x speed.
            UpdateModelLayer();
            _combatFeedback?.Tick(visualDeltaThisFrame);
            if (!_paused && !_showStory)
            {
                FlushPendingCombatVisuals();
            }

            ObserveExperienceEvents();
            // A finished battle is reported even while paused or before the story card is
            // dismissed; the flow switches to the result screen as soon as possible.
            if (_battle.Outcome != PrototypeBattleOutcome.InProgress)
            {
                ReportOutcomeOnce();
            }
        }

        private void ReportOutcomeOnce()
        {
            if (_battleReportedOutcome)
            {
                return;
            }

            if (!_paused && !_showStory && _outcomeCombatVisualUntil < 0d && HasPendingCombatPresentation())
            {
                _outcomeCombatVisualUntil = _visualSimulationTime + OutcomeCombatVisualGraceDuration;
                return;
            }
            if (!_paused && !_showStory && _outcomeCombatVisualUntil > _visualSimulationTime)
            {
                return;
            }

            _battleReportedOutcome = true;
            var victory = _battle.Outcome == PrototypeBattleOutcome.Victory;
            BattleEnded?.Invoke(victory, _battle.Lives, _level.StartingLives);
        }

        private bool HasPendingCombatPresentation()
        {
            if (_combatTimeline.PendingCount > 0 || (_combatFeedback?.ActiveCount ?? 0) > 0)
            {
                return true;
            }

            foreach (var state in _modelMotions.Values)
            {
                if (state != null && (state.IsDying || state.VisualRetainUntil > _visualSimulationTime))
                {
                    return true;
                }
            }
            return false;
        }

        private void RestartBattle(bool showStory)
        {
            if (_level == null)
            {
                throw new InvalidOperationException("RestartBattle requires a level from BeginBattle.");
            }

            DestroyAllTowerModels();
            DestroyAllEnemyModels();
            DestroyAllGuardModels();
            _combatFeedback?.Clear();
            _soundscape?.Reset();
            _modelMotions.Clear();
            _pendingTowerAttackTimes.Clear();
            _pendingUnitAttackTimes.Clear();
            _battle = new PrototypeBattle(_level, BattleSeed);
            _observedLives = _battle.Lives;
            _observedWaveActive = false;
            _outcomeSoundPlayed = false;
            _combatTimeline.Clear();
            _outcomeCombatVisualUntil = -10d;
            _tickAccumulator = 0d;
            _visualSimulationTime = 0d;
            _paused = false;
            _confirmLeaveBattle = false;
            _battleReportedOutcome = false;
            _speedMultiplier = 1;
            _selectedSiteIndex = -1;
            _showStory = showStory;
            _notice = string.Empty;
            _layoutLogged = false;
            _lastTowerCooldowns = new int[_level.BuildSites.Count];
            _attackFlashUntil = new double[_level.BuildSites.Count];
            for (var i = 0; i < _lastTowerCooldowns.Length; i++)
            {
                _lastTowerCooldowns[i] = -1;
            }

            _pathCumulativeLengths = new float[_level.Paths.Count][];
            _pathLengths = new float[_level.Paths.Count];
            for (var pathIndex = 0; pathIndex < _level.Paths.Count; pathIndex++)
            {
                var path = _level.Paths[pathIndex].Points;
                var cumulative = new float[path.Count];
                var total = 0f;
                for (var i = 1; i < path.Count; i++)
                {
                    var from = path[i - 1];
                    var to = path[i];
                    // Normalized X spans a 16:9 canvas, so weight it by the authored
                    // aspect before accumulating distance. This keeps visible movement
                    // speed stable through horizontal, vertical and diagonal segments.
                    var deltaX = (to.X - from.X) * (16f / 9f);
                    var deltaY = to.Y - from.Y;
                    total += Mathf.Sqrt(deltaX * deltaX + deltaY * deltaY);
                    cumulative[i] = total;
                }

                _pathCumulativeLengths[pathIndex] = cumulative;
                _pathLengths[pathIndex] = total;
            }
        }

        private void TrackAttackFlashes(bool resetOnly = false)
        {
            if (_lastTowerCooldowns == null)
            {
                return;
            }

            for (var siteIndex = 0; siteIndex < _lastTowerCooldowns.Length; siteIndex++)
            {
                if (!TryGetTowerAt(siteIndex, out var tower))
                {
                    _lastTowerCooldowns[siteIndex] = -1;
                    continue;
                }

                if (!resetOnly && _lastTowerCooldowns[siteIndex] >= 0 &&
                    tower.CooldownRemainingTicks > _lastTowerCooldowns[siteIndex])
                {
                    _attackFlashUntil[siteIndex] = _visualSimulationTime + 0.11d;
                }

                _lastTowerCooldowns[siteIndex] = tower.CooldownRemainingTicks;
            }
        }

        private bool TryGetTowerAt(int siteIndex, out PrototypeTowerState found)
        {
            var towers = _battle.Towers;
            for (var i = 0; i < towers.Count; i++)
            {
                if (towers[i].SiteIndex == siteIndex)
                {
                    found = towers[i];
                    return true;
                }
            }

            found = default;
            return false;
        }

        private bool HasTowerAt(int siteIndex) => TryGetTowerAt(siteIndex, out _);

        private Vector2 PointAlongPath(int pathIndex, float progress, Rect rect)
        {
            if (pathIndex < 0 || pathIndex >= _level.Paths.Count)
            {
                return rect.center;
            }

            var path = _level.Paths[pathIndex].Points;
            if (path.Count == 0)
            {
                return rect.center;
            }

            if (path.Count == 1)
            {
                return MapPoint(path[0], rect);
            }

            progress = Mathf.Clamp01(progress);
            var pathLength = _pathLengths[pathIndex];
            var cumulative = _pathCumulativeLengths[pathIndex];
            if (pathLength <= Mathf.Epsilon || cumulative == null || cumulative.Length != path.Count)
            {
                return MapPoint(path[0], rect);
            }

            var targetDistance = progress * pathLength;
            for (var segment = 0; segment < path.Count - 1; segment++)
            {
                var segmentEnd = cumulative[segment + 1];
                if (targetDistance > segmentEnd && segment < path.Count - 2)
                {
                    continue;
                }

                var segmentStart = cumulative[segment];
                var segmentLength = segmentEnd - segmentStart;
                var segmentProgress = segmentLength <= Mathf.Epsilon
                    ? 0f
                    : (targetDistance - segmentStart) / segmentLength;
                return Vector2.Lerp(MapPoint(path[segment], rect), MapPoint(path[segment + 1], rect),
                    Mathf.Clamp01(segmentProgress));
            }

            return MapPoint(path[path.Count - 1], rect);
        }

        private static Vector2 MapPoint(NormalizedPoint point, Rect rect)
        {
            return new Vector2(rect.x + point.X * rect.width, rect.y + point.Y * rect.height);
        }

        private void DrawSegment(Vector2 from, Vector2 to, float width, Color color)
        {
            var delta = to - from;
            var length = delta.magnitude;
            if (length <= 0.01f)
            {
                return;
            }

            var oldMatrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, from);
            GUI.color = color;
            GUI.DrawTexture(new Rect(from.x, from.y - width * 0.5f, length, width), _whiteTexture);
            GUI.color = Color.white;
            GUI.matrix = oldMatrix;
        }

        private void DrawCircle(Vector2 center, float diameter, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(center.x - diameter * 0.5f, center.y - diameter * 0.5f, diameter, diameter),
                _circleTexture);
            GUI.color = Color.white;
        }

        private void DrawEllipse(Vector2 center, float width, float height, Texture2D mask, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(center.x - width * 0.5f, center.y - height * 0.5f, width, height), mask);
            GUI.color = Color.white;
        }

        private void DrawRing(Vector2 center, float outerDiameter, float innerDiameter, Color outer, Color inner)
        {
            if (inner.a > 0.001f)
            {
                DrawCircle(center, outerDiameter, outer);
                DrawCircle(center, innerDiameter, inner);
            }
            else
            {
                DrawEllipse(center, outerDiameter, outerDiameter, _ringTexture, outer);
            }
        }

        private static Rect ToGuiRect(Rect screenSafeArea)
        {
            return new Rect(screenSafeArea.x, Screen.height - screenSafeArea.yMax,
                screenSafeArea.width, screenSafeArea.height);
        }

        private bool DrawButton(Rect rect, string text, bool enabled, GUIStyle style)
        {
            var previous = GUI.enabled;
            GUI.enabled = enabled;
            var clicked = GUI.Button(rect, text, style);
            GUI.enabled = previous;
            return clicked;
        }

        private void ShowNotice(string text)
        {
            _notice = text;
            _noticeUntil = Time.unscaledTime + 2.2f;
        }

        private void CreateRuntimeTextures()
        {
            _whiteTexture = CreateSolidTexture("UI White", Color.white);
            _paperTexture = CreateSolidTexture("UI Paper", Paper);
            _paperShadowTexture = CreateSolidTexture("UI Paper Shadow", PaperShadow);
            _inkTexture = CreateSolidTexture("UI Ink", Ink);
            _tealTexture = CreateSolidTexture("UI Deep Teal", DeepTeal);
            _tealLightTexture = CreateSolidTexture("UI Teal Light", DeepTealLight);
            _redTexture = CreateSolidTexture("UI Cinnabar", Cinnabar);
            _goldTexture = CreateSolidTexture("UI Gold", Gold);
            _dimTexture = CreateSolidTexture("UI Dim", new Color(0.02f, 0.07f, 0.07f, 0.82f));
            _circleTexture = CreateCircleTexture();
            _ringTexture = CreateRingTexture();
            _mountainTexture = CreateMountainTexture();
            _roundedPaperTexture = CreateRoundedRectTexture("UI Rounded Paper", Paper);
            _roundedPaperShadowTexture = CreateRoundedRectTexture("UI Rounded Paper Shadow", PaperShadow);
            _roundedInkTexture = CreateRoundedRectTexture("UI Rounded Ink",
                new Color(Ink.r, Ink.g, Ink.b, 0.94f));
            _roundedTealLightTexture = CreateRoundedRectTexture("UI Rounded Teal", DeepTealLight);
            _roundedRedTexture = CreateRoundedRectTexture("UI Rounded Cinnabar", Hex(0xD94A32));
            _roundedGoldTexture = CreateRoundedRectTexture("UI Rounded Gold", Hex(0xF2C14E));
            _battleCornerMasks = new Texture2D[4];
            for (var corner = 0; corner < _battleCornerMasks.Length; corner++)
            {
                _battleCornerMasks[corner] = CreateCornerMaskTexture(corner);
            }
        }

        private void LoadBattleBackground(string resource)
        {
            // A new map must not inherit the previous map's art/roads. Resource textures
            // are Unity-owned and are never destroyed by this controller.
            _battleBgTexture = null;
            _debugBgLogged = false;
            if (string.IsNullOrWhiteSpace(resource))
                return;

            try
            {
                _battleBgTexture = Resources.Load<Texture2D>(resource);
                if (_battleBgTexture == null)
                {
                    var backgroundSprite = Resources.Load<Sprite>(resource);
                    _battleBgTexture = backgroundSprite != null ? backgroundSprite.texture : null;
                }

                if (_battleBgTexture != null)
                {
                    _battleBgTexture.filterMode = FilterMode.Bilinear;
                    Debug.Log($"[BattleBg] Loaded {resource}: " +
                              $"{_battleBgTexture.width}x{_battleBgTexture.height}");
                }
                else
                {
                    // The level still runs on the programmatic wash; surface the missing
                    // asset instead of silently shipping a stale map.
                    Debug.LogError($"[BattleBg] Missing background resource '{resource}'. " +
                                   "The battlefield falls back to the untextured wash.");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[BattleBg] Failed to load: {e.Message}");
                _battleBgTexture = null;
            }
        }

        private static Texture2D CreateSolidTexture(string textureName, Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                name = textureName,
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixel(0, 0, color);
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D CreateRoundedRectTexture(string textureName, Color color)
        {
            const int size = 64;
            const float radius = 14f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = textureName,
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            var center = (size - 1) * 0.5f;
            var innerHalf = center - radius;
            var rgb = (Color32)color;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var qx = Mathf.Abs(x - center) - innerHalf;
                    var qy = Mathf.Abs(y - center) - innerHalf;
                    var outsideX = Mathf.Max(qx, 0f);
                    var outsideY = Mathf.Max(qy, 0f);
                    var distance = Mathf.Sqrt(outsideX * outsideX + outsideY * outsideY) +
                                   Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    var coverage = Mathf.Clamp01(0.5f - distance);
                    pixels[y * size + x] = new Color32(rgb.r, rgb.g, rgb.b,
                        (byte)Mathf.RoundToInt(rgb.a * coverage));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D CreateCornerMaskTexture(int corner)
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = $"Battle Corner Mask {corner}",
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            var center = corner switch
            {
                0 => new Vector2(size - 1f, 0f),
                1 => new Vector2(0f, 0f),
                2 => new Vector2(size - 1f, size - 1f),
                _ => new Vector2(0f, size - 1f)
            };
            var mask = (Color32)DeepTeal;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), center);
                    var coverage = Mathf.Clamp01(distance - (size - 1.5f));
                    pixels[y * size + x] = new Color32(mask.r, mask.g, mask.b,
                        (byte)Mathf.RoundToInt(coverage * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D CreateCircleTexture()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "UI Circle Mask",
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            var radius = (size - 1) * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), new Vector2(radius, radius));
                    var alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(radius + 0.5f - distance) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D CreateRingTexture()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "UI Ring Mask",
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            var radius = (size - 1) * 0.5f;
            var innerRadius = radius - 3.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), new Vector2(radius, radius));
                    var outerAlpha = Mathf.Clamp01(radius + 0.5f - distance);
                    var innerAlpha = Mathf.Clamp01(distance - innerRadius + 0.5f);
                    var alpha = (byte)Mathf.RoundToInt(outerAlpha * innerAlpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D CreateMountainTexture()
        {
            const int width = 512;
            const int height = 128;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "UI Ink Mountains",
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[width * height];
            for (var x = 0; x < width; x++)
            {
                var wave = 24f + Mathf.Abs(Mathf.Sin(x * 0.018f)) * 42f +
                    Mathf.Abs(Mathf.Sin(x * 0.047f + 1.2f)) * 29f;
                var peak = Mathf.Clamp(Mathf.RoundToInt(wave), 0, height - 1);
                for (var y = 0; y < height; y++)
                {
                    var alpha = y <= peak ? (byte)Mathf.Lerp(35f, 210f, (float)y / Mathf.Max(1, peak)) : (byte)0;
                    pixels[y * width + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void EnsureStyles(float scale)
        {
            if (_titleStyle != null && Mathf.Abs(_styledScale - scale) < 0.025f)
            {
                return;
            }

            _styledScale = scale;
            _font ??= ChineseGameFont.Shared;
            var font = _font != null ? _font : GUI.skin.font;
            _titleStyle = LabelStyle(font, Mathf.RoundToInt(27f * scale), Paper, FontStyle.Bold, TextAnchor.MiddleLeft);
            _inkTitleStyle = LabelStyle(font, Mathf.RoundToInt(27f * scale), Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
            _hudStyle = LabelStyle(font, Mathf.RoundToInt(22f * scale), Paper, FontStyle.Normal, TextAnchor.MiddleLeft);
            _hudStrongStyle = LabelStyle(font, Mathf.RoundToInt(22f * scale), Paper, FontStyle.Bold, TextAnchor.MiddleLeft);
            _bodyStyle = LabelStyle(font, Mathf.RoundToInt(29f * scale), Ink, FontStyle.Normal, TextAnchor.MiddleLeft);
            _bodyCenteredStyle = LabelStyle(font, Mathf.RoundToInt(31f * scale), Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            // Story prose is hard-wrapped by WrapCjk, so the style must not wrap on its own:
            // IMGUI's wrap measures CJK bold glyphs narrower than they render and lets a
            // centred line bleed outside the card on wide screens.
            _storyStyle = LabelStyle(font, Mathf.RoundToInt(26f * scale), Ink, FontStyle.Normal, TextAnchor.MiddleCenter);
            _storyStyle.wordWrap = false;
            _storyStyle.clipping = TextClipping.Clip;
            _smallStyle = LabelStyle(font, Mathf.RoundToInt(18f * scale), MutedInk, FontStyle.Normal, TextAnchor.MiddleCenter);
            _smallLightStyle = LabelStyle(font, Mathf.RoundToInt(16f * scale), new Color(Paper.r, Paper.g, Paper.b, 0.72f), FontStyle.Normal, TextAnchor.MiddleLeft);
            _enemyStyle = LabelStyle(font, Mathf.RoundToInt(20f * scale), Paper, FontStyle.Bold, TextAnchor.MiddleCenter);
            _towerGlyphStyle = LabelStyle(font, Mathf.RoundToInt(28f * scale), Paper, FontStyle.Bold, TextAnchor.MiddleCenter);

            _buttonStyle = ButtonStyle(font, Mathf.RoundToInt(19f * scale),
                _roundedPaperTexture, _roundedPaperShadowTexture, Ink, Ink);
            _redButtonStyle = ButtonStyle(font, Mathf.RoundToInt(19f * scale),
                _roundedRedTexture, _roundedGoldTexture, Paper, Ink);
            _goldButtonStyle = ButtonStyle(font, Mathf.RoundToInt(19f * scale),
                _roundedGoldTexture, _roundedPaperTexture, Ink, Ink);
            _ghostButtonStyle = ButtonStyle(font, Mathf.RoundToInt(18f * scale),
                _roundedTealLightTexture, _roundedPaperTexture, Paper, Ink);

            _panelStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _roundedInkTexture, textColor = Paper },
                border = new RectOffset(14, 14, 14, 14),
                padding = new RectOffset(0, 0, 0, 0)
            };
            _paperPanelStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _roundedPaperTexture, textColor = Ink },
                border = new RectOffset(14, 14, 14, 14),
                padding = new RectOffset(0, 0, 0, 0)
            };
            _sealStyle = new GUIStyle(GUI.skin.box)
            {
                font = font,
                fontSize = Mathf.RoundToInt(23f * scale),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                normal = { background = _roundedRedTexture, textColor = Paper },
                border = new RectOffset(14, 14, 14, 14)
            };
            _noticeStyle = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = Mathf.RoundToInt(19f * scale),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = _roundedInkTexture, textColor = Gold },
                border = new RectOffset(14, 14, 14, 14),
                padding = new RectOffset(10, 10, 4, 4)
            };
        }

        private static GUIStyle LabelStyle(Font font, int size, Color color, FontStyle fontStyle, TextAnchor anchor)
        {
            return new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = Mathf.Max(12, size),
                fontStyle = fontStyle,
                alignment = anchor,
                wordWrap = true,
                normal = { textColor = color }
            };
        }

        private static GUIStyle ButtonStyle(Font font, int size, Texture2D background,
            Texture2D pressedBackground, Color text, Color pressedText)
        {
            var style = new GUIStyle(GUI.skin.button)
            {
                font = font,
                fontSize = Mathf.Max(12, size),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                border = new RectOffset(14, 14, 14, 14),
                padding = new RectOffset(7, 7, 5, 5)
            };
            style.normal.background = background;
            style.normal.textColor = text;
            style.hover.background = background;
            style.hover.textColor = text;
            style.focused.background = background;
            style.focused.textColor = text;
            style.active.background = pressedBackground;
            style.active.textColor = pressedText;
            style.onNormal = style.normal;
            style.onHover = style.hover;
            style.onActive = style.active;
            return style;
        }

        private static Font TryCreateChineseFont()
        {
            try
            {
                return Font.CreateDynamicFontFromOSFont(new[]
                {
                    "Noto Sans CJK SC", "Noto Sans CJK", "Noto Sans SC", "Droid Sans Fallback", "sans-serif",
                    "Microsoft YaHei UI", "Arial Unicode MS", "Arial"
                }, 24);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[FirstBattle] Chinese system font fallback unavailable: {exception.Message}");
                return null;
            }
        }

        private void OnDisable()
        {
            TeardownModelLayer();
        }

        private void OnDestroy()
        {
            TeardownModelLayer();
            DestroyRuntimeTexture(_whiteTexture);
            DestroyRuntimeTexture(_paperTexture);
            DestroyRuntimeTexture(_paperShadowTexture);
            DestroyRuntimeTexture(_inkTexture);
            DestroyRuntimeTexture(_tealTexture);
            DestroyRuntimeTexture(_tealLightTexture);
            DestroyRuntimeTexture(_redTexture);
            DestroyRuntimeTexture(_goldTexture);
            DestroyRuntimeTexture(_dimTexture);
            DestroyRuntimeTexture(_circleTexture);
            DestroyRuntimeTexture(_ringTexture);
            DestroyRuntimeTexture(_mountainTexture);
            DestroyRuntimeTexture(_roundedPaperTexture);
            DestroyRuntimeTexture(_roundedPaperShadowTexture);
            DestroyRuntimeTexture(_roundedInkTexture);
            DestroyRuntimeTexture(_roundedTealLightTexture);
            DestroyRuntimeTexture(_roundedRedTexture);
            DestroyRuntimeTexture(_roundedGoldTexture);
            if (_battleCornerMasks != null)
            {
                foreach (var mask in _battleCornerMasks)
                {
                    DestroyRuntimeTexture(mask);
                }
            }
            // ChineseGameFont owns the shared font across battle and shell screens.
        }

        private static void DestroyRuntimeTexture(Texture2D texture)
        {
            if (texture != null)
            {
                Destroy(texture);
            }
        }

        private static Color Hex(uint rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f,
                (rgb & 0xFF) / 255f, 1f);
        }

        private static readonly TowerArchetype[] TowerKinds =
        {
            TowerArchetype.JiNu,
            TowerArchetype.SuiHuo,
            TowerArchetype.SiLing,
            TowerArchetype.SheBing
        };

        private static string TowerGlyph(TowerArchetype kind)
        {
            switch (kind)
            {
                case TowerArchetype.JiNu: return "弩";
                case TowerArchetype.SuiHuo: return "火";
                case TowerArchetype.SiLing: return "灵";
                case TowerArchetype.SheBing: return "兵";
                default: return "塔";
            }
        }

        private static Color TowerColor(TowerArchetype kind)
        {
            switch (kind)
            {
                case TowerArchetype.JiNu: return DeepTealLight;
                case TowerArchetype.SuiHuo: return Cinnabar;
                case TowerArchetype.SiLing: return new Color(0.40f, 0.32f, 0.48f, 1f);
                case TowerArchetype.SheBing: return new Color(0.48f, 0.42f, 0.25f, 1f);
                default: return MutedInk;
            }
        }

        private static string EnemyGlyph(EnemyArchetype kind)
        {
            switch (kind)
            {
                case EnemyArchetype.MoKui: return "魁";
                case EnemyArchetype.JiYuan: return "猿";
                case EnemyArchetype.JiaXiao: return "枭";
                default: return "妖";
            }
        }

        private static Color EnemyColor(EnemyArchetype kind)
        {
            switch (kind)
            {
                case EnemyArchetype.MoKui: return new Color(0.27f, 0.18f, 0.17f, 1f);
                case EnemyArchetype.JiYuan: return new Color(0.39f, 0.26f, 0.19f, 1f);
                case EnemyArchetype.JiaXiao: return new Color(0.25f, 0.29f, 0.35f, 1f);
                default: return Ink;
            }
        }

        private static float EnemySize(EnemyArchetype kind)
        {
            switch (kind)
            {
                case EnemyArchetype.MoKui: return 52f;
                case EnemyArchetype.JiYuan: return 43f;
                case EnemyArchetype.JiaXiao: return 38f;
                default: return 42f;
            }
        }
    }
}
