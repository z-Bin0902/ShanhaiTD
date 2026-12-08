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
                Destroy(_towerModels[siteIndex]);
                _towerModels.Remove(siteIndex);
            }

            SyncEnemyModels(worldHeight3D);
            SyncGuardModels(worldHeight3D);
            AnimateModelMotions();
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

            _staleGuardIds.Clear();
            foreach (var pair in _guardModels)
            {
                if (!_desiredGuardIds.Contains(pair.Key))
                {
                    _staleGuardIds.Add(pair.Key);
                }
            }

            for (var staleIdx = 0; staleIdx < _staleGuardIds.Count; staleIdx++)
            {
                var guardId = _staleGuardIds[staleIdx];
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
                    if (!towerActionRig.UsesPaintedCrew)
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
                        Destroy(state.PortraitMesh);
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

            for (var staleIdx = 0; staleIdx < _staleMotionKeys.Count; staleIdx++)
            {
                _modelMotions.Remove(_staleMotionKeys[staleIdx]);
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
            return _battle?.FindEnemyById(id);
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
                var painted = CreatePortraitBillboard(paintedBase, 1.56f, paintedName, true);
                painted.transform.SetParent(_modelRoot.transform, false);
                var card = painted.transform.Find(paintedName + "_A");
                card.name = paintedName + "_L" + level + "_A";
                card.localPosition = new Vector3(0f, -0.24f, 0f);
                PaintedTowerCrew.BindBaseCard(card.GetComponent<MeshFilter>().sharedMesh, kind, level);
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
            if (kind == EnemyArchetype.MoKui)
            {
                var painted = Resources.Load<Texture2D>(PaintedEnemyAnimator.ResourcePath);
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
            }
            else
            {
                var speciesAtlas = Resources.Load<Texture2D>(PaintedEnemyAnimator.ShanhaiAtlasResourcePath);
                if (speciesAtlas != null)
                {
                    var speciesScale = kind switch
                    {
                        EnemyArchetype.JiaXiao => 1.02f,
                        EnemyArchetype.MoYa => 0.86f,
                        EnemyArchetype.JiYuan => 0.80f,
                        _ => 0.78f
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
            model.transform.localScale = Vector3.one * 0.76f;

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
                    Destroy(pair.Value);
                }
            }
            BillboardMaterialCache.Clear();

            foreach (var pair in SolidMaterialCache)
            {
                if (pair.Value != null)
                {
                    Destroy(pair.Value);
                }
            }
            SolidMaterialCache.Clear();

            foreach (var pair in DiscMeshCache)
            {
                if (pair.Value != null)
                {
                    Destroy(pair.Value);
                }
            }
            DiscMeshCache.Clear();

            foreach (var pair in GuardMeshCache)
            {
                if (pair.Value != null)
                {
                    Destroy(pair.Value);
                }
            }
            GuardMeshCache.Clear();

            PortraitCache.Clear();
            PortraitWalkFrameCache.Clear();
            ModelPrefabCache.Clear();
            EnemyAnimationAtlas = null;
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

    }
}
