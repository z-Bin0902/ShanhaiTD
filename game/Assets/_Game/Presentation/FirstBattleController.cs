using System;
using System.Collections.Generic;
using System.Linq;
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
        /// <summary>
        /// Real-time battle pace multiplier (0.58 = ~42% more deliberate enemy march &amp; pose hold
        /// on screen while keeping deterministic tick-level simulation rules 100% invariant).
        /// </summary>
        public const float LiveBattlePaceScale = 0.58f;
        private const int MaxTicksPerFrame = 8;
        private const float FooterClearance = 58f;
        private const uint BattleSeed = 0x5A17u;

        private static readonly Color DeepTeal = Hex(0x0B3A3B);
        private static readonly Color DeepTealLight = Hex(0x165052);
        private static readonly Color Ink = Hex(0x17282A);
        private static readonly Color Paper = Hex(0xE7D6B0);
        private static readonly Color PaperShadow = Hex(0xC7B98F);
        private static readonly Color Cinnabar = Hex(0xB5402F);
        private static readonly Color Gold = Hex(0xC9A85D);
        private static readonly Color MutedInk = Hex(0x667170);

        private PrototypeLevelDefinition _level;
        private BalanceTable _balance;
        private string _levelTitle;
        private string[] _waveBriefs;
        private PrototypeBattle _battle;
        private readonly BattleClock _battleClock = new BattleClock(MaxTicksPerFrame);
        private bool _showStory = true;
        private bool _paused;
        private int _speedMultiplier = 1;
        private int _selectedSiteIndex = -1;
        private int _rallyPickSiteIndex = -1;
        private PrototypeActiveSkillKind? _activeSkillPick;
        private readonly Queue<BattlefieldPopupCue> _pendingPopups = new Queue<BattlefieldPopupCue>(32);
        private readonly HashSet<EntityId> _armorBreakPoppedEnemies = new HashSet<EntityId>();
        private readonly HashSet<EntityId> _armorPiercePoppedEnemies = new HashSet<EntityId>();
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
        private string _loadedBgResource;
        private bool _legacyChromeTexturesCreated;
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
        private double _maxSmoothSimulationTime;
        private float[][] _pathCumulativeLengths;
        private float[] _pathLengths;
        private Rect _activeTowerPanelRect;

        // 3D model layer: authored prefabs render into a RenderTexture composited over the map.
        private const float ModelFieldWorldWidth = 16f;
        private const bool PreferGameplaySprites = true;
        private const float ModelCameraTilt = 30f;
        private const float EnemyAttackAnimationDuration = 0.30f;
        private const float GuardAttackAnimationDuration = 0.28f;
        private const float UnitDeathAnimationDuration = 0.46f;
        private const float OutcomeCombatVisualGraceDuration = 1.6f;
        private const float EnemyModelScale = 1f;
        private static readonly Dictionary<string, GameObject> ModelPrefabCache = new Dictionary<string, GameObject>();
        private static readonly Dictionary<string, Mesh> DiscMeshCache = new Dictionary<string, Mesh>();
        private static readonly Dictionary<string, Mesh> GuardMeshCache = new Dictionary<string, Mesh>();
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
            public Vector3 ShadowBaseScale;
            public Transform Shadow;
            public double SpawnAnimationStartTime = -10d;
            public EnemyArchetype? EnemyKind;
            public double NextFootstepDustTime = -10d;
            public bool GuardHasVisualMapPoint;
            public NormalizedPoint GuardVisualMapPos;
            public bool IsVisuallyMarching;
            public float GuardMarchDeltaX;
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
            public bool EnemyIsAdvancing;
            public bool EnemyIsEngaged;
            public double LastTowerTrackSimTime;
            public double GuardInterceptUntil = -10d;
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
        private readonly Dictionary<EntityId, GameObject> _enemyModels = new Dictionary<EntityId, GameObject>();
        private readonly Dictionary<EntityId, GameObject> _guardModels = new Dictionary<EntityId, GameObject>();
        private readonly Dictionary<GameObject, ModelMotionState> _modelMotions = new Dictionary<GameObject, ModelMotionState>();
        private readonly Dictionary<int, double> _pendingTowerAttackTimes = new Dictionary<int, double>();
        private readonly Dictionary<EntityId, double> _pendingUnitAttackTimes = new Dictionary<EntityId, double>();
        private readonly CombatVisualTimeline _combatTimeline = new CombatVisualTimeline();
        private readonly List<PrototypeCombatEvent> _combatEventBuffer = new List<PrototypeCombatEvent>(64);
        private readonly HashSet<int> _desiredTowerSites = new HashSet<int>();
        private readonly List<int> _staleTowerSites = new List<int>(16);
        private readonly HashSet<EntityId> _desiredEnemyIds = new HashSet<EntityId>();
        private readonly List<EntityId> _staleEnemyIds = new List<EntityId>(32);
        private readonly HashSet<EntityId> _desiredGuardIds = new HashSet<EntityId>();
        private readonly List<EntityId> _staleGuardIds = new List<EntityId>(16);
        private readonly List<GameObject> _staleMotionKeys = new List<GameObject>(16);
        private double _outcomeCombatVisualUntil = -10d;

        /// <summary>Raised after the player confirms leaving the battle from the pause panel.</summary>
        public event Action ReturnToCampaignRequested;

        /// <summary>Raised once when the battle reaches a final outcome. The flow owns the result screen.</summary>
        public event Action<bool, int, int> BattleEnded;

        /// <summary>The active battle rules instance; null while no battle is running. Read-only for tests and diagnostics.</summary>
        public PrototypeBattle Battle => _battle;

        public PrototypeLevelDefinition Level => _level;

        public BalanceTable Balance => _balance ?? BalanceTable.Default;

        public string LevelTitle => _levelTitle ?? string.Empty;

        public bool HasBackgroundArt => _battleBgTexture != null;

        public Texture2D BackgroundTexture => _battleBgTexture;

        public RenderTexture ModelRenderTexture => _modelRt;

        public Texture2D TowerBaseAtlas => _towerChoiceAtlas;

        private Texture2D _towerSpecializationAtlas;

        public Texture2D TowerSpecializationAtlas => _towerSpecializationAtlas != null
            ? _towerSpecializationAtlas
            : (_towerSpecializationAtlas = Resources.Load<Texture2D>(PaintedTowerCrew.SpecializationResource));

        public bool IsShowingStory => _showStory;

        public bool IsPaused => _paused;

        public bool IsConfirmingLeave => _confirmLeaveBattle;

        public int SpeedMultiplier => _speedMultiplier;

        public int SelectedSiteIndex => _selectedSiteIndex;

        public int RallyPickSiteIndex => _rallyPickSiteIndex;

        public PrototypeActiveSkillKind? ActiveSkillPick => _activeSkillPick;

        private EntityId _selectedEnemyId;
        private EntityId _selectedGuardId;
        private Texture2D _moKuiAtlas;
        private Texture2D _speciesEnemyAtlas;
        private Texture2D _bossAtlas;
        private Texture2D _guardAtlas;

        public EntityId SelectedEnemyId => _selectedEnemyId;

        public EntityId SelectedGuardId => _selectedGuardId;

        public bool HasSelectedUnit => _selectedEnemyId.IsValid || _selectedGuardId.IsValid;

        public int LastTriggeredLandmarkIndex { get; private set; } = -1;

        public float LastTriggeredLandmarkRealtime { get; private set; } = -99f;

        public Texture2D MoKuiAtlas => _moKuiAtlas != null
            ? _moKuiAtlas
            : (_moKuiAtlas = Resources.Load<Texture2D>(PaintedEnemyAnimator.ResourcePath));

        public Texture2D SpeciesEnemyAtlas => _speciesEnemyAtlas != null
            ? _speciesEnemyAtlas
            : (_speciesEnemyAtlas = Resources.Load<Texture2D>(PaintedEnemyAnimator.ShanhaiAtlasResourcePath));

        public Texture2D BossAtlas => _bossAtlas != null
            ? _bossAtlas
            : (_bossAtlas = Resources.Load<Texture2D>(PaintedEnemyAnimator.BossResourcePath));

        public Texture2D GuardAtlas => _guardAtlas != null
            ? _guardAtlas
            : (_guardAtlas = Resources.Load<Texture2D>("Art/Production/guard_spear_p8"));

        public float LastLeakRealtime { get; private set; } = -10f;

        public NormalizedPoint LastSkyfireCastMapPoint { get; private set; }

        public float LastSkyfireCastRealtime { get; private set; } = -10f;

        public NormalizedPoint LastMilitiaCastMapPoint { get; private set; }

        public float LastMilitiaCastRealtime { get; private set; } = -10f;

        public float ImpactShakeRealtime { get; private set; } = -10f;

        public float ImpactShakeIntensity { get; private set; }

        public float ImpactShakeDuration { get; private set; } = 0.16f;

        private readonly HashSet<int> _pendingTowerPopSites = new HashSet<int>();

        public void TriggerImpactShake(float intensityPixels, float duration = 0.16f)
        {
            if (ExperienceSettings.ReducedMotion || intensityPixels <= 0f)
            {
                return;
            }

            var now = Time.unscaledTime;
            var activeRemaining = (ImpactShakeRealtime + ImpactShakeDuration) - now;
            if (activeRemaining > 0.01f && ImpactShakeIntensity > intensityPixels)
            {
                return;
            }

            ImpactShakeRealtime = now;
            ImpactShakeIntensity = intensityPixels;
            ImpactShakeDuration = Mathf.Clamp(duration, 0.05f, 0.45f);
        }

        public void EnqueuePopup(BattlefieldPopupCue cue)
        {
            if (string.IsNullOrEmpty(cue.Text))
            {
                return;
            }

            while (_pendingPopups.Count >= 32)
            {
                _pendingPopups.Dequeue();
            }

            _pendingPopups.Enqueue(cue);
        }

        public bool TryDequeuePopup(out BattlefieldPopupCue cue)
        {
            if (_pendingPopups.Count > 0)
            {
                cue = _pendingPopups.Dequeue();
                return true;
            }

            cue = default;
            return false;
        }

        public string ActiveNotice => (!string.IsNullOrEmpty(_notice) && Time.unscaledTime < _noticeUntil)
            ? _notice
            : string.Empty;

        /// <summary>
        /// True when native uGUI views (<c>BattlefieldCanvasView</c> + <c>BattleHudView</c>) own both
        /// the battlefield viewport and HUD inside <c>Shell Canvas</c>. When true, <see cref="OnGUI"/>
        /// executes zero IMGUI draw calls so it can never paint over <c>ScreenSpaceOverlay</c> UI.
        /// </summary>
        public bool HasExternalHud { get; private set; }

        /// <summary>Number of IMGUI draw passes executed during the current battle; must stay 0 when <see cref="HasExternalHud"/> is true.</summary>
        public int OnGuiDrawCount { get; private set; }

        /// <summary>Optional delegate returning true when a GUI-space pointer hits an active uGUI HUD panel.</summary>
        public Func<Vector2, bool> ExternalPointerBlocker { get; private set; }

        private bool _confirmLeaveBattle;
        private bool _battleReportedOutcome;

        public void AttachExternalHud(Func<Vector2, bool> guiPointBlocker = null)
        {
            HasExternalHud = true;
            ExternalPointerBlocker = guiPointBlocker;
        }

        public BattlePresentationSnapshot CapturePresentationSnapshot()
        {
            return new BattlePresentationSnapshot(
                _battle != null ? _battle.TickNumber : 0L,
                _paused,
                _speedMultiplier);
        }

        public string GetWaveBrief(int waveIndex)
        {
            if (_waveBriefs == null || waveIndex < 0 || waveIndex >= _waveBriefs.Length)
            {
                return string.Empty;
            }

            return _waveBriefs[waveIndex];
        }

        public bool TryGetSelectedTower(out PrototypeTowerState tower)
        {
            if (_battle != null && _selectedSiteIndex >= 0)
            {
                return TryGetTowerAt(_selectedSiteIndex, out tower);
            }

            tower = null;
            return false;
        }

        public bool TryGetTowerOnSite(int siteIndex, out PrototypeTowerState tower)
        {
            if (_battle != null && siteIndex >= 0)
            {
                return TryGetTowerAt(siteIndex, out tower);
            }

            tower = null;
            return false;
        }

        public bool IsSiteFlashing(int siteIndex)
        {
            return _attackFlashUntil != null &&
                   siteIndex >= 0 &&
                   siteIndex < _attackFlashUntil.Length &&
                   _visualSimulationTime < _attackFlashUntil[siteIndex];
        }

        public int GetDisplayedEnemyHealth(PrototypeEnemyState enemy) =>
            enemy == null ? 0 : _combatTimeline.GetDisplayedHealth(enemy);

        public int GetDisplayedGuardHealth(PrototypeGuardState guard) =>
            guard == null ? 0 : _combatTimeline.GetDisplayedHealth(guard);

        /// <summary>
        /// Returns the enemy's health-bar anchor in uGUI viewport coordinates (0..1, Y=0 bottom, Y=1 top).
        /// </summary>

        public bool TryGetSelectedEnemy(out PrototypeEnemyState enemy)
        {
            if (_battle != null && _selectedEnemyId.IsValid)
            {
                var found = _battle.FindEnemyById(_selectedEnemyId);
                if (found != null && found.IsAlive && GetDisplayedEnemyHealth(found) > 0)
                {
                    enemy = found;
                    return true;
                }
                _selectedEnemyId = EntityId.None;
            }

            enemy = null;
            return false;
        }

        public bool TryGetSelectedGuard(out PrototypeGuardState guard)
        {
            if (_battle != null && _selectedGuardId.IsValid)
            {
                var guards = _battle.Guards;
                for (var i = 0; i < guards.Count; i++)
                {
                    var candidate = guards[i];
                    if (candidate.Id.Equals(_selectedGuardId) && candidate.IsAlive && GetDisplayedGuardHealth(candidate) > 0)
                    {
                        guard = candidate;
                        return true;
                    }
                }
                _selectedGuardId = EntityId.None;
            }

            guard = null;
            return false;
        }

        public void ClearUnitSelection()
        {
            _selectedEnemyId = EntityId.None;
            _selectedGuardId = EntityId.None;
        }

        public void SelectBarracksForSelectedGuard()
        {
            if (TryGetSelectedGuard(out var guard) && !guard.IsSummonedMilitia &&
                _level != null && guard.SiteIndex >= 0 && guard.SiteIndex < _level.BuildSites.Count)
            {
                var site = guard.SiteIndex;
                ClearUnitSelection();
                SelectSite(site);
            }
        }

        public Vector2 GetEnemyFootViewportPoint(PrototypeEnemyState enemy)
        {
            if (enemy == null) return new Vector2(0.5f, 0.5f);
            if (_modelCamera != null && _modelRt != null &&
                _enemyModels.TryGetValue(enemy.Id, out var enemyModel) && enemyModel != null)
            {
                var vp = _modelCamera.WorldToViewportPoint(enemyModel.transform.position);
                return new Vector2(vp.x, vp.y);
            }
            var fallback = EnemyVisualMapPoint(enemy);
            return new Vector2(fallback.X, 1f - fallback.Y);
        }

        public Vector2 GetGuardFootViewportPoint(PrototypeGuardState guard)
        {
            if (guard == null) return new Vector2(0.5f, 0.5f);
            if (_modelCamera != null && _modelRt != null &&
                _guardModels.TryGetValue(guard.Id, out var guardModel) && guardModel != null)
            {
                var vp = _modelCamera.WorldToViewportPoint(guardModel.transform.position);
                return new Vector2(vp.x, vp.y);
            }
            var fallback = GuardVisualMapPoint(guard);
            if (_guardModels.TryGetValue(guard.Id, out var guardObj) && guardObj != null &&
                _modelMotions.TryGetValue(guardObj, out var guardMotion) && guardMotion.GuardHasVisualMapPoint)
            {
                fallback = guardMotion.GuardVisualMapPos;
            }
            return new Vector2(fallback.X, 1f - fallback.Y);
        }

        public bool TriggerLandmark(int landmarkIndex)
        {
            if (_battle == null || _level == null || _showStory || _paused ||
                _battle.Outcome != PrototypeBattleOutcome.InProgress ||
                landmarkIndex < 0 || landmarkIndex >= _battle.Landmarks.Count)
            {
                return false;
            }

            var lm = _battle.Landmarks[landmarkIndex];
            var def = lm.Definition;
            if (def.IsOneTimePermanent && lm.IsActivated)
            {
                ShowNotice($"「{def.DisplayName}」已长明生效 · {def.Summary}");
                return true;
            }

            if (!lm.IsReadyToTrigger)
            {
                var ticksPerSec = 30f * LiveBattlePaceScale * Mathf.Max(1, _speedMultiplier);
                var waitSecs = Mathf.Max(1, Mathf.CeilToInt(lm.CooldownRemainingTicks / ticksPerSec));
                ShowNotice($"「{def.DisplayName}」余韵回气中（约 {waitSecs}s）· {def.Summary}");
                return false;
            }

            if (_battle.Gold < def.GoldCost)
            {
                ShowNotice($"启用「{def.DisplayName}」需 {def.GoldCost} 灵材 · {def.Summary}");
                return false;
            }

            if (_battle.TryInteractLandmark(landmarkIndex))
            {
                LastTriggeredLandmarkIndex = landmarkIndex;
                LastTriggeredLandmarkRealtime = Time.unscaledTime;
                ProcessCombatEvents();
                UpdateModelLayer();

                var popupText = def.Kind switch
                {
                    BattlefieldLandmarkKind.BellPavilion => "惊蛰钟鸣 · 震晕异兽",
                    BattlefieldLandmarkKind.SignalBeacon => $"烽燧通明 · 全塔+8%射程 +{def.BonusGold}灵材",
                    BattlefieldLandmarkKind.MiguSacredTree => $"迷榖金风 · 缓速 +{def.BonusGold}灵材",
                    BattlefieldLandmarkKind.ZhaoyaoRuneStele => "镇山碑醒 · 周期碎甲灵波",
                    _ => def.DisplayName
                };
                EnqueuePopup(BattlefieldPopupCue.AtMap(
                    new NormalizedPoint(def.Position.X, Mathf.Clamp(def.Position.Y - 0.045f, 0.08f, 0.92f)),
                    popupText,
                    BattlefieldPopupStyle.SkillBanner));
                ShowNotice($"已触发「{def.DisplayName}」· {def.Summary}");
                return true;
            }

            return false;
        }

        public Vector2 GetEnemyHealthViewportPoint(PrototypeEnemyState enemy)
        {
            if (enemy == null)
            {
                return new Vector2(0.5f, 0.5f);
            }

            if (_modelCamera != null && _modelRt != null &&
                _enemyModels.TryGetValue(enemy.Id, out var enemyModel) && enemyModel != null)
            {
                var anchors = enemyModel.GetComponent<PresentationAnchors>();
                if (anchors != null && anchors.HeadAnchor != null)
                {
                    var vp = _modelCamera.WorldToViewportPoint(anchors.HeadAnchor.position);
                    return new Vector2(vp.x, vp.y);
                }
            }

            var fallback = EnemyVisualMapPoint(enemy);
            return new Vector2(fallback.X, (1f - fallback.Y) + 0.042f);
        }

        /// <summary>
        /// Returns the guard's health-bar anchor in uGUI viewport coordinates (0..1, Y=0 bottom, Y=1 top).
        /// </summary>
        public Vector2 GetGuardHealthViewportPoint(PrototypeGuardState guard)
        {
            if (guard == null)
            {
                return new Vector2(0.5f, 0.5f);
            }

            if (_modelCamera != null && _modelRt != null &&
                _guardModels.TryGetValue(guard.Id, out var guardModel) && guardModel != null)
            {
                var anchors = guardModel.GetComponent<PresentationAnchors>();
                if (anchors != null && anchors.HeadAnchor != null)
                {
                    var vp = _modelCamera.WorldToViewportPoint(anchors.HeadAnchor.position);
                    return new Vector2(vp.x, vp.y);
                }
            }

            var fallback = GuardVisualMapPoint(guard);
            if (_guardModels.TryGetValue(guard.Id, out var guardObj) && guardObj != null &&
                _modelMotions.TryGetValue(guardObj, out var guardMotion) && guardMotion.GuardHasVisualMapPoint)
            {
                fallback = guardMotion.GuardVisualMapPos;
            }

            return new Vector2(fallback.X, (1f - fallback.Y) + 0.036f);
        }

        /// <summary>
        /// Processes a tap in normalized authored map space (X: 0..1 left-to-right, Y: 0..1 top-to-bottom).
        /// Handles barracks rally relocation when active, or toggles build-site selection.
        /// </summary>
        public bool HandleBattlefieldMapTap(float normalizedX, float normalizedY, float metricHitRadius = 0.048f)
        {
            if (_battle == null || _level == null || _showStory || _paused)
            {
                return false;
            }

            if (_activeSkillPick.HasValue)
            {
                var clampedTarget = new NormalizedPoint(Mathf.Clamp01(normalizedX), Mathf.Clamp01(normalizedY));
                var pickedSkill = _activeSkillPick.Value;
                if (pickedSkill == PrototypeActiveSkillKind.SkyfireSeal)
                {
                    _activeSkillPick = null;
                    var hitCount = 0;
                    if (_battle.TryCastSkyfire(clampedTarget, out hitCount))
                    {
                        LastSkyfireCastMapPoint = clampedTarget;
                        LastSkyfireCastRealtime = Time.unscaledTime;
                        ProcessCombatEvents();
                        UpdateModelLayer();
                        EnqueuePopup(BattlefieldPopupCue.AtMap(
                            clampedTarget,
                            hitCount > 0 ? $"朱批天火 ×{hitCount}" : "朱批天火",
                            BattlefieldPopupStyle.SkillBanner));
                        ShowNotice(hitCount > 0
                            ? $"朱批天火落印 · 轰击 {hitCount} 敌并碎甲"
                            : "朱批天火落印 · 涤荡山径");
                        LogInput($"skyfire cast at=({clampedTarget.X:F3},{clampedTarget.Y:F3}) hits={hitCount}");
                        return true;
                    }

                    return false;
                }

                NormalizedPoint snappedRoad = default;
                if (_battle.TrySummonMilitia(clampedTarget, out snappedRoad))
                {
                    _activeSkillPick = null;
                    LastMilitiaCastMapPoint = snappedRoad;
                    LastMilitiaCastRealtime = Time.unscaledTime;
                    ProcessCombatEvents();
                    UpdateModelLayer();
                    EnqueuePopup(BattlefieldPopupCue.AtMap(
                        snappedRoad,
                        "山社义勇到阵",
                        BattlefieldPopupStyle.SkillBanner));
                    ShowNotice("山社义勇应召入卷 · 驻守山道拦敌");
                    LogInput($"militia summoned at=({snappedRoad.X:F3},{snappedRoad.Y:F3})");
                    return true;
                }

                ShowNotice("请轻触山道附近召集山社义勇（再点印章取消）");
                LogInput($"militia rejected at=({clampedTarget.X:F3},{clampedTarget.Y:F3})");
                return false;
            }

            if (_rallyPickSiteIndex >= 0)
            {
                var rallySite = _rallyPickSiteIndex;
                _rallyPickSiteIndex = -1;
                var clamped = new NormalizedPoint(Mathf.Clamp01(normalizedX), Mathf.Clamp01(normalizedY));
                if (_battle.TrySetRallyPoint(rallySite, clamped))
                {
                    _soundscape?.Play(BattleSound.Build, clamped.X);
                    ShowNotice("社兵已移驻新集结点");
                    LogInput($"rally moved site={rallySite} to=({clamped.X:F3},{clamped.Y:F3})");
                    return true;
                }

                ShowNotice("超出社兵营戍卫半径，请点选营旁道路");
                LogInput($"rally rejected site={rallySite} at=({clamped.X:F3},{clamped.Y:F3})");
                return false;
            }

            const float aspectYScale = 9f / 16f;
            var nearestIndex = -1;
            var nearestDistance = float.MaxValue;
            var sites = _level.BuildSites;
            for (var siteIndex = 0; siteIndex < sites.Count; siteIndex++)
            {
                var dx = normalizedX - sites[siteIndex].X;
                var dy = (normalizedY - sites[siteIndex].Y) * aspectYScale;
                var distance = Mathf.Sqrt((dx * dx) + (dy * dy));
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestIndex = siteIndex;
                }
            }

            if (nearestDistance > metricHitRadius)
            {
                nearestIndex = -1;
            }

            LogInput($"tap map=({normalizedX:F3},{normalizedY:F3}) nearest={nearestIndex} " +
                     $"d={nearestDistance:F3} radius={metricHitRadius:F3} selected={_selectedSiteIndex}");

            if (nearestIndex >= 0)
            {
                ClearUnitSelection();
                _selectedSiteIndex = _selectedSiteIndex == nearestIndex ? -1 : nearestIndex;
                return true;
            }

            // 2. Check clickable environmental landmarks on the painted map
            if (_battle.Landmarks != null && _battle.Landmarks.Count > 0)
            {
                var nearestLandmark = -1;
                var nearestLmDist = float.MaxValue;
                for (var lmIdx = 0; lmIdx < _battle.Landmarks.Count; lmIdx++)
                {
                    var lmPos = _battle.Landmarks[lmIdx].Definition.Position;
                    var ldx = normalizedX - lmPos.X;
                    var ldy = (normalizedY - lmPos.Y) * aspectYScale;
                    var ld = Mathf.Sqrt((ldx * ldx) + (ldy * ldy));
                    if (ld < nearestLmDist)
                    {
                        nearestLmDist = ld;
                        nearestLandmark = lmIdx;
                    }
                }

                if (nearestLandmark >= 0 && nearestLmDist <= 0.056f)
                {
                    _selectedSiteIndex = -1;
                    ClearUnitSelection();
                    TriggerLandmark(nearestLandmark);
                    return true;
                }
            }

            // 3. Check living enemies and living road guards for real-time unit inspection
            const float unitHitRadius = 0.052f;
            var bestUnitDist = unitHitRadius;
            var pickedEnemy = EntityId.None;
            var pickedGuard = EntityId.None;

            var enemies = _battle.Enemies;
            for (var eIdx = 0; eIdx < enemies.Count; eIdx++)
            {
                var enemy = enemies[eIdx];
                if (!enemy.IsAlive || GetDisplayedEnemyHealth(enemy) <= 0) continue;
                var ep = EnemyVisualMapPoint(enemy);
                var edx = normalizedX - ep.X;
                var edy = (normalizedY - (ep.Y - 0.020f)) * aspectYScale;
                var ed = Mathf.Sqrt((edx * edx) + (edy * edy));
                if (ed <= bestUnitDist)
                {
                    bestUnitDist = ed;
                    pickedEnemy = enemy.Id;
                    pickedGuard = EntityId.None;
                }
            }

            var guards = _battle.Guards;
            for (var gIdx = 0; gIdx < guards.Count; gIdx++)
            {
                var guard = guards[gIdx];
                if (!guard.IsAlive || GetDisplayedGuardHealth(guard) <= 0) continue;
                var gp = GuardVisualMapPoint(guard);
                if (_guardModels.TryGetValue(guard.Id, out var gObj) && gObj != null &&
                    _modelMotions.TryGetValue(gObj, out var gMotion) && gMotion.GuardHasVisualMapPoint)
                {
                    gp = gMotion.GuardVisualMapPos;
                }
                var gdx = normalizedX - gp.X;
                var gdy = (normalizedY - (gp.Y - 0.018f)) * aspectYScale;
                var gd = Mathf.Sqrt((gdx * gdx) + (gdy * gdy));
                if (gd < bestUnitDist)
                {
                    bestUnitDist = gd;
                    pickedGuard = guard.Id;
                    pickedEnemy = EntityId.None;
                }
            }

            if (pickedEnemy.IsValid)
            {
                _selectedSiteIndex = -1;
                _selectedGuardId = EntityId.None;
                _selectedEnemyId = _selectedEnemyId.Equals(pickedEnemy) ? EntityId.None : pickedEnemy;
                if (_selectedEnemyId.IsValid)
                {
                    _soundscape?.Play(BattleSound.Build, normalizedX);
                }
                return true;
            }

            if (pickedGuard.IsValid)
            {
                _selectedSiteIndex = -1;
                _selectedEnemyId = EntityId.None;
                _selectedGuardId = _selectedGuardId.Equals(pickedGuard) ? EntityId.None : pickedGuard;
                if (_selectedGuardId.IsValid)
                {
                    _soundscape?.Play(BattleSound.Build, normalizedX);
                }
                return true;
            }

            if (_selectedSiteIndex >= 0 || HasSelectedUnit)
            {
                _selectedSiteIndex = -1;
                ClearUnitSelection();
                return true;
            }

            return false;
        }

        public void CancelRallyPointPick()
        {
            _rallyPickSiteIndex = -1;
        }

        public void ToggleSkillTargeting(PrototypeActiveSkillKind kind)
        {
            if (_battle == null || _showStory || _paused || _battle.Outcome != PrototypeBattleOutcome.InProgress)
            {
                return;
            }

            if (_activeSkillPick.HasValue && _activeSkillPick.Value == kind)
            {
                _activeSkillPick = null;
                return;
            }

            if (!_battle.CanCastSkill(kind))
            {
                ShowNotice("神通研墨回气中，请稍候");
                return;
            }

            _activeSkillPick = kind;
            _selectedSiteIndex = -1;
            _rallyPickSiteIndex = -1;
            ClearUnitSelection();
        }

        public void CancelSkillTargeting()
        {
            _activeSkillPick = null;
        }

        public void DismissStory()
        {
            if (!_showStory)
            {
                return;
            }

            _showStory = false;
            _battleClock.DiscardAccumulatedStep();
            ShowNotice("先择塔落印，再启妖潮");
        }

        public void TogglePause() => SetPaused(!_paused);

        public void SetPaused(bool paused)
        {
            if (_showStory || _battle == null)
            {
                return;
            }

            _paused = paused;
            if (_paused)
            {
                _activeSkillPick = null;
            }
            else
            {
                ExperienceSettings.Save();
            }

            _confirmLeaveBattle = false;
            _battleClock.DiscardAccumulatedStep();
        }

        public void RequestLeaveConfirmation()
        {
            if (_paused)
            {
                _confirmLeaveBattle = true;
            }
        }

        public void CancelLeaveConfirmation()
        {
            _confirmLeaveBattle = false;
        }

        public void ConfirmLeaveToCampaign()
        {
            _confirmLeaveBattle = false;
            ExperienceSettings.Save();
            ReturnToCampaignRequested?.Invoke();
        }

        public void SetSpeedMultiplier(int multiplier)
        {
            if (_showStory)
            {
                return;
            }

            _speedMultiplier = multiplier == 2 ? 2 : 1;
            _battleClock.SetSpeed(_speedMultiplier == 2 ? BattleSpeed.TwoX : BattleSpeed.OneX);
        }

        public bool TriggerWaveOrEarlyCall() => TriggerWaveOrEarlyCallFromRoute(-1);

        public bool TriggerWaveOrEarlyCallFromRoute(int routeIndex)
        {
            if (_battle == null || _showStory || _paused || _battle.Outcome != PrototypeBattleOutcome.InProgress)
            {
                return false;
            }

            _activeSkillPick = null;
            var bonusGold = 0;
            if (_battle.CanCallWaveEarly && _battle.TryCallWaveEarly(out bonusGold))
            {
                var anchor = ResolveWaveCallPopupPoint(routeIndex);
                _soundscape?.Play(BattleSound.Wave, anchor.X);
                EnqueuePopup(BattlefieldPopupCue.AtMap(
                    anchor,
                    $"催阵 +{bonusGold} 灵材",
                    BattlefieldPopupStyle.EarlyWaveBonus));
                ShowNotice($"击鼓催阵 · 额外获补给 +{bonusGold} 灵材");
                return true;
            }

            if (_battle.CanStartWave && _battle.TryStartNextWave())
            {
                var anchor = ResolveWaveCallPopupPoint(routeIndex);
                _soundscape?.Play(BattleSound.Wave, anchor.X);
                ShowNotice("墨痕涌动，妖潮入卷");
                return true;
            }

            return false;
        }

        private NormalizedPoint ResolveWaveCallPopupPoint(int routeIndex)
        {
            if (_level != null && _level.Paths != null &&
                routeIndex >= 0 && routeIndex < _level.Paths.Count &&
                _level.Paths[routeIndex].Points.Count > 0)
            {
                var entry = _level.Paths[routeIndex].Points[0];
                return new NormalizedPoint(
                    Mathf.Clamp(entry.X, 0.10f, 0.90f),
                    Mathf.Clamp(entry.Y - 0.04f, 0.14f, 0.86f));
            }

            return new NormalizedPoint(0.50f, 0.20f);
        }

        public void SelectSite(int siteIndex)
        {
            if (_level == null || siteIndex < -1 || siteIndex >= _level.BuildSites.Count)
            {
                _selectedSiteIndex = -1;
                return;
            }

            _activeSkillPick = null;
            _rallyPickSiteIndex = -1;
            if (siteIndex >= 0) ClearUnitSelection();
            _selectedSiteIndex = siteIndex;
        }

        public bool TryBuildAtSelectedSite(TowerArchetype kind)
        {
            if (_battle == null || _selectedSiteIndex < 0)
            {
                return false;
            }

            var definition = Balance.GetTowerDefinition(kind);
            var built = _battle.TryBuildTower(_selectedSiteIndex, kind);
            LogInput($"picker {kind} on site {_selectedSiteIndex} built={built} gold={_battle.Gold}");
            if (built)
            {
                CelebrateConstruction(_selectedSiteIndex, false);
                ShowNotice($"{definition.DisplayName} 已落印");
                _selectedSiteIndex = -1;
                TrackAttackFlashes(true);
                return true;
            }

            ShowNotice("灵材不足，暂不能落印");
            return false;
        }

        public bool TryUpgradeSelectedTower()
        {
            if (_battle == null || _selectedSiteIndex < 0 || !TryGetTowerAt(_selectedSiteIndex, out var tower))
            {
                return false;
            }

            var towerDefinition = Balance.GetTowerDefinition(tower.Kind);
            if (_battle.TryUpgradeTower(_selectedSiteIndex))
            {
                CelebrateConstruction(_selectedSiteIndex, true);
                ShowNotice($"{towerDefinition.DisplayName} 升至 {FormatTierNumeral(tower.Level)}");
                return true;
            }

            ShowNotice("灵材不足，暂不能升级");
            return false;
        }

        public bool TrySpecializeSelectedTower(TowerSpecializationBranch branch)
        {
            if (_battle == null || _selectedSiteIndex < 0 || !TryGetTowerAt(_selectedSiteIndex, out var tower))
            {
                return false;
            }

            if (!_battle.IsSpecializationAllowed)
            {
                ShowNotice("孤印绝境规则：百工最高限升叁阶，禁用肆阶专精");
                return false;
            }

            var spec = Balance.GetTowerSpecialization(tower.Kind, branch);
            if (_battle.TrySpecializeTower(_selectedSiteIndex, branch))
            {
                CelebrateConstruction(_selectedSiteIndex, true);
                TriggerImpactShake(4.2f, 0.15f);
                ShowNotice($"{spec.DisplayName} 已晋升肆阶 · 习得绝技「{spec.SkillName}」");
                return true;
            }

            ShowNotice("灵材不足，暂不能晋升专精");
            return false;
        }

        public void BeginRallyPointPickForSelectedSite()
        {
            if (_battle == null || _selectedSiteIndex < 0 || !TryGetTowerAt(_selectedSiteIndex, out var tower) ||
                tower.Kind != TowerArchetype.SheBing)
            {
                return;
            }

            _activeSkillPick = null;
            ClearUnitSelection();
            _rallyPickSiteIndex = _selectedSiteIndex;
            _selectedSiteIndex = -1;
            ShowNotice("轻触营旁青圈内的道路以迁驻社兵");
        }

        public int SellSelectedTower()
        {
            if (_battle == null || _selectedSiteIndex < 0)
            {
                return -1;
            }

            var returned = _battle.SellTower(_selectedSiteIndex);
            if (returned < 0)
            {
                return -1;
            }

            if (_rallyPickSiteIndex == _selectedSiteIndex)
            {
                _rallyPickSiteIndex = -1;
            }

            _selectedSiteIndex = -1;
            ShowNotice($"塔已拆除，灵材返还 {returned}");
            return returned;
        }

        public static string FormatTierNumeral(int level)
        {
            switch (level)
            {
                case 2: return "贰";
                case 3: return "叁";
                case 4: return "肆";
                default: return "壹";
            }
        }

        public static string DescribeTowerRole(TowerArchetype kind)
        {
            return kind switch
            {
                TowerArchetype.JiNu => "速射 · 对空",
                TowerArchetype.SuiHuo => "爆燃 · 清群",
                TowerArchetype.SiLing => "破甲 · 克重",
                _ => "拦截 · 驻守"
            };
        }

        public static IReadOnlyList<TowerArchetype> AvailableTowerKinds => TowerKinds;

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
        public void BeginBattle(
            PrototypeLevelDefinition level,
            string displayTitle = null,
            BalanceTable balance = null)
        {
            _level = level ?? throw new ArgumentNullException(nameof(level));
            _balance = balance ?? BalanceTable.Default;
            OnGuiDrawCount = 0;
            TeardownModelLayer();
            _levelTitle = string.IsNullOrWhiteSpace(displayTitle) ? level.DisplayName : displayTitle;
            _waveBriefs = level.Waves.Select(wave => BuildWaveBrief(level, wave, _balance)).ToArray();
            LoadBattleBackground(level.BackgroundResource);
            enabled = true;
            RestartBattle(true);
            InitializeExperience();
            // Ensure _modelRt exists immediately on frame 0 so uGUI BattlefieldCanvasView can bind it on Show().
            UpdateModelLayer();
        }

        /// <summary>
        /// Stops ticking and hides this controller. No enemies, selection, notice or battle
        /// state survives, so the next BeginBattle always starts from scratch.
        /// </summary>
        public void StopBattle()
        {
            var hadBattle = _battle != null;
            _confirmLeaveBattle = false;
            _battleReportedOutcome = false;
            _activeSkillPick = null;
            ClearUnitSelection();
            LastTriggeredLandmarkIndex = -1;
            LastTriggeredLandmarkRealtime = -99f;
            _pendingPopups.Clear();
            _armorBreakPoppedEnemies.Clear();
            _armorPiercePoppedEnemies.Clear();
            _pendingTowerPopSites.Clear();
            ImpactShakeRealtime = -10f;
            ImpactShakeIntensity = 0f;
            ImpactShakeDuration = 0.16f;
            _maxSmoothSimulationTime = 0d;
            _notice = string.Empty;
            _battle = null;
            _level = null;
            _balance = null;
            _battleClock.Reset();
            ReleaseBattleResources();
            enabled = false;
            if (hadBattle && Application.isPlaying)
            {
                Resources.UnloadUnusedAssets();
            }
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
            _battleClock.SetPaused(_showStory || _paused);
            _battleClock.SetSpeed(_speedMultiplier == 2 ? BattleSpeed.TwoX : BattleSpeed.OneX);

            if (!_showStory && !_paused && _battle.Outcome == PrototypeBattleOutcome.InProgress)
            {
                var dueSteps = _battleClock.Advance(Math.Min(Time.unscaledDeltaTime, 0.25f) * LiveBattlePaceScale);
                while (steps < dueSteps && _battle.Outcome == PrototypeBattleOutcome.InProgress)
                {
                    _battle.Tick();
                    _visualSimulationTime += TickSeconds;
                    ProcessCombatEvents();
                    steps++;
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
                var visualDelta = Math.Min(Time.unscaledDeltaTime, 0.10f) * _speedMultiplier;
                _visualSimulationTime += visualDelta;
                visualDeltaThisFrame = visualDelta;
            }

            UpdateModelLayer();
            _combatFeedback?.Tick(visualDeltaThisFrame);
            if (!_paused && !_showStory)
            {
                FlushPendingCombatVisuals();
            }

            ObserveExperienceEvents();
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
            _combatEventBuffer.Clear();
            _battle = new PrototypeBattle(_level, BattleSeed, Balance);
            _observedLives = _battle.Lives;
            _observedWaveActive = false;
            _outcomeSoundPlayed = false;
            _combatTimeline.Clear();
            _outcomeCombatVisualUntil = -10d;
            _battleClock.Reset();
            _visualSimulationTime = 0d;
            _paused = false;
            _confirmLeaveBattle = false;
            _battleReportedOutcome = false;
            _speedMultiplier = 1;
            _selectedSiteIndex = -1;
            _rallyPickSiteIndex = -1;
            _activeSkillPick = null;
            ClearUnitSelection();
            LastTriggeredLandmarkIndex = -1;
            LastTriggeredLandmarkRealtime = -99f;
            _pendingPopups.Clear();
            _armorBreakPoppedEnemies.Clear();
            _armorPiercePoppedEnemies.Clear();
            _pendingTowerPopSites.Clear();
            ImpactShakeRealtime = -10f;
            ImpactShakeIntensity = 0f;
            ImpactShakeDuration = 0.16f;
            _maxSmoothSimulationTime = 0d;
            LastLeakRealtime = -10f;
            LastSkyfireCastRealtime = -10f;
            LastMilitiaCastRealtime = -10f;
            _showStory = showStory;
            _battleClock.SetPaused(_showStory);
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

        public bool TryGetTowerAt(int siteIndex, out PrototypeTowerState found)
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
            _inkTexture = CreateSolidTexture("UI Ink", Ink);
            _tealTexture = CreateSolidTexture("UI Deep Teal", DeepTeal);
            _redTexture = CreateSolidTexture("UI Cinnabar", Cinnabar);
            _goldTexture = CreateSolidTexture("UI Gold", Gold);
            _circleTexture = CreateCircleTexture();
            _ringTexture = CreateRingTexture();
            _battleCornerMasks = new Texture2D[4];
            for (var corner = 0; corner < _battleCornerMasks.Length; corner++)
            {
                _battleCornerMasks[corner] = CreateCornerMaskTexture(corner);
            }
        }

        private void EnsureLegacyChromeTextures()
        {
            if (_legacyChromeTexturesCreated)
            {
                return;
            }

            _legacyChromeTexturesCreated = true;
            _paperTexture = CreateSolidTexture("UI Paper", Paper);
            _paperShadowTexture = CreateSolidTexture("UI Paper Shadow", PaperShadow);
            _tealLightTexture = CreateSolidTexture("UI Teal Light", DeepTealLight);
            _dimTexture = CreateSolidTexture("UI Dim", new Color(0.02f, 0.07f, 0.07f, 0.82f));
            _mountainTexture = CreateMountainTexture();
            _roundedPaperTexture = CreateRoundedRectTexture("UI Rounded Paper", Paper);
            _roundedPaperShadowTexture = CreateRoundedRectTexture("UI Rounded Paper Shadow", PaperShadow);
            _roundedInkTexture = CreateRoundedRectTexture("UI Rounded Ink",
                new Color(Ink.r, Ink.g, Ink.b, 0.94f));
            _roundedTealLightTexture = CreateRoundedRectTexture("UI Rounded Teal", DeepTealLight);
            _roundedRedTexture = CreateRoundedRectTexture("UI Rounded Cinnabar", Hex(0xD94A32));
            _roundedGoldTexture = CreateRoundedRectTexture("UI Rounded Gold", Hex(0xF2C14E));
        }

        private void ReleaseLegacyChromeTextures()
        {
            if (!_legacyChromeTexturesCreated) return;

            // Cached GUIStyles retain the old backgrounds even when the next battle uses the same scale.
            _styledScale = -1f;
            _buttonStyle = _redButtonStyle = _goldButtonStyle = _ghostButtonStyle = null;
            _panelStyle = _paperPanelStyle = _sealStyle = _noticeStyle = null;
            ReleaseGeneratedTexture(ref _paperTexture);
            ReleaseGeneratedTexture(ref _paperShadowTexture);
            ReleaseGeneratedTexture(ref _tealLightTexture);
            ReleaseGeneratedTexture(ref _dimTexture);
            ReleaseGeneratedTexture(ref _mountainTexture);
            ReleaseGeneratedTexture(ref _roundedPaperTexture);
            ReleaseGeneratedTexture(ref _roundedPaperShadowTexture);
            ReleaseGeneratedTexture(ref _roundedInkTexture);
            ReleaseGeneratedTexture(ref _roundedTealLightTexture);
            ReleaseGeneratedTexture(ref _roundedRedTexture);
            ReleaseGeneratedTexture(ref _roundedGoldTexture);
            _legacyChromeTexturesCreated = false;
        }

        private static void ReleaseGeneratedTexture(ref Texture2D texture)
        {
            DestroyGeneratedObject(texture);
            texture = null;
        }

        private void LoadBattleBackground(string resource)
        {
            if (_battleBgTexture != null && resource == _loadedBgResource) return;
            _loadedBgResource = resource;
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

        private void EnsureWorldStyles(float scale)
        {
            if (_smallStyle != null && Mathf.Abs(_styledScale - scale) < 0.025f && _titleStyle != null)
            {
                return;
            }

            _styledScale = scale;
            _font ??= ChineseGameFont.Shared;
            var font = _font != null ? _font : GUI.skin.font;
            _smallStyle = LabelStyle(font, Mathf.RoundToInt(18f * scale), MutedInk, FontStyle.Normal, TextAnchor.MiddleCenter);
            _smallLightStyle = LabelStyle(font, Mathf.RoundToInt(16f * scale), new Color(Paper.r, Paper.g, Paper.b, 0.72f), FontStyle.Normal, TextAnchor.MiddleLeft);
            _enemyStyle = LabelStyle(font, Mathf.RoundToInt(20f * scale), Paper, FontStyle.Bold, TextAnchor.MiddleCenter);
            _towerGlyphStyle = LabelStyle(font, Mathf.RoundToInt(28f * scale), Paper, FontStyle.Bold, TextAnchor.MiddleCenter);

            EnsureLegacyChromeTextures();
            _titleStyle = LabelStyle(font, Mathf.RoundToInt(27f * scale), Paper, FontStyle.Bold, TextAnchor.MiddleLeft);
            _inkTitleStyle = LabelStyle(font, Mathf.RoundToInt(27f * scale), Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
            _hudStyle = LabelStyle(font, Mathf.RoundToInt(22f * scale), Paper, FontStyle.Normal, TextAnchor.MiddleLeft);
            _hudStrongStyle = LabelStyle(font, Mathf.RoundToInt(22f * scale), Paper, FontStyle.Bold, TextAnchor.MiddleLeft);
            _bodyStyle = LabelStyle(font, Mathf.RoundToInt(29f * scale), Ink, FontStyle.Normal, TextAnchor.MiddleLeft);
            _bodyCenteredStyle = LabelStyle(font, Mathf.RoundToInt(31f * scale), Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            _storyStyle = LabelStyle(font, Mathf.RoundToInt(26f * scale), Ink, FontStyle.Normal, TextAnchor.MiddleCenter);
            _storyStyle.wordWrap = false;
            _storyStyle.clipping = TextClipping.Clip;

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

        private void OnDisable()
        {
            TeardownModelLayer();
        }

        private void ReleaseBattleResources()
        {
            TeardownModelLayer();
            ReleaseStaticCaches();
            ReleaseLegacyChromeTextures();

            // The campaign compendium can still be using these Resources assets.
            _battleBgTexture = null;
            _loadedBgResource = null;
            _towerChoiceAtlas = null;
            _towerSpecializationAtlas = null;
            _moKuiAtlas = null;
            _speciesEnemyAtlas = null;
            _bossAtlas = null;
            _guardAtlas = null;
        }

        private void OnDestroy()
        {
            ReleaseBattleResources();
            DestroyGeneratedObject(_whiteTexture);
            DestroyGeneratedObject(_inkTexture);
            DestroyGeneratedObject(_tealTexture);
            DestroyGeneratedObject(_redTexture);
            DestroyGeneratedObject(_goldTexture);
            DestroyGeneratedObject(_circleTexture);
            DestroyGeneratedObject(_ringTexture);
            if (_battleCornerMasks != null)
            {
                foreach (var mask in _battleCornerMasks)
                {
                    DestroyGeneratedObject(mask);
                }
            }
        }

        private static void DestroyGeneratedObject(UnityEngine.Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Destroy(value);
            else DestroyImmediate(value);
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
