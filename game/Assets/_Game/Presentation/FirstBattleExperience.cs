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
                _soundscape?.Play(BattleSound.Leak);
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
            _soundscape?.Play(upgraded ? BattleSound.Upgrade : BattleSound.Build, _level.BuildSites[site].X);
            if (_combatFeedback == null || ExperienceSettings.ReducedMotion) return;
            var point = EventWorldPoint(_level.BuildSites[site]);
            _combatFeedback.SpawnImpact(point, upgraded ? Gold : new Color(0.58f, 0.85f, 0.65f), 0.70f, false);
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
            _tickAccumulator = 0d;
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
                    atlas, new Rect(((int)kind % 2) * 0.5f, (1 - (int)kind / 2) * 0.5f, 0.5f, 0.5f));
                GUI.color = previous;
            }
            var role = kind switch {
                ShanhaiTD.Content.TowerArchetype.JiNu => "穿甲 · 点杀",
                ShanhaiTD.Content.TowerArchetype.SuiHuo => "爆燃 · 清群",
                ShanhaiTD.Content.TowerArchetype.SiLing => "灵术 · 减速",
                _ => "拦截 · 驻守"
            };
            GUI.Label(new Rect(rect.x, rect.y + 77f * scale, rect.width, 58f * scale),
                $"{title} · {cost}\n{role}", _buttonStyle);
        }
    }
}
