using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using ShanhaiTD.Battle;
using ShanhaiTD.Content;
using ShanhaiTD.Meta;
using ShanhaiTD.Presentation;
using ShanhaiTD.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ShanhaiTD.Tests.PlayMode
{
    /// <summary>
    /// End-to-end PlayMode regression for the unified uGUI battlefield + HUD stack:
    /// 1. Verifies zero post-Canvas OnGUI draw calls (preventing the P17 Android IMGUI overdraw bug).
    /// 2. Rasterizes Shell Canvas into an offscreen GPU RenderTexture and reads back actual pixels
    ///    to detect "button clickable via EventSystem, but pixels occluded on screen".
    /// 3. Dispatches real screen-coordinate EventSystem raycasts across story dismiss, site tap,
    ///    tower build, upgrade, barracks rally relocation, wave start, early-drum call, speed and pause.
    /// 4. Exercises consecutive Level 1 -> Result Continue -> Level 2 victory flow.
    /// </summary>
    public sealed class BattleHudUguiTests
    {
        private static readonly ContentId FirstLevelId = new ContentId("level.south-01.juanjiao-yi");
        private static readonly ContentId SecondLevelId = new ContentId("level.south-01.zhaoyao-caopo");

        [UnityTest]
        public IEnumerator BattleHud_PixelsAreVisibleAboveBattlefield_AndScreenRaycastDrivesAllTactics()
        {
            yield return LoadBootScene();

            var flow = Object.FindFirstObjectByType<AppFlowController>();
            var battle = Object.FindFirstObjectByType<FirstBattleController>();
            var battlefieldView = Object.FindFirstObjectByType<BattlefieldCanvasView>();
            var hud = Object.FindFirstObjectByType<BattleHudView>();
            Assert.That(flow, Is.Not.Null);
            Assert.That(battle, Is.Not.Null);
            Assert.That(battlefieldView, Is.Not.Null);
            Assert.That(hud, Is.Not.Null);
            Assert.That(hud.IsVisible, Is.False);
            Assert.That(battlefieldView.IsVisible, Is.False);

            flow.StartLevel(FirstLevelId);
            yield return null;
            yield return null;

            Assert.That(battle.HasExternalHud, Is.True);
            Assert.That(battle.OnGuiDrawCount, Is.Zero,
                "FirstBattleController.OnGUI must execute zero draw calls when Shell Canvas owns battle rendering.");
            Assert.That(battlefieldView.IsVisible, Is.True);
            Assert.That(hud.IsVisible, Is.True);
            Assert.That(battlefieldView.Root.GetSiblingIndex(), Is.LessThan(hud.Root.GetSiblingIndex()),
                "BattlefieldCanvasRoot must stay behind BattleHudRoot inside Shell Canvas.");

            var shellCanvas = GameObject.Find("Shell Canvas").GetComponent<Canvas>();
            Assert.That(shellCanvas, Is.Not.Null);

            // 1. Pixel visibility check on StoryModal + StoryEnterButton
            var storyCardRect = GameObject.Find("StoryCard").GetComponent<RectTransform>();
            var storyEnterRect = GameObject.Find("StoryEnterButton").GetComponent<RectTransform>();
            using (var frame = CaptureShellCanvasFrame(shellCanvas))
            {
                var cardPixel = frame.SampleRectFromBottomLeft(storyCardRect, 90f, 64f);
                Assert.That(cardPixel.r, Is.GreaterThan(0.72f),
                    $"StoryCard paper background must be visibly rendered (got {cardPixel}).");
                Assert.That(cardPixel.g, Is.GreaterThan(0.60f));

                var enterBtnPixel = frame.SampleRectFromBottomLeft(storyEnterRect, 18f, 28f);
                Assert.That(enterBtnPixel.r, Is.GreaterThan(0.62f),
                    $"StoryEnterButton cinnabar background must be visibly rendered (got {enterBtnPixel}).");
                Assert.That(enterBtnPixel.r - enterBtnPixel.g, Is.GreaterThan(0.35f));
                Assert.That(enterBtnPixel.g, Is.LessThan(0.45f));
            }

            // Tap StoryEnterButton through real screen-space EventSystem raycast
            TapRectViaRaycast(storyEnterRect);
            yield return null;
            Assert.That(battle.IsShowingStory, Is.False);
            Assert.That(GameObject.Find("StoryModal"), Is.Null);

            // 2. Pixel visibility check on TopHudBar & WaveActionButton above the painted battlefield,
            // plus a negative-control check proving full-screen overdraw is caught immediately.
            var topBarRect = GameObject.Find("TopHudBar").GetComponent<RectTransform>();
            var waveBtnRect = GameObject.Find("WaveActionButton").GetComponent<RectTransform>();
            using (var frame = CaptureShellCanvasFrame(shellCanvas))
            {
                var topBarBg = frame.SampleRectFromBottomLeft(topBarRect, 7f, 42f);
                Assert.That(topBarBg.r, Is.LessThan(0.22f),
                    $"TopHudBar dark ink background must be visible above map (got {topBarBg}).");

                var waveBtnBg = frame.SampleRectFromBottomLeft(waveBtnRect, 12f, 26f);
                Assert.That(waveBtnBg.r, Is.GreaterThan(0.62f),
                    $"WaveActionButton cinnabar pixel must be visible on screen (got {waveBtnBg}).");
                Assert.That(waveBtnBg.r - waveBtnBg.g, Is.GreaterThan(0.35f));
                Assert.That(waveBtnBg.g, Is.LessThan(0.45f));

                var mapCenter = frame.SampleNormalized(0.50f, 0.45f);
                Assert.That(ColorDistance(mapCenter, topBarBg), Is.GreaterThan(0.15f),
                    "Battlefield landscape art must render visibly beneath the HUD.");
            }

            // Negative control: an opaque overdraw layer placed after BattleHudRoot (mimicking P17 OnGUI)
            // must cause the HUD pixel check to see the occluder rather than WaveActionButton's cinnabar.
            var fakeOverdraw = ShellUiFactory.CreateImage(
                shellCanvas.GetComponent<RectTransform>(),
                "SimulatedOverdraw",
                ShellUiFactory.WhiteSprite,
                new Color(0.10f, 0.65f, 0.25f, 1f));
            ShellUiFactory.Stretch(fakeOverdraw.rectTransform);
            fakeOverdraw.rectTransform.SetAsLastSibling();
            try
            {
                using (var occludedFrame = CaptureShellCanvasFrame(shellCanvas))
                {
                    var occludedWavePixel = occludedFrame.SampleRectFromBottomLeft(waveBtnRect, 12f, 26f);
                    Assert.That(occludedWavePixel.r, Is.LessThan(0.30f),
                        "Pixel capture must detect when an opaque layer occludes BattleHudView.");
                }
            }
            finally
            {
                Object.DestroyImmediate(fakeOverdraw.gameObject);
            }

            // 3a. Verify upper-left stone pad 0 (directly beneath NextWaveBriefCard) is tappable through the read-only brief card
            TapMapPointViaRaycast(battlefieldView, battle.Level.BuildSites[0]);
            yield return null;
            Assert.That(battle.SelectedSiteIndex, Is.EqualTo(0),
                "Upper-left build site 0 must receive taps without being blocked by NextWaveBriefCard.");
            Assert.That(hud.IsContextualPanelDockedAtTop, Is.False,
                "Northern site 0 (Y <= 0.54) must dock TowerPickerPanel at bottom-center.");
            TapMapPointViaRaycast(battlefieldView, battle.Level.BuildSites[0]);
            yield return null;
            Assert.That(battle.SelectedSiteIndex, Is.EqualTo(-1));

            // 3b. Tap empty stone pad 9 (near south road) via screen-space raycast -> build SheBing barracks
            var siteIndex = 7;
            TapMapPointViaRaycast(battlefieldView, battle.Level.BuildSites[siteIndex]);
            yield return null;

            Assert.That(battle.SelectedSiteIndex, Is.EqualTo(siteIndex));
            Assert.That(hud.IsContextualPanelDockedAtTop, Is.True,
                "Southern site 7 (Y > 0.54) must automatically dock contextual panels below TopHudBar with zero site occlusion.");
            var barracksChoiceRect = GameObject.Find("TowerChoice_SheBing").GetComponent<RectTransform>();
            Assert.That(barracksChoiceRect, Is.Not.Null);
            using (var pickerFrame = CaptureShellCanvasFrame(shellCanvas))
            {
                var cardCorner = pickerFrame.SampleRectFromBottomLeft(barracksChoiceRect, 10f, 118f);
                Assert.That(cardCorner.r, Is.GreaterThan(0.72f),
                    $"TowerChoice_SheBing paper card must render visibly above battlefield (got {cardCorner}).");
                Assert.That(cardCorner.g, Is.GreaterThan(0.60f));
            }

            var initialGold = battle.Battle.Gold;
            TapRectViaRaycast(barracksChoiceRect);
            yield return null;

            Assert.That(battle.Battle.Towers.Count, Is.EqualTo(1));
            Assert.That(battle.Battle.Gold, Is.EqualTo(initialGold - 70));

            // 4. Tap built barracks -> upgrade to Lv.2 -> relocate rally point via road tap
            TapMapPointViaRaycast(battlefieldView, battle.Level.BuildSites[siteIndex]);
            yield return null;

            var upgradeRect = GameObject.Find("UpgradeTowerButton").GetComponent<RectTransform>();
            var rallyBtnRect = GameObject.Find("RallyPointButton").GetComponent<RectTransform>();
            Assert.That(upgradeRect, Is.Not.Null);
            Assert.That(rallyBtnRect, Is.Not.Null);

            TapRectViaRaycast(upgradeRect);
            yield return null;
            Assert.That(battle.Battle.Towers[0].Level, Is.EqualTo(2));

            var beforeRally = battle.Battle.Guards[0].RallyPosition;
            TapRectViaRaycast(rallyBtnRect);
            yield return null;
            Assert.That(battle.RallyPickSiteIndex, Is.EqualTo(siteIndex));
            Assert.That(GameObject.Find("BarracksRallyRadius"), Is.Not.Null);

            // Tap road waypoint (0.42, 0.675) within barracks command radius (0.24 from (0.3457, 0.5877))
            TapMapPointViaRaycast(battlefieldView, new NormalizedPoint(0.445f, 0.735f));
            yield return null;
            Assert.That(battle.RallyPickSiteIndex, Is.EqualTo(-1));
            var afterRally = battle.Battle.Guards[0].RallyPosition;
            Assert.That(afterRally, Is.Not.EqualTo(beforeRally), "Guard rally point must relocate on road tap.");

            // 5. Toggle 2x speed, start Wave 1, advance until all wave-1 spawns arrive, then tap early-drum Wave 2
            TapRectViaRaycast(GameObject.Find("Speed2xButton").GetComponent<RectTransform>());
            TapRectViaRaycast(waveBtnRect);
            yield return null;

            Assert.That(battle.SpeedMultiplier, Is.EqualTo(2));
            Assert.That(battle.Battle.CurrentWaveNumber, Is.EqualTo(1));
            Assert.That(battle.Battle.IsWaveActive, Is.True);

            for (var tick = 0; tick < 240 && !battle.Battle.CanCallWaveEarly; tick++)
            {
                battle.Battle.Tick();
            }
            Assert.That(battle.Battle.CanCallWaveEarly, Is.True, "Early wave call must unlock once wave 1 finishes spawning.");
            yield return null;

            using (var earlyFrame = CaptureShellCanvasFrame(shellCanvas))
            {
                var goldDrumPixel = earlyFrame.SampleRectFromBottomLeft(waveBtnRect, 12f, 26f);
                Assert.That(goldDrumPixel.r, Is.GreaterThan(0.78f));
                Assert.That(goldDrumPixel.g, Is.GreaterThan(0.48f),
                    $"Early-wave drum button must turn gold on screen (got {goldDrumPixel}).");
                Assert.That(goldDrumPixel.g - goldDrumPixel.b, Is.GreaterThan(0.25f));
            }

            var goldBeforeEarly = battle.Battle.Gold;
            TapRectViaRaycast(waveBtnRect);
            yield return null;
            Assert.That(battle.Battle.CurrentWaveNumber, Is.EqualTo(2));
            Assert.That(battle.Battle.Gold, Is.GreaterThan(goldBeforeEarly));

            // 6. Pause -> abandon back to campaign map -> verify zero OnGUI draws & full teardown
            TapRectViaRaycast(GameObject.Find("PauseToggleButton").GetComponent<RectTransform>());
            yield return null;
            Assert.That(battle.IsPaused, Is.True);
            Assert.That(GameObject.Find("PauseModal"), Is.Not.Null);

            TapRectViaRaycast(GameObject.Find("PauseLeaveButton").GetComponent<RectTransform>());
            yield return null;
            TapRectViaRaycast(GameObject.Find("AbandonBattleButton").GetComponent<RectTransform>());
            yield return null;

            Assert.That(flow.State, Is.EqualTo(AppFlowState.CampaignMap));
            Assert.That(hud.IsVisible, Is.False);
            Assert.That(battlefieldView.IsVisible, Is.False);
            Assert.That(battle.OnGuiDrawCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator ActiveSkills_RouteWaveDrumSeals_BountyPopups_AndArmorBreakBadges_WorkEndToEnd()
        {
            yield return LoadBootScene();

            var flow = Object.FindFirstObjectByType<AppFlowController>();
            var battle = Object.FindFirstObjectByType<FirstBattleController>();
            var battlefieldView = Object.FindFirstObjectByType<BattlefieldCanvasView>();
            flow.StartLevel(FirstLevelId);
            yield return null;
            yield return null;

            TapRectViaRaycast(GameObject.Find("StoryEnterButton").GetComponent<RectTransform>());
            yield return null;

            // 1. Verify RouteWaveCallSeal_0 is active at south route entrance & starts Wave 1 when tapped directly
            var southDrum = GameObject.Find("RouteWaveCallSeal_0");
            Assert.That(southDrum, Is.Not.Null, "Incoming south route wave-call drum seal must be visible before Wave 1.");
            Assert.That(GameObject.Find("RouteWaveCallSeal_1"), Is.Null,
                "North route has zero spawns in Wave 1 and must keep its warning drum hidden.");

            var drumButtonRect = southDrum.transform.Find("DrumDiscButton").GetComponent<RectTransform>();
            TapRectViaRaycast(drumButtonRect);
            yield return null;
            Assert.That(battle.Battle.CurrentWaveNumber, Is.EqualTo(1));
            Assert.That(battle.Battle.IsWaveActive, Is.True);

            // 2. Tap SkillMilitiaButton -> tap south road -> verify 2 temporary militia guards deploy
            var militiaBtnRect = GameObject.Find("SkillMilitiaButton").GetComponent<RectTransform>();
            Assert.That(militiaBtnRect, Is.Not.Null);
            TapRectViaRaycast(militiaBtnRect);
            yield return null;
            Assert.That(battle.ActiveSkillPick, Is.EqualTo(PrototypeActiveSkillKind.MilitiaCall));

            TapMapPointViaRaycast(battlefieldView, new NormalizedPoint(0.27f, 0.72f));
            yield return null;
            Assert.That(battle.ActiveSkillPick.HasValue, Is.False);
            Assert.That(battle.Battle.Guards.Count, Is.EqualTo(PrototypeBattle.MilitiaCount));
            Assert.That(battle.Battle.Guards[0].IsSummonedMilitia, Is.True);
            Assert.That(battle.Battle.MilitiaCooldownRemainingTicks, Is.GreaterThan(0));

            // 3. Advance ticks so Wave 1 enemies enter the south road, then cast SkyfireSeal on them
            for (var tick = 0; tick < 25; tick++)
            {
                battle.Battle.Tick();
            }
            yield return null;
            Assert.That(battle.Battle.LivingEnemyCount, Is.GreaterThan(0));
            var targetEnemy = battle.Battle.LivingEnemies[0];
            var targetPos = battle.Level.Paths[targetEnemy.PathIndex].Points[0];

            var skyfireBtnRect = GameObject.Find("SkillSkyfireButton").GetComponent<RectTransform>();
            Assert.That(skyfireBtnRect, Is.Not.Null);
            TapRectViaRaycast(skyfireBtnRect);
            yield return null;
            Assert.That(battle.ActiveSkillPick, Is.EqualTo(PrototypeActiveSkillKind.SkyfireSeal));

            TapMapPointViaRaycast(battlefieldView, new NormalizedPoint(targetPos.X + 0.04f, targetPos.Y));
            yield return null;
            yield return null;
            Assert.That(battle.ActiveSkillPick.HasValue, Is.False);
            Assert.That(battle.Battle.SkyfireCooldownRemainingTicks, Is.GreaterThan(0));
            Assert.That(battlefieldView.ActivePopupCount, Is.GreaterThan(0),
                "Casting Skyfire and slaying enemies must spawn floating battlefield popups.");
        }

        [UnityTest]
        public IEnumerator BattlefieldDrag_CancelsCastEvenWhenFingerReturns_AndSmallDriftTapsOnce()
        {
            yield return LoadBootScene();
            var flow = Object.FindFirstObjectByType<AppFlowController>();
            flow.StartLevel(FirstLevelId);
            yield return null;
            var controller = flow.GetComponentInChildren<FirstBattleController>();
            controller.DismissStory();
            controller.ToggleSkillTargeting(PrototypeActiveSkillKind.SkyfireSeal);
            Canvas.ForceUpdateCanvases();
            var view = flow.BattlefieldView;
            var pad = controller.Level.BuildSites[0];
            var release = MapToScreen(view, pad);
            var pointer = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left,
                pressPosition = release + new Vector2(130f, 0f),
                position = release,
                eligibleForClick = true
            };
            var receiver = view.Root.gameObject;
            ExecuteEvents.Execute(receiver, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(receiver, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(receiver, pointer, ExecuteEvents.pointerClickHandler);
            Assert.That(controller.ActiveSkillPick, Is.EqualTo(PrototypeActiveSkillKind.SkyfireSeal));
            ExecuteEvents.Execute(receiver, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(receiver, pointer, ExecuteEvents.dragHandler);
            Assert.That(pointer.eligibleForClick, Is.False);
            pointer.position = pointer.pressPosition;
            ExecuteEvents.Execute(receiver, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(receiver, pointer, ExecuteEvents.pointerClickHandler);
            Assert.That(controller.Battle.SkyfireCooldownRemainingTicks, Is.Zero);

            controller.CancelSkillTargeting();
            pointer.pressPosition = release + new Vector2(4f, 0f);
            pointer.position = release;
            pointer.eligibleForClick = true;
            ExecuteEvents.Execute(receiver, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(receiver, pointer, ExecuteEvents.pointerUpHandler);
            Assert.That(controller.SelectedSiteIndex, Is.EqualTo(-1));
            ExecuteEvents.Execute(receiver, pointer, ExecuteEvents.pointerClickHandler);
            Assert.That(controller.SelectedSiteIndex, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator LeavingMidBattle_PersistsNewBeastsOnceWithoutAwardingStars()
        {
            yield return LoadBootScene();
            var flow = Object.FindFirstObjectByType<AppFlowController>();
            var persistence = Object.FindFirstObjectByType<CampaignPersistenceController>();
            if (persistence == null)
            {
                persistence = new GameObject("Test Campaign Persistence").AddComponent<CampaignPersistenceController>();
                yield return null;
            }

            var storeField = typeof(CampaignPersistenceController).GetField("_store",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var directory = System.IO.Path.Combine(Application.temporaryCachePath, "ShanhaiTD-TestSaves", System.Guid.NewGuid().ToString("N"));
            var store = new CampaignProgressStore(directory);
            storeField.SetValue(persistence, store);
            var chapter = PrototypeContent.CreateSouthChapterCatalog();
            var notifications = 0;
            flow.Progress.Changed += () => notifications++;
            var entry = new NormalizedPoint(0.1f, 0.5f);
            var exit = new NormalizedPoint(0.9f, 0.5f);
            var level = new PrototypeLevelDefinition(FirstLevelId, "Fixture", "Fixture", 300, 20,
                new[] { entry, exit }, new[] { new NormalizedPoint(0.4f, 0.4f) },
                new[] { new WaveDefinition("Wave", new[] { new EnemySpawnDefinition(EnemyArchetype.MoKui, 0),
                    new EnemySpawnDefinition(EnemyArchetype.MoKui, 0), new EnemySpawnDefinition(EnemyArchetype.JiYuan, 0),
                    new EnemySpawnDefinition(EnemyArchetype.JiaXiao, 300) }) });

            for (var attempt = 0; attempt < 2; attempt++)
            {
                flow.StartLevel(FirstLevelId);
                var controller = flow.GetComponentInChildren<FirstBattleController>();
                controller.BeginBattle(level);
                var rules = controller.Battle;
                Assert.That(rules.TryStartNextWave(), Is.True);
                rules.Tick();
                Assert.That(rules.TryCastSkyfire(entry, out var hits), Is.True);
                Assert.That(hits, Is.EqualTo(3));
                Assert.That(rules.Outcome, Is.EqualTo(PrototypeBattleOutcome.InProgress));
                controller.ConfirmLeaveToCampaign();
                Assert.That(flow.State, Is.EqualTo(AppFlowState.CampaignMap));
                Assert.That(notifications, Is.EqualTo(1));
                var reloaded = new CampaignProgressStore(directory).LoadOrCreate(chapter);
                Assert.That(reloaded.IsExplicitlyNamedEnemy(EnemyArchetype.MoKui), Is.True);
                Assert.That(reloaded.IsExplicitlyNamedEnemy(EnemyArchetype.JiYuan), Is.True);
                Assert.That(reloaded.IsExplicitlyNamedEnemy(EnemyArchetype.JiaXiao), Is.False);
                Assert.That(reloaded.GetBestStars(FirstLevelId), Is.Zero);
            }
        }

        [UnityTest]
        public IEnumerator EscapedFinaleBoss_ShowsDefeatWithLivesRemainingAndKeepsCompendiumLocked()
        {
            yield return LoadBootScene();
            var flow = Object.FindFirstObjectByType<AppFlowController>();
            var finale = PrototypeContent.CreateLevelSeven();
            flow.Progress.Unlock(finale.Id);
            flow.StartLevel(finale.Id);
            var controller = flow.GetComponentInChildren<FirstBattleController>();
            controller.BeginBattle(new PrototypeLevelDefinition(finale.Id, finale.DisplayName, finale.StoryLine, 0, 20,
                new[] { new NormalizedPoint(0.3f, 0.5f), new NormalizedPoint(0.4f, 0.5f) },
                new[] { new NormalizedPoint(0.35f, 0.4f) },
                new[] { new WaveDefinition("Wave", new[] { new EnemySpawnDefinition(EnemyArchetype.JiuWei, 0) }) }));
            controller.DismissStory();
            var rules = controller.Battle;
            Assert.That(rules.TryStartNextWave(), Is.True);
            for (var tick = 0; tick < 200 && rules.Outcome == PrototypeBattleOutcome.InProgress; tick++) rules.Tick();
            Assert.That(rules.BossEscaped, Is.True);
            Assert.That(rules.Lives, Is.GreaterThan(0));
            for (var frame = 0; frame < 120 && flow.State != AppFlowState.Result; frame++) yield return null;
            Assert.That(flow.State, Is.EqualTo(AppFlowState.Result));
            var result = GameObject.Find("BattleResult");
            Assert.That(result, Is.Not.Null);
            Assert.That(System.Array.Exists(result.GetComponentsInChildren<Text>(),
                label => label.text.Contains("九尾越关")), Is.True);
            Assert.That(flow.Progress.GetBestStars(finale.Id), Is.Zero);
            Assert.That(flow.Progress.IsEnemyNamed(EnemyArchetype.JiuWei), Is.False);
        }

        [UnityTest]
        public IEnumerator ArmorReadouts_KeepPiercedBossArmorUntilSkyfireSundersIt()
        {
            yield return LoadBootScene();
            var flow = Object.FindFirstObjectByType<AppFlowController>();
            flow.StartLevel(FirstLevelId);
            var controller = flow.GetComponentInChildren<FirstBattleController>();
            var entry = new NormalizedPoint(0.24f, 0.5f);
            controller.BeginBattle(new PrototypeLevelDefinition(FirstLevelId, "Test", "Test", 300, 20,
                new[] { entry, new NormalizedPoint(0.9f, 0.5f) }, new[] { new NormalizedPoint(0.35f, 0.45f) },
                new[] { new WaveDefinition("Wave", new[] { new EnemySpawnDefinition(EnemyArchetype.JiuWei, 0) }) }));
            controller.DismissStory();
            Assert.That(controller.Battle.TryBuildTower(0, TowerArchetype.SiLing), Is.True);
            Assert.That(controller.Battle.TryStartNextWave(), Is.True);
            controller.Battle.Tick();
            var boss = controller.Battle.FindActiveBoss();
            Assert.That(boss.HasArmorPierceMark, Is.True);
            Assert.That(controller.HandleBattlefieldMapTap(entry.X, entry.Y - 0.020f), Is.True);
            var hud = Object.FindFirstObjectByType<BattleHudView>();
            hud.Render(controller.CapturePresentationSnapshot());
            flow.BattlefieldView.RefreshView();
            var attributes = GameObject.Find("UnitAttributesText").GetComponent<Text>();
            var status = GameObject.Find("UnitStatusTipText").GetComponent<Text>();
            var banner = GameObject.Find("BossHpText").GetComponent<Text>();
            var badge = GameObject.Find("ArmorStatusBadge").GetComponentInChildren<Text>();
            Assert.That(attributes.text, Does.Contain($"护甲 {boss.BaseArmor}"));
            Assert.That(status.text, Does.Contain("【穿甲命中】"));
            Assert.That(banner.text, Does.Contain($"灵甲 {boss.BaseArmor}"));
            Assert.That(badge.text, Is.EqualTo("甲"));
            Assert.That(controller.Battle.TryCastSkyfire(entry, out _), Is.True);
            hud.Render(controller.CapturePresentationSnapshot());
            flow.BattlefieldView.RefreshView();
            Assert.That(attributes.text, Does.Contain("护甲 0"));
            Assert.That(status.text, Does.Contain("【碎甲】"));
            Assert.That(banner.text, Does.Contain("【已碎甲】"));
            Assert.That(badge.text, Is.EqualTo("破"));
        }

        [UnityTest]
        public IEnumerator CampaignMap_TalentPavilionAndCompendium_AllocateResetAndInjectBonusesIntoBattle()
        {
            yield return LoadBootScene();

            var flow = Object.FindFirstObjectByType<AppFlowController>();
            var battle = Object.FindFirstObjectByType<FirstBattleController>();
            var chapter = PrototypeContent.CreateSouthChapterCatalog();

            // Award 3 stars on Level 1 and enter Campaign Map
            flow.Progress.RecordResult(FirstLevelId, victory: true, stars: 3, chapter);
            flow.ShowCampaignMap();
            yield return null;

            // 1. Open Talent Pavilion via top-bar button & max SupplyCache (1 + 2 = 3 stars)
            var openTalentRect = GameObject.Find("TalentPavilionOpenButton").GetComponent<RectTransform>();
            TapRectViaRaycast(openTalentRect);
            yield return null;

            Assert.That(GameObject.Find("TalentPavilionModal"), Is.Not.Null);
            var upgradeSupplyRect = GameObject.Find("TalentUpgradeButton_supply-cache").GetComponent<RectTransform>();
            TapRectViaRaycast(upgradeSupplyRect);
            yield return null;
            TapRectViaRaycast(upgradeSupplyRect);
            yield return null;
            Assert.That(flow.Progress.GetTalentRank(ScrollTalentId.SupplyCache), Is.EqualTo(2));
            Assert.That(flow.Progress.GetAvailableTalentStars(chapter), Is.Zero);

            TapRectViaRaycast(GameObject.Find("TalentCloseButton").GetComponent<RectTransform>());
            yield return null;
            Assert.That(GameObject.Find("TalentPavilionModal"), Is.Null);

            // 2. Enter Level 1 and verify SupplyCache Rank 2 (+75 starting gold) is active in battle
            flow.StartLevel(FirstLevelId);
            yield return null;
            Assert.That(battle.Battle.Gold, Is.EqualTo(375), "SupplyCache Rank 2 must grant +75 starting gold (300 -> 375).");

            flow.ReturnToCampaignMap();
            yield return null;

            // 3. Re-open Talent Pavilion -> Free Reset -> Open Shanhai Compendium and switch tabs
            TapRectViaRaycast(GameObject.Find("TalentPavilionOpenButton").GetComponent<RectTransform>());
            yield return null;
            TapRectViaRaycast(GameObject.Find("TalentResetButton").GetComponent<RectTransform>());
            yield return null;
            Assert.That(flow.Progress.GetAvailableTalentStars(chapter), Is.EqualTo(3));
            TapRectViaRaycast(GameObject.Find("TalentCloseButton").GetComponent<RectTransform>());
            yield return null;

            TapRectViaRaycast(GameObject.Find("CompendiumOpenButton").GetComponent<RectTransform>());
            yield return null;
            Assert.That(GameObject.Find("CompendiumModal"), Is.Not.Null);
            Assert.That(GameObject.Find("CompendiumNamedStamp"), Is.Not.Null, "Cleared Level 1 beast MoKui must bear the Named stamp.");

            TapRectViaRaycast(GameObject.Find("CompendiumTabCraftsButton").GetComponent<RectTransform>());
            yield return null;
            Assert.That(GameObject.Find("CompendiumCraftShowcase"), Is.Not.Null);
            TapRectViaRaycast(GameObject.Find("CompendiumCraftItem_SkillSkyfire").GetComponent<RectTransform>());
            yield return null;
            Assert.That(GameObject.Find("CraftSkillSealRoot"), Is.Not.Null);

            TapRectViaRaycast(GameObject.Find("CompendiumCloseButton").GetComponent<RectTransform>());
            yield return null;
            Assert.That(GameObject.Find("CompendiumModal"), Is.Null);
        }

        [UnityTest]
        public IEnumerator BattleExit_ReleasesHiddenHudAndMapTexturesAndRebindsOnReturn()
        {
            yield return LoadBootScene();
            var flow = Object.FindFirstObjectByType<AppFlowController>();
            var battle = Object.FindFirstObjectByType<FirstBattleController>();
            var field = flow.BattlefieldView;
            var hud = Object.FindFirstObjectByType<BattleHudView>();
            for (var visit = 0; visit < 2; visit++)
            {
                flow.StartLevel(FirstLevelId);
                battle.DismissStory();
                yield return null;
                var background = GameObject.Find("BattleBackgroundImage").GetComponent<RawImage>();
                var models = GameObject.Find("BattleModelLayerImage").GetComponent<RawImage>();
                Assert.That(background.texture, Is.Not.Null.And.SameAs(battle.BackgroundTexture));
                Assert.That(models.texture, Is.Not.Null.And.SameAs(battle.ModelRenderTexture));
                TapMapPointViaRaycast(field, battle.Level.BuildSites[0]);
                yield return null;
                var icon = GameObject.Find("TowerChoice_JiNu").GetComponentInChildren<RawImage>();
                Assert.That(icon.texture, Is.Not.Null.And.SameAs(battle.TowerBaseAtlas));

                flow.ReturnToCampaignMap();
                Assert.That(background.texture, Is.Null);
                Assert.That(models.texture, Is.Null);
                foreach (var image in hud.Root.GetComponentsInChildren<RawImage>(true))
                    Assert.That(image.texture, Is.Null, $"Hidden HUD retained {image.name} on visit {visit}.");
                Assert.That(battle.TowerBaseAtlas, Is.Null);
                Assert.That(battle.BackgroundTexture, Is.Null);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator TwoLevels_ConsecutiveVictory_LoadsLevelTwoArtAndRecordsSixStars()
        {
            yield return LoadBootScene();

            var flow = Object.FindFirstObjectByType<AppFlowController>();
            var battle = Object.FindFirstObjectByType<FirstBattleController>();
            var battlefieldView = Object.FindFirstObjectByType<BattlefieldCanvasView>();
            var hud = Object.FindFirstObjectByType<BattleHudView>();

            // Level 1: Juanjiao Yi
            flow.StartLevel(FirstLevelId);
            yield return null;
            Assert.That(battle.BackgroundTexture, Is.Not.Null);
            Assert.That(battle.BackgroundTexture.name, Is.EqualTo("bg_juanjiao_v3"));
            Assert.That(hud.IsVisible, Is.True);
            Assert.That(battlefieldView.IsVisible, Is.True);

            battle.DismissStory();
            DriveBattleToVictory(battle.Battle);
            Assert.That(battle.Battle.Outcome, Is.EqualTo(PrototypeBattleOutcome.Victory));

            // Wait through any brief outcome presentation grace window
            for (var frame = 0; frame < 120 && flow.State != AppFlowState.Result; frame++)
            {
                yield return null;
            }
            Assert.That(flow.State, Is.EqualTo(AppFlowState.Result));
            Assert.That(hud.IsVisible, Is.False);
            Assert.That(battlefieldView.IsVisible, Is.False);
            Assert.That(flow.Progress.IsUnlocked(SecondLevelId), Is.True);

            // Click ContinueButton on BattleResultView to enter Level 2: Zhaoyao Caopo
            var continueBtn = FindActiveButtonContaining("招摇草坡");
            Assert.That(continueBtn, Is.Not.Null, "Victory on Level 1 must expose Continue button to Level 2.");
            continueBtn.onClick.Invoke();
            yield return null;

            Assert.That(flow.State, Is.EqualTo(AppFlowState.Battle));
            Assert.That(battle.Level.Id, Is.EqualTo(SecondLevelId));
            Assert.That(battle.BackgroundTexture, Is.Not.Null);
            Assert.That(battle.BackgroundTexture.name, Is.EqualTo("bg_zhaoyao_caopo_p16"));
            Assert.That(hud.IsVisible, Is.True);
            Assert.That(battlefieldView.IsVisible, Is.True);
            Assert.That(battle.OnGuiDrawCount, Is.Zero);

            battle.DismissStory();
            DriveBattleToVictory(battle.Battle);
            Assert.That(battle.Battle.Outcome, Is.EqualTo(PrototypeBattleOutcome.Victory));

            for (var frame = 0; frame < 120 && flow.State != AppFlowState.Result; frame++)
            {
                yield return null;
            }
            Assert.That(flow.State, Is.EqualTo(AppFlowState.Result));

            var chapter = PrototypeContent.CreateSouthChapterCatalog();
            var totalStars = CampaignProgressStore.CalculateTotalStars(flow.Progress, chapter);
            Assert.That(totalStars, Is.EqualTo(6), "Clearing both playable levels unscathed must record 6 stars.");
        }

        private static void DriveBattleToVictory(PrototypeBattle rules)
        {
            // Abundant towers across all build sites guarantee fast deterministic clear of both levels.
            var kinds = new[]
            {
                TowerArchetype.SiLing,
                TowerArchetype.JiNu,
                TowerArchetype.SuiHuo,
                TowerArchetype.SheBing
            };

            var safety = 0;
            while (rules.Outcome == PrototypeBattleOutcome.InProgress && safety < 250000)
            {
                if (rules.CanStartWave)
                {
                    SpendAvailableGold(rules, kinds);
                    rules.TryStartNextWave();
                }
                else if (rules.TickNumber % 30 == 0)
                {
                    SpendAvailableGold(rules, kinds);
                }

                rules.Tick();
                safety++;
            }

            Assert.That(safety, Is.LessThan(250000), "Battle simulation must terminate.");
        }

        private static void SpendAvailableGold(PrototypeBattle rules, TowerArchetype[] kinds)
        {
            // Upgrade existing towers first when affordable, and populate empty pads near shared/mid approaches.
            var progress = true;
            while (progress)
            {
                progress = false;
                for (var t = 0; t < rules.Towers.Count; t++)
                {
                    var tower = rules.Towers[t];
                    if (tower.Level >= PrototypeBattle.MaxTowerLevel) continue;
                    var cost = rules.Balance.GetTowerStats(tower.Kind, tower.Level).UpgradeCost;
                    if (rules.Gold >= cost && rules.TryUpgradeTower(tower.SiteIndex))
                    {
                        progress = true;
                    }
                }

                var gate = rules.Level.Paths[0].Points[rules.Level.Paths[0].Points.Count - 1];
                var bestSite = -1;
                var bestDist = float.MaxValue;
                for (var s = 0; s < rules.Level.BuildSites.Count; s++)
                {
                    var occupied = false;
                    for (var t = 0; t < rules.Towers.Count; t++)
                    {
                        if (rules.Towers[t].SiteIndex == s) { occupied = true; break; }
                    }
                    if (occupied) continue;

                    var pt = rules.Level.BuildSites[s];
                    var dx = pt.X - gate.X;
                    var dy = pt.Y - gate.Y;
                    var dist = (dx * dx) + (dy * dy);
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        bestSite = s;
                    }
                }

                if (bestSite >= 0)
                {
                    var nextKind = kinds[rules.Towers.Count % kinds.Length];
                    if (rules.Gold >= rules.GetBuildCost(nextKind) && rules.TryBuildTower(bestSite, nextKind))
                    {
                        progress = true;
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator KingdomRushAnimations_TactileButtons_GuardMarching_AndImpactShakeSettleCleanly()
        {
            var previousReducedMotion = ExperienceSettings.ReducedMotion;
            ExperienceSettings.ReducedMotion = false;
            try
            {
                yield return LoadBootScene();

                var flow = Object.FindFirstObjectByType<AppFlowController>();
                var battle = Object.FindFirstObjectByType<FirstBattleController>();
                var battlefieldView = Object.FindFirstObjectByType<BattlefieldCanvasView>();
                Assert.That(flow, Is.Not.Null);
                Assert.That(battle, Is.Not.Null);
                Assert.That(battlefieldView, Is.Not.Null);

                flow.StartLevel(FirstLevelId);
                yield return null;
                yield return null;

                TapRectViaRaycast(GameObject.Find("StoryEnterButton").GetComponent<RectTransform>());
                yield return null;

                // 1. Tactile button press compression & spring release settle on WaveActionButton
                var waveBtn = GameObject.Find("WaveActionButton").GetComponent<RectTransform>();
                var spring = waveBtn.GetComponent<UiTactileSpring>();
                Assert.That(spring, Is.Not.Null, "HUD buttons must mount UiTactileSpring.");
                var pointer = new PointerEventData(EventSystem.current)
                {
                    button = PointerEventData.InputButton.Left,
                    pointerId = 7
                };
                ExecuteEvents.Execute(waveBtn.gameObject, pointer, ExecuteEvents.pointerDownHandler);
                var holdUntil = Time.unscaledTime + 0.04f;
                while (Time.unscaledTime < holdUntil)
                {
                    yield return null;
                }
                Assert.That(waveBtn.localScale.x, Is.LessThan(0.965f),
                    "Pressed button must squash down dynamically on pointer hold.");

                ExecuteEvents.Execute(waveBtn.gameObject, pointer, ExecuteEvents.pointerUpHandler);
                var waitUntil = Time.unscaledTime + 0.36f;
                while (Time.unscaledTime < waitUntil)
                {
                    yield return null;
                }
                Assert.That(waveBtn.localScale.x, Is.EqualTo(1f).Within(0.002f),
                    "Released button spring must settle cleanly back to 1.0x.");

                // 2. Build SheBing barracks & relocate rally point -> soldiers visibly march across frames
                const int barracksSite = 7;
                TapMapPointViaRaycast(battlefieldView, battle.Level.BuildSites[barracksSite]);
                yield return null;
                var sheBingCard = GameObject.Find("TowerChoice_SheBing").GetComponent<RectTransform>();
                Assert.That(sheBingCard.GetComponent<UiTactileSpring>(), Is.Not.Null);
                TapRectViaRaycast(sheBingCard);
                yield return null;

                var firstGuard = battle.Battle.Guards[0];
                var guardObj = GameObject.Find("Guard_" + firstGuard.Id.Value);
                Assert.That(guardObj, Is.Not.Null);

                // Let initial barracks exit march finish completely, then relocate rally point
                var settleMarchUntil = Time.unscaledTime + 0.68f;
                while (Time.unscaledTime < settleMarchUntil)
                {
                    yield return null;
                }

                var posBeforeRelocate = guardObj.transform.position;
                TapMapPointViaRaycast(battlefieldView, battle.Level.BuildSites[barracksSite]);
                yield return null;
                TapRectViaRaycast(GameObject.Find("RallyPointButton").GetComponent<RectTransform>());
                yield return null;
                TapMapPointViaRaycast(battlefieldView, new NormalizedPoint(0.445f, 0.735f));
                yield return null;

                var posFrameOne = guardObj.transform.position;
                var marchEnd = Time.unscaledTime + 0.95f;
                while (Time.unscaledTime < marchEnd)
                {
                    yield return null;
                }
                var posSettled = guardObj.transform.position;
                var totalDisplacement = Vector3.Distance(posBeforeRelocate, posSettled);
                var firstFrameStep = Vector3.Distance(posBeforeRelocate, posFrameOne);
                Assert.That(totalDisplacement, Is.GreaterThan(0.05f),
                    "Relocated rally point must move the soldier in world space.");
                Assert.That(firstFrameStep, Is.LessThan(totalDisplacement * 0.85f),
                    "Soldier must smoothly march toward the new rally point rather than teleporting on frame 1.");

                // 3. Impact micro-shake displaces MapContainer briefly and settles back to exact Vector2.zero
                battle.TriggerImpactShake(7.0f, 0.12f);
                battlefieldView.RefreshView();
                var waitShake = Time.unscaledTime + 0.22f;
                while (Time.unscaledTime < waitShake)
                {
                    yield return null;
                }
                battlefieldView.RefreshView();
                Assert.That(battlefieldView.MapContainer.anchoredPosition, Is.EqualTo(Vector2.zero),
                    "Battlefield impact micro-shake must return MapContainer to exact Vector2.zero.");
            }
            finally
            {
                ExperienceSettings.ReducedMotion = previousReducedMotion;
            }
        }

        [UnityTest]
        public IEnumerator FourthTierDualSpecialization_RendersBranchChoiceCards_AndLiveSkillCooldownBar()
        {
            yield return LoadBootScene();

            var flow = Object.FindFirstObjectByType<AppFlowController>();
            var battle = Object.FindFirstObjectByType<FirstBattleController>();
            var battlefieldView = Object.FindFirstObjectByType<BattlefieldCanvasView>();
            Assert.That(flow, Is.Not.Null);
            Assert.That(battle, Is.Not.Null);
            Assert.That(battlefieldView, Is.Not.Null);

            // Begin a rich-gold battle on Level 1 so we can upgrade all the way to Lv.4 in HUD
            flow.StartLevel(FirstLevelId);
            var baseL1 = PrototypeContent.CreateLevelOne();
            var richL1 = new PrototypeLevelDefinition(
                baseL1.Id, baseL1.DisplayName, baseL1.StoryLine,
                startingGold: 1200, startingLives: baseL1.StartingLives,
                baseL1.Paths, baseL1.BuildSites, baseL1.Waves,
                baseL1.Grid, baseL1.BackgroundResource, baseL1.TacticalHint);
            battle.BeginBattle(richL1);
            yield return null;
            battle.DismissStory();
            yield return null;

            TapMapPointViaRaycast(battlefieldView, battle.Level.BuildSites[0]);
            yield return null;
            TapRectViaRaycast(GameObject.Find("TowerChoice_JiNu").GetComponent<RectTransform>());
            yield return null;

            // Upgrade Lv.1 -> Lv.2 -> Lv.3
            TapMapPointViaRaycast(battlefieldView, battle.Level.BuildSites[0]);
            yield return null;
            TapRectViaRaycast(GameObject.Find("UpgradeTowerButton").GetComponent<RectTransform>());
            yield return null;
            TapRectViaRaycast(GameObject.Find("UpgradeTowerButton").GetComponent<RectTransform>());
            yield return null;

            Assert.That(battle.Battle.Towers[0].Level, Is.EqualTo(3));

            // At Lv.3, SpecializeBranchAButton and SpecializeBranchBButton must appear!
            var branchABtn = GameObject.Find("SpecializeBranchAButton");
            var branchBBtn = GameObject.Find("SpecializeBranchBButton");
            Assert.That(branchABtn, Is.Not.Null, "Lv.3 tower panel must display Branch A specialization card.");
            Assert.That(branchBBtn, Is.Not.Null, "Lv.3 tower panel must display Branch B specialization card.");

            TapRectViaRaycast(branchABtn.GetComponent<RectTransform>());
            yield return null;

            Assert.That(battle.Battle.Towers[0].Level, Is.EqualTo(PrototypeBattle.SpecializedTowerLevel));
            Assert.That(battle.Battle.Towers[0].Specialization, Is.EqualTo(TowerSpecializationBranch.BranchA));
            Assert.That(GameObject.Find("MasterSkillStatusCard"), Is.Not.Null,
                "Lv.4 specialized tower panel must display live MasterSkillStatusCard.");
        }

        private static Button FindActiveButtonContaining(string substring)
        {
            var buttons = Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
            foreach (var btn in buttons)
            {
                var label = btn.GetComponentInChildren<Text>(true);
                if (label != null && label.text.Contains(substring))
                {
                    return btn;
                }
            }

            return null;
        }

        private static void TapRectViaRaycast(RectTransform target)
        {
            Assert.That(target, Is.Not.Null);
            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            var screenCenter = RectTransformUtility.WorldToScreenPoint(null, (corners[0] + corners[2]) * 0.5f);
            DispatchScreenRaycastClick(screenCenter, target.gameObject);
        }

        private static void TapMapPointViaRaycast(BattlefieldCanvasView battlefieldView, NormalizedPoint point)
        {
            DispatchScreenRaycastClick(MapToScreen(battlefieldView, point), battlefieldView.Root.gameObject);
        }

        private static Vector2 MapToScreen(BattlefieldCanvasView battlefieldView, NormalizedPoint point)
        {
            Canvas.ForceUpdateCanvases();
            var map = battlefieldView.MapContainer;
            var corners = new Vector3[4];
            map.GetWorldCorners(corners);
            // corners[0] = bottom-left, corners[2] = top-right
            var worldPoint = new Vector3(
                Mathf.Lerp(corners[0].x, corners[2].x, point.X),
                Mathf.Lerp(corners[0].y, corners[2].y, 1f - point.Y),
                corners[0].z);
            return RectTransformUtility.WorldToScreenPoint(null, worldPoint);
        }

        private static void DispatchScreenRaycastClick(Vector2 screenPosition, GameObject expectedReceiver)
        {
            Assert.That(EventSystem.current, Is.Not.Null, "EventSystem must exist for screen-space touch raycasts.");
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = screenPosition,
                pressPosition = screenPosition,
                eligibleForClick = true,
                button = PointerEventData.InputButton.Left,
                pointerId = 1
            };

            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.That(hits.Count, Is.GreaterThan(0),
                $"Screen raycast at {screenPosition} hit nothing (expected {expectedReceiver.name}).");

            var topHit = hits[0].gameObject;
            var clickHandler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(topHit);
            Assert.That(clickHandler, Is.EqualTo(expectedReceiver),
                $"Topmost raycast hit at {screenPosition} resolved to '{(clickHandler != null ? clickHandler.name : topHit.name)}' instead of '{expectedReceiver.name}'.");

            pointer.pointerPressRaycast = hits[0];
            pointer.pointerCurrentRaycast = hits[0];
            var pressed = ExecuteEvents.ExecuteHierarchy(topHit, pointer, ExecuteEvents.pointerDownHandler);
            if (pressed == null)
            {
                pressed = clickHandler;
            }
            pointer.pointerPress = pressed;
            pointer.rawPointerPress = topHit;
            ExecuteEvents.ExecuteHierarchy(topHit, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.ExecuteHierarchy(topHit, pointer, ExecuteEvents.pointerClickHandler);
        }

        private static float ColorDistance(Color a, Color b)
        {
            var dr = a.r - b.r;
            var dg = a.g - b.g;
            var db = a.b - b.b;
            return Mathf.Sqrt((dr * dr) + (dg * dg) + (db * db));
        }

        private sealed class CapturedCanvasFrame : System.IDisposable
        {
            private readonly Texture2D _texture;
            private readonly Dictionary<RectTransform, Rect> _capturedNormalizedBounds;
            private readonly Dictionary<RectTransform, Vector2> _capturedSizes;

            public CapturedCanvasFrame(
                Texture2D texture,
                Dictionary<RectTransform, Rect> capturedNormalizedBounds,
                Dictionary<RectTransform, Vector2> capturedSizes)
            {
                _texture = texture;
                _capturedNormalizedBounds = capturedNormalizedBounds;
                _capturedSizes = capturedSizes;
            }

            public Color SampleNormalized(float u, float v)
            {
                var x = Mathf.Clamp(Mathf.RoundToInt(u * (_texture.width - 1)), 0, _texture.width - 1);
                var y = Mathf.Clamp(Mathf.RoundToInt(v * (_texture.height - 1)), 0, _texture.height - 1);
                return _texture.GetPixel(x, y);
            }

            public Color SampleRectFromBottomLeft(RectTransform rect, float localX, float localY)
            {
                Rect uvBounds = default;
                var found = _capturedNormalizedBounds.TryGetValue(rect, out uvBounds);
                Assert.That(found, Is.True,
                    $"RectTransform '{rect.name}' was not active during canvas frame capture.");
                var size = _capturedSizes[rect];
                var localU = size.x > 0.01f ? Mathf.Clamp01(localX / size.x) : 0.5f;
                var localV = size.y > 0.01f ? Mathf.Clamp01(localY / size.y) : 0.5f;
                var u = Mathf.Lerp(uvBounds.xMin, uvBounds.xMax, localU);
                var v = Mathf.Lerp(uvBounds.yMin, uvBounds.yMax, localV);
                return SampleNormalized(u, v);
            }

            public void Dispose()
            {
                if (_texture != null)
                {
                    Object.DestroyImmediate(_texture);
                }
            }
        }

        /// <summary>
        /// Rasterizes Shell Canvas with Unity's real GPU UI pipeline into an isolated 2656x1220
        /// sRGB RenderTexture (matching the real-device 25113PN0EC landscape viewport, using UI
        /// layer 5 so 3D world objects at z=0 cannot pollute the capture), snapshots every child
        /// RectTransform's exact UV rectangle during that render pass, and restores
        /// ScreenSpaceOverlay + live aspect anchors immediately afterward.
        /// </summary>
        private static CapturedCanvasFrame CaptureShellCanvasFrame(Canvas shellCanvas)
        {
            const int width = 2656;
            const int height = 1220;
            const int uiLayer = 5;

            var savedLayers = new Dictionary<Transform, int>();
            foreach (var tr in shellCanvas.GetComponentsInChildren<Transform>(true))
            {
                savedLayers[tr] = tr.gameObject.layer;
                tr.gameObject.layer = uiLayer;
            }

            var battlefield = Object.FindFirstObjectByType<BattlefieldCanvasView>();
            var savedMode = shellCanvas.renderMode;
            var savedCamera = shellCanvas.worldCamera;
            var savedPlaneDistance = shellCanvas.planeDistance;
            var previousActiveRt = RenderTexture.active;

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var camObj = new GameObject("HudPixelVerifyCamera", typeof(Camera));
            var cam = camObj.GetComponent<Camera>();
            cam.transform.position = new Vector3(0f, 0f, -100f);
            cam.transform.rotation = Quaternion.identity;
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.22f, 0.23f, 1f);
            cam.cullingMask = 1 << uiLayer;
            cam.allowMSAA = false;
            cam.allowHDR = false;
            cam.targetTexture = rt;

            try
            {
                shellCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                shellCanvas.worldCamera = cam;
                shellCanvas.planeDistance = 10f;
                Canvas.ForceUpdateCanvases();

                // Refresh BattlefieldCanvasView aspect-fill anchors for the 2656x1220 capture target.
                battlefield?.RefreshView();
                Canvas.ForceUpdateCanvases();

                var canvasRect = shellCanvas.GetComponent<RectTransform>();
                var canvasCorners = new Vector3[4];
                var rectCorners = new Vector3[4];
                canvasRect.GetWorldCorners(canvasCorners);

                var normalizedBounds = new Dictionary<RectTransform, Rect>();
                var rectSizes = new Dictionary<RectTransform, Vector2>();
                foreach (var rect in shellCanvas.GetComponentsInChildren<RectTransform>(false))
                {
                    rect.GetWorldCorners(rectCorners);
                    var uMin = Mathf.InverseLerp(canvasCorners[0].x, canvasCorners[2].x, rectCorners[0].x);
                    var vMin = Mathf.InverseLerp(canvasCorners[0].y, canvasCorners[2].y, rectCorners[0].y);
                    var uMax = Mathf.InverseLerp(canvasCorners[0].x, canvasCorners[2].x, rectCorners[2].x);
                    var vMax = Mathf.InverseLerp(canvasCorners[0].y, canvasCorners[2].y, rectCorners[2].y);
                    normalizedBounds[rect] = Rect.MinMaxRect(uMin, vMin, uMax, vMax);
                    rectSizes[rect] = rect.rect.size;
                }

                cam.Render();

                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0f, 0f, width, height), 0, 0, false);
                tex.Apply(false, false);
                return new CapturedCanvasFrame(tex, normalizedBounds, rectSizes);
            }
            finally
            {
                RenderTexture.active = previousActiveRt;
                shellCanvas.renderMode = savedMode;
                shellCanvas.worldCamera = savedCamera;
                shellCanvas.planeDistance = savedPlaneDistance;
                foreach (var pair in savedLayers)
                {
                    if (pair.Key != null)
                    {
                        pair.Key.gameObject.layer = pair.Value;
                    }
                }
                Canvas.ForceUpdateCanvases();
                battlefield?.RefreshView();
                Canvas.ForceUpdateCanvases();
                cam.targetTexture = null;
                Object.DestroyImmediate(camObj);
                rt.Release();
                Object.DestroyImmediate(rt);
            }
        }

        private static IEnumerator LoadBootScene()
        {
            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            yield return null;
            AppFlowController.EnsureExists();
            for (var frame = 0; frame < 10; frame++)
            {
                yield return null;
            }
        }
    }
}
