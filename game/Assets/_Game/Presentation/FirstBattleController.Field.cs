using System;
using System.Collections.Generic;
using System.Linq;
using ShanhaiTD.Battle;
using ShanhaiTD.Content;
using UnityEngine;

namespace ShanhaiTD.Presentation
{
    public sealed partial class FirstBattleController : MonoBehaviour
    {
        private void OnGUI()
        {
            if (_battle == null || Event.current == null)
            {
                return;
            }

            var safe = ToGuiRect(Screen.safeArea);
            var scale = ComputeUiScale();
            EnsureWorldStyles(scale);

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
                         $"map={mapRect} sites={_level.BuildSites.Count} externalHud={HasExternalHud}");
            }

            _activeTowerPanelRect = _selectedSiteIndex >= 0
                ? GetTowerPickerRect(fieldRect, scale)
                : Rect.zero;

            DrawBattlefield(battleViewportRect, mapRect, scale);
            DrawBattlefieldCornerMasks(battleViewportRect, scale);

            if (!HasExternalHud)
            {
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
            }

            HandleBattlefieldPointer(battleViewportRect, mapRect, hudRect, scale);
        }

        private void DrawBackgroundWash(Rect safe, float scale)
        {
            if (_battleBgTexture != null)
            {
                return;
            }

            EnsureLegacyChromeTextures();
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
            var canCallEarly = !_showStory && !_paused && _battle.CanCallWaveEarly;
            var waveLabel = canCallEarly ? "击鼓催阵" :
                _battle.IsWaveActive ? "妖潮行进" :
                (_battle.CurrentWaveNumber >= _battle.TotalWaves ? "末波已出" : "开始下一波");
            if (DrawButton(waveRect, waveLabel, canStart || canCallEarly, canCallEarly ? _goldButtonStyle : _redButtonStyle))
            {
                TriggerWaveOrEarlyCall();
            }

            if (DrawButton(pauseRect, _paused ? "续笔" : "暂停", !_showStory, _buttonStyle))
            {
                TogglePause();
            }

            if (DrawButton(speedOneRect, "1×", !_showStory,
                    _speedMultiplier == 1 ? _goldButtonStyle : _ghostButtonStyle))
            {
                SetSpeedMultiplier(1);
            }

            if (DrawButton(speedTwoRect, "2×", !_showStory,
                    _speedMultiplier == 2 ? _goldButtonStyle : _ghostButtonStyle))
            {
                SetSpeedMultiplier(2);
            }
        }

        private static string BuildWaveBrief(PrototypeLevelDefinition level, WaveDefinition wave, BalanceTable balance)
        {
            var resolvedBalance = balance ?? BalanceTable.Default;
            var routes = new List<string>();
            for (var index = 0; index < level.Paths.Count; index++)
            {
                var routeIndex = index;
                var groups = wave.Spawns.Where(spawn => spawn.PathIndex == routeIndex)
                    .GroupBy(spawn => spawn.Kind)
                    .Select(group => $"{resolvedBalance.GetEnemyDefinition(group.Key).DisplayName}×{group.Count()}");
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

            if (hasBg)
            {
                GUI.color = new Color(0.03f, 0.12f, 0.13f, 0.96f);
                GUI.DrawTexture(rect, _tealTexture, ScaleMode.StretchToFill, true);
                GUI.color = Color.white;
                GUI.DrawTexture(mapRect, _battleBgTexture, ScaleMode.StretchToFill, true);
            }
            else
            {
                EnsureLegacyChromeTextures();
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
            DrawRing(end, 76f * scale, 54f * scale, Gold, hasBg ? new Color(0f, 0f, 0f, 0f) : Paper);
        }

        private void DrawSelectedRange(Rect rect, float scale)
        {
            if (_selectedSiteIndex < 0 || !TryGetTowerAt(_selectedSiteIndex, out var tower))
            {
                return;
            }

            var site = MapPoint(_level.BuildSites[_selectedSiteIndex], rect);
            var stats = Balance.GetTowerStats(tower.Kind, tower.Level);
            var diameterX = Mathf.Clamp(stats.Range * rect.width * 2f, 110f * scale, rect.width);
            var diameterY = Mathf.Clamp(stats.Range * rect.height * 2f, 90f * scale, rect.height);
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

                var center = MapPoint(EnemyVisualMapPoint(enemy), rect);
                var size = EnemySize(enemy.Kind) * scale;
                _enemyModels.TryGetValue(enemy.Id, out var enemyModel);
                var hasEnemyModel = _modelRt != null && enemyModel != null;
                if (!hasEnemyModel)
                {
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
            if (HasExternalHud && ExternalPointerBlocker != null && ExternalPointerBlocker(pointer))
            {
                return;
            }

            if (!battleViewportRect.Contains(pointer) || hudRect.Contains(pointer) ||
                _activeTowerPanelRect.Contains(pointer))
            {
                return;
            }

            if (_rallyPickSiteIndex >= 0 && mapRect.width > 1f && mapRect.height > 1f)
            {
                var nx = Mathf.Clamp01((pointer.x - mapRect.x) / mapRect.width);
                var ny = Mathf.Clamp01((pointer.y - mapRect.y) / mapRect.height);
                if (_battle.TrySetRallyPoint(_rallyPickSiteIndex, new NormalizedPoint(nx, ny)))
                {
                    _soundscape?.Play(BattleSound.Build, nx);
                    ShowNotice("社兵已移驻新集结点");
                }
                else
                {
                    ShowNotice("超出社兵营戍卫半径，请点选营旁道路");
                }
                _rallyPickSiteIndex = -1;
                currentEvent.Use();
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
                var definition = Balance.GetTowerDefinition(kind);
                var choiceRect = new Rect(choicesX + i * (choiceWidth + gap), panelRect.y + 14f * scale,
                    choiceWidth, panelRect.height - 28f * scale);
                var affordable = _battle.Gold >= definition.Cost;
                var clicked = DrawButton(choiceRect, string.Empty, affordable, affordable ? _buttonStyle : _ghostButtonStyle);
                DrawTowerChoiceArt(choiceRect, kind, definition.DisplayName, definition.Cost, affordable, scale);
                if (clicked)
                {
                    TryBuildAtSelectedSite(kind);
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

            var towerDefinition = Balance.GetTowerDefinition(tower.Kind);
            var stats = Balance.GetTowerStats(tower.Kind, tower.Level);
            var maxed = tower.Level >= PrototypeBattle.MaxTowerLevel;

            var infoWidth = 276f * scale;
            var iconSize = 72f * scale;
            var textOffsetX = 14f * scale;
            if (_towerChoiceAtlas != null)
            {
                var previewLevel = maxed ? tower.Level : tower.Level + 1;
                GUI.DrawTextureWithTexCoords(
                    new Rect(panelRect.x + 12f * scale, panelRect.center.y - iconSize * 0.5f, iconSize, iconSize),
                    _towerChoiceAtlas,
                    PaintedTowerCrew.GetBaseUvRect(tower.Kind, previewLevel));
                textOffsetX = 92f * scale;
            }
            GUI.Label(new Rect(panelRect.x + textOffsetX, panelRect.y + 12f * scale,
                infoWidth - textOffsetX + 14f * scale, 36f * scale),
                $"{towerDefinition.DisplayName} · {FormatTierNumeral(tower.Level)}", _hudStrongStyle);
            GUI.Label(new Rect(panelRect.x + textOffsetX, panelRect.y + 52f * scale,
                infoWidth - textOffsetX + 14f * scale, 40f * scale),
                $"伤害 {stats.Damage} · 射程 {Mathf.RoundToInt(stats.Range * 100)}%", _smallLightStyle);

            var gap = 8f * scale;
            var buttonsX = panelRect.x + infoWidth + 20f * scale;
            var buttonsWidth = panelRect.xMax - buttonsX - 14f * scale;
            var isBarracks = tower.Kind == TowerArchetype.SheBing;
            var buttonCount = isBarracks ? 3 : 2;
            var buttonWidth = (buttonsWidth - gap * (buttonCount - 1)) / buttonCount;
            var buttonY = panelRect.y + 14f * scale;
            var buttonHeight = panelRect.height - 28f * scale;

            var cursorX = buttonsX;
            var upgradeRect = new Rect(cursorX, buttonY, buttonWidth, buttonHeight);
            cursorX += buttonWidth + gap;
            var upgradeAffordable = !maxed && _battle.Gold >= stats.UpgradeCost;
            var upgradeLabel = maxed
                ? "已至圆满"
                : $"升级 · {stats.UpgradeCost}";
            if (DrawButton(upgradeRect, upgradeLabel, upgradeAffordable,
                    maxed ? _ghostButtonStyle : _goldButtonStyle))
            {
                TryUpgradeSelectedTower();
            }

            if (isBarracks)
            {
                var rallyRect = new Rect(cursorX, buttonY, buttonWidth, buttonHeight);
                cursorX += buttonWidth + gap;
                if (DrawButton(rallyRect, "调集结点", true, _buttonStyle))
                {
                    BeginRallyPointPickForSelectedSite();
                }
            }

            var sellRect = new Rect(cursorX, buttonY, buttonWidth, buttonHeight);
            var refund = (int)Math.Floor((tower.TotalInvested * Math.Round(Balance.SellRefundRatio, 4)) + 1e-9d);
            if (DrawButton(sellRect, $"出售 · 返还 {refund}", true, _redButtonStyle))
            {
                SellSelectedTower();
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
                DismissStory();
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
                SetPaused(false);
            }

            var leave = new Rect(panel.x + 40f * scale, panel.y + 232f * scale,
                panel.width - 80f * scale, 50f * scale);
            if (DrawButton(leave, "返回南山", true, _goldButtonStyle))
            {
                RequestLeaveConfirmation();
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
                CancelLeaveConfirmation();
            }

            var abandon = new Rect(keep.xMax + 20f * scale, keep.y, keep.width, keep.height);
            if (DrawButton(abandon, "放弃并返回", true, _redButtonStyle))
            {
                ConfirmLeaveToCampaign();
            }
        }
    }
}
