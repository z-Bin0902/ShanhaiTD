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
    /// <summary>
    /// Scene-free, touch-friendly presentation for the first playable battle slice.
    /// Everything is deliberately generated at runtime so the prototype remains honest
    /// about its greybox status and can boot from the diagnostic Boot scene.
    /// </summary>
    [DisallowMultipleComponent]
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
        public void BeginBattle(PrototypeLevelDefinition level)
        {
            _level = level ?? throw new ArgumentNullException(nameof(level));
            TeardownModelLayer();
            _levelTitle = PrototypeContent.GetCampaignLevelTitle(level.Id);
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

        private void OnGUI()
        {
            if (_battle == null || Event.current == null)
            {
                return;
            }

            var safe = ToGuiRect(Screen.safeArea);
            var scale = ComputeUiScale();
            EnsureStyles(scale);

            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _tealTexture);
            DrawBackgroundWash(safe, scale);

            var hudRect = new Rect(safe.x + 18f * scale, safe.y + 16f * scale,
                safe.width - 36f * scale, 82f * scale);
            var fieldRect = ComputeFieldRect(safe, scale);
            var battleViewportRect = ComputeBattleViewportRect();
            var mapRect = ComputeMapProjectionRect(battleViewportRect);

            if (!_layoutLogged)
            {
                _layoutLogged = true;
                LogInput($"layout {Screen.width}x{Screen.height} safe={safe} scale={scale:F2} " +
                         $"map={mapRect} sites={_level.BuildSites.Count}");
            }

            // Both the empty-site picker and the built-tower panel occupy this rectangle.
            // Mask it in either state so invisible map-site buttons cannot steal its clicks.
            _activeTowerPanelRect = _selectedSiteIndex >= 0
                ? GetTowerPickerRect(fieldRect, scale)
                : Rect.zero;

            DrawBattlefield(battleViewportRect, mapRect, scale);
            DrawBattlefieldCornerMasks(battleViewportRect, scale);
            DrawHud(hudRect, scale);
            DrawNextWaveBrief(hudRect, scale);

            if (_selectedSiteIndex >= 0 && HasTowerAt(_selectedSiteIndex))
            {
                DrawTowerPanel(fieldRect, scale);
            }
            else if (_selectedSiteIndex >= 0)
            {
                DrawTowerPicker(fieldRect, scale);
            }

            if (_paused && !_showStory && _battle.Outcome == PrototypeBattleOutcome.InProgress)
            {
                DrawPausePanel(fieldRect, scale);
            }

            if (!string.IsNullOrEmpty(_notice) && Time.unscaledTime < _noticeUntil)
            {
                var noticeRect = new Rect(safe.center.x - 230f * scale, hudRect.yMax + 18f * scale,
                    460f * scale, 50f * scale);
                GUI.Label(noticeRect, _notice, _noticeStyle);
            }

            if (_showStory)
            {
                DrawStoryCard(safe, scale);
            }

            // Site selection and blank-click dismissal run last, so any control drawn above
            // (HUD, tower panel, story card) consumes the release first.
            HandleBattlefieldPointer(battleViewportRect, mapRect, hudRect, scale);
        }

        private void DrawBackgroundWash(Rect safe, float scale)
        {
            // Battle mode draws the authored map once inside DrawBattlefield's
            // fixed projection rect. Repeating it across the safe area here
            // creates a second, stretched map behind the aligned one.
            if (_battleBgTexture != null)
            {
                return;
            }
            else
            {
                // Fallback: subtle mountain wash + horizontal lines
                GUI.color = new Color(1f, 1f, 1f, 0.08f);
                GUI.DrawTexture(new Rect(safe.x, safe.yMax - 180f * scale, safe.width, 180f * scale), _mountainTexture,
                    ScaleMode.StretchToFill, true);
                GUI.color = Color.white;

                for (var i = 0; i < 5; i++)
                {
                    var y = safe.y + (128f + i * 172f) * scale;
                    GUI.color = new Color(0.79f, 0.66f, 0.36f, 0.055f);
                    GUI.DrawTexture(new Rect(safe.x + 28f * scale, y, safe.width - 56f * scale, 1f), _whiteTexture);
                }
                GUI.color = Color.white;
            }
        }

        private void DrawHud(Rect rect, float scale)
        {
            GUI.Box(rect, GUIContent.none, _panelStyle);
            var pad = 15f * scale;
            var titleWidth = Mathf.Min(270f * scale, rect.width * 0.18f);
            GUI.Label(new Rect(rect.x + pad, rect.y + 5f * scale, titleWidth, 36f * scale),
                _levelTitle, _titleStyle);
            GUI.Label(new Rect(rect.x + pad, rect.y + 42f * scale, titleWidth, 27f * scale),
                _battleBgTexture != null ? $"山海守卷 · v{Application.version}" : "玩法草图 · 美术待制作", _smallLightStyle);

            var buttonHeight = 50f * scale;
            var buttonY = rect.y + (rect.height - buttonHeight) * 0.5f;
            var speedWidth = 60f * scale;
            var pauseWidth = 88f * scale;
            var waveWidth = 170f * scale;
            var gap = 8f * scale;
            var right = rect.xMax - pad;

            var speedTwoRect = new Rect(right - speedWidth, buttonY, speedWidth, buttonHeight);
            right = speedTwoRect.x - gap;
            var speedOneRect = new Rect(right - speedWidth, buttonY, speedWidth, buttonHeight);
            right = speedOneRect.x - gap;
            var pauseRect = new Rect(right - pauseWidth, buttonY, pauseWidth, buttonHeight);
            right = pauseRect.x - gap;
            var waveRect = new Rect(right - waveWidth, buttonY, waveWidth, buttonHeight);

            var statsX = rect.x + titleWidth + pad * 2f;
            var statsWidth = Mathf.Max(0f, waveRect.x - statsX - gap);
            var statWidth = statsWidth / 3f;
            GUI.Label(new Rect(statsX, rect.y + 11f * scale, statWidth, 27f * scale),
                $"灵材  {_battle.Gold}", _hudStrongStyle);
            GUI.Label(new Rect(statsX, rect.y + 42f * scale, statWidth, 24f * scale),
                "筑塔所需的残卷灵息", _smallLightStyle);
            GUI.Label(new Rect(statsX + statWidth, rect.y + 11f * scale, statWidth, 27f * scale),
                $"卷面完整度  {_battle.Lives}", _hudStrongStyle);
            GUI.Label(new Rect(statsX + statWidth, rect.y + 42f * scale, statWidth, 24f * scale),
                "妖物抵达卷尾时受损", _smallLightStyle);
            GUI.Label(new Rect(statsX + statWidth * 2f, rect.y + 11f * scale, statWidth, 27f * scale),
                $"波次  {_battle.CurrentWaveNumber} / {_battle.TotalWaves}", _hudStrongStyle);
            GUI.Label(new Rect(statsX + statWidth * 2f, rect.y + 42f * scale, statWidth, 24f * scale),
                _battle.IsWaveActive ? _level.Waves[_battle.CurrentWaveNumber - 1].DisplayName : "山路暂得清静", _smallLightStyle);

            var canStart = !_showStory && !_paused && _battle.CanStartWave &&
                _battle.Outcome == PrototypeBattleOutcome.InProgress;
            var waveLabel = _battle.IsWaveActive ? "妖潮行进" :
                (_battle.CurrentWaveNumber >= _battle.TotalWaves ? "末波已出" : "开始下一波");
            if (DrawButton(waveRect, waveLabel, canStart, _redButtonStyle))
            {
                if (_battle.TryStartNextWave())
                {
                    _soundscape?.Play(BattleSound.Wave);
                    ShowNotice("墨痕涌动，妖潮入卷");
                }
            }

            if (DrawButton(pauseRect, _paused ? "续笔" : "暂停", !_showStory, _buttonStyle))
            {
                _paused = !_paused;
                if (!_paused) ExperienceSettings.Save();
                _confirmLeaveBattle = false;
                _tickAccumulator = 0d;
            }

            if (DrawButton(speedOneRect, "1×", !_showStory,
                    _speedMultiplier == 1 ? _goldButtonStyle : _ghostButtonStyle))
            {
                _speedMultiplier = 1;
            }

            if (DrawButton(speedTwoRect, "2×", !_showStory,
                    _speedMultiplier == 2 ? _goldButtonStyle : _ghostButtonStyle))
            {
                _speedMultiplier = 2;
            }
        }

        private static string BuildWaveBrief(PrototypeLevelDefinition level, WaveDefinition wave)
        {
            var routes = new List<string>();
            for (var index = 0; index < level.Paths.Count; index++)
            {
                var routeIndex = index;
                var groups = wave.Spawns.Where(spawn => spawn.PathIndex == routeIndex)
                    .GroupBy(spawn => spawn.Kind)
                    .Select(group => $"{PrototypeContent.GetEnemyDefinition(group.Key).DisplayName}×{group.Count()}");
                var enemies = string.Join("  ", groups);
                routes.Add($"{level.Paths[index].DisplayName}：{(enemies.Length > 0 ? enemies : "无来敌")}");
            }
            return string.Join("\n", routes);
        }

        private void DrawNextWaveBrief(Rect hudRect, float scale)
        {
            if (_showStory || _paused || _selectedSiteIndex >= 0 || !_battle.CanStartWave)
                return;

            var waveIndex = _battle.CurrentWaveNumber;
            var height = (44f + 28f * _level.Paths.Count) * scale;
            var panel = new Rect(hudRect.x, hudRect.yMax + 8f * scale,
                Mathf.Min(820f * scale, hudRect.width), height);
            GUI.Box(panel, GUIContent.none, _paperPanelStyle);
            GUI.Label(new Rect(panel.x + 14f * scale, panel.y + 5f * scale,
                panel.width - 28f * scale, 30f * scale),
                $"下一波 · {_level.Waves[waveIndex].DisplayName}    布阵后开波", _smallStyle);
            GUI.Label(new Rect(panel.x + 14f * scale, panel.y + 36f * scale,
                panel.width - 28f * scale, height - 38f * scale), _waveBriefs[waveIndex], _smallStyle);
        }

        private void DrawBattlefield(Rect rect, Rect mapRect, float scale)
        {
            var hasBg = _battleBgTexture != null;
            if (_debugBgLogged == false)
            {
                Debug.Log($"[BattleBg] DrawBattlefield hasBg={hasBg}, tex={_battleBgTexture}");
                _debugBgLogged = true;
            }

            // Aspect-fill the authored 16:9 map on wide screens. Background, model RT,
            // roads, build sites and hit targets all use mapRect, so the centered crop cannot
            // introduce drift between painted terrain and gameplay coordinates.
            if (hasBg)
            {
                // Do not reuse the paper panel's background here: it can retain an older
                // battle texture and produce a second, stretched map behind mapRect.
                GUI.color = new Color(0.03f, 0.12f, 0.13f, 0.96f);
                GUI.DrawTexture(rect, _tealTexture, ScaleMode.StretchToFill, true);
                GUI.color = Color.white;
                GUI.DrawTexture(mapRect, _battleBgTexture, ScaleMode.StretchToFill, true);
            }
            else
            {
                GUI.Box(rect, GUIContent.none, _paperPanelStyle);
            }

            DrawModelTexture(mapRect);

            if (!hasBg)
            {
                GUI.color = new Color(0.08f, 0.24f, 0.24f, 0.17f);
                GUI.DrawTexture(new Rect(mapRect.x, mapRect.y, mapRect.width, mapRect.height * 0.28f), _mountainTexture,
                    ScaleMode.StretchToFill, true);
                GUI.DrawTexture(new Rect(mapRect.x, mapRect.yMax - mapRect.height * 0.24f, mapRect.width, mapRect.height * 0.24f),
                    _mountainTexture, ScaleMode.StretchToFill, true);
                GUI.color = Color.white;
            }

            DrawMapMarks(mapRect, scale);
            DrawRoad(mapRect, scale);
            DrawSelectedRange(mapRect, scale);
            DrawEnemies(mapRect, scale);
            DrawGuards(mapRect, scale);
            DrawBuildSites(mapRect, scale);

            GUI.Label(new Rect(rect.x + 16f * scale, rect.yMax - 37f * scale, 260f * scale, 27f * scale),
                "双径  ·  妖物由此入卷", _smallStyle);
            GUI.Label(new Rect(rect.xMax - 296f * scale, rect.yMax - 37f * scale, 280f * scale, 27f * scale),
                $"{_level.DisplayName}  ·  守住卷尾", _smallStyle);
        }

        private void DrawBattlefieldCornerMasks(Rect rect, float scale)
        {
            if (_battleCornerMasks == null || _battleCornerMasks.Length != 4)
            {
                return;
            }

            var size = Mathf.Clamp(30f * scale, 24f, 42f);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(rect.x, rect.y, size, size),
                _battleCornerMasks[0], ScaleMode.StretchToFill, true);
            GUI.DrawTexture(new Rect(rect.xMax - size, rect.y, size, size),
                _battleCornerMasks[1], ScaleMode.StretchToFill, true);
            GUI.DrawTexture(new Rect(rect.x, rect.yMax - size, size, size),
                _battleCornerMasks[2], ScaleMode.StretchToFill, true);
            GUI.DrawTexture(new Rect(rect.xMax - size, rect.yMax - size, size, size),
                _battleCornerMasks[3], ScaleMode.StretchToFill, true);
        }

        private void DrawMapMarks(Rect rect, float scale)
        {
            // The guide grid is useful for the paper-greybox fallback, but it makes the
            // finished diorama art look like an editor overlay.
            if (_battleBgTexture != null)
            {
                return;
            }

            GUI.color = new Color(0.08f, 0.16f, 0.16f, 0.10f);
            for (var i = 1; i < 7; i++)
            {
                var x = rect.x + rect.width * i / 7f;
                GUI.DrawTexture(new Rect(x, rect.y + 14f * scale, 1f, rect.height - 28f * scale), _whiteTexture);
            }

            for (var i = 1; i < 4; i++)
            {
                var y = rect.y + rect.height * i / 4f;
                GUI.DrawTexture(new Rect(rect.x + 14f * scale, y, rect.width - 28f * scale, 1f), _whiteTexture);
            }

            GUI.color = Color.white;
        }

        private void DrawRoad(Rect rect, float scale)
        {
            var paths = _level.Paths;
            if (paths == null || paths.Count == 0)
            {
                return;
            }

            var hasBg = _battleBgTexture != null;
            // When a background art is present, draw paths as subtle semi-transparent
            // overlays so the illustrated road shows through. Without art, use the
            // original opaque road for visibility.
            // The painted background already contains the road. On the finished map only a
            // narrow, translucent guide is drawn; a wide grey strip makes tiny coordinate
            // errors look like a second road and can cover unit feet.
            var edgeAlpha = hasBg ? 0.07f : 0.72f;
            var roadAlpha = hasBg ? 0.05f : 1f;
            var edgeWidth = hasBg ? 12f * scale : 58f * scale;
            var roadWidth = hasBg ? 5f * scale : 39f * scale;

            for (var pathIndex = 0; pathIndex < paths.Count; pathIndex++)
            {
                var path = paths[pathIndex].Points;
                for (var i = 0; i < path.Count - 1; i++)
                {
                    var from = MapPoint(path[i], rect);
                    var to = MapPoint(path[i + 1], rect);
                    DrawSegment(from, to, edgeWidth, new Color(Ink.r, Ink.g, Ink.b, edgeAlpha));
                }
            }

            for (var pathIndex = 0; pathIndex < paths.Count; pathIndex++)
            {
                var path = paths[pathIndex].Points;
                for (var i = 0; i < path.Count - 1; i++)
                {
                    var from = MapPoint(path[i], rect);
                    var to = MapPoint(path[i + 1], rect);
                    DrawSegment(from, to, roadWidth, new Color(PaperShadow.r, PaperShadow.g, PaperShadow.b, roadAlpha));
                }

                for (var i = 0; i < path.Count; i++)
                {
                    var point = MapPoint(path[i], rect);
                    DrawCircle(point, edgeWidth, new Color(Ink.r, Ink.g, Ink.b, edgeAlpha));
                    DrawCircle(point, roadWidth, new Color(PaperShadow.r, PaperShadow.g, PaperShadow.b, roadAlpha));
                }
            }

            var end = MapPoint(paths[0].Points[paths[0].Points.Count - 1], rect);
            for (var pathIndex = 0; pathIndex < paths.Count; pathIndex++)
            {
                var start = MapPoint(paths[pathIndex].Points[0], rect);
                DrawRing(start, 70f * scale, 50f * scale, Cinnabar,
                    hasBg ? new Color(0f, 0f, 0f, 0f) : Paper);
            }
            DrawRing(end, 76f * scale, 54f * scale, Gold, hasBg ? new Color(0f,0f,0f,0f) : Paper);
        }

        private void DrawSelectedRange(Rect rect, float scale)
        {
            if (_selectedSiteIndex < 0 || !TryGetTowerAt(_selectedSiteIndex, out var tower))
            {
                return;
            }

            var site = MapPoint(_level.BuildSites[_selectedSiteIndex], rect);
            var definition = PrototypeContent.GetTowerDefinition(tower.Kind);
            var diameterX = Mathf.Clamp(definition.Range * rect.width * 2f, 110f * scale, rect.width);
            var diameterY = Mathf.Clamp(definition.Range * rect.height * 2f, 90f * scale, rect.height);
            DrawEllipse(site, diameterX, diameterY, _circleTexture, new Color(Gold.r, Gold.g, Gold.b, 0.16f));
            DrawEllipse(site, diameterX, diameterY, _ringTexture, new Color(Gold.r, Gold.g, Gold.b, 0.72f));
        }

        private void DrawEnemies(Rect rect, float scale)
        {
            var enemies = _battle.Enemies;
            for (var i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                var displayedHealth = _combatTimeline.GetDisplayedHealth(enemy);
                if (displayedHealth <= 0)
                {
                    continue;
                }

                // Use exactly the same sampled map point as the model layer, including the
                // tiny deterministic lane separation. Health bars can no longer trail or
                // sit beside their rendered enemy.
                var center = MapPoint(EnemyVisualMapPoint(enemy), rect);
                var size = EnemySize(enemy.Kind) * scale;
                _enemyModels.TryGetValue(enemy.Id, out var enemyModel);
                var hasEnemyModel = _modelRt != null && enemyModel != null;
                if (!hasEnemyModel)
                {
                    // No 3D layer: fall back to the 2D enemy icon (circle + glyph).
                    // With the 3D model layer active the enemy model itself is rendered
                    // underneath, so the icon is skipped (only the health bar stays).
                    var color = EnemyColor(enemy.Kind);
                    DrawCircle(center + new Vector2(3f * scale, 4f * scale), size + 8f * scale,
                        new Color(Ink.r, Ink.g, Ink.b, 0.30f));
                    DrawCircle(center, size, color);
                    GUI.Label(new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size),
                        EnemyGlyph(enemy.Kind), _enemyStyle);
                }

                var healthRatio = enemy.MaxHealth <= 0 ? 0f : Mathf.Clamp01((float)displayedHealth / enemy.MaxHealth);
                var healthAnchor = center - Vector2.up * size * 0.72f;
                if (hasEnemyModel)
                    healthAnchor = AnchorGuiPoint(enemyModel.GetComponent<PresentationAnchors>().HeadAnchor, rect);
                var barRect = new Rect(healthAnchor.x - size * 0.48f, healthAnchor.y - 5f * scale,
                    size * 0.96f, 5f * scale);
                GUI.DrawTexture(barRect, _inkTexture);
                GUI.DrawTexture(new Rect(barRect.x + 1f, barRect.y + 1f,
                    (barRect.width - 2f) * healthRatio, Mathf.Max(1f, barRect.height - 2f)), _redTexture);
            }
        }

        private void DrawGuards(Rect rect, float scale)
        {
            var guards = _battle.Guards;
            for (var i = 0; i < guards.Count; i++)
            {
                var guard = guards[i];
                var displayedHealth = _combatTimeline.GetDisplayedHealth(guard);
                if (displayedHealth <= 0)
                {
                    continue;
                }

                var center = MapPoint(GuardVisualMapPoint(guard), rect);
                var healthRatio = guard.MaxHealth <= 0
                    ? 0f
                    : Mathf.Clamp01((float)displayedHealth / guard.MaxHealth);
                var width = 34f * scale;
                var healthAnchor = center - Vector2.up * 30f * scale;
                if (_guardModels.TryGetValue(guard.Id, out var model) && model != null)
                    healthAnchor = AnchorGuiPoint(model.GetComponent<PresentationAnchors>().HeadAnchor, rect);
                var barRect = new Rect(healthAnchor.x - width * 0.5f, healthAnchor.y - 4f * scale,
                    width, 4f * scale);
                GUI.DrawTexture(barRect, _inkTexture);
                GUI.color = DeepTealLight;
                GUI.DrawTexture(new Rect(barRect.x + 1f, barRect.y + 1f,
                    (barRect.width - 2f) * healthRatio, Mathf.Max(1f, barRect.height - 2f)), _whiteTexture);
                GUI.color = Color.white;
            }
        }

        private Vector2 AnchorGuiPoint(Transform anchor, Rect rect)
        {
            var viewport = _modelCamera.WorldToViewportPoint(anchor.position);
            return new Vector2(rect.x + viewport.x * rect.width, rect.y + (1f - viewport.y) * rect.height);
        }

        private void DrawBuildSites(Rect rect, float scale)
        {
            for (var siteIndex = 0; siteIndex < _level.BuildSites.Count; siteIndex++)
            {
                var center = MapPoint(_level.BuildSites[siteIndex], rect);
                var selected = siteIndex == _selectedSiteIndex;

                if (TryGetTowerAt(siteIndex, out var tower))
                {
                    if (selected)
                    {
                        DrawCircle(center, 78f * scale, new Color(Gold.r, Gold.g, Gold.b, 0.45f));
                    }

                    var hasTowerModel = _modelRt != null &&
                        _towerModels.TryGetValue(siteIndex, out var towerModel) && towerModel != null;
                    if (!hasTowerModel)
                    {
                        // No 3D layer: fall back to the 2D tower icon (circle + glyph).
                        // With the 3D model layer active we skip the icon so the actual
                        // 3D tower (rendered underneath into the RT) is what the player sees.
                        DrawCircle(center + new Vector2(2f * scale, 5f * scale), 66f * scale,
                            new Color(Ink.r, Ink.g, Ink.b, 0.38f));
                        DrawCircle(center, 62f * scale, TowerColor(tower.Kind));
                        DrawRing(center, 62f * scale, 53f * scale, Ink, TowerColor(tower.Kind));
                        GUI.Label(new Rect(center.x - 31f * scale, center.y - 31f * scale,
                            62f * scale, 62f * scale), TowerGlyph(tower.Kind), _towerGlyphStyle);
                    }

                    if (tower.Level > 1)
                    {
                        GUI.Label(new Rect(center.x - 31f * scale, center.y + 34f * scale,
                            62f * scale, 26f * scale), $"Lv.{tower.Level}", _smallLightStyle);
                    }

                    if (_attackFlashUntil != null && siteIndex < _attackFlashUntil.Length &&
                        _visualSimulationTime < _attackFlashUntil[siteIndex])
                    {
                        DrawRing(center, 89f * scale, 80f * scale,
                            new Color(Gold.r, Gold.g, Gold.b, 0.86f), new Color(1f, 1f, 1f, 0f));
                    }
                }
                else
                {
                    if (_battleBgTexture != null)
                    {
                        // The illustrated background already draws a stone platform at this
                        // exact spot; only mark the selection / hover state on top.
                        if (selected)
                        {
                            DrawRing(center, 52f * scale, 44f * scale, Cinnabar, new Color(0f, 0f, 0f, 0f));
                        }
                        else
                        {
                            DrawRing(center, 44f * scale, 36f * scale,
                                new Color(Gold.r, Gold.g, Gold.b, 0.30f), new Color(0f, 0f, 0f, 0f));
                        }
                    }
                    else
                    {
                        DrawCircle(center + new Vector2(2f * scale, 4f * scale), 62f * scale,
                            new Color(Ink.r, Ink.g, Ink.b, 0.24f));
                        DrawRing(center, 60f * scale, 46f * scale,
                            selected ? Cinnabar : MutedInk, new Color(Paper.r, Paper.g, Paper.b, 0.86f));
                        GUI.Label(new Rect(center.x - 30f * scale, center.y - 30f * scale,
                            60f * scale, 60f * scale), "+", _towerGlyphStyle);
                    }
                }
            }
        }

        private void HandleBattlefieldPointer(Rect battleViewportRect, Rect mapRect, Rect hudRect, float scale)
        {
            var currentEvent = Event.current;
            if (currentEvent == null || currentEvent.type != EventType.MouseUp || currentEvent.button != 0 ||
                _showStory || _paused || _level == null)
            {
                return;
            }

            var pointer = currentEvent.mousePosition;
            if (!battleViewportRect.Contains(pointer) || hudRect.Contains(pointer) ||
                _activeTowerPanelRect.Contains(pointer))
            {
                return;
            }

            var hitRadius = SiteHitRadius * scale;
            var nearestIndex = -1;
            var nearestDistance = float.MaxValue;
            var sites = _level.BuildSites;
            for (var siteIndex = 0; siteIndex < sites.Count; siteIndex++)
            {
                var center = MapPoint(sites[siteIndex], mapRect);
                var distance = Vector2.Distance(pointer, center);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestIndex = siteIndex;
                }
            }

            if (nearestDistance > hitRadius)
            {
                nearestIndex = -1;
            }

            LogInput($"click {pointer.x:F0},{pointer.y:F0} nearest={nearestIndex} " +
                     $"d={nearestDistance:F0} radius={hitRadius:F0} selected={_selectedSiteIndex}");

            if (nearestIndex >= 0)
            {
                _selectedSiteIndex = _selectedSiteIndex == nearestIndex ? -1 : nearestIndex;
                currentEvent.Use();
                return;
            }

            if (_selectedSiteIndex >= 0)
            {
                _selectedSiteIndex = -1;
                currentEvent.Use();
            }
        }

        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private static void LogInput(string message) => Debug.Log("[Input] " + message);

        /// <summary>Half-width of the site hit radius, in reference pixels (touch is imprecise).</summary>
        private const float SiteHitRadius = 66f;

        private void DrawTowerPicker(Rect fieldRect, float scale)
        {
            var panelRect = GetTowerPickerRect(fieldRect, scale);
            GUI.Box(panelRect, GUIContent.none, _panelStyle);

            var labelWidth = 125f * scale;
            GUI.Label(new Rect(panelRect.x + 14f * scale, panelRect.y + 14f * scale,
                labelWidth, 34f * scale), "择塔落印", _hudStrongStyle);
            GUI.Label(new Rect(panelRect.x + 14f * scale, panelRect.y + 52f * scale,
                labelWidth, 53f * scale), "点击塔位可收起\n价格以灵材计", _smallLightStyle);

            var kinds = TowerKinds;
            var gap = 9f * scale;
            var choicesX = panelRect.x + labelWidth + 28f * scale;
            var choicesWidth = panelRect.xMax - choicesX - 14f * scale;
            var choiceWidth = (choicesWidth - gap * 3f) / 4f;
            for (var i = 0; i < kinds.Length; i++)
            {
                var kind = kinds[i];
                var definition = PrototypeContent.GetTowerDefinition(kind);
                var choiceRect = new Rect(choicesX + i * (choiceWidth + gap), panelRect.y + 14f * scale,
                    choiceWidth, panelRect.height - 28f * scale);
                var affordable = _battle.Gold >= definition.Cost;
                var clicked = DrawButton(choiceRect, string.Empty, affordable, affordable ? _buttonStyle : _ghostButtonStyle);
                DrawTowerChoiceArt(choiceRect, kind, definition.DisplayName, definition.Cost, affordable, scale);
                if (clicked)
                {
                    var built = _battle.TryBuildTower(_selectedSiteIndex, kind);
                    LogInput($"picker {kind} on site {_selectedSiteIndex} built={built} gold={_battle.Gold}");
                    if (built)
                    {
                        CelebrateConstruction(_selectedSiteIndex, false);
                        ShowNotice($"{definition.DisplayName} 已落印");
                        _selectedSiteIndex = -1;
                        TrackAttackFlashes(true);
                    }
                    else
                    {
                        ShowNotice("灵材不足，暂不能落印");
                    }
                }
            }
        }

        private static Rect GetTowerPickerRect(Rect fieldRect, float scale)
        {
            var panelWidth = Mathf.Min(fieldRect.width - 40f * scale, 900f * scale);
            var panelHeight = 176f * scale;
            return new Rect(fieldRect.center.x - panelWidth * 0.5f,
                fieldRect.yMax - panelHeight - 16f * scale, panelWidth, panelHeight);
        }

        private void DrawTowerPanel(Rect fieldRect, float scale)
        {
            if (!TryGetTowerAt(_selectedSiteIndex, out var tower))
            {
                _selectedSiteIndex = -1;
                return;
            }

            var panelRect = GetTowerPickerRect(fieldRect, scale);
            GUI.Box(panelRect, GUIContent.none, _panelStyle);

            var towerDefinition = PrototypeContent.GetTowerDefinition(tower.Kind);
            var stats = PrototypeContent.GetTowerStats(tower.Kind, tower.Level);
            var maxed = tower.Level >= PrototypeBattle.MaxTowerLevel;

            var infoWidth = 240f * scale;
            GUI.Label(new Rect(panelRect.x + 14f * scale, panelRect.y + 12f * scale,
                infoWidth, 36f * scale),
                $"{towerDefinition.DisplayName} · {RomanNumeral(tower.Level)}", _hudStrongStyle);
            GUI.Label(new Rect(panelRect.x + 14f * scale, panelRect.y + 52f * scale,
                infoWidth, 40f * scale),
                $"伤害 {stats.Damage} · 射程 {Mathf.RoundToInt(stats.Range * 100)}%", _smallLightStyle);

            var gap = 9f * scale;
            var buttonsX = panelRect.x + infoWidth + 28f * scale;
            var buttonsWidth = panelRect.xMax - buttonsX - 14f * scale;
            var buttonWidth = (buttonsWidth - gap) * 0.5f;
            var buttonY = panelRect.y + 14f * scale;
            var buttonHeight = panelRect.height - 28f * scale;

            var upgradeRect = new Rect(buttonsX, buttonY, buttonWidth, buttonHeight);
            var upgradeAffordable = !maxed && _battle.Gold >= stats.UpgradeCost;
            var upgradeLabel = maxed
                ? "已至圆满"
                : $"升级 · {stats.UpgradeCost} 灵材";
            if (DrawButton(upgradeRect, upgradeLabel, upgradeAffordable,
                    maxed ? _ghostButtonStyle : _goldButtonStyle))
            {
                if (_battle.TryUpgradeTower(_selectedSiteIndex))
                {
                    CelebrateConstruction(_selectedSiteIndex, true);
                    ShowNotice($"{towerDefinition.DisplayName} 升至 {RomanNumeral(tower.Level)}");
                }
                else
                {
                    ShowNotice("灵材不足，暂不能升级");
                }
            }

            var sellRect = new Rect(buttonsX + buttonWidth + gap, buttonY, buttonWidth, buttonHeight);
            var refund = (int)(tower.TotalInvested * 0.7);
            if (DrawButton(sellRect, $"出售 · 返还 {refund}", true, _redButtonStyle))
            {
                var returned = _battle.SellTower(_selectedSiteIndex);
                _selectedSiteIndex = -1;
                ShowNotice($"塔已拆除，灵材返还 {returned}");
            }
        }

        private static string RomanNumeral(int level)
        {
            switch (level)
            {
                case 2: return "贰";
                case 3: return "叁";
                default: return "壹";
            }
        }

        private void DrawStoryCard(Rect safe, float scale)
        {
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _dimTexture);
            var width = Mathf.Min(810f * scale, safe.width - 70f * scale);
            var height = Mathf.Min(430f * scale, safe.height - 70f * scale);
            var card = new Rect(safe.center.x - width * 0.5f, safe.center.y - height * 0.5f, width, height);
            GUI.Box(card, GUIContent.none, _paperPanelStyle);

            GUI.DrawTexture(new Rect(card.x + 24f * scale, card.y + 22f * scale,
                card.width - 48f * scale, 3f * scale), _redTexture);
            GUI.DrawTexture(new Rect(card.x + 24f * scale, card.yMax - 25f * scale,
                card.width - 48f * scale, 3f * scale), _goldTexture);

            var seal = new Rect(card.x + 38f * scale, card.y + 44f * scale, 82f * scale, 82f * scale);
            GUI.Box(seal, "南\n山", _sealStyle);
            GUI.Label(new Rect(card.x + 142f * scale, card.y + 39f * scale,
                card.width - 190f * scale, 50f * scale), _levelTitle, _inkTitleStyle);
            GUI.Label(new Rect(card.x + 142f * scale, card.y + 88f * scale,
                card.width - 190f * scale, 35f * scale), "第一章 · 青丘失字", _smallStyle);

            var storyRect = new Rect(card.x + 54f * scale, card.y + 133f * scale,
                card.width - 108f * scale, 108f * scale);
            var storyFontSize = Mathf.Max(12, Mathf.RoundToInt(26f * scale));
            var storyCharsPerLine = ChineseTextLayout.CharsPerLine(storyRect.width, storyFontSize);
            GUI.Label(storyRect, ChineseTextLayout.WrapLines(_level.StoryLine, storyCharsPerLine), _storyStyle);
            GUI.Label(new Rect(card.x + 54f * scale, card.y + 244f * scale,
                card.width - 108f * scale, 60f * scale), _level.TacticalHint, _smallStyle);

            var buttonRect = new Rect(card.center.x - 125f * scale, card.yMax - 91f * scale,
                250f * scale, 54f * scale);
            if (GUI.Button(buttonRect, "轻触入卷", _redButtonStyle))
            {
                _showStory = false;
                _tickAccumulator = 0d;
                ShowNotice("先择塔落印，再启妖潮");
            }
        }

        private void DrawPausePanel(Rect fieldRect, float scale)
        {
            if (_confirmLeaveBattle) { DrawConfirmLeave(fieldRect, scale); return; }
            var panel = new Rect(fieldRect.center.x - 250f * scale, fieldRect.center.y - 185f * scale,
                500f * scale, 370f * scale);
            GUI.Box(panel, GUIContent.none, _paperPanelStyle);
            GUI.Label(new Rect(panel.x, panel.y + 18f * scale, panel.width, 42f * scale),
                "已停笔 · 山间小憩", _bodyCenteredStyle);
            DrawExperienceSettings(panel, scale);

            var resume = new Rect(panel.x + 40f * scale, panel.yMax - 76f * scale,
                panel.width - 80f * scale, 52f * scale);
            if (DrawButton(resume, "续笔", true, _buttonStyle))
            {
                _paused = false;
                ExperienceSettings.Save();
                _confirmLeaveBattle = false;
                _tickAccumulator = 0d;
            }

            var leave = new Rect(panel.x + 40f * scale, panel.y + 232f * scale,
                panel.width - 80f * scale, 50f * scale);
            if (DrawButton(leave, "返回南山", true, _goldButtonStyle))
            {
                _confirmLeaveBattle = true;
            }

            if (_confirmLeaveBattle)
            {
                DrawConfirmLeave(fieldRect, scale);
            }
        }

        private void DrawConfirmLeave(Rect fieldRect, float scale)
        {
            var modal = new Rect(fieldRect.center.x - 310f * scale, fieldRect.center.y - 122f * scale,
                620f * scale, 244f * scale);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _dimTexture);
            GUI.Box(modal, GUIContent.none, _paperPanelStyle);

            GUI.Label(new Rect(modal.x + 36f * scale, modal.y + 30f * scale,
                modal.width - 72f * scale, 64f * scale),
                "返回南山将放弃本局进度。", _bodyCenteredStyle);

            var keep = new Rect(modal.x + 52f * scale, modal.yMax - 84f * scale,
                (modal.width - 124f * scale) * 0.5f, 58f * scale);
            if (DrawButton(keep, "留在本局", true, _buttonStyle))
            {
                _confirmLeaveBattle = false;
            }

            var abandon = new Rect(keep.xMax + 20f * scale, keep.y, keep.width, keep.height);
            if (DrawButton(abandon, "放弃并返回", true, _redButtonStyle))
            {
                ExperienceSettings.Save();
                ReturnToCampaignRequested?.Invoke();
            }
        }

        // ------------------------------------------------------------------
        // 3D placeholder model layer (towers render behind the IMGUI field)
        // ------------------------------------------------------------------

        private static float ComputeUiScale()
        {
            var safe = Screen.safeArea;
            return Mathf.Clamp(Mathf.Min(safe.width / 1920f, safe.height / 1080f), 0.68f, 1.25f);
        }

        private static Rect ComputeFieldRect(Rect safe, float scale)
        {
            var hudHeight = 82f * scale;
            var hudRect = new Rect(safe.x + 18f * scale, safe.y + 16f * scale,
                safe.width - 36f * scale, hudHeight);
            var footer = FooterClearance * scale;
            var fieldTop = hudRect.yMax + 14f * scale;
            return new Rect(safe.x + 18f * scale, fieldTop,
                safe.width - 36f * scale,
                Mathf.Max(120f, safe.yMax - footer - fieldTop - 12f * scale));
        }

        private static Rect ComputeBattleInnerRect(Rect fieldRect, float scale)
        {
            var inset = 10f * scale;
            return new Rect(fieldRect.x + inset, fieldRect.y + inset,
                Mathf.Max(1f, fieldRect.width - inset * 2f),
                Mathf.Max(1f, fieldRect.height - inset * 2f));
        }

        private static Rect ComputeBattleViewportRect()
        {
            return new Rect(0f, 0f, Screen.width, Screen.height);
        }

        private static Rect ComputeBattleMapRect()
        {
            return ComputeMapProjectionRect(ComputeBattleViewportRect());
        }

        private static Rect ComputeMapProjectionRect(Rect inner)
        {
            const float authoredAspect = 16f / 9f;
            var filledWidth = inner.height * authoredAspect;
            if (filledWidth >= inner.width)
            {
                return new Rect(inner.center.x - filledWidth * 0.5f, inner.y,
                    filledWidth, inner.height);
            }

            var filledHeight = inner.width / authoredAspect;
            return new Rect(inner.x, inner.center.y - filledHeight * 0.5f,
                inner.width, filledHeight);
        }

        private void DrawModelTexture(Rect inner)
        {
            if (_modelRt == null)
            {
                return;
            }

            // Draw with alpha blending so battle scene art shows through
            GUI.DrawTexture(inner, _modelRt, ScaleMode.StretchToFill, true, 1f);
        }

        private void UpdateModelLayer()
        {
            if (_battle == null || _level == null)
            {
                return;
            }

            EnsureModelLayer();
            if (_modelCamera == null)
            {
                return;
            }

            // Background, model RT and all gameplay overlays share one full-screen map
            // projection. Keeping one source of truth prevents safe-area offsets from
            // separating units or tower bases from their painted terrain anchors.
            var modelRect = ComputeBattleMapRect();
            // The safe area can change after Android finishes rotating or after a system bar
            // appears. Recreate the model RT when that happens; otherwise the camera and the
            // IMGUI map would use different pixel rectangles and every unit would drift.
            RefreshModelRenderTarget(modelRect);
            var worldHeight = ModelFieldWorldWidth * modelRect.height / Mathf.Max(1f, modelRect.width);
            // With a tilted camera the z axis is foreshortened by cos(tilt) in the RT;
            // stretch the 3D field along z by the inverse so towers project onto the same
            // screen positions as the 2D overlay (which uses worldHeight unscaled).
            var worldHeight3D = worldHeight / Mathf.Cos(ModelCameraTilt * Mathf.Deg2Rad);
            _modelCamera.orthographicSize = worldHeight * 0.5f;
            _modelCamera.aspect = ModelFieldWorldWidth / worldHeight;
            if (_modelGround != null)
            {
                _modelGround.transform.localScale =
                    new Vector3(ModelFieldWorldWidth / 10f, 1f, worldHeight3D / 10f);
            }

            var desiredSites = new HashSet<int>();
            foreach (var tower in _battle.Towers)
            {
                desiredSites.Add(tower.SiteIndex);
                var prefabName = TowerModelPrefabName(tower.Kind, tower.Level);
                var prefab = PreferGameplaySprites ? null : LoadTowerModel(prefabName);
                var expectedName = prefab != null
                    ? prefabName
                    : "Portrait_" + TowerPortraitName(tower.Kind, tower.Level);
                var expectedPortraitVisualName = expectedName + "_L" + tower.Level + "_A";
                if (_towerModels.TryGetValue(tower.SiteIndex, out var existing) && existing != null &&
                    existing.name == expectedName &&
                    (prefab != null || existing.transform.Find(expectedPortraitVisualName) != null))
                {
                    existing.transform.position = SiteWorldPosition(tower.SiteIndex, worldHeight3D);
                    if (_modelMotions.TryGetValue(existing, out var existingMotion))
                    {
                        existingMotion.BaseLocalPosition = existing.transform.localPosition;
                    }
                    if (IsPortraitModel(existing))
                    {
                        FaceModelCamera(existing);
                    }
                    continue;
                }

                if (existing != null)
                {
                    UnregisterModelMotion(existing);
                    Destroy(existing);
                    _towerModels.Remove(tower.SiteIndex);
                }

                GameObject instance;
                if (prefab != null)
                {
                    instance = Instantiate(prefab, _modelRoot.transform);
                    instance.name = prefabName;
                    var modelScale = TowerPrefabScale(tower.Kind);
                    instance.transform.localScale = Vector3.one * modelScale;
                    AddPrefabGroundShadow(instance, 0.72f / modelScale);
                }
                else
                {
                    instance = CreateTowerBillboard(tower.Kind, tower.Level, worldHeight3D);
                    if (instance == null)
                    {
                        continue;
                    }
                }

                instance.transform.position = SiteWorldPosition(tower.SiteIndex, worldHeight3D);
                if (IsPortraitModel(instance))
                {
                    FaceModelCamera(instance);
                }
                RegisterModelMotion(instance, false, (ulong)(tower.SiteIndex + 1), tower.Kind);
                _towerModels[tower.SiteIndex] = instance;
                ApplyPendingTowerAttack(tower.SiteIndex);
            }

            var stale = new List<int>();
            foreach (var pair in _towerModels)
            {
                if (!desiredSites.Contains(pair.Key))
                {
                    stale.Add(pair.Key);
                }
            }
            foreach (var siteIndex in stale)
            {
                _pendingTowerAttackTimes.Remove(siteIndex);
                UnregisterModelMotion(_towerModels[siteIndex]);
                Destroy(_towerModels[siteIndex]);
                _towerModels.Remove(siteIndex);
            }

            SyncEnemyModels(worldHeight3D);
            SyncGuardModels(worldHeight3D);
            AnimateModelMotions();
        }

        private void ProcessCombatEvents()
        {
            var combatEvents = _battle?.ConsumeCombatEvents();
            if (combatEvents == null || combatEvents.Length == 0)
            {
                return;
            }

            // Event positions are authored in the same normalized map space as roads and
            // tower sites. Project them through the model camera too, so effects cannot drift
            // away from the painted battlefield on wide Android screens.
            EnsureModelLayer();
            if (_modelCamera == null)
            {
                return;
            }

            var modelRect = ComputeBattleMapRect();
            var worldHeight = ModelFieldWorldWidth * modelRect.height / Mathf.Max(1f, modelRect.width);
            var worldHeight3D = worldHeight / Mathf.Cos(ModelCameraTilt * Mathf.Deg2Rad);
            _modelCamera.orthographicSize = worldHeight * 0.5f;
            _modelCamera.aspect = ModelFieldWorldWidth / worldHeight;

            var now = (float)_visualSimulationTime;
            foreach (var combatEvent in combatEvents)
            {
                var sourceFallback = WorldMapPoint(combatEvent.SourcePosition, worldHeight3D);
                var targetFallback = WorldMapPoint(combatEvent.TargetPosition, worldHeight3D);

                switch (combatEvent.Kind)
                {
                    case PrototypeCombatEventKind.TowerFired:
                        TriggerTowerAttack(combatEvent, now);
                        _combatTimeline.Enqueue(combatEvent, _visualSimulationTime);
                        break;

                    case PrototypeCombatEventKind.SoldierAttacked:
                        if (TryGetGuardMotion(combatEvent.SourceEntityId, out var attackingGuard))
                        {
                            attackingGuard.AttackAnimationStartTime = _visualSimulationTime;
                        }
                        else _pendingUnitAttackTimes[combatEvent.SourceEntityId] = _visualSimulationTime;
                        TriggerBarracksAttack(combatEvent.SourceEntityId, now);
                        break;

                    case PrototypeCombatEventKind.EnemyCounterattacked:
                        if (TryGetEnemyMotion(combatEvent.SourceEntityId, out var attackingEnemy))
                        {
                            attackingEnemy.AttackAnimationStartTime = _visualSimulationTime;
                            attackingEnemy.CounterattackTarget = combatEvent.TargetEntityId;
                        }
                        else _pendingUnitAttackTimes[combatEvent.SourceEntityId] = _visualSimulationTime;
                        break;

                    case PrototypeCombatEventKind.EnemyHit:
                    case PrototypeCombatEventKind.EnemyDied:
                        _combatTimeline.Enqueue(combatEvent, _visualSimulationTime);
                        break;

                    case PrototypeCombatEventKind.SoldierHit:
                    case PrototypeCombatEventKind.SoldierDied:
                        _combatTimeline.Enqueue(combatEvent, _visualSimulationTime);
                        break;
                }
            }
        }

        private void FlushPendingCombatVisuals()
        {
            _combatTimeline.Advance(_visualSimulationTime, ReleaseTowerProjectile,
                ApplyTowerGroundImpact, ApplyEnemyContact);
        }

        private Vector3 EventWorldPoint(NormalizedPoint point)
        {
            var rect = ComputeBattleMapRect();
            var height = ModelFieldWorldWidth * rect.height / Mathf.Max(1f, rect.width);
            return WorldMapPoint(point, height / Mathf.Cos(ModelCameraTilt * Mathf.Deg2Rad));
        }

        private void ReleaseTowerProjectile(PrototypeCombatEvent combatEvent)
        {
            _soundscape?.Play(combatEvent.TowerKind == TowerArchetype.SuiHuo ? BattleSound.Fire :
                combatEvent.TowerKind == TowerArchetype.SiLing ? BattleSound.Spell : BattleSound.Arrow,
                combatEvent.SourcePosition.X);
            if (_towerModels.TryGetValue(combatEvent.TowerSiteIndex, out var model) && model != null &&
                _modelMotions.TryGetValue(model, out var motion))
                motion.TowerActionRig?.ShowReleaseFrame((float)_visualSimulationTime);
            SpawnTowerProjectile(combatEvent,
                ResolveTowerVisualAnchor(combatEvent.TowerSiteIndex, EventWorldPoint(combatEvent.SourcePosition)),
                ResolveEnemyVisualAnchor(combatEvent.TargetEntityId, EventWorldPoint(combatEvent.TargetPosition)));
        }

        private void ApplyTowerGroundImpact(PrototypeCombatEvent combatEvent)
        {
            if (combatEvent.TowerKind != TowerArchetype.SuiHuo) return;
            var target = ResolveEnemyFeetAnchor(combatEvent.TargetEntityId,
                EventWorldPoint(combatEvent.TargetPosition));
            var radius = Mathf.Clamp(combatEvent.SplashRadius * ModelFieldWorldWidth * 0.24f, 0.54f, 0.96f);
            _combatFeedback?.SpawnImpact(target, new Color(1f, 0.34f, 0.06f, 0.94f), radius, true);
        }

        private void ApplyEnemyContact(PrototypeCombatEvent combatEvent)
        {
            if (combatEvent.Kind == PrototypeCombatEventKind.SoldierHit ||
                combatEvent.Kind == PrototypeCombatEventKind.SoldierDied)
            {
                var guardTarget = ResolveGuardVisualAnchor(combatEvent.TargetEntityId,
                    EventWorldPoint(combatEvent.TargetPosition));
                if (combatEvent.Kind == PrototypeCombatEventKind.SoldierHit)
                    ApplyGuardHitVisual(combatEvent.TargetEntityId, guardTarget);
                else ApplyGuardDeathVisual(combatEvent.TargetEntityId, guardTarget);
                return;
            }
            var target = ResolveEnemyVisualAnchor(combatEvent.TargetEntityId,
                EventWorldPoint(combatEvent.TargetPosition));
            if (combatEvent.Kind == PrototypeCombatEventKind.EnemyHit) ApplyEnemyHitVisual(combatEvent, target);
            else ApplyEnemyDeathVisual(combatEvent, target);
        }

        private void ApplyEnemyHitVisual(PrototypeCombatEvent combatEvent, Vector3 target)
        {
            _soundscape?.Play(BattleSound.Hit, combatEvent.TargetPosition.X);
            if (TryGetEnemyMotion(combatEvent.TargetEntityId, out var hitEnemy))
            {
                hitEnemy.HitAnimationUntil = _visualSimulationTime + 0.16d;
                if (hitEnemy.EnemySprite != null) _combatFeedback?.SpawnInkScatter(target);
            }
            SpawnEnemyImpact(combatEvent, target);
        }

        private void ApplyEnemyDeathVisual(PrototypeCombatEvent combatEvent, Vector3 target)
        {
            _soundscape?.Play(BattleSound.Death, combatEvent.TargetPosition.X);
            if (TryGetEnemyMotion(combatEvent.TargetEntityId, out var dyingEnemy))
            {
                dyingEnemy.IsDying = true;
                dyingEnemy.DeathAnimationStartTime = _visualSimulationTime;
                dyingEnemy.VisualRetainUntil = Math.Max(dyingEnemy.VisualRetainUntil,
                    _visualSimulationTime + UnitDeathAnimationDuration);
            }
            if (dyingEnemy?.EnemySprite != null)
                _combatFeedback?.SpawnInkScatter(ResolveEnemyFeetAnchor(combatEvent.TargetEntityId, target), true);
            else _combatFeedback?.SpawnDeath(target, new Color(0.92f, 0.27f, 0.12f, 0.92f), 0.66f);
        }

        private void ApplyGuardHitVisual(ShanhaiTD.Core.EntityId guardId, Vector3 target)
        {
            if (TryGetGuardMotion(guardId, out var hitGuard))
            {
                hitGuard.HitAnimationUntil = _visualSimulationTime + 0.16d;
            }
            _combatFeedback?.SpawnBodyImpact(target, new Color(1f, 0.70f, 0.36f, 0.94f), 0.30f);
        }

        private void ApplyGuardDeathVisual(ShanhaiTD.Core.EntityId guardId, Vector3 target)
        {
            if (TryGetGuardMotion(guardId, out var dyingGuard))
            {
                ResetGuardParts(dyingGuard);
                dyingGuard.IsDying = true;
                dyingGuard.DeathAnimationStartTime = _visualSimulationTime;
                dyingGuard.VisualRetainUntil = _visualSimulationTime + UnitDeathAnimationDuration;
            }
            _combatFeedback?.SpawnDeath(target, new Color(0.88f, 0.31f, 0.15f, 0.90f), 0.52f);
        }

        private Vector3 ResolveTowerVisualAnchor(int siteIndex, Vector3 fallback)
        {
            if (_towerModels.TryGetValue(siteIndex, out var model) && model != null)
            {
                if (_modelMotions.TryGetValue(model, out var motion) &&
                    motion.TowerActionRig?.MuzzleAnchor != null)
                    return motion.TowerActionRig.MuzzleAnchor.position;
                return model.transform.position;
            }
            return fallback;
        }

        private Vector3 ResolveEnemyVisualAnchor(ShanhaiTD.Core.EntityId enemyId, Vector3 fallback)
        {
            return _enemyModels.TryGetValue(enemyId, out var model) && model != null
                ? model.GetComponent<PresentationAnchors>().BodyHitAnchor.position
                : fallback;
        }

        private Vector3 ResolveGuardVisualAnchor(ShanhaiTD.Core.EntityId guardId, Vector3 fallback)
        {
            return _guardModels.TryGetValue(guardId, out var model) && model != null
                ? model.GetComponent<PresentationAnchors>().BodyHitAnchor.position
                : fallback;
        }

        private Vector3 ResolveEnemyFeetAnchor(ShanhaiTD.Core.EntityId enemyId, Vector3 fallback)
        {
            return _enemyModels.TryGetValue(enemyId, out var model) && model != null
                ? model.GetComponent<PresentationAnchors>().FeetAnchor.position : fallback;
        }

        private void TriggerTowerAttack(PrototypeCombatEvent combatEvent, float now)
        {
            if (!_towerModels.TryGetValue(combatEvent.TowerSiteIndex, out var towerModel) ||
                towerModel == null || !_modelMotions.TryGetValue(towerModel, out var motion))
            {
                _pendingTowerAttackTimes[combatEvent.TowerSiteIndex] = _visualSimulationTime;
                return;
            }

            motion.AttackAnimationStartTime = _visualSimulationTime;
            motion.TowerActionRig?.AimAt(ResolveEnemyVisualAnchor(combatEvent.TargetEntityId,
                EventWorldPoint(combatEvent.TargetPosition)));
            motion.TowerActionRig?.TriggerAttack(now);
        }

        private void TriggerBarracksAttack(ShanhaiTD.Core.EntityId guardId, float now)
        {
            var guards = _battle.Guards;
            for (var index = 0; index < guards.Count; index++)
            {
                if (!guards[index].Id.Equals(guardId))
                {
                    continue;
                }

                if (_towerModels.TryGetValue(guards[index].SiteIndex, out var towerModel) &&
                    towerModel != null && _modelMotions.TryGetValue(towerModel, out var towerMotion))
                {
                    towerMotion.AttackAnimationStartTime = _visualSimulationTime;
                    towerMotion.TowerActionRig?.TriggerAttack(now);
                }
                else
                {
                    _pendingTowerAttackTimes[guards[index].SiteIndex] = _visualSimulationTime;
                }
                return;
            }
        }

        private void SpawnTowerProjectile(PrototypeCombatEvent combatEvent, Vector3 source, Vector3 target)
        {
            if (_combatFeedback == null || !combatEvent.TowerKind.HasValue)
            {
                return;
            }

            Transform targetTransform = null;
            if (_enemyModels.TryGetValue(combatEvent.TargetEntityId, out var enemyModel) && enemyModel != null)
            {
                targetTransform = enemyModel.GetComponent<PresentationAnchors>().BodyHitAnchor;
            }
            var duration = CombatVisualTimeline.FlightDuration(combatEvent.TowerKind.Value);
            switch (combatEvent.TowerKind.Value)
            {
                case TowerArchetype.JiNu:
                    _combatFeedback.SpawnProjectile(source, target,
                        CombatFeedbackLayer.ProjectileStyle.Arrow,
                        new Color(1f, 0.78f, 0.24f, 0.98f), duration, 0.14f, 0.14f, targetTransform);
                    break;
                case TowerArchetype.SuiHuo:
                    _combatFeedback.SpawnProjectile(source, target,
                        CombatFeedbackLayer.ProjectileStyle.Orb,
                        new Color(1f, 0.30f, 0.06f, 0.96f), duration, 0.48f, 0.22f, targetTransform);
                    break;
                case TowerArchetype.SiLing:
                    _combatFeedback.SpawnProjectile(source, target,
                        CombatFeedbackLayer.ProjectileStyle.Arcane,
                        new Color(0.22f, 0.92f, 1f, 0.94f), duration, 0.30f, 0.19f, targetTransform);
                    break;
            }
        }

        private void SpawnEnemyImpact(PrototypeCombatEvent combatEvent, Vector3 target)
        {
            var color = combatEvent.TowerKind == TowerArchetype.SiLing
                ? new Color(0.24f, 0.90f, 1f, 0.94f)
                : combatEvent.TowerKind == TowerArchetype.JiNu
                    ? new Color(1f, 0.76f, 0.22f, 0.94f)
                    : new Color(1f, 0.88f, 0.54f, 0.90f);
            _combatFeedback?.SpawnBodyImpact(target, color, combatEvent.TowerKind.HasValue ? 0.34f : 0.27f,
                combatEvent.TowerKind == TowerArchetype.SiLing
                    ? CombatFeedbackLayer.ProjectileStyle.Arcane : combatEvent.TowerKind.HasValue
                        ? CombatFeedbackLayer.ProjectileStyle.Arrow : CombatFeedbackLayer.ProjectileStyle.Bolt);
        }

        private bool TryGetEnemyMotion(ShanhaiTD.Core.EntityId enemyId, out ModelMotionState motion)
        {
            motion = null;
            return _enemyModels.TryGetValue(enemyId, out var model) && model != null &&
                   _modelMotions.TryGetValue(model, out motion);
        }

        private bool TryGetGuardMotion(ShanhaiTD.Core.EntityId guardId, out ModelMotionState motion)
        {
            motion = null;
            return _guardModels.TryGetValue(guardId, out var model) && model != null &&
                   _modelMotions.TryGetValue(model, out motion);
        }

        /// <summary>
        /// Mirrors living enemies into 3D models on the battlefield (one model per enemy id),
        /// positioned along the level path in the same world space as the towers. Dead/leaked
        /// enemies have their models removed, so the 3D layer always matches the battle state.
        /// </summary>
        private void SyncEnemyModels(float worldHeight3D)
        {
            var desired = new HashSet<ShanhaiTD.Core.EntityId>();
            foreach (var enemy in _battle.Enemies)
            {
                if (!enemy.IsAlive && !_combatTimeline.HasPendingTarget(enemy.Id))
                {
                    continue;
                }

                desired.Add(enemy.Id);
                var prefabName = EnemyModelPrefabName(enemy.Kind);
                var prefab = PreferGameplaySprites ? null : LoadTowerModel(prefabName);
                var expectedName = prefab != null
                    ? prefabName
                    : "Portrait_" + EnemyPortraitName(enemy.Kind);
                if (_enemyModels.TryGetValue(enemy.Id, out var existing) && existing != null &&
                    existing.name == expectedName)
                {
                    UpdateEnemyModelTransform(existing, enemy, worldHeight3D);
                    continue;
                }

                if (existing != null)
                {
                    UnregisterModelMotion(existing);
                    Destroy(existing);
                    _enemyModels.Remove(enemy.Id);
                }

                GameObject instance;
                if (prefab != null)
                {
                    instance = Instantiate(prefab, _modelRoot.transform);
                    instance.name = prefabName;
                    instance.transform.localScale = Vector3.one * EnemyModelScale;
                    AddPrefabGroundShadow(instance, EnemyShadowRadius(enemy.Kind));
                }
                else
                {
                    instance = CreateEnemyBillboard(enemy.Kind, worldHeight3D);
                    if (instance == null)
                    {
                        continue;
                    }
                }

                UpdateEnemyModelTransform(instance, enemy, worldHeight3D);
                RegisterModelMotion(instance, true, enemy.Id.Value);
                UpdateEnemyFacing(instance, enemy);
                _enemyModels[enemy.Id] = instance;
            }

            var stale = new List<ShanhaiTD.Core.EntityId>();
            foreach (var pair in _enemyModels)
            {
                if (!desired.Contains(pair.Key))
                {
                    if (pair.Value != null && _modelMotions.TryGetValue(pair.Value, out var motion) &&
                        (motion.VisualRetainUntil > _visualSimulationTime ||
                         (motion.IsDying &&
                          _visualSimulationTime - motion.DeathAnimationStartTime < UnitDeathAnimationDuration)))
                    {
                        continue;
                    }
                    stale.Add(pair.Key);
                }
            }
            foreach (var enemyId in stale)
            {
                UnregisterModelMotion(_enemyModels[enemyId]);
                Destroy(_enemyModels[enemyId]);
                _enemyModels.Remove(enemyId);
            }
        }

        /// <summary>
        /// Keeps barracks guards in their own stable object set. A dead guard is hidden but
        /// retained for respawn; only selling its barracks removes the object from this set.
        /// </summary>
        private void SyncGuardModels(float worldHeight3D)
        {
            var desired = new HashSet<ShanhaiTD.Core.EntityId>();
            foreach (var guard in _battle.Guards)
            {
                desired.Add(guard.Id);
                if (!_guardModels.TryGetValue(guard.Id, out var model) || model == null)
                {
                    model = CreateGuardModel(guard);
                    if (model == null)
                    {
                        continue;
                    }

                    RegisterGuardMotion(model, guard.Id.Value);
                    _guardModels[guard.Id] = model;
                }

                if (_modelMotions.TryGetValue(model, out var motion))
                {
                    if (motion.GuardIsEngaged != guard.IsEngaged)
                    {
                        motion.GuardIsEngaged = guard.IsEngaged;
                        motion.AnimationStartTime = _visualSimulationTime;
                        ResetGuardParts(motion);
                    }
                }

                if (guard.IsAlive)
                {
                    if (motion != null && motion.IsDying)
                    {
                        motion.IsDying = false;
                        motion.DeathAnimationStartTime = -10d;
                        motion.HitAnimationUntil = -10d;
                        ResetGuardParts(motion);
                    }
                    var nextPosition = WorldMapPoint(GuardVisualMapPoint(guard), worldHeight3D);
                    if (motion != null && (nextPosition - model.transform.position).sqrMagnitude > 0.000001f)
                        motion.GuardMovingUntil = _visualSimulationTime + 0.08d;
                    model.transform.position = nextPosition;
                    FaceModelCamera(model);
                    UpdateGuardFacing(model, guard);
                    if (!model.activeSelf)
                    {
                        ResetGuardParts(motion);
                        model.SetActive(true);
                    }
                }
                else if (model.activeSelf)
                {
                    var playingDeath = motion != null && motion.IsDying &&
                        _visualSimulationTime - motion.DeathAnimationStartTime < UnitDeathAnimationDuration;
                    if (!playingDeath && !_combatTimeline.HasPendingTarget(guard.Id))
                    {
                        ResetGuardParts(motion);
                        model.SetActive(false);
                    }
                }
            }

            var stale = new List<ShanhaiTD.Core.EntityId>();
            foreach (var pair in _guardModels)
            {
                if (!desired.Contains(pair.Key))
                {
                    stale.Add(pair.Key);
                }
            }

            foreach (var guardId in stale)
            {
                UnregisterModelMotion(_guardModels[guardId]);
                Destroy(_guardModels[guardId]);
                _guardModels.Remove(guardId);
            }
        }

        private void UpdateEnemyModelTransform(GameObject model, PrototypeEnemyState enemy, float worldHeight3D)
        {
            var position = WorldMapPoint(EnemyVisualMapPoint(enemy), worldHeight3D);
            if (_modelMotions.TryGetValue(model, out var motion) &&
                (position - model.transform.position).sqrMagnitude > 0.000001f)
                motion.EnemyMovingUntil = _visualSimulationTime + 0.08d;
            model.transform.position = position;
            // Portrait billboards always face the tilted camera; real mesh prefabs rotate
            // along the path so their silhouette and side lighting remain readable.
            if (IsPortraitModel(model))
            {
                FaceModelCamera(model);
                UpdateEnemyFacing(model, enemy);
                return;
            }

            var ahead = WorldPointAlongPath(enemy.PathIndex,
                Mathf.Clamp01(enemy.PathProgress + 0.01f), worldHeight3D);
            var delta = ahead - position;
            if (delta.sqrMagnitude > 0.0001f)
            {
                model.transform.rotation = Quaternion.LookRotation(new Vector3(delta.x, 0f, delta.z), Vector3.up);
            }
        }

        private void RegisterModelMotion(GameObject model, bool isEnemy, ulong stablePhaseKey,
            TowerArchetype? towerKind = null)
        {
            if (model == null)
            {
                return;
            }

            var isPortrait = IsPortraitModel(model);
            var portraitVisual = isPortrait ? FindPortraitVisual(model) : null;
            var shadow = model.transform.Find("Ground Shadow") ?? model.transform.Find("Shadow_" + model.name);
            var portraitName = isPortrait && model.name.StartsWith("Portrait_", StringComparison.Ordinal)
                ? model.name.Substring("Portrait_".Length)
                : string.Empty;
            var enemySprite = portraitVisual != null ? portraitVisual.GetComponent<PaintedEnemyAnimator>() : null;
            var portraitFrames = isPortrait && isEnemy && enemySprite == null
                ? LoadPortraitWalkFrames(portraitName)
                : null;
            var portraitScale = portraitVisual != null ? portraitVisual.localScale : Vector3.one;
            if (portraitVisual != null && portraitFrames != null && portraitFrames.Length > 0 && portraitFrames[0] != null &&
                portraitFrames[0].rect.height > 0)
            {
                // The authored tower/static portraits are square, while extracted walk
                // frames are portrait cells. Correct the visual card before its first render
                // so frame swaps do not stretch the character into a wide rectangle.
                portraitScale.x = Mathf.Sign(portraitScale.x) * Mathf.Abs(portraitScale.y) *
                    portraitFrames[0].rect.width / portraitFrames[0].rect.height;
                portraitVisual.localScale = portraitScale;
                portraitVisual.localPosition = new Vector3(0f, -portraitFrames[0].pivot.y / portraitFrames[0].rect.height, 0f);
            }
            var portraitMesh = portraitVisual != null
                ? portraitVisual.GetComponent<MeshFilter>()?.sharedMesh
                : null;
            var isWingedPortrait = isEnemy && portraitName == "sprite_enemy_moya";
            if (isWingedPortrait && portraitMesh != null)
            {
                portraitMesh.MarkDynamic();
            }
            TowerActionRig towerActionRig = null;
            if (towerKind.HasValue)
            {
                try
                {
                    towerActionRig = TowerActionRig.Create(model, towerKind.Value);
                    var baseArt = Resources.Load<Sprite>("Art/Production/tower_" +
                        TowerPortraitName(towerKind.Value, 1).Substring("sprite_tower_".Length) + "_base");
                    towerActionRig.AlignToBaseArt(baseArt.pivot.y / baseArt.rect.height);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("[BattleModel] Tower action rig unavailable for " + towerKind.Value +
                                     ": " + exception.Message);
                }
            }
            var state = new ModelMotionState
            {
                BaseLocalPosition = model.transform.localPosition,
                BaseLocalRotation = model.transform.localRotation,
                BaseLocalScale = model.transform.localScale,
                Shadow = shadow,
                ShadowLocalPosition = shadow != null ? shadow.localPosition : Vector3.zero,
                PortraitVisual = portraitVisual,
                PortraitVisualBasePosition = portraitVisual != null ? portraitVisual.localPosition : Vector3.zero,
                PortraitVisualBaseScale = portraitScale,
                PortraitVisualBaseRotation = portraitVisual != null ? portraitVisual.localRotation : Quaternion.identity,
                PortraitRenderer = portraitVisual != null ? portraitVisual.GetComponent<MeshRenderer>() : null,
                PortraitMesh = portraitMesh,
                PortraitBaseVertices = portraitMesh != null ? portraitMesh.vertices : null,
                PortraitDeformedVertices = isWingedPortrait && portraitMesh != null
                    ? new Vector3[portraitMesh.vertexCount]
                    : null,
                PortraitFrames = portraitFrames,
                PortraitFrameIndex = -1,
                PortraitPropertyBlock = isPortrait && isEnemy
                    ? new MaterialPropertyBlock()
                    : null,
                Phase = (stablePhaseKey % 17u) * 0.071f,
                AnimationStartTime = _visualSimulationTime,
                IsEnemy = isEnemy,
                IsPortrait = isPortrait,
                IsWingedPortrait = isWingedPortrait,
                TowerKind = towerKind,
                EnemySprite = enemySprite,
                TowerActionRig = towerActionRig
            };
            _modelMotions[model] = state;
            if (isEnemy) ApplyPendingUnitAttack(state, new EntityId(stablePhaseKey));
            if (isEnemy) PresentationAnchors.Unit(model, portraitVisual);
            else PresentationAnchors.Tower(model, towerActionRig);

            // Bind frame zero during creation, before the first camera render. This avoids a
            // one-frame flash of the unrelated static portrait on Android.
            if (state.PortraitFrames != null && state.PortraitFrames.Length > 0 &&
                state.PortraitRenderer != null)
            {
                ApplyPortraitFrame(state, 0);
            }
        }

        private void RegisterGuardMotion(GameObject model, ulong stablePhaseKey)
        {
            if (model == null)
            {
                return;
            }

            var visual = model.transform.Find("GuardVisual");
            if (visual == null)
            {
                return;
            }

            var body = visual.Find("Body");
            var head = visual.Find("Head");
            var shield = visual.Find("Shield");
            var spear = visual.Find("Spear");
            var leftLeg = visual.Find("LeftLeg");
            var rightLeg = visual.Find("RightLeg");
            var shadow = model.transform.Find("GuardShadow");
            _modelMotions[model] = new ModelMotionState
            {
                BaseLocalPosition = model.transform.localPosition,
                BaseLocalRotation = model.transform.localRotation,
                BaseLocalScale = model.transform.localScale,
                Shadow = shadow,
                ShadowLocalPosition = shadow != null ? shadow.localPosition : Vector3.zero,
                Phase = (stablePhaseKey % 17u) * 0.071f,
                AnimationStartTime = _visualSimulationTime,
                FacingSign = 1f,
                IsGuard = true,
                GuardSprite = visual.GetComponent<PaintedGuardAnimator>(),
                GuardVisual = visual,
                GuardVisualBaseRotation = visual.localRotation,
                GuardVisualBaseScale = visual.localScale,
                GuardBody = body,
                GuardHead = head,
                GuardShield = shield,
                GuardSpear = spear,
                GuardLeftLeg = leftLeg,
                GuardRightLeg = rightLeg,
                GuardBodyBasePosition = body != null ? body.localPosition : Vector3.zero,
                GuardHeadBasePosition = head != null ? head.localPosition : Vector3.zero,
                GuardShieldBasePosition = shield != null ? shield.localPosition : Vector3.zero,
                GuardSpearBasePosition = spear != null ? spear.localPosition : Vector3.zero,
                GuardShieldBaseRotation = shield != null ? shield.localRotation : Quaternion.identity,
                GuardSpearBaseRotation = spear != null ? spear.localRotation : Quaternion.identity,
                GuardLeftLegBaseRotation = leftLeg != null ? leftLeg.localRotation : Quaternion.identity,
                GuardRightLegBaseRotation = rightLeg != null ? rightLeg.localRotation : Quaternion.identity
            };
            PresentationAnchors.Unit(model, visual, head);
            ApplyPendingUnitAttack(_modelMotions[model], new EntityId(stablePhaseKey));
        }

        private void ApplyPendingUnitAttack(ModelMotionState state, EntityId id)
        {
            if (!_pendingUnitAttackTimes.TryGetValue(id, out var attackTime)) return;
            state.AttackAnimationStartTime = attackTime;
            _pendingUnitAttackTimes.Remove(id);
        }

        private void UpdateGuardFacing(GameObject model, PrototypeGuardState guard)
        {
            if (model == null || guard == null ||
                !_modelMotions.TryGetValue(model, out var state) || state.GuardVisual == null)
            {
                return;
            }

            float deltaX;
            if (guard.IsEngaged)
            {
                var target = FindEnemyState(guard.TargetEnemyId);
                var targetPoint = target != null ? EnemyVisualMapPoint(target) : guard.Position;
                deltaX = targetPoint.X - GuardVisualMapPoint(guard).X;
            }
            else
            {
                const float directionSample = 0.006f;
                var from = PathMapPoint(guard.PathIndex,
                    Mathf.Max(0f, guard.RallyPathProgress - directionSample));
                var to = PathMapPoint(guard.PathIndex,
                    Mathf.Min(1f, guard.RallyPathProgress + directionSample));
                deltaX = to.X - from.X;
            }

            if (Mathf.Abs(deltaX) > 0.0002f)
            {
                state.FacingSign = deltaX >= 0f ? 1f : -1f;
            }
            var scale = state.GuardVisualBaseScale;
            scale.x = Mathf.Abs(scale.x) * state.FacingSign;
            state.GuardVisual.localScale = scale;
        }

        private static void ResetGuardParts(ModelMotionState state)
        {
            if (state == null || !state.IsGuard)
            {
                return;
            }

            if (state.GuardVisual != null)
            {
                var scale = state.GuardVisualBaseScale;
                scale.x = Mathf.Abs(scale.x) * state.FacingSign;
                state.GuardVisual.localScale = scale;
                state.GuardVisual.localRotation = state.GuardVisualBaseRotation;
            }
            if (state.GuardBody != null) state.GuardBody.localPosition = state.GuardBodyBasePosition;
            if (state.GuardHead != null) state.GuardHead.localPosition = state.GuardHeadBasePosition;
            if (state.GuardShield != null)
            {
                state.GuardShield.localPosition = state.GuardShieldBasePosition;
                state.GuardShield.localRotation = state.GuardShieldBaseRotation;
            }
            if (state.GuardSpear != null)
            {
                state.GuardSpear.localPosition = state.GuardSpearBasePosition;
                state.GuardSpear.localRotation = state.GuardSpearBaseRotation;
            }
            if (state.GuardLeftLeg != null) state.GuardLeftLeg.localRotation = state.GuardLeftLegBaseRotation;
            if (state.GuardRightLeg != null) state.GuardRightLeg.localRotation = state.GuardRightLegBaseRotation;
        }

        private static void AnimateGuardMotion(ModelMotionState state, float now)
        {
            if (state.GuardVisual == null)
            {
                return;
            }

            if (state.GuardSprite != null)
            {
                state.GuardSprite.Sample(now + state.Phase,
                    now - (float)state.AttackAnimationStartTime,
                    !state.GuardIsEngaged && now < state.GuardMovingUntil,
                    Mathf.Max(0f, (float)state.HitAnimationUntil - now),
                    state.IsDying, now - (float)state.DeathAnimationStartTime,
                    UnitDeathAnimationDuration);
                return;
            }

            if (state.IsDying)
            {
                var deathProgress = Mathf.Clamp01((now - (float)state.DeathAnimationStartTime) /
                                                  UnitDeathAnimationDuration);
                var easedDeath = deathProgress * deathProgress * (3f - 2f * deathProgress);
                var deathScale = state.GuardVisualBaseScale * Mathf.Lerp(1f, 0.78f, easedDeath);
                deathScale.x = Mathf.Abs(deathScale.x) * state.FacingSign;
                state.GuardVisual.localScale = deathScale;
                state.GuardVisual.localRotation = state.GuardVisualBaseRotation *
                    Quaternion.Euler(0f, 0f, -state.FacingSign * Mathf.Lerp(0f, 76f, easedDeath));
                return;
            }

            var animationAge = Mathf.Max(0f, now - (float)state.AnimationStartTime);
            var cadence = state.GuardIsEngaged ? 5.2f : 4.2f;
            var stride = Mathf.Sin(animationAge * cadence + state.Phase);
            var counterStride = Mathf.Sin(animationAge * cadence + state.Phase + Mathf.PI);
            var legSwing = state.GuardIsEngaged ? 4f : 12f;
            var hitActive = state.HitAnimationUntil > now;
            var hitWobble = hitActive
                ? Mathf.Sin((float)(state.HitAnimationUntil - now) * 92f) * 7f
                : 0f;
            var visualScale = state.GuardVisualBaseScale;
            visualScale.x = Mathf.Abs(visualScale.x) * state.FacingSign;
            state.GuardVisual.localScale = visualScale;
            state.GuardVisual.localRotation = state.GuardVisualBaseRotation *
                Quaternion.Euler(0f, 0f, hitWobble);

            if (state.GuardLeftLeg != null)
            {
                state.GuardLeftLeg.localRotation = state.GuardLeftLegBaseRotation *
                    Quaternion.Euler(0f, 0f, stride * legSwing);
            }
            if (state.GuardRightLeg != null)
            {
                state.GuardRightLeg.localRotation = state.GuardRightLegBaseRotation *
                    Quaternion.Euler(0f, 0f, counterStride * legSwing);
            }

            var lift = Mathf.Abs(stride) * (state.GuardIsEngaged ? 0.007f : 0.012f);
            if (state.GuardBody != null)
            {
                state.GuardBody.localPosition = state.GuardBodyBasePosition + Vector3.up * lift;
            }
            if (state.GuardHead != null)
            {
                state.GuardHead.localPosition = state.GuardHeadBasePosition + Vector3.up * lift * 0.7f;
            }
            if (state.GuardShield != null)
            {
                state.GuardShield.localPosition = state.GuardShieldBasePosition + Vector3.up * lift * 0.5f;
                state.GuardShield.localRotation = state.GuardShieldBaseRotation *
                    Quaternion.Euler(0f, 0f, -stride * (state.GuardIsEngaged ? 4f : 2f) -
                                                (hitActive ? 12f : 0f));
            }
            if (state.GuardSpear != null)
            {
                var attackAge = now - (float)state.AttackAnimationStartTime;
                var attackProgress = attackAge >= 0f && attackAge < GuardAttackAnimationDuration
                    ? Mathf.Clamp01(attackAge / GuardAttackAnimationDuration)
                    : -1f;
                var jab = attackProgress >= 0f ? Mathf.Sin(attackProgress * Mathf.PI) * 0.19f : 0f;
                state.GuardSpear.localPosition = state.GuardSpearBasePosition + Vector3.right * jab;
                state.GuardSpear.localRotation = state.GuardSpearBaseRotation *
                    Quaternion.Euler(0f, 0f, -jab * 46f + (state.GuardIsEngaged ? 0f : stride * 2f));
            }
        }

        private void UnregisterModelMotion(GameObject model)
        {
            if (model != null && _modelMotions.TryGetValue(model, out var motion))
            {
                motion.TowerActionRig?.Dispose();
                if (motion.IsPortrait && motion.PortraitMesh != null)
                {
                    Destroy(motion.PortraitMesh);
                    motion.PortraitMesh = null;
                }
                _modelMotions.Remove(model);
            }
        }

        private void ApplyPendingTowerAttack(int siteIndex)
        {
            if (!_pendingTowerAttackTimes.TryGetValue(siteIndex, out var attackTime) ||
                !_towerModels.TryGetValue(siteIndex, out var towerModel) || towerModel == null ||
                !_modelMotions.TryGetValue(towerModel, out var motion))
            {
                return;
            }

            motion.AttackAnimationStartTime = attackTime;
            motion.TowerActionRig?.TriggerAttack((float)attackTime);
            _pendingTowerAttackTimes.Remove(siteIndex);
        }

        private void AnimateModelMotions()
        {
            if (_modelMotions.Count == 0)
            {
                return;
            }

            var now = (float)_visualSimulationTime;
            var stale = new List<GameObject>();
            foreach (var pair in _modelMotions)
            {
                var model = pair.Key;
                var state = pair.Value;
                if (model == null)
                {
                    state.TowerActionRig?.Dispose();
                    if (state.IsPortrait && state.PortraitMesh != null)
                    {
                        Destroy(state.PortraitMesh);
                        state.PortraitMesh = null;
                    }
                    stale.Add(model);
                    continue;
                }

                if (state.IsGuard)
                {
                    // The root remains the exact road contact point. Only articulated child
                    // parts move, so the soldier never becomes a stretching/flickering card.
                    model.transform.localScale = state.BaseLocalScale;
                    if (state.Shadow != null)
                    {
                        state.Shadow.localPosition = state.ShadowLocalPosition;
                    }
                    if (model.activeSelf)
                    {
                        AnimateGuardMotion(state, now);
                    }
                    continue;
                }

                state.TowerActionRig?.Tick(now);

                // Portrait units use a vertical card whose lower edge is the authored
                // ground contact. Keep the root completely fixed at its tower site/path
                // anchor; bobbing the root makes the feet visibly float above the road and
                // makes the contact shadow drift away from the unit. The legacy mesh prefab
                // path below keeps its subtle motion when it is enabled again.
                if (state.IsPortrait)
                {
                    model.transform.localPosition = state.IsEnemy
                        ? model.transform.localPosition
                        : state.BaseLocalPosition;
                    model.transform.localRotation = state.BaseLocalRotation;
                    model.transform.localScale = state.BaseLocalScale;

                    // Animate only the painted figure, never its ground anchor or shadow.
                    if (state.PortraitVisual != null)
                    {
                        if (state.EnemySprite != null)
                        {
                            var scale = state.PortraitVisualBaseScale;
                            scale.x = Mathf.Abs(scale.x) * state.FacingSign;
                            state.PortraitVisual.localScale = scale;
                            state.EnemySprite.Sample(now + state.Phase,
                                now - (float)state.AttackAnimationStartTime,
                                state.EnemyMovingUntil > _visualSimulationTime,
                                (float)(state.HitAnimationUntil - _visualSimulationTime),
                                state.IsDying, now - (float)state.DeathAnimationStartTime,
                                UnitDeathAnimationDuration);
                            continue;
                        }
                        var portraitCadence = state.IsEnemy ? 7.5f : 2.1f;
                        var stride = Mathf.Sin(now * portraitCadence + state.Phase);
                        var attackAge = now - (float)state.AttackAnimationStartTime;
                        var attacking = state.IsEnemy && attackAge >= 0f &&
                                        attackAge < EnemyAttackAnimationDuration;
                        if (state.PortraitFrames != null && state.PortraitFrames.Length > 1 &&
                            state.PortraitRenderer != null)
                        {
                            // The authored sequence changes the limbs and silhouette. Play it
                            // as 0-1-2-3-2-1 so the last pose never snaps straight to the
                            // first; simulation time makes pause/1x/2x deterministic.
                            var animationAge = Mathf.Max(0f,
                                (float)(_visualSimulationTime - state.AnimationStartTime));
                            var frameIndex = attacking || state.IsDying
                                ? state.PortraitFrames.Length - 1
                                : PingPongFrameIndex(animationAge, 6f, state.PortraitFrames.Length);
                            if (frameIndex != state.PortraitFrameIndex)
                            {
                                ApplyPortraitFrame(state, frameIndex);
                            }

                            // Never squash/stretch an authored frame. Preserve its fixed
                            // canvas/pivot and only mirror X when the route changes direction.
                            var frameScale = state.PortraitVisualBaseScale;
                            frameScale.x = Mathf.Abs(frameScale.x) * state.FacingSign;
                            state.PortraitVisual.localScale = frameScale;
                            state.PortraitVisual.localRotation = state.PortraitVisualBaseRotation;
                            ResetPortraitMesh(state);
                        }
                        else
                        {
                            // Never fake walking by stretching the whole card. The flying
                            // MoYa bends only its wing regions; towers and any missing-frame
                            // fallback stay rigidly grounded.
                            var fallbackScale = state.PortraitVisualBaseScale;
                            fallbackScale.x = Mathf.Abs(fallbackScale.x) * state.FacingSign;
                            state.PortraitVisual.localScale = fallbackScale;
                            state.PortraitVisual.localRotation = state.PortraitVisualBaseRotation;
                            if (state.IsWingedPortrait)
                            {
                                AnimateWingedPortrait(state, stride);
                            }
                            else
                            {
                                ResetPortraitMesh(state);
                            }
                        }

                        AnimatePortraitCombatState(state, now, attacking);
                    }
                    continue;
                }

                // These are real MeshFilter/MeshRenderer prefabs. The small, phase-shifted
                // transforms make their geometry read as living 3D units without changing
                // simulation state or rebuilding the authored mesh.
                var cadence = state.IsEnemy ? 8.5f : 2.4f;
                var breathing = 1f + Mathf.Sin(now * cadence * 0.72f + state.Phase * 1.31f) *
                    (state.IsEnemy ? 0.018f : 0.022f);
                var yaw = Mathf.Sin(now * cadence * 0.61f + state.Phase * 0.83f) *
                    (state.IsPortrait ? 0f : state.IsEnemy ? 4.5f : 3.5f);
                var roll = Mathf.Sin(now * cadence * 0.49f + state.Phase * 1.17f) *
                    (state.IsPortrait ? 0f : state.IsEnemy ? 2.4f : 1.2f);

                // Enemy positions are authored by the shared path sampler every frame. Keep
                // the root and contact shadow on that ground anchor; only rotate/scale the
                // legacy mesh silhouette.
                var anchorPosition = state.IsEnemy
                    ? model.transform.localPosition
                    : state.BaseLocalPosition;
                model.transform.localPosition = anchorPosition;
                model.transform.localRotation = state.BaseLocalRotation * Quaternion.Euler(0f, yaw, roll);
                model.transform.localScale = state.BaseLocalScale * breathing;

                if (state.Shadow != null)
                {
                    state.Shadow.localPosition = state.ShadowLocalPosition;
                }
            }

            foreach (var model in stale)
            {
                _modelMotions.Remove(model);
            }
        }

        private static void AnimatePortraitCombatState(ModelMotionState state, float now, bool attacking)
        {
            if (state?.PortraitVisual == null)
            {
                return;
            }

            state.PortraitVisual.localPosition = state.PortraitVisualBasePosition;
            if (!state.IsEnemy)
            {
                return;
            }

            var scale = state.PortraitVisualBaseScale;
            scale.x = Mathf.Abs(scale.x) * state.FacingSign;
            var rotation = state.PortraitVisualBaseRotation;
            var tint = Color.white;

            if (state.IsDying)
            {
                var progress = Mathf.Clamp01((now - (float)state.DeathAnimationStartTime) /
                                             UnitDeathAnimationDuration);
                var eased = progress * progress * (3f - 2f * progress);
                var uniformScale = Mathf.Lerp(1f, 0.74f, eased);
                scale *= uniformScale;
                rotation *= Quaternion.Euler(0f, 0f,
                    -state.FacingSign * Mathf.Lerp(0f, 82f, eased));
                tint = new Color(1f, Mathf.Lerp(1f, 0.54f, eased),
                    Mathf.Lerp(1f, 0.42f, eased), Mathf.Lerp(1f, 0.30f, eased));
            }
            else if (state.HitAnimationUntil > now)
            {
                var shake = Mathf.Sin(Mathf.Clamp01((float)(state.HitAnimationUntil - now) / 0.16f) * Mathf.PI);
                state.PortraitVisual.localPosition = state.PortraitVisualBasePosition +
                                                     Vector3.right * (-state.FacingSign * shake * 0.045f);
                rotation *= Quaternion.Euler(0f, 0f, state.FacingSign * shake * 5f);
                tint = Color.Lerp(Color.white, new Color(1f, 0.68f, 0.48f), shake);
            }
            else if (attacking)
            {
                var attackProgress = Mathf.Clamp01((now - (float)state.AttackAnimationStartTime) /
                                                   EnemyAttackAnimationDuration);
                var lunge = Mathf.Sin(attackProgress * Mathf.PI);
                state.PortraitVisual.localPosition = state.PortraitVisualBasePosition +
                                                     Vector3.right * (state.FacingSign * lunge * 0.075f);
                rotation *= Quaternion.Euler(0f, 0f, -state.FacingSign * lunge * 5.5f);
            }

            state.PortraitVisual.localScale = scale;
            state.PortraitVisual.localRotation = rotation;
            SetPortraitTint(state, tint);
        }

        private static void SetPortraitTint(ModelMotionState state, Color tint)
        {
            if (state?.PortraitRenderer == null)
            {
                return;
            }
            if (state.PortraitPropertyBlock == null)
            {
                state.PortraitPropertyBlock = new MaterialPropertyBlock();
            }

            state.PortraitPropertyBlock.SetColor("_White", tint);
            state.PortraitPropertyBlock.SetColor("_BaseColor", tint);
            state.PortraitPropertyBlock.SetColor("_Color", tint);
            state.PortraitRenderer.SetPropertyBlock(state.PortraitPropertyBlock);
        }

        private static void ApplyPortraitFrame(ModelMotionState state, int frameIndex)
        {
            if (state?.PortraitFrames == null || state.PortraitFrames.Length == 0 ||
                state.PortraitRenderer == null)
            {
                return;
            }

            frameIndex = Mathf.Clamp(frameIndex, 0, state.PortraitFrames.Length - 1);
            if (state.PortraitPropertyBlock == null)
            {
                state.PortraitPropertyBlock = new MaterialPropertyBlock();
            }

            // Keep the renderer and shared material stable. Android only receives a texture
            // property update, avoiding the material rebind that previously flashed.
            var frame = state.PortraitFrames[frameIndex];
            state.PortraitPropertyBlock.SetTexture("_MainTex", frame.texture);
            state.PortraitPropertyBlock.SetTexture("_BaseMap", frame.texture);
            var rect = frame.textureRect;
            var uv = state.PortraitMesh.uv;
            for (var i = 0; i < uv.Length; i++)
            {
                var x = i % 4;
                var u = x == 0 ? 0f : x == 1 ? 0.32f : x == 2 ? 0.68f : 1f;
                uv[i] = new Vector2((rect.x + u * rect.width) / frame.texture.width,
                    (rect.y + (i < 4 ? 0f : rect.height)) / frame.texture.height);
            }
            state.PortraitMesh.uv = uv;
            state.PortraitRenderer.SetPropertyBlock(state.PortraitPropertyBlock);
            state.PortraitFrameIndex = frameIndex;
        }

        private static void ResetPortraitMesh(ModelMotionState state)
        {
            if (state?.PortraitMesh == null || state.PortraitBaseVertices == null ||
                !state.IsWingedPortrait)
            {
                return;
            }

            state.PortraitMesh.vertices = state.PortraitBaseVertices;
            state.PortraitMesh.RecalculateBounds();
        }

        private static void AnimateWingedPortrait(ModelMotionState state, float stride)
        {
            if (state?.PortraitMesh == null || state.PortraitBaseVertices == null ||
                state.PortraitBaseVertices.Length < 8)
            {
                return;
            }

            // The billboard mesh has four vertical columns. Bend the two outer wing
            // columns around the fixed body columns so the silhouette actually flaps;
            // the feet/body anchor and overall card scale never move or stretch.
            var vertices = state.PortraitDeformedVertices;
            if (vertices == null || vertices.Length != state.PortraitBaseVertices.Length)
            {
                return;
            }
            Array.Copy(state.PortraitBaseVertices, vertices, vertices.Length);
            var lift = stride * 0.12f;
            var fold = stride * 0.055f;
            vertices[0].y -= lift * 0.16f;
            vertices[3].y -= lift * 0.16f;
            vertices[4].y += lift;
            vertices[7].y += lift;
            vertices[4].x += fold;
            vertices[7].x -= fold;
            vertices[5].y += lift * 0.32f;
            vertices[6].y += lift * 0.32f;
            state.PortraitMesh.vertices = vertices;
            state.PortraitMesh.RecalculateBounds();
        }

        private static int PingPongFrameIndex(float animationAge, float framesPerSecond, int frameCount)
        {
            if (frameCount <= 1)
            {
                return 0;
            }

            var period = frameCount * 2 - 2;
            var step = Mathf.FloorToInt(Mathf.Max(0f, animationAge) * framesPerSecond) % period;
            return step < frameCount ? step : period - step;
        }

        private void UpdateEnemyFacing(GameObject model, PrototypeEnemyState enemy)
        {
            if (model == null || enemy == null ||
                !_modelMotions.TryGetValue(model, out var state) || state.PortraitVisual == null)
            {
                return;
            }

            const float directionSample = 0.006f;
            var from = PathMapPoint(enemy.PathIndex,
                Mathf.Max(0f, enemy.PathProgress - directionSample));
            var to = PathMapPoint(enemy.PathIndex,
                Mathf.Min(1f, enemy.PathProgress + directionSample));
            var deltaX = to.X - from.X;
            // A stopped ink puppet looks at its opponent, not the next path bend.
            if (state.EnemySprite != null)
            {
                foreach (var guard in _battle.Guards)
                    if ((guard.IsEngaged && guard.TargetEnemyId.Equals(enemy.Id)) ||
                        (guard.Id.Equals(state.CounterattackTarget) &&
                         _visualSimulationTime - state.AttackAnimationStartTime < EnemyAttackAnimationDuration))
                    {
                        var guardPoint = GuardVisualMapPoint(guard);
                        deltaX = guardPoint.X - EnemyVisualMapPoint(enemy).X;
                        break;
                    }
            }
            if (Mathf.Abs(deltaX) > 0.0002f)
            {
                state.FacingSign = deltaX >= 0f ? 1f : -1f;
            }

            var scale = state.PortraitVisualBaseScale;
            scale.x = Mathf.Abs(scale.x) * state.FacingSign;
            state.PortraitVisual.localScale = scale;
        }

        private NormalizedPoint EnemyVisualMapPoint(PrototypeEnemyState enemy)
        {
            var center = PathMapPoint(enemy.PathIndex, enemy.PathProgress);
            const float tangentSample = 0.006f;
            var before = PathMapPoint(enemy.PathIndex,
                Mathf.Max(0f, enemy.PathProgress - tangentSample));
            var after = PathMapPoint(enemy.PathIndex,
                Mathf.Min(1f, enemy.PathProgress + tangentSample));

            // Build the perpendicular in authored 16:9 screen space, then convert it back
            // to normalized map units. Three tiny deterministic lanes reduce exact sprite
            // overlap without allowing any enemy to leave the painted road.
            const float mapAspect = 16f / 9f;
            const float laneSpacing = 0.006f;
            var tangent = new Vector2((after.X - before.X) * mapAspect,
                after.Y - before.Y);
            if (tangent.sqrMagnitude < 0.000001f)
            {
                return center;
            }

            tangent.Normalize();
            var normal = new Vector2(-tangent.y / mapAspect, tangent.x);
            var lane = (int)(enemy.Id.Value % 3ul) - 1;
            return new NormalizedPoint(
                Mathf.Clamp01(center.X + normal.x * lane * laneSpacing),
                Mathf.Clamp01(center.Y + normal.y * lane * laneSpacing));
        }

        private NormalizedPoint GuardVisualMapPoint(PrototypeGuardState guard)
        {
            if (!guard.IsEngaged)
            {
                return guard.RallyPosition;
            }

            var target = FindEnemyState(guard.TargetEnemyId);
            var targetPoint = target != null ? EnemyVisualMapPoint(target) : guard.Position;
            const float mapAspect = 16f / 9f;
            var direction = new Vector2(
                (guard.RallyPosition.X - targetPoint.X) * mapAspect,
                guard.RallyPosition.Y - targetPoint.Y);
            if (direction.sqrMagnitude < 0.000001f)
            {
                var fallbackAngle = (guard.SlotIndex - 1) * 42f * Mathf.Deg2Rad;
                direction = new Vector2(-Mathf.Cos(fallbackAngle), Mathf.Sin(fallbackAngle));
            }
            direction.Normalize();

            // Keep melee contact readable without moving either combatant off the route.
            // The separation is measured in authored 16:9 screen space, not world axes.
            const float contactGap = 0.026f;
            return new NormalizedPoint(
                Mathf.Clamp01(targetPoint.X + direction.x * contactGap / mapAspect),
                Mathf.Clamp01(targetPoint.Y + direction.y * contactGap));
        }

        private PrototypeEnemyState FindEnemyState(ShanhaiTD.Core.EntityId id)
        {
            if (!id.IsValid)
            {
                return null;
            }

            var enemies = _battle.Enemies;
            for (var i = 0; i < enemies.Count; i++)
            {
                if (enemies[i].Id.Equals(id))
                {
                    return enemies[i];
                }
            }
            return null;
        }

        private NormalizedPoint PathMapPoint(int pathIndex, float progress)
        {
            var point = PointAlongPath(pathIndex, progress, new Rect(0f, 0f, 1f, 1f));
            return new NormalizedPoint(Mathf.Clamp01(point.x), Mathf.Clamp01(point.y));
        }

        /// <summary>Builds a tower portrait billboard, or null when the art texture is missing.</summary>
        private GameObject CreateTowerBillboard(TowerArchetype kind, int level, float worldHeight3D)
        {
            var portraitName = TowerPortraitName(kind, level);
            var paintedBase = Resources.Load<Texture2D>(PaintedTowerCrew.BaseResource);
            if (paintedBase != null)
            {
                var paintedName = "Portrait_" + portraitName;
                var painted = CreatePortraitBillboard(paintedBase, 1.42f * (1f + (level - 1) * 0.07f), paintedName, true);
                painted.transform.SetParent(_modelRoot.transform, false);
                var card = painted.transform.Find(paintedName + "_A");
                card.name = paintedName + "_L" + level + "_A";
                card.localPosition = new Vector3(0f, -0.055f, 0f);
                PaintedTowerCrew.BindBaseCard(card.GetComponent<MeshFilter>().sharedMesh, kind);
                new GameObject("P9 Painted Base").transform.SetParent(painted.transform, false);
                return painted;
            }
            var stem = portraitName.Substring("sprite_tower_".Length);
            var baseArt = Resources.Load<Sprite>("Art/Production/tower_" + stem + "_base");
            var frontArt = Resources.Load<Sprite>("Art/Production/tower_" + stem + "_front");
            if (baseArt == null || frontArt == null)
                throw new InvalidOperationException("Missing offline tower layers: " + stem);
            var height = (kind == TowerArchetype.SheBing ? 1.38f : 1.32f) *
                         (1f + (level - 1) * 0.07f);
            var boardName = "Portrait_" + portraitName;
            var board = CreatePortraitBillboard(baseArt.texture, height, boardName, true);
            board.transform.SetParent(_modelRoot.transform, false);
            var visual = board.transform.Find(boardName + "_A");
            visual.name = boardName + "_L" + level + "_A";
            visual.localPosition = new Vector3(0.5f - baseArt.pivot.x / baseArt.rect.width,
                -baseArt.pivot.y / baseArt.rect.height, 0f);
            var baseNode = new GameObject("Base").transform;
            baseNode.SetParent(visual, false);
            var front = new GameObject("FrontOccluder");
            front.transform.SetParent(board.transform, false);
            front.transform.localPosition = visual.localPosition;
            front.transform.localScale = visual.localScale;
            // Both layers share the one owned card mesh, released by UnregisterModelMotion.
            front.AddComponent<MeshFilter>().sharedMesh = visual.GetComponent<MeshFilter>().sharedMesh;
            var renderer = front.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = GetBillboardMaterial(frontArt.texture);
            renderer.sortingOrder = 32;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return board;
        }

        private static Transform FindPortraitVisual(GameObject model)
        {
            var exact = model.transform.Find(model.name + "_A");
            if (exact != null)
            {
                return exact;
            }

            for (var index = 0; index < model.transform.childCount; index++)
            {
                var child = model.transform.GetChild(index);
                if (child.name.EndsWith("_A", StringComparison.Ordinal))
                {
                    return child;
                }
            }
            return null;
        }

        /// <summary>Builds an enemy portrait billboard, or null when the art texture is missing.</summary>
        private GameObject CreateEnemyBillboard(EnemyArchetype kind, float worldHeight3D)
        {
            var portraitName = EnemyPortraitName(kind);
            var painted = kind == EnemyArchetype.MoKui
                ? Resources.Load<Texture2D>(PaintedEnemyAnimator.ResourcePath) : null;
            if (painted != null)
            {
                var inkBoard = CreatePortraitBillboard(painted, 0.74f, "Portrait_" + portraitName, false);
                inkBoard.transform.SetParent(_modelRoot.transform, false);
                var visual = FindPortraitVisual(inkBoard);
                visual.localScale = Vector3.one;
                visual.gameObject.AddComponent<PaintedEnemyAnimator>().Initialize(
                    visual.GetComponent<MeshFilter>().sharedMesh, visual.GetComponent<MeshRenderer>());
                return inkBoard;
            }
            var texture = LoadPortraitTexture(portraitName);
            if (texture == null)
            {
                return null;
            }

            // Keep the feet planted on the road while leaving enough lane space for the
            // authored spawn cadence. The previous 1.15/1.5 world-unit cards occupied most
            // of a path segment and made adjacent enemies visually merge on phone screens.
            var height = kind switch
            {
                EnemyArchetype.JiaXiao => 0.96f,
                EnemyArchetype.MoYa => 0.88f,
                EnemyArchetype.MoKui => 0.74f,
                EnemyArchetype.JiYuan => 0.76f,
                EnemyArchetype.ShanZao => 0.74f,
                _ => 0.74f
            };
            var board = CreatePortraitBillboard(texture, height, "Portrait_" + portraitName, false);
            board.transform.SetParent(_modelRoot.transform, false);
            return board;
        }

        private GameObject CreateGuardModel(PrototypeGuardState guard)
        {
            var model = new GameObject("Guard_" + guard.Id.Value);
            model.transform.SetParent(_modelRoot.transform, false);
            model.transform.localScale = Vector3.one * 0.64f;

            var visualObject = new GameObject("GuardVisual");
            visualObject.transform.SetParent(model.transform, false);
            var visual = visualObject.transform;

            var paintedGuard = Resources.Load<Texture2D>("Art/Production/guard_spear_p8");
            if (paintedGuard != null)
            {
                visualObject.AddComponent<PaintedGuardAnimator>().Initialize(GetBillboardMaterial(paintedGuard));
                AddGuardShadow(model);
                return model;
            }

            CreateGuardPart(visual, "LeftLeg", "TopPivotQuad",
                new Vector3(-0.10f, 0.38f, 0.012f), new Vector3(0.13f, 0.38f, 1f),
                "Guard Leg Material", Ink);
            CreateGuardPart(visual, "RightLeg", "TopPivotQuad",
                new Vector3(0.10f, 0.38f, 0.011f), new Vector3(0.13f, 0.38f, 1f),
                "Guard Leg Material", Ink);
            CreateGuardPart(visual, "Body", "Trapezoid",
                new Vector3(0f, 0.51f, 0f), new Vector3(0.44f, 0.43f, 1f),
                "Guard Tunic Material", DeepTealLight);
            CreateGuardPart(visual, "Belt", "Quad",
                new Vector3(0f, 0.40f, -0.012f), new Vector3(0.42f, 0.075f, 1f),
                "Guard Belt Material", Gold);

            var headObject = new GameObject("Head");
            headObject.transform.SetParent(visual, false);
            headObject.transform.localPosition = new Vector3(0f, 0.76f, -0.012f);
            CreateGuardPart(headObject.transform, "Face", "Hexagon", Vector3.zero,
                new Vector3(0.24f, 0.25f, 1f), "Guard Skin Material", Hex(0xD7AA72));
            CreateGuardPart(headObject.transform, "Helmet", "Trapezoid",
                new Vector3(0f, 0.095f, -0.012f), new Vector3(0.32f, 0.18f, 1f),
                "Guard Helmet Material", PaperShadow);
            CreateGuardPart(headObject.transform, "HelmetRim", "Quad",
                new Vector3(0f, 0.025f, -0.024f), new Vector3(0.35f, 0.055f, 1f),
                "Guard Helmet Rim Material", Ink);

            var shield = CreateGuardPart(visual, "Shield", "Hexagon",
                new Vector3(-0.23f, 0.48f, -0.045f), new Vector3(0.34f, 0.42f, 1f),
                "Guard Shield Material", Cinnabar);
            CreateGuardPart(shield, "ShieldBoss", "Hexagon", new Vector3(0f, 0f, -0.012f),
                new Vector3(0.32f, 0.28f, 1f), "Guard Shield Boss Material", Gold);

            var spearObject = new GameObject("Spear");
            spearObject.transform.SetParent(visual, false);
            spearObject.transform.localPosition = new Vector3(0.23f, 0.15f, -0.035f);
            spearObject.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
            CreateGuardPart(spearObject.transform, "Shaft", "BottomPivotQuad", Vector3.zero,
                new Vector3(0.035f, 0.72f, 1f), "Guard Spear Material", Gold);
            CreateGuardPart(spearObject.transform, "Tip", "BottomPivotTriangle",
                new Vector3(0f, 0.70f, -0.01f), new Vector3(0.14f, 0.18f, 1f),
                "Guard Spear Tip Material", PaperShadow);

            AddGuardShadow(model);
            return model;
        }

        private static void AddGuardShadow(GameObject model)
        {
            var shadow = CreateDisc("GuardShadow", 0.36f, 24);
            shadow.transform.SetParent(model.transform, false);
            shadow.transform.localPosition = new Vector3(0f, 0.003f, 0f);
            shadow.transform.localScale = new Vector3(1f, 1f, 0.42f);
            shadow.GetComponent<MeshRenderer>().sharedMaterial = GetSolidMaterial(
                "Guard Shadow Material", new Color(0.02f, 0.04f, 0.04f, 0.32f));
        }

        private static Transform CreateGuardPart(
            Transform parent,
            string name,
            string meshKey,
            Vector3 localPosition,
            Vector3 localScale,
            string materialName,
            Color color)
        {
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            var filter = part.AddComponent<MeshFilter>();
            filter.sharedMesh = GetGuardMesh(meshKey);
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = GetSolidMaterial(materialName, color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return part.transform;
        }

        private static Mesh GetGuardMesh(string key)
        {
            if (GuardMeshCache.TryGetValue(key, out var cached))
            {
                return cached;
            }

            Vector3[] vertices;
            int[] triangles;
            switch (key)
            {
                case "TopPivotQuad":
                    vertices = new[]
                    {
                        new Vector3(-0.5f, -1f, 0f), new Vector3(0.5f, -1f, 0f),
                        new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f)
                    };
                    triangles = new[] { 0, 2, 1, 1, 2, 3 };
                    break;
                case "BottomPivotQuad":
                    vertices = new[]
                    {
                        new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f),
                        new Vector3(-0.5f, 1f, 0f), new Vector3(0.5f, 1f, 0f)
                    };
                    triangles = new[] { 0, 2, 1, 1, 2, 3 };
                    break;
                case "BottomPivotTriangle":
                    vertices = new[]
                    {
                        new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f),
                        new Vector3(0f, 1f, 0f)
                    };
                    triangles = new[] { 0, 2, 1 };
                    break;
                case "Trapezoid":
                    vertices = new[]
                    {
                        new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                        new Vector3(-0.34f, 0.5f, 0f), new Vector3(0.34f, 0.5f, 0f)
                    };
                    triangles = new[] { 0, 2, 1, 1, 2, 3 };
                    break;
                case "Hexagon":
                    vertices = new[]
                    {
                        Vector3.zero,
                        new Vector3(-0.34f, -0.5f, 0f), new Vector3(0.34f, -0.5f, 0f),
                        new Vector3(0.5f, 0f, 0f), new Vector3(0.34f, 0.5f, 0f),
                        new Vector3(-0.34f, 0.5f, 0f), new Vector3(-0.5f, 0f, 0f)
                    };
                    triangles = new[]
                    {
                        0, 2, 1, 0, 3, 2, 0, 4, 3,
                        0, 5, 4, 0, 6, 5, 0, 1, 6
                    };
                    break;
                default:
                    vertices = new[]
                    {
                        new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                        new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f)
                    };
                    triangles = new[] { 0, 2, 1, 1, 2, 3 };
                    break;
            }

            var mesh = new Mesh { name = "Shared Guard " + key };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.normals = Enumerable.Repeat(Vector3.forward, vertices.Length).ToArray();
            mesh.uv = vertices.Select(vertex => new Vector2(vertex.x + 0.5f, vertex.y + 0.5f)).ToArray();
            mesh.RecalculateBounds();
            GuardMeshCache[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// Creates one camera-facing hand-painted card and a feathered contact shadow.
        /// Uses collider-free meshes because the Android build strips the Physics module.
        /// </summary>
        private static GameObject CreatePortraitBillboard(Texture2D texture, float height, string name,
            bool includeStoneBase)
        {
            var board = new GameObject(name);

            // One camera-facing quad keeps the hand-painted silhouette crisp. The source
            // sprite already contains a dark ink outline, so a second crossed card would
            // double the edges and make small units look like a ghosted 3D model.
            AddBillboardQuad(board, name + "_A", 0f, texture);

            board.transform.localScale = new Vector3(height, height, height);

            // Ground shadow disc (soft dark ellipse slightly below the figure) so the
            // portrait reads as a solid object standing on the terrain, not a floating card.
            var shadowRadius = includeStoneBase ? 0.41f : 0.29f;
            var shadowDepth = includeStoneBase ? 0.55f : 0.44f;
            var shadowAlpha = includeStoneBase ? 0.42f : 0.34f;
            var shadow = CreateDisc("Shadow_" + name, shadowRadius, 24);
            shadow.transform.SetParent(board.transform, false);
            shadow.transform.localPosition = new Vector3(0f, 0.003f, 0f);
            shadow.transform.localScale = new Vector3(1f, 1f, shadowDepth);
            var shadowMat = GetSolidMaterial("ShadowMat_" + name,
                new Color(0.02f, 0.05f, 0.05f, shadowAlpha));
            shadow.GetComponent<MeshRenderer>().sharedMaterial = shadowMat;

            // The tower artwork already contains its own painted grass/stone foot. Do not
            // add a separate green disc here: it reads as a floating platform on the map.

            return board;
        }

        /// <summary>Adds one upright quad (local size 1x1, yaw-rotated) to a cross billboard.</summary>
        private static void AddBillboardQuad(GameObject parent, string quadName, float yawDegrees, Texture2D texture)
        {
            var quad = new GameObject(quadName);
            quad.transform.SetParent(parent.transform, false);
            quad.transform.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
            // Keep the card's aspect ratio. Walk frames are portrait-oriented
            // (256x308), while the authored tower portraits are square. A square
            // card stretches the walk artwork horizontally and makes pose changes
            // look like a visual glitch.
            if (texture != null && texture.height > 0)
            {
                quad.transform.localScale = new Vector3(
                    (float)texture.width / texture.height, 1f, 1f);
            }

            var mesh = new Mesh { name = quadName + " Mesh" };
            // Four vertical columns keep ordinary portraits visually identical while giving
            // the winged MoYa two outer mesh regions that can flap around a fixed body.
            mesh.SetVertices(new[]
            {
                new Vector3(-0.5f, 0f, 0f),
                new Vector3(-0.18f, 0f, 0f),
                new Vector3(0.18f, 0f, 0f),
                new Vector3(0.5f, 0f, 0f),
                new Vector3(-0.5f, 1f, 0f),
                new Vector3(-0.18f, 1f, 0f),
                new Vector3(0.18f, 1f, 0f),
                new Vector3(0.5f, 1f, 0f)
            });
            mesh.SetNormals(new[]
            {
                Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward,
                Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward
            });
            mesh.SetUVs(0, new[]
            {
                new Vector2(0f, 0f),
                new Vector2(0.32f, 0f),
                new Vector2(0.68f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(0.32f, 1f),
                new Vector2(0.68f, 1f),
                new Vector2(1f, 1f)
            });
            mesh.SetTriangles(new[]
            {
                0, 4, 1, 1, 4, 5,
                1, 5, 2, 2, 5, 6,
                2, 6, 3, 3, 6, 7
            }, 0);
            mesh.RecalculateBounds();

            var filter = quad.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            var renderer = quad.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = GetBillboardMaterial(texture);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        /// <summary>Creates a flat circle mesh (radius 1, y-up) for shadow/base discs.</summary>
        private static GameObject CreateDisc(string name, float radius, int segments)
        {
            var disc = new GameObject(name);
            var meshKey = segments + ":" + Mathf.RoundToInt(radius * 1000f);
            if (!DiscMeshCache.TryGetValue(meshKey, out var mesh))
            {
                mesh = new Mesh { name = "Shared Disc " + meshKey };
                var verts = new List<Vector3>(segments * 2 + 3);
                var colors = new List<Color>(segments * 2 + 3);
                var tris = new List<int>(segments * 9);
                verts.Add(Vector3.zero);
                colors.Add(Color.white);
                for (var ring = 0; ring < 2; ring++)
                {
                    var ringRadius = radius * (ring == 0 ? 0.42f : 1f);
                    for (var i = 0; i <= segments; i++)
                    {
                        var angle = i * 2f * Mathf.PI / segments;
                        verts.Add(new Vector3(Mathf.Cos(angle) * ringRadius, 0f, Mathf.Sin(angle) * ringRadius));
                        colors.Add(new Color(1f, 1f, 1f, ring == 0 ? 0.68f : 0f));
                    }
                }
                for (var i = 1; i <= segments; i++)
                {
                    tris.Add(0);
                    tris.Add(i + 1);
                    tris.Add(i);
                    var outer = i + segments + 1;
                    tris.Add(i); tris.Add(outer + 1); tris.Add(outer);
                    tris.Add(i); tris.Add(i + 1); tris.Add(outer + 1);
                }
                mesh.SetVertices(verts);
                mesh.SetColors(colors);
                mesh.SetTriangles(tris, 0);
                mesh.SetNormals(Enumerable.Repeat(Vector3.up, verts.Count).ToList());
                mesh.SetUVs(0, verts.Select(v => new Vector2(v.x + 0.5f, v.z + 0.5f)).ToList());
                mesh.RecalculateBounds();
                DiscMeshCache[meshKey] = mesh;
            }

            var filter = disc.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = disc.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return disc;
        }

        private static void AddPrefabGroundShadow(GameObject model, float radius)
        {
            var shadow = CreateDisc("Ground Shadow", radius, 18);
            shadow.transform.SetParent(model.transform, false);
            shadow.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            shadow.GetComponent<MeshRenderer>().sharedMaterial = GetSolidMaterial(
                "Prefab Ground Shadow Material", new Color(0.02f, 0.04f, 0.04f, 0.34f));
        }

        private static readonly Dictionary<string, Material> SolidMaterialCache = new Dictionary<string, Material>();

        private static Material GetSolidMaterial(string name, Color color)
        {
            if (SolidMaterialCache.TryGetValue(name, out var cached))
            {
                return cached;
            }

            var shader = Resources.Load<Shader>("Art/Production/BattlePaint") ??
                         Shader.Find("Universal Render Pipeline/2D/Mesh2D-Lit-Default");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }
            var material = new Material(shader)
            {
                name = name
            };
            if (material.HasProperty("_White"))
            {
                material.SetColor("_White", color);
            }
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }
            SolidMaterialCache[name] = material;
            return material;
        }

        private static Material GetBillboardMaterial(Texture2D texture)
        {
            if (BillboardMaterialCache.TryGetValue(texture.name, out var cached))
            {
                return cached;
            }

            var shader = Resources.Load<Shader>("Art/Production/BattlePaint") ??
                         Shader.Find("Universal Render Pipeline/2D/Mesh2D-Lit-Default");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }
            var material = new Material(shader)
            {
                name = "Billboard_" + texture.name
            };
            if (material.HasProperty("_Saturation"))
                material.SetFloat("_Saturation", texture.name.StartsWith("tower_", StringComparison.Ordinal) ? 0.78f : 0.94f);
            if (material.HasProperty("_MainTex"))
            {
                material.SetTexture("_MainTex", texture);
            }
            if (material.HasProperty("_White"))
            {
                material.SetColor("_White", Color.white);
            }
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", Color.white);
            }
            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", Color.white);
            }
            BillboardMaterialCache[texture.name] = material;
            return material;
        }

        private static Texture2D LoadPortraitTexture(string portraitName)
        {
            if (portraitName.StartsWith("sprite_enemy_", StringComparison.Ordinal))
                return LoadPortraitWalkFrames(portraitName)[0].texture;
            if (PortraitCache.TryGetValue(portraitName, out var cached))
            {
                return cached;
            }

            var texture = Resources.Load<Texture2D>("Art/Units/" + portraitName);
            if (texture == null)
            {
                Debug.LogWarning("[BattleModel] Missing portrait art: Art/Units/" + portraitName);
            }
            else
            {
                PreparePortraitTexture(texture);
            }
            PortraitCache[portraitName] = texture;
            return texture;
        }

        private static Sprite[] LoadPortraitWalkFrames(string portraitName)
        {
            if (PortraitWalkFrameCache.TryGetValue(portraitName, out var cached)) return cached;
            if (EnemyAnimationAtlas == null)
                EnemyAnimationAtlas = Resources.Load<UnityEngine.U2D.SpriteAtlas>("Art/Production/EnemyWalkP7");
            if (EnemyAnimationAtlas == null)
                throw new InvalidOperationException("Missing offline EnemyWalkP7 SpriteAtlas. Run ShanhaiTD/Bake M0 Battle Art.");
            var frames = new Sprite[portraitName == "sprite_enemy_moya" ? 1 : 4];
            for (var i = 0; i < frames.Length; i++)
            {
                frames[i] = EnemyAnimationAtlas.GetSprite(portraitName + "_walk_" + i);
                if (frames[i] == null) throw new InvalidOperationException("Missing atlas frame: " + portraitName + " " + i);
            }
            PortraitWalkFrameCache[portraitName] = frames;
            return frames;
        }

        private static void PreparePortraitTexture(Texture2D texture)
        {
            if (texture == null)
            {
                return;
            }

            // Units render at roughly one third of their texture size on the RT
            // (256x308 source into a ~90px on-screen figure), so this is pure
            // minification. Point filtering under sub-pixel movement drops whole
            // columns of texels per frame and reads as flickering; bilinear keeps
            // the hand-painted edges stable while walking.
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.anisoLevel = 0;
        }

        /// <summary>Rotates the model so its +Z face points straight at the tilted camera.</summary>
        private void FaceModelCamera(GameObject model)
        {
            if (_modelCamera == null)
            {
                return;
            }
            // Authored sprite proportions are screen-space proportions. Inheriting yaw
            // alone foreshortens their height by 50% under the 60-degree camera.
            model.transform.rotation = _modelCamera.transform.rotation;
            var shadow = model.transform.Find("Ground Shadow") ?? model.transform.Find("GuardShadow") ??
                model.transform.Find("Shadow_" + model.name);
            if (shadow != null) shadow.rotation = Quaternion.identity;
        }

        private static bool IsPortraitModel(GameObject model)
        {
            return model != null && model.name.StartsWith("Portrait_", StringComparison.Ordinal);
        }

        private static float TowerPrefabScale(TowerArchetype kind)
        {
            return kind == TowerArchetype.JiNu || kind == TowerArchetype.SheBing ? 0.62f : 0.90f;
        }

        private static float EnemyShadowRadius(EnemyArchetype kind)
        {
            return kind == EnemyArchetype.JiaXiao ? 0.58f : 0.44f;
        }

        private static string EnemyModelPrefabName(EnemyArchetype kind)
        {
            return "Enemy_" + kind;
        }

        private static string EnemyPortraitName(EnemyArchetype kind)
        {
            return "sprite_enemy_" + kind.ToString().ToLowerInvariant();
        }

        private static string TowerPortraitName(TowerArchetype kind, int level)
        {
            // Enum names (JiNu, SuiHuo, ...) differ from the art file names (jinutai,
            // suihuotai, ...), so map explicitly.
            var stem = kind switch
            {
                TowerArchetype.JiNu => "jinutai",
                TowerArchetype.SuiHuo => "suihuotai",
                TowerArchetype.SiLing => "silingtai",
                TowerArchetype.SheBing => "shebingying",
                _ => kind.ToString().ToLowerInvariant()
            };
            // The production sprite sheet currently provides one readable silhouette per
            // tower family. Level progression is represented by size and the existing
            // upgrade UI until dedicated L2/L3 animation frames are authored.
            return "sprite_tower_" + stem;
        }

        private Vector3 WorldPointAlongPath(int pathIndex, float progress, float worldHeight3D)
        {
            if (pathIndex < 0 || pathIndex >= _level.Paths.Count)
            {
                return Vector3.zero;
            }

            var path = _level.Paths[pathIndex].Points;
            if (path.Count == 0)
            {
                return Vector3.zero;
            }

            if (path.Count == 1)
            {
                return WorldMapPoint(path[0], worldHeight3D);
            }

            progress = Mathf.Clamp01(progress);
            var pathLength = _pathLengths[pathIndex];
            var cumulative = _pathCumulativeLengths[pathIndex];
            if (pathLength <= Mathf.Epsilon || cumulative == null || cumulative.Length != path.Count)
            {
                return WorldMapPoint(path[0], worldHeight3D);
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
                return Vector3.Lerp(WorldMapPoint(path[segment], worldHeight3D),
                    WorldMapPoint(path[segment + 1], worldHeight3D),
                    Mathf.Clamp01(segmentProgress));
            }

            return WorldMapPoint(path[path.Count - 1], worldHeight3D);
        }

        private Vector3 WorldMapPoint(NormalizedPoint point, float worldHeight3D)
        {
            // Use the actual camera ray instead of a hand-derived tilt compensation.
            // This is exact for the current orthographic camera and remains correct if
            // the device aspect ratio, RT size, or camera tilt changes: normalized map
            // coordinates and the 2D overlay are converted through the same viewport.
            if (_modelCamera != null)
            {
                var viewport = new Vector3(Mathf.Clamp01(point.X),
                    1f - Mathf.Clamp01(point.Y), 0f);
                var ray = _modelCamera.ViewportPointToRay(viewport);
                if (Mathf.Abs(ray.direction.y) > 0.0001f)
                {
                    var distance = -ray.origin.y / ray.direction.y;
                    if (distance >= 0f)
                    {
                        var groundPoint = ray.origin + ray.direction * distance;
                        groundPoint.y = 0f;
                        return groundPoint;
                    }
                }
            }

            // Safe fallback before the model camera is initialized.
            return new Vector3((point.X - 0.5f) * ModelFieldWorldWidth, 0f,
                (0.5f - point.Y) * worldHeight3D);
        }

        private void EnsureModelLayer()
        {
            if (_modelCamera != null)
            {
                return;
            }

            try
            {
                _modelRoot = new GameObject("Battle Model Layer");
                _modelRoot.transform.SetParent(transform, false);
                _combatFeedback = new CombatFeedbackLayer(_modelRoot.transform);

                _modelGround = BuildGroundPlane();
                _modelGround.name = "Battle Ground";
                _modelGround.transform.SetParent(_modelRoot.transform, false);
                _modelGround.transform.position = new Vector3(0f, -0.02f, 0f);
                // The project runs URP 2D (QualitySettings assigns UniversalRP.asset with the
                // Renderer2D data on every quality level), and that renderer only draws passes
                // tagged "Universal2D". Mesh2D-Lit-Default carries that tag (the Unlit variant
                // does not); built-in Standard and URP/Lit are not in that pass list either, so
                // they render nothing on device. Never pass a null shader to new Material
                // (throws and kills the whole layer).
                var groundShader = Shader.Find("Universal Render Pipeline/2D/Mesh2D-Lit-Default");
                if (groundShader == null)
                {
                    groundShader = Shader.Find("Unlit/Color");
                }
                Debug.Log("[BattleModel] ground shader: " + (groundShader == null ? "NULL" : groundShader.name));
                var groundMaterial = new Material(groundShader)
                {
                    name = "Battle Ground Material"
                };
                // The authored background is painted once by DrawBattlefield. Do not bind
                // it to the 3D ground plane as well: that would render a second copy inside
                // the model RT and visibly separate paths/sites from the artwork. The ground
                // remains a transparent carrier for the fallback greybox only.
                var groundRenderer = _modelGround.GetComponent<MeshRenderer>();
                if (_battleBgTexture != null)
                {
                    groundRenderer.enabled = false;
                }
                if (groundMaterial.HasProperty("_White"))
                {
                    groundMaterial.SetColor("_White", Color.white);
                }
                if (groundMaterial.HasProperty("_BaseColor"))
                {
                    groundMaterial.SetColor("_BaseColor", Color.white);
                }
                if (groundMaterial.HasProperty("_Color"))
                {
                    groundMaterial.SetColor("_Color", Color.white);
                }
                groundRenderer.sharedMaterial = groundMaterial;

                var cameraObject = new GameObject("Battle Model Camera", typeof(Camera));
                cameraObject.transform.SetParent(_modelRoot.transform, false);
                _modelCamera = cameraObject.GetComponent<Camera>();
                _modelCamera.orthographic = true;
                _modelCamera.transform.rotation = Quaternion.Euler(90f - ModelCameraTilt, 0f, 0f);
                // Aim the camera at the field center (world origin): with a tilted camera the
                // height offset would otherwise push the battlefield out of the viewport in the
                // screen-up direction. Position = center - forward * distance.
                const float cameraDistance = 60f;
                _modelCamera.transform.position = -_modelCamera.transform.forward * cameraDistance;
                _modelCamera.nearClipPlane = 40f;
                _modelCamera.farClipPlane = 80f;
                _modelCamera.clearFlags = _battleBgTexture != null ? CameraClearFlags.SolidColor : CameraClearFlags.SolidColor;
                // When battle bg exists, clear to transparent so art shows through; otherwise Paper
                _modelCamera.backgroundColor = _battleBgTexture != null
                    ? new Color(0f, 0f, 0f, 0f)
                    : Paper;
                _modelCamera.allowHDR = false;
                _modelCamera.allowMSAA = false;
                _combatFeedback.BodyImpactRotation = Quaternion.FromToRotation(Vector3.up,
                    -_modelCamera.transform.forward);

                // Create the RT to match the battlefield area's actual aspect ratio and pixel
                // size (1:1 with the on-screen rect), so the model layer is never stretched or
                // blurred by the StretchToFill draw. A fixed 1024x576 RT got magnified ~2.5x
                // onto a ~2600x1000 field and double-distorted (RT aspect 1.78 vs camera
                // aspect ~2.6), which is exactly why models looked soft and warped.
                var modelFieldRect = ComputeBattleMapRect();
                var rtSize = ComputeModelRenderTargetSize(modelFieldRect);
                var rtWidth = rtSize.x;
                var rtHeight = rtSize.y;
                _modelRt = new RenderTexture(rtWidth, rtHeight, 16, RenderTextureFormat.ARGB32)
                {
                    name = "Battle Model RT"
                };
                _modelCamera.targetTexture = _modelRt;
                Debug.Log($"[BattleModel] RT {rtWidth}x{rtHeight} (field {modelFieldRect.width:F0}x{modelFieldRect.height:F0})");

                var lightObject = new GameObject("Battle Model Light", typeof(Light));
                lightObject.transform.SetParent(_modelRoot.transform, false);
                _modelLight = lightObject.GetComponent<Light>();
                _modelLight.type = LightType.Directional;
                _modelLight.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                _modelLight.intensity = 1.1f;

                Debug.Log($"[BattleModel] 3D layer ready. camera={_modelCamera != null} rt={_modelRt != null} " +
                          $"shader={groundShader?.name ?? "NULL"} width={ModelFieldWorldWidth}");
            }
            catch (Exception exception)
            {
                Debug.LogError("[BattleModel] 3D model layer unavailable: " + exception);
                TeardownModelLayer();
            }
        }

        private void RefreshModelRenderTarget(Rect modelFieldRect)
        {
            if (_modelCamera == null)
            {
                return;
            }

            var rtSize = ComputeModelRenderTargetSize(modelFieldRect);
            var rtWidth = rtSize.x;
            var rtHeight = rtSize.y;
            if (_modelRt != null && _modelRt.width == rtWidth && _modelRt.height == rtHeight)
            {
                return;
            }

            if (_modelRt != null)
            {
                _modelRt.Release();
                Destroy(_modelRt);
            }

            _modelRt = new RenderTexture(rtWidth, rtHeight, 16, RenderTextureFormat.ARGB32)
            {
                name = "Battle Model RT"
            };
            _modelCamera.targetTexture = _modelRt;
            Debug.Log($"[BattleModel] RT resized to {rtWidth}x{rtHeight} (field {modelFieldRect.width:F0}x{modelFieldRect.height:F0})");
        }

        private static Vector2Int ComputeModelRenderTargetSize(Rect modelFieldRect)
        {
            var sourceWidth = Mathf.Max(1f, modelFieldRect.width);
            var sourceHeight = Mathf.Max(1f, modelFieldRect.height);
            // One shared factor preserves the projection aspect ratio if a 4K-class device
            // reaches either GPU texture limit. Independent clamps would stretch the model
            // layer while the painted map and IMGUI overlays remained correctly proportioned.
            var downscale = Mathf.Min(1f, 4096f / sourceWidth, 2048f / sourceHeight);
            return new Vector2Int(
                Mathf.Max(64, Mathf.RoundToInt(sourceWidth * downscale)),
                Mathf.Max(64, Mathf.RoundToInt(sourceHeight * downscale)));
        }

        /// <summary>
        /// Builds a 10x10 unit plane mesh manually (MeshFilter + MeshRenderer only).
        /// Avoids GameObject.CreatePrimitive because that attaches a MeshCollider, and the
        /// Physics module is stripped from the Android build (no com.unity.modules.physics
        /// in the manifest), so CreatePrimitive throws on device and silently kills the
        /// whole 3D model layer.
        /// </summary>
        private static GameObject BuildGroundPlane()
        {
            var ground = new GameObject("Battle Ground");
            var mesh = new Mesh { name = "Battle Ground Plane" };
            mesh.SetVertices(new[]
            {
                new Vector3(-5f, 0f, -5f),
                new Vector3(5f, 0f, -5f),
                new Vector3(-5f, 0f, 5f),
                new Vector3(5f, 0f, 5f)
            });
            mesh.SetNormals(new[]
            {
                Vector3.up,
                Vector3.up,
                Vector3.up,
                Vector3.up
            });
            mesh.SetUVs(0, new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f)
            });
            mesh.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
            mesh.RecalculateBounds();

            var filter = ground.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            ground.AddComponent<MeshRenderer>();
            return ground;
        }

        private void TeardownModelLayer()
        {
            _soundscape?.Dispose();
            _soundscape = null;
            _combatTimeline.Clear();
            _outcomeCombatVisualUntil = -10d;
            _combatFeedback?.Dispose();
            _combatFeedback = null;
            _pendingTowerAttackTimes.Clear();
            _pendingUnitAttackTimes.Clear();
            DestroyAllTowerModels();
            DestroyAllEnemyModels();
            DestroyAllGuardModels();
            _modelMotions.Clear();
            if (_modelCamera != null) _modelCamera.targetTexture = null;
            if (_modelGround != null)
            {
                Destroy(_modelGround.GetComponent<MeshFilter>().sharedMesh);
                Destroy(_modelGround.GetComponent<MeshRenderer>().sharedMaterial);
            }
            if (_modelRt != null)
            {
                _modelRt.Release();
                Destroy(_modelRt);
                _modelRt = null;
            }
            if (_modelRoot != null)
            {
                Destroy(_modelRoot);
                _modelRoot = null;
            }
            _modelCamera = null;
            _modelLight = null;
            _modelGround = null;
        }

        private void DestroyAllTowerModels()
        {
            foreach (var pair in _towerModels)
            {
                if (pair.Value != null)
                {
                    UnregisterModelMotion(pair.Value);
                    Destroy(pair.Value);
                }
            }
            _towerModels.Clear();
        }

        private void DestroyAllEnemyModels()
        {
            foreach (var pair in _enemyModels)
            {
                if (pair.Value != null)
                {
                    UnregisterModelMotion(pair.Value);
                    Destroy(pair.Value);
                }
            }
            _enemyModels.Clear();
        }

        private void DestroyAllGuardModels()
        {
            foreach (var pair in _guardModels)
            {
                if (pair.Value != null)
                {
                    UnregisterModelMotion(pair.Value);
                    Destroy(pair.Value);
                }
            }
            _guardModels.Clear();
        }

        private Vector3 SiteWorldPosition(int siteIndex, float worldHeight)
        {
            var point = _level.BuildSites[siteIndex];
            return WorldMapPoint(point, worldHeight);
        }

        private static string TowerModelPrefabName(TowerArchetype kind, int level)
        {
            return "Tower_" + kind + "_L" + level;
        }

        private static GameObject LoadTowerModel(string prefabName)
        {
            if (ModelPrefabCache.TryGetValue(prefabName, out var cached))
            {
                return cached;
            }

            var loaded = Resources.Load<GameObject>("Models/Prefabs/" + prefabName);
            if (loaded == null)
            {
                Debug.LogWarning("[BattleModel] Missing placeholder model prefab: " + prefabName);
            }
            else
            {
                Debug.Log($"[BattleModel] loaded prefab {prefabName}; meshes={loaded.transform.childCount}; " +
                          $"rendererShader={GetFirstMaterialShader(loaded)}");
            }
            ModelPrefabCache[prefabName] = loaded;
            return loaded;
        }

        private static string GetFirstMaterialShader(GameObject root)
        {
            var renderer = root.GetComponentInChildren<Renderer>();
            if (renderer == null || renderer.sharedMaterial == null || renderer.sharedMaterial.shader == null)
            {
                return "NONE";
            }
            return renderer.sharedMaterial.shader.name;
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
