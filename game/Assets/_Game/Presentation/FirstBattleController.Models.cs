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

        public static Rect ComputeMapProjectionRect(Rect inner)
        {
            const float authoredAspect = 16f / 9f;
            // Route entrances can sit on either horizontal edge, even on a 4:3 tablet.
            var height = inner.width / authoredAspect;
            return new Rect(inner.x, inner.center.y - height * 0.5f, inner.width, height);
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

            _desiredTowerSites.Clear();
            var towers = _battle.Towers;
            for (var towerIdx = 0; towerIdx < towers.Count; towerIdx++)
            {
                var tower = towers[towerIdx];
                _desiredTowerSites.Add(tower.SiteIndex);
                var prefabName = TowerModelPrefabName(tower.Kind, tower.Level);
                var prefab = PreferGameplaySprites ? null : LoadTowerModel(prefabName);
                var expectedName = prefab != null
                    ? prefabName
                    : "Portrait_" + TowerPortraitName(tower.Kind, tower.Level);
                var tierSuffix = tower.IsSpecialized
                    ? (tower.Specialization == TowerSpecializationBranch.BranchA ? "_L4A_A" : "_L4B_A")
                    : ("_L" + tower.Level + "_A");
                var expectedPortraitVisualName = expectedName + tierSuffix;
                if (_towerModels.TryGetValue(tower.SiteIndex, out var existing) && existing != null &&
                    existing.name == expectedName &&
                    (prefab != null || existing.transform.Find(expectedPortraitVisualName) != null))
                {
                    existing.transform.position = SiteWorldPosition(tower.SiteIndex, worldHeight3D);
                    if (_modelMotions.TryGetValue(existing, out var existingMotion))
                    {
                        existingMotion.BaseLocalPosition = existing.transform.localPosition;
                        if (_pendingTowerPopSites.Remove(tower.SiteIndex))
                        {
                            existingMotion.SpawnAnimationStartTime = CurrentSmoothSimulationTime();
                        }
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
                    DestroyGeneratedObject(existing);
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
                    instance = CreateTowerBillboard(tower.Kind, tower.Level, tower.Specialization, worldHeight3D);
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
                if ((_pendingTowerPopSites.Remove(tower.SiteIndex) || (!_paused && !_showStory && _visualSimulationTime > 0.001d)) &&
                    _modelMotions.TryGetValue(instance, out var createdTowerMotion))
                {
                    createdTowerMotion.SpawnAnimationStartTime = CurrentSmoothSimulationTime();
                }
                _towerModels[tower.SiteIndex] = instance;
                ApplyPendingTowerAttack(tower.SiteIndex);
            }

            _staleTowerSites.Clear();
            foreach (var pair in _towerModels)
            {
                if (!_desiredTowerSites.Contains(pair.Key))
                {
                    _staleTowerSites.Add(pair.Key);
                }
            }
            for (var staleIdx = 0; staleIdx < _staleTowerSites.Count; staleIdx++)
            {
                var siteIndex = _staleTowerSites[staleIdx];
                _pendingTowerAttackTimes.Remove(siteIndex);
                UnregisterModelMotion(_towerModels[siteIndex]);
                DestroyGeneratedObject(_towerModels[siteIndex]);
                _towerModels.Remove(siteIndex);
            }

            SyncEnemyModels(worldHeight3D);
            SyncGuardModels(worldHeight3D);
            UpdateTowerTargetTracking(worldHeight3D);
            AnimateModelMotions();
        }

        private void UpdateTowerTargetTracking(float worldHeight3D)
        {
            if (_battle == null || _level == null)
            {
                return;
            }

            var smoothNow = CurrentSmoothSimulationTime();
            var towers = _battle.Towers;
            var enemies = _battle.Enemies;
            const float aspectY = 9f / 16f;

            for (var t = 0; t < towers.Count; t++)
            {
                var tower = towers[t];
                if (tower.Kind == TowerArchetype.SheBing)
                {
                    continue;
                }

                if (!_towerModels.TryGetValue(tower.SiteIndex, out var towerModel) ||
                    towerModel == null ||
                    !_modelMotions.TryGetValue(towerModel, out var motion) ||
                    motion.TowerActionRig == null)
                {
                    continue;
                }

                var dt = motion.LastTowerTrackSimTime > 0d
                    ? Mathf.Max(0f, (float)(smoothNow - motion.LastTowerTrackSimTime))
                    : 0.016f;
                if (_paused || _showStory)
                {
                    dt = 0f;
                }
                motion.LastTowerTrackSimTime = smoothNow;

                var sitePos = _level.BuildSites[tower.SiteIndex];
                var range = _battle.GetEffectiveTowerStats(tower).Range;
                var rangeSq = range * range;
                PrototypeEnemyState bestEnemy = null;
                var bestProgress = -1f;

                for (var e = 0; e < enemies.Count; e++)
                {
                    var candidate = enemies[e];
                    if (!candidate.IsAlive)
                    {
                        continue;
                    }
                    if (tower.Kind == TowerArchetype.SuiHuo && candidate.Kind == EnemyArchetype.MoYa)
                    {
                        continue;
                    }

                    var enemyPt = EnemyVisualMapPoint(candidate);
                    var dx = enemyPt.X - sitePos.X;
                    var dy = (enemyPt.Y - sitePos.Y) * aspectY;
                    if ((dx * dx) + (dy * dy) <= rangeSq && candidate.PathProgress > bestProgress)
                    {
                        bestProgress = candidate.PathProgress;
                        bestEnemy = candidate;
                    }
                }

                if (bestEnemy != null)
                {
                    var targetWorld = ResolveEnemyVisualAnchor(
                        bestEnemy.Id,
                        WorldMapPoint(EnemyVisualMapPoint(bestEnemy), worldHeight3D));
                    motion.TowerActionRig.TrackTarget(targetWorld, dt);
                }
                else
                {
                    motion.TowerActionRig.TrackTarget(null, dt);
                }
            }
        }

        private void ProcessCombatEvents()
        {
            if (_battle == null || _battle.ConsumeCombatEvents(_combatEventBuffer) == 0)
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
            for (var eventIndex = 0; eventIndex < _combatEventBuffer.Count; eventIndex++)
            {
                var combatEvent = _combatEventBuffer[eventIndex];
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

                    case PrototypeCombatEventKind.SkyfireCast:
                        _soundscape?.Play(BattleSound.Skyfire, combatEvent.SourcePosition.X);
                        TriggerImpactShake(8.5f, 0.24f);
                        var skyfireWorldRadius = Mathf.Clamp(
                            combatEvent.SplashRadius * ModelFieldWorldWidth * 0.48f, 0.86f, 1.50f);
                        _combatFeedback?.SpawnSkyfireStrike(sourceFallback, skyfireWorldRadius);
                        break;

                    case PrototypeCombatEventKind.MilitiaSummoned:
                        _soundscape?.Play(BattleSound.Militia, combatEvent.SourcePosition.X);
                        _combatFeedback?.SpawnMilitiaSummon(sourceFallback);
                        break;

                    case PrototypeCombatEventKind.TowerSkillTriggered:
                        PresentTowerSkillTriggered(combatEvent, sourceFallback, targetFallback, now);
                        break;

                    case PrototypeCombatEventKind.LandmarkTriggered:
                        PresentLandmarkTriggered(combatEvent, sourceFallback);
                        break;

                    case PrototypeCombatEventKind.BossSkillTriggered:
                        PresentBossSkillTriggered(combatEvent, sourceFallback);
                        break;
                }
            }
        }


        private void PresentBossSkillTriggered(PrototypeCombatEvent combatEvent, Vector3 bossWorld)
        {
            var isEnrage = combatEvent.TowerSiteIndex == PrototypeBattle.BossEnrageEventSiteTag;
            if (isEnrage)
            {
                _soundscape?.Play(BattleSound.Skyfire, combatEvent.SourcePosition.X);
                TriggerImpactShake(7.6f, 0.24f);
                _combatFeedback?.SpawnImpact(bossWorld, new Color(1.00f, 0.30f, 0.14f, 0.96f), 1.28f, true);
                EnqueuePopup(BattlefieldPopupCue.AtMap(
                    new NormalizedPoint(combatEvent.SourcePosition.X, Mathf.Clamp(combatEvent.SourcePosition.Y - 0.055f, 0.08f, 0.92f)),
                    "九尾怒焰 · 狂暴召鸦！",
                    BattlefieldPopupStyle.SkillBanner));
                ShowNotice("警告：「讹火九尾」半血觉醒【九尾怒焰】，移速激增并召唤双路墨鸦护驾！");
            }
            else
            {
                _soundscape?.Play(BattleSound.Spell, combatEvent.SourcePosition.X);
                TriggerImpactShake(4.2f, 0.16f);
                _combatFeedback?.SpawnImpact(bossWorld, new Color(0.95f, 0.42f, 0.22f, 0.92f), 1.02f, false);
                EnqueuePopup(BattlefieldPopupCue.AtMap(
                    new NormalizedPoint(combatEvent.SourcePosition.X, Mathf.Clamp(combatEvent.SourcePosition.Y - 0.050f, 0.08f, 0.92f)),
                    "浊墨狐火障",
                    BattlefieldPopupStyle.SkillBanner));
            }
        }

        private void PresentLandmarkTriggered(PrototypeCombatEvent combatEvent, Vector3 landmarkWorld)
        {
            var lmIdx = combatEvent.TowerSiteIndex;
            BattlefieldLandmarkKind kind = BattlefieldLandmarkKind.BellPavilion;
            if (_level != null && _level.Landmarks != null && lmIdx >= 0 && lmIdx < _level.Landmarks.Count &&
                _level.Landmarks[lmIdx] != null)
            {
                kind = _level.Landmarks[lmIdx].Kind;
            }

            TriggerImpactShake(4.2f, 0.16f);
            switch (kind)
            {
                case BattlefieldLandmarkKind.BellPavilion:
                    _soundscape?.Play(BattleSound.ArmorBreak, combatEvent.SourcePosition.X);
                    _combatFeedback?.SpawnImpact(landmarkWorld, new Color(0.98f, 0.80f, 0.28f, 0.94f), 1.08f, true);
                    break;
                case BattlefieldLandmarkKind.SignalBeacon:
                    _soundscape?.Play(BattleSound.Fire, combatEvent.SourcePosition.X);
                    _combatFeedback?.SpawnImpact(landmarkWorld, new Color(1.00f, 0.46f, 0.12f, 0.94f), 0.96f, true);
                    break;
                case BattlefieldLandmarkKind.MiguSacredTree:
                    _soundscape?.Play(BattleSound.Spell, combatEvent.SourcePosition.X);
                    _combatFeedback?.SpawnImpact(landmarkWorld, new Color(0.96f, 0.82f, 0.26f, 0.94f), 1.08f, false);
                    break;
                case BattlefieldLandmarkKind.ZhaoyaoRuneStele:
                    _soundscape?.Play(BattleSound.ArmorBreak, combatEvent.SourcePosition.X);
                    _combatFeedback?.SpawnImpact(landmarkWorld, new Color(0.26f, 0.92f, 0.84f, 0.94f), 1.02f, true);
                    break;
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
            TriggerImpactShake(3.0f, 0.13f);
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
                    ApplyGuardHitVisual(combatEvent, guardTarget);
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
            if (!combatEvent.TowerKind.HasValue && !ExperienceSettings.ReducedMotion)
            {
                var clashPoint = combatEvent.SourceEntityId.IsValid
                    ? Vector3.Lerp(ResolveGuardVisualAnchor(combatEvent.SourceEntityId, target), target, 0.52f)
                    : target;
                _combatFeedback?.SpawnMeleeClash(clashPoint, false);
            }

            var enemyState = _battle?.FindEnemyById(combatEvent.TargetEntityId);
            if (enemyState != null && enemyState.IsAlive && enemyState.BaseArmor > 0)
            {
                var sunder = enemyState.IsArmorSundered;
                if (sunder ? _armorBreakPoppedEnemies.Add(enemyState.Id)
                    : combatEvent.TowerKind == TowerArchetype.SiLing && enemyState.HasArmorPierceMark &&
                      _armorPiercePoppedEnemies.Add(enemyState.Id))
                {
                    if (sunder) _soundscape?.Play(BattleSound.ArmorBreak, combatEvent.TargetPosition.X);
                    var vp = GetEnemyHealthViewportPoint(enemyState);
                    EnqueuePopup(BattlefieldPopupCue.AtViewport(
                        new Vector2(vp.x, vp.y + 0.022f),
                        sunder ? "碎甲" : "穿甲",
                        BattlefieldPopupStyle.ArmorBreak));
                }
            }
        }

        private void ApplyEnemyDeathVisual(PrototypeCombatEvent combatEvent, Vector3 target)
        {
            _soundscape?.Play(BattleSound.Death, combatEvent.TargetPosition.X);
            var enemyState = _battle?.FindEnemyById(combatEvent.TargetEntityId);
            if (enemyState != null)
            {
                var def = Balance.GetEnemyDefinition(enemyState.Kind);
                if (def.Bounty > 0)
                {
                    var vp = GetEnemyHealthViewportPoint(enemyState);
                    EnqueuePopup(BattlefieldPopupCue.AtViewport(
                        new Vector2(vp.x, vp.y + 0.012f),
                        $"+{def.Bounty} 灵材",
                        BattlefieldPopupStyle.BountyGold));
                }
            }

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

        private void ApplyGuardHitVisual(PrototypeCombatEvent combatEvent, Vector3 target)
        {
            var guardId = combatEvent.TargetEntityId;
            if (TryGetGuardMotion(guardId, out var hitGuard))
            {
                hitGuard.HitAnimationUntil = _visualSimulationTime + 0.16d;
            }
            var clashPoint = combatEvent.SourceEntityId.IsValid
                ? Vector3.Lerp(ResolveEnemyVisualAnchor(combatEvent.SourceEntityId, target), target, 0.52f)
                : target;
            _combatFeedback?.SpawnBodyImpact(clashPoint, new Color(1f, 0.72f, 0.38f, 0.94f), 0.30f);
            if (!ExperienceSettings.ReducedMotion)
            {
                _combatFeedback?.SpawnMeleeClash(clashPoint, true);
            }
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

                if (guards[index].SiteIndex < 0)
                {
                    return;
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
                        new Color(1f, 0.78f, 0.24f, 0.98f), duration, 0.19f, 0.15f, targetTransform);
                    break;
                case TowerArchetype.SuiHuo:
                    _combatFeedback.SpawnProjectile(source, target,
                        CombatFeedbackLayer.ProjectileStyle.Orb,
                        new Color(1f, 0.30f, 0.06f, 0.96f), duration, 0.78f, 0.24f, targetTransform);
                    if (!ExperienceSettings.ReducedMotion)
                    {
                        _combatFeedback.SpawnCannonMuzzleSmoke(source);
                    }
                    break;
                case TowerArchetype.SiLing:
                    _combatFeedback.SpawnProjectile(source, target,
                        CombatFeedbackLayer.ProjectileStyle.Arcane,
                        new Color(0.22f, 0.92f, 1f, 0.94f), duration, 0.34f, 0.20f, targetTransform);
                    if (!ExperienceSettings.ReducedMotion)
                    {
                        _combatFeedback.SpawnArcaneCastPulse(source);
                    }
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
            _desiredEnemyIds.Clear();
            var enemies = _battle.Enemies;
            for (var enemyIndex = 0; enemyIndex < enemies.Count; enemyIndex++)
            {
                var enemy = enemies[enemyIndex];
                if (!enemy.IsAlive && !_combatTimeline.HasPendingTarget(enemy.Id))
                {
                    continue;
                }

                _desiredEnemyIds.Add(enemy.Id);
                var prefabName = EnemyModelPrefabName(enemy.Kind);
                var prefab = PreferGameplaySprites ? null : LoadTowerModel(prefabName);
                var expectedName = prefab != null
                    ? prefabName
                    : "Portrait_" + EnemyPortraitName(enemy.Kind);
                if (_enemyModels.TryGetValue(enemy.Id, out var existing) && existing != null &&
                    existing.name == expectedName)
                {
                    UpdateEnemyModelTransform(existing, enemy, worldHeight3D);
                    if (enemy.IsBoss && _modelMotions.TryGetValue(existing, out var bossMotion))
                    {
                        bossMotion.EnemySprite?.SetBossEnraged(enemy.IsBossEnraged);
                    }
                    continue;
                }

                if (existing != null)
                {
                    UnregisterModelMotion(existing);
                    DestroyGeneratedObject(existing);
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
                RegisterModelMotion(instance, true, enemy.Id.Value, null, enemy.Kind);
                UpdateEnemyFacing(instance, enemy);
                _enemyModels[enemy.Id] = instance;
            }

            _staleEnemyIds.Clear();
            foreach (var pair in _enemyModels)
            {
                if (!_desiredEnemyIds.Contains(pair.Key))
                {
                    if (pair.Value != null && _modelMotions.TryGetValue(pair.Value, out var motion) &&
                        (motion.VisualRetainUntil > _visualSimulationTime ||
                         (motion.IsDying &&
                          _visualSimulationTime - motion.DeathAnimationStartTime < UnitDeathAnimationDuration)))
                    {
                        continue;
                    }
                    _staleEnemyIds.Add(pair.Key);
                }
            }
            for (var staleIdx = 0; staleIdx < _staleEnemyIds.Count; staleIdx++)
            {
                var enemyId = _staleEnemyIds[staleIdx];
                UnregisterModelMotion(_enemyModels[enemyId]);
                DestroyGeneratedObject(_enemyModels[enemyId]);
                _enemyModels.Remove(enemyId);
            }
        }

        /// <summary>
        /// Keeps barracks guards in their own stable object set. A dead guard is hidden but
        /// retained for respawn; only selling its barracks removes the object from this set.
        /// </summary>
        private void SyncGuardModels(float worldHeight3D)
        {
            _desiredGuardIds.Clear();
            var guards = _battle.Guards;
            for (var guardIndex = 0; guardIndex < guards.Count; guardIndex++)
            {
                var guard = guards[guardIndex];
                _desiredGuardIds.Add(guard.Id);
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
                    ResolveBarracksTierAndSpecialization(guard.SiteIndex, out var guardTier, out var guardSpec);
                    var desiredGuardScale = guard.IsSummonedMilitia
                        ? 0.55f
                        : (guardTier >= 4
                            ? (guardSpec == TowerSpecializationBranch.BranchA ? 0.63f : 0.62f)
                            : (guardTier == 3 ? 0.60f : guardTier == 2 ? 0.57f : 0.55f));
                    motion.BaseLocalScale = Vector3.one * desiredGuardScale;
                    motion.GuardSprite?.SetVisualTier(guardTier, guard.IsSummonedMilitia, guardSpec);

                    if (motion.GuardIsEngaged != guard.IsEngaged)
                    {
                        var newlyEngaged = !motion.GuardIsEngaged && guard.IsEngaged;
                        motion.GuardIsEngaged = guard.IsEngaged;
                        motion.AnimationStartTime = _visualSimulationTime;
                        ResetGuardParts(motion);
                        if (newlyEngaged && !_paused && !_showStory && _visualSimulationTime > 0.05d)
                        {
                            motion.GuardInterceptUntil = _visualSimulationTime + 0.22d;
                            if (!ExperienceSettings.ReducedMotion && model.activeSelf)
                            {
                                _combatFeedback?.SpawnFootstepDust(model.transform.position, 0.16f);
                            }
                        }
                    }
                }

                if (guard.IsAlive)
                {
                    var respawningFromHidden = !model.activeSelf;
                    if (motion != null && motion.IsDying)
                    {
                        motion.IsDying = false;
                        motion.DeathAnimationStartTime = -10d;
                        motion.HitAnimationUntil = -10d;
                        ResetGuardParts(motion);
                    }

                    var visualMapPoint = GuardVisualMapPoint(guard);
                    if (motion != null)
                    {
                        if ((!motion.GuardHasVisualMapPoint || respawningFromHidden) && guard.IsSummonedMilitia)
                        {
                            motion.SpawnAnimationStartTime = CurrentSmoothSimulationTime();
                        }

                        motion.GuardHasVisualMapPoint = true;
                        motion.GuardVisualMapPos = visualMapPoint;
                        motion.GuardMarchDeltaX = guard.Position.X - guard.PreviousPosition.X;
                        motion.IsVisuallyMarching = !guard.IsEngaged && !guard.Position.Equals(guard.PreviousPosition);
                    }
                    var nextPosition = WorldMapPoint(visualMapPoint, worldHeight3D);
                    if (motion != null && (nextPosition - model.transform.position).sqrMagnitude > 0.000001f)
                    {
                        motion.GuardMovingUntil = _visualSimulationTime + 0.08d;
                    }

                    model.transform.position = nextPosition;
                    if (motion != null && motion.IsVisuallyMarching && !_paused && !_showStory &&
                        !ExperienceSettings.ReducedMotion && _visualSimulationTime >= motion.NextFootstepDustTime)
                    {
                        motion.NextFootstepDustTime = _visualSimulationTime + 0.24d;
                        _combatFeedback?.SpawnFootstepDust(nextPosition, 0.12f);
                    }

                    FaceModelCamera(model);
                    UpdateGuardFacing(model, guard);
                    if (respawningFromHidden)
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

            _staleGuardIds.Clear();
            foreach (var pair in _guardModels)
            {
                if (!_desiredGuardIds.Contains(pair.Key))
                {
                    if (pair.Value != null && _modelMotions.TryGetValue(pair.Value, out var dyingGuardMotion) &&
                        (dyingGuardMotion.VisualRetainUntil > _visualSimulationTime ||
                         (dyingGuardMotion.IsDying &&
                          _visualSimulationTime - dyingGuardMotion.DeathAnimationStartTime < UnitDeathAnimationDuration)))
                    {
                        continue;
                    }

                    _staleGuardIds.Add(pair.Key);
                }
            }

            for (var staleIdx = 0; staleIdx < _staleGuardIds.Count; staleIdx++)
            {
                var guardId = _staleGuardIds[staleIdx];
                UnregisterModelMotion(_guardModels[guardId]);
                DestroyGeneratedObject(_guardModels[guardId]);
                _guardModels.Remove(guardId);
            }
        }

        private int ResolveBarracksLevel(int siteIndex)
        {
            ResolveBarracksTierAndSpecialization(siteIndex, out var tier, out _);
            return tier;
        }

        private void ResolveBarracksTierAndSpecialization(
            int siteIndex,
            out int level,
            out TowerSpecializationBranch specialization)
        {
            level = 1;
            specialization = TowerSpecializationBranch.None;
            if (_battle == null || siteIndex < 0)
            {
                return;
            }

            var towers = _battle.Towers;
            for (var i = 0; i < towers.Count; i++)
            {
                if (towers[i].SiteIndex == siteIndex)
                {
                    level = Mathf.Clamp(towers[i].Level, 1, 4);
                    specialization = towers[i].Specialization;
                    return;
                }
            }
        }

        private void PresentTowerSkillTriggered(
            PrototypeCombatEvent combatEvent,
            Vector3 sourceFallback,
            Vector3 targetFallback,
            float now)
        {
            if (combatEvent.TowerSiteIndex >= 0)
            {
                TriggerTowerAttack(combatEvent, now);
            }

            var source = combatEvent.TowerSiteIndex >= 0
                ? ResolveTowerVisualAnchor(combatEvent.TowerSiteIndex, sourceFallback)
                : sourceFallback;
            var target = combatEvent.TargetEntityId.IsValid
                ? ResolveEnemyVisualAnchor(combatEvent.TargetEntityId, targetFallback)
                : targetFallback;

            string bannerLabel = null;
            switch (combatEvent.TowerSkillKind)
            {
                case TowerSpecializationSkillKind.NetSnare:
                    bannerLabel = "天罗缚足";
                    _soundscape?.Play(BattleSound.Arrow, combatEvent.SourcePosition.X);
                    _combatFeedback?.SpawnProjectile(source, target,
                        CombatFeedbackLayer.ProjectileStyle.Orb,
                        new Color(1.00f, 0.84f, 0.26f, 0.96f), 0.22f, 0.36f, 0.22f);
                    _combatFeedback?.SpawnImpact(targetFallback, new Color(1.00f, 0.82f, 0.24f, 0.94f), 0.72f, false);
                    break;

                case TowerSpecializationSkillKind.SunPiercerBolt:
                    bannerLabel = "贯日神矢";
                    _soundscape?.Play(BattleSound.ArmorBreak, combatEvent.SourcePosition.X);
                    TriggerImpactShake(3.8f, 0.14f);
                    _combatFeedback?.SpawnProjectile(source, target,
                        CombatFeedbackLayer.ProjectileStyle.Bolt,
                        new Color(1.00f, 0.48f, 0.12f, 0.98f), 0.16f, 0.10f, 0.28f);
                    _combatFeedback?.SpawnImpact(targetFallback, new Color(1.00f, 0.56f, 0.16f, 0.95f), 0.68f, true);
                    break;

                case TowerSpecializationSkillKind.BlazingMire:
                    bannerLabel = "流火焚原";
                    _soundscape?.Play(BattleSound.Skyfire, combatEvent.SourcePosition.X);
                    TriggerImpactShake(4.8f, 0.17f);
                    _combatFeedback?.SpawnProjectile(source, target,
                        CombatFeedbackLayer.ProjectileStyle.Orb,
                        new Color(1.00f, 0.26f, 0.05f, 0.98f), 0.30f, 0.85f, 0.30f);
                    _combatFeedback?.SpawnImpact(targetFallback, new Color(1.00f, 0.30f, 0.06f, 0.96f), 0.96f, true);
                    break;

                case TowerSpecializationSkillKind.ThunderQuake:
                    bannerLabel = "雷霆震地";
                    _soundscape?.Play(BattleSound.Fire, combatEvent.SourcePosition.X);
                    TriggerImpactShake(6.2f, 0.20f);
                    _combatFeedback?.SpawnProjectile(source, target,
                        CombatFeedbackLayer.ProjectileStyle.Orb,
                        new Color(0.96f, 0.72f, 0.20f, 0.98f), 0.28f, 0.72f, 0.28f);
                    _combatFeedback?.SpawnImpact(targetFallback, new Color(0.98f, 0.78f, 0.24f, 0.96f), 0.92f, true);
                    break;

                case TowerSpecializationSkillKind.ArcaneChain:
                    bannerLabel = "九霄雷链";
                    _soundscape?.Play(BattleSound.Spell, combatEvent.SourcePosition.X);
                    _combatFeedback?.SpawnProjectile(source, target,
                        CombatFeedbackLayer.ProjectileStyle.Arcane,
                        new Color(0.20f, 0.96f, 1.00f, 0.98f), 0.15f, 0.14f, 0.26f);
                    _combatFeedback?.SpawnImpact(targetFallback, new Color(0.22f, 0.92f, 1.00f, 0.95f), 0.82f, true);
                    break;

                case TowerSpecializationSkillKind.ChronoVortex:
                    bannerLabel = "归墟回风";
                    _soundscape?.Play(BattleSound.Spell, combatEvent.SourcePosition.X);
                    _combatFeedback?.SpawnProjectile(source, target,
                        CombatFeedbackLayer.ProjectileStyle.Arcane,
                        new Color(0.68f, 0.44f, 1.00f, 0.96f), 0.22f, 0.28f, 0.24f);
                    _combatFeedback?.SpawnImpact(targetFallback, new Color(0.64f, 0.42f, 1.00f, 0.94f), 0.86f, false);
                    break;

                case TowerSpecializationSkillKind.AegiswardDrum:
                    bannerLabel = "镇岳金钟";
                    _soundscape?.Play(BattleSound.Militia, combatEvent.TargetPosition.X);
                    _combatFeedback?.SpawnImpact(targetFallback, new Color(0.98f, 0.80f, 0.28f, 0.95f), 0.78f, false);
                    break;

                case TowerSpecializationSkillKind.FalconJavelinVolley:
                    bannerLabel = "惊鸿裂甲戟";
                    _soundscape?.Play(BattleSound.Arrow, combatEvent.SourcePosition.X);
                    _combatFeedback?.SpawnProjectile(sourceFallback + Vector3.up * 0.22f, target,
                        CombatFeedbackLayer.ProjectileStyle.Bolt,
                        new Color(0.24f, 0.90f, 0.84f, 0.98f), 0.18f, 0.26f, 0.21f);
                    _combatFeedback?.SpawnImpact(targetFallback, new Color(0.24f, 0.88f, 0.82f, 0.92f), 0.56f, false);
                    break;
            }

            if (!string.IsNullOrEmpty(bannerLabel))
            {
                var popupAnchor = new NormalizedPoint(
                    Mathf.Clamp(combatEvent.SourcePosition.X, 0.08f, 0.92f),
                    Mathf.Clamp(combatEvent.SourcePosition.Y - 0.055f, 0.10f, 0.90f));
                EnqueuePopup(BattlefieldPopupCue.AtMap(
                    popupAnchor,
                    $"「{bannerLabel}」",
                    BattlefieldPopupStyle.SkillBanner));
            }
        }

        private void UpdateEnemyModelTransform(GameObject model, PrototypeEnemyState enemy, float worldHeight3D)
        {
            var position = WorldMapPoint(EnemyVisualMapPoint(enemy), worldHeight3D);
            if (_modelMotions.TryGetValue(model, out var motion))
            {
                if ((position - model.transform.position).sqrMagnitude > 0.00000004f)
                {
                    motion.EnemyMovingUntil = _visualSimulationTime + 0.10d;
                }
                var blockedByGuard = IsEnemyBlockedByLivingGuard(enemy.Id);
                motion.EnemyIsEngaged = enemy.IsAlive && blockedByGuard;
                motion.EnemyIsAdvancing = !_paused && !_showStory && _battle != null &&
                                          _battle.Outcome == PrototypeBattleOutcome.InProgress &&
                                          enemy.IsAlive && !enemy.IsStunned && !blockedByGuard;
            }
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
            TowerArchetype? towerKind = null, EnemyArchetype? enemyKind = null)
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
                    if (!towerActionRig.UsesPaintedCrew && !towerActionRig.UsesArchitecturalMechanism)
                    {
                        var baseArt = Resources.Load<Sprite>("Art/Production/tower_" +
                            TowerPortraitName(towerKind.Value, 1).Substring("sprite_tower_".Length) + "_base");
                        if (baseArt != null)
                        {
                            towerActionRig.AlignToBaseArt(baseArt.pivot.y / baseArt.rect.height);
                        }
                    }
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
                ShadowBaseScale = shadow != null ? shadow.localScale : Vector3.one,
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
                EnemyKind = enemyKind,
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
                ShadowBaseScale = shadow != null ? shadow.localScale : Vector3.one,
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
            if (state.IsVisuallyMarching && Mathf.Abs(state.GuardMarchDeltaX) > 0.0002f)
            {
                deltaX = state.GuardMarchDeltaX;
            }
            else if (guard.IsEngaged)
            {
                var target = FindEnemyState(guard.TargetEnemyId);
                var targetPoint = target != null ? EnemyVisualMapPoint(target) : guard.Position;
                var selfPoint = state.GuardHasVisualMapPoint ? state.GuardVisualMapPos : GuardVisualMapPoint(guard);
                deltaX = targetPoint.X - selfPoint.X;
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
                var isRunning = state.IsVisuallyMarching ||
                                (!state.GuardIsEngaged && now < state.GuardMovingUntil);
                var effectiveAttackAge = state.IsVisuallyMarching
                    ? 10f
                    : (now - (float)state.AttackAnimationStartTime);
                state.GuardSprite.Sample(now + state.Phase,
                    effectiveAttackAge,
                    isRunning,
                    Mathf.Max(0f, (float)state.HitAnimationUntil - now),
                    state.IsDying, now - (float)state.DeathAnimationStartTime,
                    UnitDeathAnimationDuration,
                    engaged: state.GuardIsEngaged && !isRunning);

                var spawnAge = now - (float)state.SpawnAnimationStartTime;
                if (spawnAge >= 0f && spawnAge < 0.26f && !ExperienceSettings.ReducedMotion)
                {
                    EvaluateElasticPop(spawnAge, 0.26f, out var popSx, out var popSy);
                    var guardScale = state.GuardVisualBaseScale;
                    guardScale.x = Mathf.Abs(guardScale.x) * popSx * state.FacingSign;
                    guardScale.y *= popSy;
                    state.GuardVisual.localScale = guardScale;
                }
                else
                {
                    var guardScale = state.GuardVisualBaseScale;
                    guardScale.x = Mathf.Abs(guardScale.x) * state.FacingSign;
                    state.GuardVisual.localScale = guardScale;
                }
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
                    DestroyGeneratedObject(motion.PortraitMesh);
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
            _staleMotionKeys.Clear();
            foreach (var pair in _modelMotions)
            {
                var model = pair.Key;
                var state = pair.Value;
                if (model == null)
                {
                    state.TowerActionRig?.Dispose();
                    if (state.IsPortrait && state.PortraitMesh != null)
                    {
                        DestroyGeneratedObject(state.PortraitMesh);
                        state.PortraitMesh = null;
                    }
                    _staleMotionKeys.Add(model);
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
                        AnimateGuardMotion(state, (float)CurrentSmoothSimulationTime());
                    }
                    continue;
                }

                state.TowerActionRig?.Tick((float)CurrentSmoothSimulationTime());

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
                            var smoothNow = (float)CurrentSmoothSimulationTime();
                            var movingNow = state.EnemyIsAdvancing || state.EnemyMovingUntil > _visualSimulationTime;
                            state.EnemySprite.Sample(smoothNow + state.Phase,
                                smoothNow - (float)state.AttackAnimationStartTime,
                                movingNow,
                                (float)(state.HitAnimationUntil - _visualSimulationTime),
                                state.IsDying, smoothNow - (float)state.DeathAnimationStartTime,
                                UnitDeathAnimationDuration,
                                engaged: state.EnemyIsEngaged && !movingNow);

                            if (state.Shadow != null)
                            {
                                if (state.EnemyKind == EnemyArchetype.MoYa && !state.IsDying)
                                {
                                    var wingLift = 0.5f + 0.5f * Mathf.Sin((smoothNow + state.Phase) * 7.2f);
                                    var shadowScale = Mathf.Lerp(1.04f, 0.84f, wingLift);
                                    state.Shadow.localScale = new Vector3(
                                        state.ShadowBaseScale.x * shadowScale,
                                        state.ShadowBaseScale.y,
                                        state.ShadowBaseScale.z * shadowScale);
                                }
                                else
                                {
                                    state.Shadow.localScale = state.ShadowBaseScale;
                                }
                            }

                            if (state.EnemyKind == EnemyArchetype.JiaXiao && movingNow && !state.IsDying &&
                                !_paused && !_showStory && !ExperienceSettings.ReducedMotion &&
                                _visualSimulationTime > 0.20d &&
                                _visualSimulationTime >= state.NextFootstepDustTime)
                            {
                                state.NextFootstepDustTime = _visualSimulationTime + 0.44d;
                                _combatFeedback?.SpawnFootstepDust(model.transform.position, 0.17f);
                            }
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

            for (var staleIdx = 0; staleIdx < _staleMotionKeys.Count; staleIdx++)
            {
                _modelMotions.Remove(_staleMotionKeys[staleIdx]);
            }
        }

        private double CurrentSmoothSimulationTime()
        {
            var subTickSeconds = !_paused && !_showStory && _battle != null &&
                                 _battle.Outcome == PrototypeBattleOutcome.InProgress
                ? _battleClock.InterpolationAlpha * TickSeconds
                : 0f;
            var raw = _visualSimulationTime + subTickSeconds;
            if (_visualSimulationTime + (TickSeconds * 1.5d) < _maxSmoothSimulationTime)
            {
                _maxSmoothSimulationTime = raw;
            }
            else if (raw > _maxSmoothSimulationTime)
            {
                _maxSmoothSimulationTime = raw;
            }

            return _maxSmoothSimulationTime;
        }

        private static void EvaluateElasticPop(float age, float duration, out float scaleX, out float scaleY)
        {
            var t = Mathf.Clamp01(age / Mathf.Max(0.05f, duration));
            if (t < 0.42f)
            {
                var p = t / 0.42f;
                var eased = 1f - ((1f - p) * (1f - p));
                scaleX = Mathf.Lerp(1.24f, 0.90f, eased);
                scaleY = Mathf.Lerp(0.28f, 1.15f, eased);
            }
            else if (t < 0.72f)
            {
                var p = (t - 0.42f) / 0.30f;
                var eased = p * p * (3f - (2f * p));
                scaleX = Mathf.Lerp(0.90f, 1.05f, eased);
                scaleY = Mathf.Lerp(1.15f, 0.95f, eased);
            }
            else
            {
                var p = (t - 0.72f) / 0.28f;
                var eased = p * p * (3f - (2f * p));
                scaleX = Mathf.Lerp(1.05f, 1f, eased);
                scaleY = Mathf.Lerp(0.95f, 1f, eased);
            }
        }

        private void AnimateTowerCardMotion(ModelMotionState state, float smoothNow)
        {
            if (state?.PortraitVisual == null || !state.TowerKind.HasValue)
            {
                return;
            }

            var sx = 1f;
            var sy = 1f;
            if (!ExperienceSettings.ReducedMotion)
            {
                var popAge = smoothNow - (float)state.SpawnAnimationStartTime;
                if (popAge >= 0f && popAge < 0.34f)
                {
                    EvaluateElasticPop(popAge, 0.34f, out sx, out sy);
                }

                var kind = state.TowerKind.Value;
                var duration = CombatVisualTimeline.AttackDuration(kind);
                var attackElapsed = smoothNow - (float)state.AttackAnimationStartTime;
                if (attackElapsed >= 0f && attackElapsed < duration && duration > 0.01f)
                {
                    var relPhase = CombatVisualTimeline.ReleasePhase(kind);
                    var phase = attackElapsed / duration;
                    if (phase < relPhase)
                    {
                        // Phase 1: Anticipation wind-up (coiling before release)
                        var windup = Mathf.Sin((phase / Mathf.Max(0.01f, relPhase)) * Mathf.PI * 0.5f);
                        switch (kind)
                        {
                            case TowerArchetype.SuiHuo:
                                sx *= 1f + (0.044f * windup);
                                sy *= 1f - (0.054f * windup);
                                break;
                            case TowerArchetype.JiNu:
                                sx *= 1f - (0.024f * windup);
                                sy *= 1f + (0.030f * windup);
                                break;
                            case TowerArchetype.SiLing:
                                sx *= 1f - (0.028f * windup);
                                sy *= 1f + (0.042f * windup);
                                break;
                            case TowerArchetype.SheBing:
                                sx *= 1f + (0.018f * windup);
                                sy *= 1f - (0.022f * windup);
                                break;
                        }
                    }
                    else
                    {
                        // Phases 2 & 3: Explosive release kick -> damped spring settle
                        var postT = (phase - relPhase) / Mathf.Max(0.01f, 1f - relPhase);
                        var kick = Mathf.Exp(-3.4f * postT) * Mathf.Sin(postT * Mathf.PI * 1.45f);
                        switch (kind)
                        {
                            case TowerArchetype.SuiHuo:
                                sx *= 1f - (0.056f * kick);
                                sy *= 1f + (0.074f * kick);
                                break;
                            case TowerArchetype.JiNu:
                                sx *= 1f + (0.036f * kick);
                                sy *= 1f - (0.034f * kick);
                                break;
                            case TowerArchetype.SiLing:
                                sx *= 1f + (0.038f * kick);
                                sy *= 1f - (0.032f * kick);
                                break;
                            case TowerArchetype.SheBing:
                                sx *= 1f + (0.028f * kick);
                                sy *= 1f + (0.024f * kick);
                                break;
                        }
                    }
                }
                else
                {
                    // Gentle idle architectural life (furnace bellows breathing / mystic spire resonance)
                    var breath = Mathf.Sin((smoothNow + state.Phase * 4f) * 2.6f);
                    if (kind == TowerArchetype.SuiHuo)
                    {
                        sx *= 1f + 0.009f * breath;
                        sy *= 1f - 0.009f * breath;
                    }
                    else if (kind == TowerArchetype.SiLing)
                    {
                        sx *= 1f - 0.007f * breath;
                        sy *= 1f + 0.008f * breath;
                    }
                }
            }

            var baseScale = state.PortraitVisualBaseScale;
            var basePos = state.PortraitVisualBasePosition;
            state.PortraitVisual.localScale = new Vector3(
                Mathf.Abs(baseScale.x) * sx * state.FacingSign,
                baseScale.y * sy,
                baseScale.z);
            // Lock the painted stone-pad center at board local y = 0 regardless of vertical squash/stretch.
            state.PortraitVisual.localPosition = new Vector3(basePos.x, basePos.y * sy, basePos.z);

            state.TowerActionRig?.SetElasticScale(sx, sy);

            var parent = state.PortraitVisual.parent;
            var occluder = parent != null ? parent.Find("FrontOccluder") : null;
            if (occluder != null)
            {
                occluder.localScale = state.PortraitVisual.localScale;
                occluder.localPosition = state.PortraitVisual.localPosition;
            }
        }

        private void AnimatePortraitCombatState(ModelMotionState state, float now, bool attacking)
        {
            if (state?.PortraitVisual == null)
            {
                return;
            }

            state.PortraitVisual.localPosition = state.PortraitVisualBasePosition;
            if (!state.IsEnemy)
            {
                AnimateTowerCardMotion(state, (float)CurrentSmoothSimulationTime());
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
                PrototypeGuardState focusGuard = null;
                var counterActive = state.CounterattackTarget.IsValid &&
                                    _visualSimulationTime - state.AttackAnimationStartTime < EnemyAttackAnimationDuration;
                var guards = _battle.Guards;
                for (var g = 0; g < guards.Count; g++)
                {
                    var candidate = guards[g];
                    if (!candidate.IsAlive) continue;
                    if (counterActive && candidate.Id.Equals(state.CounterattackTarget))
                    {
                        focusGuard = candidate;
                        break;
                    }
                    if (focusGuard == null && candidate.IsEngaged && candidate.TargetEnemyId.Equals(enemy.Id))
                    {
                        focusGuard = candidate;
                    }
                }
                if (focusGuard != null)
                {
                    var guardPoint = GuardVisualMapPoint(focusGuard);
                    deltaX = guardPoint.X - EnemyVisualMapPoint(enemy).X;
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

        private bool IsEnemyBlockedByLivingGuard(EntityId enemyId)
        {
            if (_battle == null) return false;
            var guards = _battle.Guards;
            for (var i = 0; i < guards.Count; i++)
            {
                if (guards[i].IsAlive && guards[i].TargetEnemyId.Equals(enemyId))
                {
                    return true;
                }
            }

            return false;
        }

        private NormalizedPoint EnemyVisualMapPoint(PrototypeEnemyState enemy)
        {
            var visualProgress = enemy.PathProgress;
            if (!_paused && !_showStory && _battle != null &&
                _battle.Outcome == PrototypeBattleOutcome.InProgress &&
                enemy.IsAlive && !enemy.IsStunned && !IsEnemyBlockedByLivingGuard(enemy.Id))
            {
                var metricLen = _pathLengths != null && enemy.PathIndex >= 0 && enemy.PathIndex < _pathLengths.Length
                    ? Mathf.Max(0.01f, _pathLengths[enemy.PathIndex] * (9f / 16f))
                    : 1f;
                var speedMult = (enemy.IsSlowed ? enemy.ActiveSlowMultiplier : 1f) * (enemy.IsBossEnraged ? 1.18f : 1f);
                var effectiveSpeed = Balance.GetEnemyDefinition(enemy.Kind).SpeedPerTick * speedMult;
                var subTickDelta = (_battleClock.InterpolationAlpha * effectiveSpeed) / metricLen;
                visualProgress = Mathf.Clamp01(visualProgress + subTickDelta);
            }

            var center = PathMapPoint(enemy.PathIndex, visualProgress);
            const float tangentSample = 0.006f;
            var before = PathMapPoint(enemy.PathIndex,
                Mathf.Max(0f, visualProgress - tangentSample));
            var after = PathMapPoint(enemy.PathIndex,
                Mathf.Min(1f, visualProgress + tangentSample));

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
            var lane = enemy.IsBoss ? 0 : ((int)(enemy.Id.Value % 3ul) - 1);
            return new NormalizedPoint(
                Mathf.Clamp01(center.X + normal.x * lane * laneSpacing),
                Mathf.Clamp01(center.Y + normal.y * lane * laneSpacing));
        }

        private NormalizedPoint GuardVisualMapPoint(PrototypeGuardState guard)
        {
            var alpha = _paused || _showStory ? 1f : (float)_battleClock.InterpolationAlpha;
            return new NormalizedPoint(
                Mathf.Lerp(guard.PreviousPosition.X, guard.Position.X, alpha),
                Mathf.Lerp(guard.PreviousPosition.Y, guard.Position.Y, alpha));
        }
        private PrototypeEnemyState FindEnemyState(ShanhaiTD.Core.EntityId id)
        {
            return _battle?.FindEnemyById(id);
        }

        private NormalizedPoint PathMapPoint(int pathIndex, float progress)
        {
            var point = PointAlongPath(pathIndex, progress, new Rect(0f, 0f, 1f, 1f));
            return new NormalizedPoint(Mathf.Clamp01(point.x), Mathf.Clamp01(point.y));
        }

        /// <summary>Builds a tower portrait billboard, or null when the art texture is missing.</summary>
        private GameObject CreateTowerBillboard(
            TowerArchetype kind,
            int level,
            TowerSpecializationBranch specialization,
            float worldHeight3D)
        {
            var portraitName = TowerPortraitName(kind, level);
            if (level >= 4 && specialization != TowerSpecializationBranch.None)
            {
                var specAtlas = Resources.Load<Texture2D>(PaintedTowerCrew.SpecializationResource);
                if (specAtlas != null)
                {
                    var paintedName = "Portrait_" + portraitName;
                    const float masterTowerWorldHeight = 1.54f;
                    var painted = CreatePortraitBillboard(specAtlas, masterTowerWorldHeight, paintedName, true);
                    painted.transform.SetParent(_modelRoot.transform, false);
                    var card = painted.transform.Find(paintedName + "_A");
                    card.name = paintedName + (specialization == TowerSpecializationBranch.BranchA ? "_L4A_A" : "_L4B_A");
                    card.localScale = Vector3.one;
                    card.localPosition = new Vector3(0f, -0.24f, 0f);
                    PaintedTowerCrew.BindSpecializationCard(card.GetComponent<MeshFilter>().sharedMesh, kind, specialization);
                    new GameObject("P9 Painted Base").transform.SetParent(painted.transform, false);
                    new GameObject("P25 Architectural Mechanism").transform.SetParent(painted.transform, false);
                    return painted;
                }
            }

            var paintedBase = Resources.Load<Texture2D>(PaintedTowerCrew.BaseResource);
            if (paintedBase != null)
            {
                var paintedName = "Portrait_" + portraitName;
                var towerWorldHeight = 1.36f + (Mathf.Clamp(level, 1, 3) - 1) * 0.06f;
                var painted = CreatePortraitBillboard(paintedBase, towerWorldHeight, paintedName, true);
                painted.transform.SetParent(_modelRoot.transform, false);
                var card = painted.transform.Find(paintedName + "_A");
                card.name = paintedName + "_L" + Mathf.Clamp(level, 1, 3) + "_A";
                card.localScale = Vector3.one;
                card.localPosition = new Vector3(0f, -0.24f, 0f);
                PaintedTowerCrew.BindBaseCard(card.GetComponent<MeshFilter>().sharedMesh, kind, Mathf.Clamp(level, 1, 3));
                new GameObject("P9 Painted Base").transform.SetParent(painted.transform, false);
                new GameObject("P25 Architectural Mechanism").transform.SetParent(painted.transform, false);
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
            if (kind == EnemyArchetype.MoKui)
            {
                var painted = Resources.Load<Texture2D>(PaintedEnemyAnimator.ResourcePath);
                if (painted != null)
                {
                    var inkBoard = CreatePortraitBillboard(painted, 0.53f, "Portrait_" + portraitName, false);
                    inkBoard.transform.SetParent(_modelRoot.transform, false);
                    var visual = FindPortraitVisual(inkBoard);
                    visual.localScale = Vector3.one;
                    visual.gameObject.AddComponent<PaintedEnemyAnimator>().Initialize(
                        visual.GetComponent<MeshFilter>().sharedMesh, visual.GetComponent<MeshRenderer>());
                    return inkBoard;
                }
            }
            else if (kind == EnemyArchetype.JiuWei)
            {
                var bossTex = Resources.Load<Texture2D>(PaintedEnemyAnimator.BossResourcePath);
                if (bossTex != null)
                {
                    var bossBoard = CreatePortraitBillboard(bossTex, 0.90f, "Portrait_" + portraitName, false);
                    bossBoard.transform.SetParent(_modelRoot.transform, false);
                    var visual = FindPortraitVisual(bossBoard);
                    visual.localScale = Vector3.one;
                    visual.gameObject.AddComponent<PaintedEnemyAnimator>().InitializeBoss(
                        visual.GetComponent<MeshFilter>().sharedMesh, visual.GetComponent<MeshRenderer>());
                    var shadow = bossBoard.transform.Find("Shadow_Portrait_" + portraitName);
                    if (shadow != null) shadow.localScale = new Vector3(1.38f, 1f, 0.56f);
                    return bossBoard;
                }
            }
            else
            {
                var speciesAtlas = Resources.Load<Texture2D>(PaintedEnemyAnimator.ShanhaiAtlasResourcePath);
                if (speciesAtlas != null)
                {
                    var speciesScale = kind switch
                    {
                        EnemyArchetype.JiaXiao => 0.68f,
                        EnemyArchetype.MoYa => 0.58f,
                        EnemyArchetype.JiYuan => 0.56f,
                        _ => 0.54f
                    };
                    var speciesBoard = CreatePortraitBillboard(speciesAtlas, speciesScale, "Portrait_" + portraitName, false);
                    speciesBoard.transform.SetParent(_modelRoot.transform, false);
                    var visual = FindPortraitVisual(speciesBoard);
                    visual.localScale = Vector3.one;
                    visual.gameObject.AddComponent<PaintedEnemyAnimator>().InitializeSpecies(
                        visual.GetComponent<MeshFilter>().sharedMesh, visual.GetComponent<MeshRenderer>(), kind);
                    return speciesBoard;
                }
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
                EnemyArchetype.JiaXiao => 0.76f,
                EnemyArchetype.MoYa => 0.63f,
                EnemyArchetype.MoKui => 0.57f,
                EnemyArchetype.JiYuan => 0.60f,
                EnemyArchetype.ShanZao => 0.59f,
                _ => 0.58f
            };
            var board = CreatePortraitBillboard(texture, height, "Portrait_" + portraitName, false);
            board.transform.SetParent(_modelRoot.transform, false);
            return board;
        }

        private GameObject CreateGuardModel(PrototypeGuardState guard)
        {
            var model = new GameObject("Guard_" + guard.Id.Value);
            model.transform.SetParent(_modelRoot.transform, false);
            ResolveBarracksTierAndSpecialization(guard.SiteIndex, out var initialTier, out var initialSpec);
            var guardScale = guard.IsSummonedMilitia
                ? 0.55f
                : (initialTier >= 4
                    ? (initialSpec == TowerSpecializationBranch.BranchA ? 0.63f : 0.62f)
                    : (initialTier == 3 ? 0.60f : initialTier == 2 ? 0.57f : 0.55f));
            model.transform.localScale = Vector3.one * guardScale;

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
            if (GuardMeshCache.TryGetValue(key, out var cached) && cached != null)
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
            var shadowRadius = includeStoneBase ? 0.33f : 0.25f;
            var shadowDepth = includeStoneBase ? 0.50f : 0.42f;
            var shadowAlpha = includeStoneBase ? 0.30f : 0.30f;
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
            if (!DiscMeshCache.TryGetValue(meshKey, out var mesh) || mesh == null)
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
            if (SolidMaterialCache.TryGetValue(name, out var cached) && cached != null)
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
            if (BillboardMaterialCache.TryGetValue(texture.name, out var cached) && cached != null)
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
                material.SetFloat("_Saturation", 0.98f);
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
            if (PortraitCache.TryGetValue(portraitName, out var cached) && cached != null)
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
            return kind == EnemyArchetype.JiuWei ? 0.78f : (kind == EnemyArchetype.JiaXiao ? 0.58f : 0.44f);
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
            {                if (_modelCamera != null && _modelCamera.targetTexture == _modelRt) _modelCamera.targetTexture = null; if (RenderTexture.active == _modelRt) RenderTexture.active = null;
                _modelRt.Release();
                DestroyGeneratedObject(_modelRt); _modelRt = null;
            }

            _modelRt = new RenderTexture(rtWidth, rtHeight, 16, RenderTextureFormat.ARGB32)
            {
                name = "Battle Model RT"
            }; _modelRt.hideFlags = HideFlags.DontSave;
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
                DestroyGeneratedObject(_modelGround.GetComponent<MeshFilter>().sharedMesh);
                DestroyGeneratedObject(_modelGround.GetComponent<MeshRenderer>().sharedMaterial);
            }
            if (_modelRt != null)
            {
                _modelRt.Release();
                DestroyGeneratedObject(_modelRt);
                _modelRt = null;
            }
            if (_modelRoot != null)
            {
                DestroyGeneratedObject(_modelRoot);
                _modelRoot = null;
            }
            _modelCamera = null;
            _modelLight = null;
            _modelGround = null;
        }

        /// <summary>
        /// Destroys runtime-instantiated Materials and Meshes held in static caches and drops
        /// strong references to Resources-owned textures/sprites/prefabs when leaving battle.
        /// </summary>
        public static void ReleaseStaticCaches()
        {
            foreach (var pair in BillboardMaterialCache)
            {
                if (pair.Value != null)
                {
                    DestroyGeneratedObject(pair.Value);
                }
            }
            BillboardMaterialCache.Clear();

            foreach (var pair in SolidMaterialCache)
            {
                if (pair.Value != null)
                {
                    DestroyGeneratedObject(pair.Value);
                }
            }
            SolidMaterialCache.Clear();

            foreach (var pair in DiscMeshCache)
            {
                if (pair.Value != null)
                {
                    DestroyGeneratedObject(pair.Value);
                }
            }
            DiscMeshCache.Clear();

            foreach (var pair in GuardMeshCache)
            {
                if (pair.Value != null)
                {
                    DestroyGeneratedObject(pair.Value);
                }
            }
            GuardMeshCache.Clear();
            foreach (var pair in PortraitWalkFrameCache) { if (pair.Value == null) continue; for (int i = 0; i < pair.Value.Length; i++) { if (pair.Value[i] != null) DestroyGeneratedObject(pair.Value[i]); } }
            PortraitCache.Clear();
            PortraitWalkFrameCache.Clear();
            ModelPrefabCache.Clear();
            EnemyAnimationAtlas = null; TowerActionRig.ReleaseStaticCaches();
        }

        private void DestroyAllTowerModels()
        {
            foreach (var pair in _towerModels)
            {
                if (pair.Value != null)
                {
                    UnregisterModelMotion(pair.Value);
                    DestroyGeneratedObject(pair.Value);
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
                    DestroyGeneratedObject(pair.Value);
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
                    DestroyGeneratedObject(pair.Value);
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

    }
}
