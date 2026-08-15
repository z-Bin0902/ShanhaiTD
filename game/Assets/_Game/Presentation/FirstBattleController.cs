using System;
using ShanhaiTD.Battle;
using ShanhaiTD.Content;
using UnityEngine;

namespace ShanhaiTD.Presentation
{
    /// <summary>
    /// Scene-free, touch-friendly presentation for the first playable battle slice.
    /// Everything is deliberately generated at runtime so the prototype remains honest
    /// about its greybox status and can boot from the diagnostic Boot scene.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FirstBattleController : MonoBehaviour
    {
        private const float TickSeconds = 1f / 30f;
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

        private GUIStyle _titleStyle;
        private GUIStyle _inkTitleStyle;
        private GUIStyle _hudStyle;
        private GUIStyle _hudStrongStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _bodyCenteredStyle;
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
        private float[] _attackFlashUntil;
        private float[][] _pathCumulativeLengths;
        private float[] _pathLengths;
        private Rect _activePickerRect;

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
            enabled = true;
            _level = level ?? throw new ArgumentNullException(nameof(level));
            RestartBattle(true);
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
            enabled = false;
        }

        private void Update()
        {
            // A finished battle is reported even while paused or before the story card is
            // dismissed; the flow switches to the result screen as soon as possible.
            if (_battle != null && _battle.Outcome != PrototypeBattleOutcome.InProgress)
            {
                ReportOutcomeOnce();
                return;
            }

            if (_battle == null || _showStory || _paused)
            {
                return;
            }

            _tickAccumulator += Math.Min(Time.unscaledDeltaTime, 0.25f) * _speedMultiplier;
            var steps = 0;
            while (_tickAccumulator >= TickSeconds && steps < MaxTicksPerFrame)
            {
                _battle.Tick();
                _tickAccumulator -= TickSeconds;
                steps++;
            }

            if (steps == MaxTicksPerFrame && _tickAccumulator >= TickSeconds)
            {
                _tickAccumulator %= TickSeconds;
            }

            if (steps > 0)
            {
                TrackAttackFlashes();
            }
        }

        private void ReportOutcomeOnce()
        {
            if (_battleReportedOutcome)
            {
                return;
            }

            _battleReportedOutcome = true;
            var victory = _battle.Outcome == PrototypeBattleOutcome.Victory;
            BattleEnded?.Invoke(victory, _battle.Lives, _level.StartingLives);
        }

        private void OnGUI()
        {
            if (_battle == null || Event.current == null)
            {
                return;
            }

            var safe = ToGuiRect(Screen.safeArea);
            var scale = Mathf.Clamp(Mathf.Min(safe.width / 1920f, safe.height / 1080f), 0.68f, 1.25f);
            EnsureStyles(scale);

            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _tealTexture);
            DrawBackgroundWash(safe, scale);

            var hudHeight = 82f * scale;
            var hudRect = new Rect(safe.x + 18f * scale, safe.y + 16f * scale,
                safe.width - 36f * scale, hudHeight);
            var footer = FooterClearance * scale;
            var fieldTop = hudRect.yMax + 14f * scale;
            var fieldRect = new Rect(safe.x + 18f * scale, fieldTop,
                safe.width - 36f * scale,
                Mathf.Max(120f, safe.yMax - footer - fieldTop - 12f * scale));

            _activePickerRect = _selectedSiteIndex >= 0 && !HasTowerAt(_selectedSiteIndex)
                ? GetTowerPickerRect(fieldRect, scale)
                : Rect.zero;

            DrawBattlefield(fieldRect, scale);
            DrawHud(hudRect, scale);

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
        }

        private void DrawBackgroundWash(Rect safe, float scale)
        {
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

        private void DrawHud(Rect rect, float scale)
        {
            GUI.Box(rect, GUIContent.none, _panelStyle);
            var pad = 15f * scale;
            var titleWidth = Mathf.Min(270f * scale, rect.width * 0.18f);
            GUI.Label(new Rect(rect.x + pad, rect.y + 5f * scale, titleWidth, 36f * scale),
                "第一关 · 卷角驿", _titleStyle);
            GUI.Label(new Rect(rect.x + pad, rect.y + 42f * scale, titleWidth, 27f * scale),
                "南山残卷 · 灰盒实机", _smallLightStyle);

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
                _battle.IsWaveActive ? "妖潮正在入卷" : "山路暂得清静", _smallLightStyle);

            var canStart = !_showStory && !_paused && _battle.CanStartWave &&
                _battle.Outcome == PrototypeBattleOutcome.InProgress;
            var waveLabel = _battle.IsWaveActive ? "妖潮行进" :
                (_battle.CurrentWaveNumber >= _battle.TotalWaves ? "末波已出" : "开始下一波");
            if (DrawButton(waveRect, waveLabel, canStart, _redButtonStyle))
            {
                if (_battle.TryStartNextWave())
                {
                    ShowNotice("墨痕涌动，妖潮入卷");
                }
            }

            if (DrawButton(pauseRect, _paused ? "续笔" : "暂停", !_showStory, _buttonStyle))
            {
                _paused = !_paused;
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

        private void DrawBattlefield(Rect rect, float scale)
        {
            GUI.Box(rect, GUIContent.none, _paperPanelStyle);
            var inner = new Rect(rect.x + 10f * scale, rect.y + 10f * scale,
                rect.width - 20f * scale, rect.height - 20f * scale);

            GUI.color = new Color(0.08f, 0.24f, 0.24f, 0.17f);
            GUI.DrawTexture(new Rect(inner.x, inner.y, inner.width, inner.height * 0.28f), _mountainTexture,
                ScaleMode.StretchToFill, true);
            GUI.DrawTexture(new Rect(inner.x, inner.yMax - inner.height * 0.24f, inner.width, inner.height * 0.24f),
                _mountainTexture, ScaleMode.StretchToFill, true);
            GUI.color = Color.white;

            DrawMapMarks(inner, scale);
            DrawRoad(inner, scale);
            DrawSelectedRange(inner, scale);
            DrawEnemies(inner, scale);
            DrawBuildSites(inner, scale);

            GUI.Label(new Rect(inner.x + 16f * scale, inner.yMax - 37f * scale, 260f * scale, 27f * scale),
                "山门  ·  妖物由此入卷", _smallStyle);
            GUI.Label(new Rect(inner.xMax - 296f * scale, inner.yMax - 37f * scale, 280f * scale, 27f * scale),
                "卷角驿  ·  守住残卷", _smallStyle);
        }

        private void DrawMapMarks(Rect rect, float scale)
        {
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

            var edgeWidth = 58f * scale;
            var roadWidth = 39f * scale;
            for (var pathIndex = 0; pathIndex < paths.Count; pathIndex++)
            {
                var path = paths[pathIndex].Points;
                for (var i = 0; i < path.Count - 1; i++)
                {
                    var from = MapPoint(path[i], rect);
                    var to = MapPoint(path[i + 1], rect);
                    DrawSegment(from, to, edgeWidth, new Color(Ink.r, Ink.g, Ink.b, 0.72f));
                }
            }

            for (var pathIndex = 0; pathIndex < paths.Count; pathIndex++)
            {
                var path = paths[pathIndex].Points;
                for (var i = 0; i < path.Count - 1; i++)
                {
                    var from = MapPoint(path[i], rect);
                    var to = MapPoint(path[i + 1], rect);
                    DrawSegment(from, to, roadWidth, PaperShadow);
                }

                for (var i = 0; i < path.Count; i++)
                {
                    var point = MapPoint(path[i], rect);
                    DrawCircle(point, edgeWidth, new Color(Ink.r, Ink.g, Ink.b, 0.72f));
                    DrawCircle(point, roadWidth, PaperShadow);
                }
            }

            var start = MapPoint(paths[0].Points[0], rect);
            var end = MapPoint(paths[0].Points[paths[0].Points.Count - 1], rect);
            DrawRing(start, 70f * scale, 50f * scale, Cinnabar, Paper);
            DrawRing(end, 76f * scale, 54f * scale, Gold, Paper);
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
                if (!enemy.IsAlive)
                {
                    continue;
                }

                var center = PointAlongPath(enemy.PathIndex, enemy.PathProgress, rect);
                var size = EnemySize(enemy.Kind) * scale;
                var color = EnemyColor(enemy.Kind);
                DrawCircle(center + new Vector2(3f * scale, 4f * scale), size + 8f * scale,
                    new Color(Ink.r, Ink.g, Ink.b, 0.30f));
                DrawCircle(center, size, color);
                GUI.Label(new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size),
                    EnemyGlyph(enemy.Kind), _enemyStyle);

                var healthRatio = enemy.MaxHealth <= 0 ? 0f : Mathf.Clamp01((float)enemy.Health / enemy.MaxHealth);
                var barRect = new Rect(center.x - size * 0.48f, center.y - size * 0.72f,
                    size * 0.96f, 5f * scale);
                GUI.DrawTexture(barRect, _inkTexture);
                GUI.DrawTexture(new Rect(barRect.x + 1f, barRect.y + 1f,
                    (barRect.width - 2f) * healthRatio, Mathf.Max(1f, barRect.height - 2f)), _redTexture);
            }
        }

        private void DrawBuildSites(Rect rect, float scale)
        {
            for (var siteIndex = 0; siteIndex < _level.BuildSites.Count; siteIndex++)
            {
                var center = MapPoint(_level.BuildSites[siteIndex], rect);
                var hitSize = 82f * scale;
                var hitRect = new Rect(center.x - hitSize * 0.5f, center.y - hitSize * 0.5f, hitSize, hitSize);
                var selected = siteIndex == _selectedSiteIndex;

                if (TryGetTowerAt(siteIndex, out var tower))
                {
                    if (selected)
                    {
                        DrawCircle(center, 78f * scale, new Color(Gold.r, Gold.g, Gold.b, 0.45f));
                    }

                    DrawCircle(center + new Vector2(2f * scale, 5f * scale), 66f * scale,
                        new Color(Ink.r, Ink.g, Ink.b, 0.38f));
                    DrawCircle(center, 62f * scale, TowerColor(tower.Kind));
                    DrawRing(center, 62f * scale, 53f * scale, Ink, TowerColor(tower.Kind));
                    GUI.Label(new Rect(center.x - 31f * scale, center.y - 31f * scale,
                        62f * scale, 62f * scale), TowerGlyph(tower.Kind), _towerGlyphStyle);

                    if (tower.Level > 1)
                    {
                        GUI.Label(new Rect(center.x - 31f * scale, center.y + 34f * scale,
                            62f * scale, 26f * scale), $"Lv.{tower.Level}", _smallLightStyle);
                    }

                    if (_attackFlashUntil != null && siteIndex < _attackFlashUntil.Length &&
                        Time.unscaledTime < _attackFlashUntil[siteIndex])
                    {
                        DrawRing(center, 89f * scale, 80f * scale,
                            new Color(Gold.r, Gold.g, Gold.b, 0.86f), new Color(1f, 1f, 1f, 0f));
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

                if (!_activePickerRect.Overlaps(hitRect) && GUI.Button(hitRect, GUIContent.none, GUIStyle.none))
                {
                    _selectedSiteIndex = _selectedSiteIndex == siteIndex ? -1 : siteIndex;
                }
            }
        }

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
                var label = $"{TowerGlyph(kind)}  {definition.DisplayName}\n{definition.Cost} 灵材";
                if (DrawButton(choiceRect, label, affordable, affordable ? _buttonStyle : _ghostButtonStyle))
                {
                    if (_battle.TryBuildTower(_selectedSiteIndex, kind))
                    {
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
            var panelHeight = 126f * scale;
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
            var height = Mathf.Min(390f * scale, safe.height - 70f * scale);
            var card = new Rect(safe.center.x - width * 0.5f, safe.center.y - height * 0.5f, width, height);
            GUI.Box(card, GUIContent.none, _paperPanelStyle);

            GUI.DrawTexture(new Rect(card.x + 24f * scale, card.y + 22f * scale,
                card.width - 48f * scale, 3f * scale), _redTexture);
            GUI.DrawTexture(new Rect(card.x + 24f * scale, card.yMax - 25f * scale,
                card.width - 48f * scale, 3f * scale), _goldTexture);

            var seal = new Rect(card.x + 38f * scale, card.y + 44f * scale, 82f * scale, 82f * scale);
            GUI.Box(seal, "卷\n一", _sealStyle);
            GUI.Label(new Rect(card.x + 142f * scale, card.y + 39f * scale,
                card.width - 190f * scale, 50f * scale), "第一关 · 卷角驿", _inkTitleStyle);
            GUI.Label(new Rect(card.x + 142f * scale, card.y + 88f * scale,
                card.width - 190f * scale, 35f * scale), "山海残卷，南山缺村", _smallStyle);

            GUI.Label(new Rect(card.x + 54f * scale, card.y + 150f * scale,
                card.width - 108f * scale, 72f * scale),
                "残卷入南山，图上却少了一座村。", _bodyCenteredStyle);
            GUI.Label(new Rect(card.x + 80f * scale, card.y + 224f * scale,
                card.width - 160f * scale, 42f * scale),
                "守卷人，请在妖潮抵达卷角驿之前补全防线。", _smallStyle);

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
            var panel = new Rect(fieldRect.center.x - 190f * scale, fieldRect.center.y - 96f * scale,
                380f * scale, 192f * scale);
            GUI.Box(panel, GUIContent.none, _paperPanelStyle);
            GUI.Label(new Rect(panel.x, panel.y + 18f * scale, panel.width, 42f * scale),
                "已停笔", _inkTitleStyle);

            var resume = new Rect(panel.x + 40f * scale, panel.yMax - 76f * scale,
                panel.width - 80f * scale, 52f * scale);
            if (DrawButton(resume, "续笔", true, _buttonStyle))
            {
                _paused = false;
                _confirmLeaveBattle = false;
                _tickAccumulator = 0d;
            }

            var leave = new Rect(panel.x + 40f * scale, panel.y + 70f * scale,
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
                ReturnToCampaignRequested?.Invoke();
            }
        }

        private void RestartBattle(bool showStory)
        {
            if (_level == null)
            {
                throw new InvalidOperationException("RestartBattle requires a level from BeginBattle.");
            }

            _battle = new PrototypeBattle(_level, BattleSeed);
            _tickAccumulator = 0d;
            _paused = false;
            _confirmLeaveBattle = false;
            _battleReportedOutcome = false;
            _speedMultiplier = 1;
            _selectedSiteIndex = -1;
            _showStory = showStory;
            _notice = string.Empty;
            _lastTowerCooldowns = new int[_level.BuildSites.Count];
            _attackFlashUntil = new float[_level.BuildSites.Count];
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
                    var deltaX = to.X - from.X;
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
                    _attackFlashUntil[siteIndex] = Time.unscaledTime + 0.11f;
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
            _font ??= TryCreateChineseFont();
            var font = _font != null ? _font : GUI.skin.font;
            _titleStyle = LabelStyle(font, Mathf.RoundToInt(27f * scale), Paper, FontStyle.Bold, TextAnchor.MiddleLeft);
            _inkTitleStyle = LabelStyle(font, Mathf.RoundToInt(27f * scale), Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
            _hudStyle = LabelStyle(font, Mathf.RoundToInt(22f * scale), Paper, FontStyle.Normal, TextAnchor.MiddleLeft);
            _hudStrongStyle = LabelStyle(font, Mathf.RoundToInt(22f * scale), Paper, FontStyle.Bold, TextAnchor.MiddleLeft);
            _bodyStyle = LabelStyle(font, Mathf.RoundToInt(29f * scale), Ink, FontStyle.Normal, TextAnchor.MiddleLeft);
            _bodyCenteredStyle = LabelStyle(font, Mathf.RoundToInt(31f * scale), Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            _smallStyle = LabelStyle(font, Mathf.RoundToInt(18f * scale), MutedInk, FontStyle.Normal, TextAnchor.MiddleCenter);
            _smallLightStyle = LabelStyle(font, Mathf.RoundToInt(16f * scale), new Color(Paper.r, Paper.g, Paper.b, 0.72f), FontStyle.Normal, TextAnchor.MiddleLeft);
            _enemyStyle = LabelStyle(font, Mathf.RoundToInt(20f * scale), Paper, FontStyle.Bold, TextAnchor.MiddleCenter);
            _towerGlyphStyle = LabelStyle(font, Mathf.RoundToInt(28f * scale), Paper, FontStyle.Bold, TextAnchor.MiddleCenter);

            _buttonStyle = ButtonStyle(font, Mathf.RoundToInt(19f * scale), _paperTexture, Ink, PaperShadow);
            _redButtonStyle = ButtonStyle(font, Mathf.RoundToInt(19f * scale), _redTexture, Paper, Gold);
            _goldButtonStyle = ButtonStyle(font, Mathf.RoundToInt(19f * scale), _goldTexture, Ink, Paper);
            _ghostButtonStyle = ButtonStyle(font, Mathf.RoundToInt(18f * scale), _tealLightTexture, Paper, MutedInk);

            _panelStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _inkTexture, textColor = Paper },
                border = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(0, 0, 0, 0)
            };
            _paperPanelStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _paperTexture, textColor = Ink },
                border = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(0, 0, 0, 0)
            };
            _sealStyle = new GUIStyle(GUI.skin.box)
            {
                font = font,
                fontSize = Mathf.RoundToInt(23f * scale),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                normal = { background = _redTexture, textColor = Paper },
                border = new RectOffset(0, 0, 0, 0)
            };
            _noticeStyle = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = Mathf.RoundToInt(19f * scale),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = _inkTexture, textColor = Gold },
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

        private GUIStyle ButtonStyle(Font font, int size, Texture2D background, Color text, Color pressed)
        {
            var style = new GUIStyle(GUI.skin.button)
            {
                font = font,
                fontSize = Mathf.Max(12, size),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                border = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(7, 7, 5, 5)
            };
            style.normal.background = background;
            style.normal.textColor = text;
            style.hover.background = background;
            style.hover.textColor = text;
            style.focused.background = background;
            style.focused.textColor = text;
            style.active.background = pressed == PaperShadow ? _paperShadowTexture :
                (pressed == Gold ? _goldTexture : _paperTexture);
            style.active.textColor = Ink;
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

        private void OnDestroy()
        {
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
            if (_font != null)
            {
                Destroy(_font);
            }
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
