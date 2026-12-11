using ShanhaiTD.Battle;
using UnityEngine;

namespace ShanhaiTD.Presentation
{
    public sealed partial class FirstBattleController
    {
        private BattleSoundscape _soundscape;
        private int _observedLives;
        private bool _observedWaveActive;
        private bool _outcomeSoundPlayed;
        private Texture2D _towerChoiceAtlas;

        private void InitializeExperience()
        {
            _soundscape = new BattleSoundscape(transform);
            _towerChoiceAtlas = Resources.Load<Texture2D>(PaintedTowerCrew.BaseResource);
            _soundscape.Update(_showStory || _paused);
            _observedLives = _battle.Lives;
            _observedWaveActive = false;
            _outcomeSoundPlayed = false;
        }

        private void ObserveExperienceEvents()
        {
            if (_battle.Lives < _observedLives)
            {
                var lostLives = _observedLives - _battle.Lives;
                LastLeakRealtime = Time.unscaledTime;
                TriggerImpactShake(6.5f, 0.22f);
                _soundscape?.Play(BattleSound.Leak);
                if (_level != null && _level.Paths != null && _level.Paths.Count > 0 && _level.Paths[0].Points.Count > 0)
                {
                    var gate = _level.Paths[0].Points[_level.Paths[0].Points.Count - 1];
                    EnqueuePopup(BattlefieldPopupCue.AtMap(
                        new ShanhaiTD.Content.NormalizedPoint(
                            Mathf.Clamp(gate.X, 0.08f, 0.90f),
                            Mathf.Clamp(gate.Y - 0.05f, 0.14f, 0.86f)),
                        $"-{lostLives} 卷损",
                        BattlefieldPopupStyle.GateLeak));
                }
                ShowNotice("妖物越过山门 · 卷面受损");
            }
            _observedLives = _battle.Lives;
            if (_observedWaveActive && !_battle.IsWaveActive && _battle.Outcome == PrototypeBattleOutcome.InProgress)
            {
                _soundscape?.Play(BattleSound.Upgrade);
                ShowNotice("此路暂安 · 补给已到账，可以修整工事");
            }
            _observedWaveActive = _battle.IsWaveActive;
            if (!_outcomeSoundPlayed && _battle.Outcome != PrototypeBattleOutcome.InProgress)
            {
                _outcomeSoundPlayed = true;
                _soundscape?.Play(_battle.Outcome == PrototypeBattleOutcome.Victory ? BattleSound.Victory : BattleSound.Defeat);
            }
        }

        private void CelebrateConstruction(int site, bool upgraded)
        {
            _pendingTowerPopSites.Add(site);
            _soundscape?.Play(upgraded ? BattleSound.Upgrade : BattleSound.Build, _level.BuildSites[site].X);
            TriggerImpactShake(upgraded ? 2.6f : 1.8f, 0.11f);
            if (_combatFeedback == null || ExperienceSettings.ReducedMotion) return;
            var point = EventWorldPoint(_level.BuildSites[site]);
            _combatFeedback.SpawnConstructionBurst(point, upgraded);
        }

        private void DrawExperienceSettings(Rect panel, float scale)
        {
            var x = panel.x + 40f * scale; var width = panel.width - 80f * scale;
            var sound = new Rect(x, panel.y + 80f * scale, width, 28f * scale);
            GUI.Label(sound, $"战斗音效    {Mathf.RoundToInt(ExperienceSettings.SoundVolume * 100)}%", _smallStyle);
            var soundValue = GUI.HorizontalSlider(new Rect(x, sound.yMax + 5f * scale, width, 22f * scale),
                ExperienceSettings.SoundVolume, 0f, 1f);
            if (!Mathf.Approximately(soundValue, ExperienceSettings.SoundVolume)) ExperienceSettings.SoundVolume = soundValue;
            var ambience = new Rect(x, panel.y + 136f * scale, width, 28f * scale);
            GUI.Label(ambience, $"山间环境声    {Mathf.RoundToInt(ExperienceSettings.AmbienceVolume * 100)}%", _smallStyle);
            var ambienceValue = GUI.HorizontalSlider(new Rect(x, ambience.yMax + 5f * scale, width, 22f * scale),
                ExperienceSettings.AmbienceVolume, 0f, 1f);
            if (!Mathf.Approximately(ambienceValue, ExperienceSettings.AmbienceVolume)) ExperienceSettings.AmbienceVolume = ambienceValue;
            if (DrawButton(new Rect(x, panel.y + 188f * scale, width, 34f * scale),
                ExperienceSettings.ReducedMotion ? "精简装饰动效：开" : "精简装饰动效：关", true, _ghostButtonStyle))
            {
                ExperienceSettings.ReducedMotion = !ExperienceSettings.ReducedMotion;
                ExperienceSettings.Save();
            }
        }

        private void OnApplicationPause(bool suspended)
        {
            if (!suspended) return;
            ExperienceSettings.Save();
            if (_battle == null || _battle.Outcome != PrototypeBattleOutcome.InProgress) return;
            _paused = true;
            _battleClock.SetPaused(true);
            _battleClock.DiscardAccumulatedStep();
            _soundscape?.Update(true);
        }

        private void DrawTowerChoiceArt(Rect rect, ShanhaiTD.Content.TowerArchetype kind,
            string title, int cost, bool affordable, float scale)
        {
            var atlas = _towerChoiceAtlas;
            var size = 74f * scale;
            if (atlas != null)
            {
                var previous = GUI.color;
                GUI.color = affordable ? Color.white : new Color(0.6f, 0.6f, 0.6f);
                GUI.DrawTextureWithTexCoords(new Rect(rect.center.x - size / 2, rect.y + 3f * scale, size, size),
                    atlas, PaintedTowerCrew.GetBaseUvRect(kind, 1));
                GUI.color = previous;
            }
            GUI.Label(new Rect(rect.x, rect.y + 77f * scale, rect.width, 58f * scale),
                $"{title} · {cost}\n{DescribeTowerRole(kind)}", _buttonStyle);
        }
    }
}
