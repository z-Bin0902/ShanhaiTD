using UnityEngine;

namespace ShanhaiTD.Presentation
{
    /// <summary>Local-only presentation preferences, deliberately separate from campaign saves.</summary>
    public static class ExperienceSettings
    {
        public const string SoundKey = "ShanhaiTD.Experience.Sound";
        public const string AmbienceKey = "ShanhaiTD.Experience.Ambience";
        public const string MotionKey = "ShanhaiTD.Experience.ReducedMotion";
        private static float _sound = -1f;
        private static float _ambience = -1f;
        private static int _motion = -1;
        public static float SoundVolume {
            get => _sound < 0 ? _sound = FiniteVolume(PlayerPrefs.GetFloat(SoundKey, 0.65f)) : _sound;
            set { _sound = FiniteVolume(value); PlayerPrefs.SetFloat(SoundKey, _sound); }
        }
        public static float AmbienceVolume {
            get => _ambience < 0 ? _ambience = FiniteVolume(PlayerPrefs.GetFloat(AmbienceKey, 0.25f)) : _ambience;
            set { _ambience = FiniteVolume(value); PlayerPrefs.SetFloat(AmbienceKey, _ambience); }
        }
        public static bool ReducedMotion {
            get { if (_motion < 0) _motion = PlayerPrefs.GetInt(MotionKey, 0); return _motion != 0; }
            set { _motion = value ? 1 : 0; PlayerPrefs.SetInt(MotionKey, _motion); }
        }
        public static void Save() => PlayerPrefs.Save();
        public static void Reload() { _sound = -1f; _ambience = -1f; _motion = -1; }
        private static float FiniteVolume(float value) =>
            float.IsNaN(value) || float.IsInfinity(value) ? 0f : Mathf.Clamp01(value);
    }
}
