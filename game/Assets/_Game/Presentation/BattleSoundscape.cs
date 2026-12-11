using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ShanhaiTD.Presentation
{
    public enum BattleSound { Build, Upgrade, Arrow, Fire, Spell, Hit, Wave, Death, Leak, Victory, Defeat, Skyfire, Militia, ArmorBreak }

    /// <summary>Original synthesized cues; bounded voices and per-cue throttles, no external audio rights.</summary>
    public sealed class BattleSoundscape : IDisposable
    {
        public const int VoiceLimit = 10;
        private readonly GameObject _root;
        private readonly AudioSource[] _voices = new AudioSource[VoiceLimit];
        private readonly AudioClip[] _clips;
        private readonly double[] _lastPlayed;
        private readonly AudioSource _ambience;
        private readonly AudioClip _ambientClip;
        private int _nextVoice;
        private bool _suspended;
        private bool _disposed;

        public BattleSoundscape(Transform parent)
        {
            _root = new GameObject("Battle Soundscape");
            _root.transform.SetParent(parent, false);
            if (Object.FindAnyObjectByType<AudioListener>() == null) _root.AddComponent<AudioListener>();
            _clips = new AudioClip[Enum.GetValues(typeof(BattleSound)).Length];
            _lastPlayed = new double[_clips.Length];
            for (var i = 0; i < _clips.Length; i++)
            {
                _lastPlayed[i] = double.NegativeInfinity;
                var data = CreateCueSamples((BattleSound)i);
                _clips[i] = AudioClip.Create("Original " + (BattleSound)i, data.Length, 1, 22050, false);
                _clips[i].SetData(data, 0);
            }
            for (var i = 0; i < VoiceLimit; i++) _voices[i] = CreateSource("Voice " + i);
            _ambience = CreateSource("Mountain air");
            var bed = CreateAmbientSamples();
            _ambientClip = AudioClip.Create("Original mountain wind", bed.Length, 1, 22050, false);
            _ambientClip.SetData(bed, 0);
            _ambience.clip = _ambientClip;
            _ambience.loop = true;
            _ambience.volume = ExperienceSettings.AmbienceVolume * 0.28f;
            _ambience.Play();
        }

        private AudioSource CreateSource(string name)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(_root.transform, false);
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            return source;
        }

        public void Play(BattleSound cue, float mapX = 0.5f)
        {
            if (_disposed || _suspended || ExperienceSettings.SoundVolume <= 0f) return;
            var index = (int)cue;
            var time = Time.unscaledTimeAsDouble;
            var gap = cue == BattleSound.Hit || cue == BattleSound.Arrow ? 0.065 : 0.12;
            if (time - _lastPlayed[index] < gap) return;
            _lastPlayed[index] = time;
            // Select a free voice first; bounded round-robin stealing only under overload.
            for (var i = 0; i < _voices.Length; i++)
            {
                var candidate = (_nextVoice + i) % _voices.Length;
                if (_voices[candidate].isPlaying) continue;
                _nextVoice = candidate;
                break;
            }
            var voice = _voices[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _voices.Length;
            voice.Stop();
            voice.clip = _clips[index];
            voice.panStereo = Mathf.Clamp((mapX - 0.5f) * 0.8f, -0.4f, 0.4f);
            voice.volume = ExperienceSettings.SoundVolume * (cue == BattleSound.Hit ? 0.33f : 0.62f);
            voice.pitch = 1f;
            voice.Play();
        }

        public void Update(bool suspended)
        {
            if (_disposed) return;
            _ambience.volume = ExperienceSettings.AmbienceVolume * 0.28f;
            if (ExperienceSettings.SoundVolume <= 0f)
                foreach (var voice in _voices) voice.Stop();
            if (_suspended == suspended) return;
            _suspended = suspended;
            foreach (var voice in _voices) { if (suspended) voice.Pause(); else voice.UnPause(); }
            if (suspended) _ambience.Pause(); else _ambience.UnPause();
        }

        public void Reset()
        {
            if (_disposed) return;
            foreach (var voice in _voices) voice.Stop();
            for (var i = 0; i < _lastPlayed.Length; i++) _lastPlayed[i] = double.NegativeInfinity;
        }

        public static float[] CreateCueSamples(BattleSound cue)
        {
            const int rate = 22050;
            var duration = cue == BattleSound.Victory ? 1.4f : cue == BattleSound.Wave ? 0.85f :
                cue == BattleSound.Defeat ? 1.1f : cue == BattleSound.Skyfire ? 0.68f :
                cue == BattleSound.Spell || cue == BattleSound.Upgrade || cue == BattleSound.Militia ? 0.52f : 0.28f;
            var output = new float[(int)(duration * rate)];
            uint noiseState = 0x27A4E91u + (uint)cue * 713u;
            var filtered = 0f;
            for (var i = 0; i < output.Length; i++)
            {
                var t = i / (float)rate; var p = t / duration;
                noiseState ^= noiseState << 13; noiseState ^= noiseState >> 17; noiseState ^= noiseState << 5;
                var noise = (noiseState & 65535) / 32767.5f - 1f;
                filtered += (noise - filtered) * 0.13f;
                var fade = Mathf.Min(1f, t * 450f) * Mathf.Pow(1f - p, 2f);
                float sample;
                switch (cue)
                {
                    case BattleSound.Arrow:
                        sample = (noise * Mathf.Exp(-t * 28f) * 0.55f + Mathf.Sin(t * 2800f) * Mathf.Exp(-t * 70f)) * fade;
                        break;
                    case BattleSound.Fire:
                        sample = (filtered * 2.2f + Mathf.Sin(2 * Mathf.PI * (95 * t - 70 * t * t)) * 0.5f) * fade;
                        break;
                    case BattleSound.Spell:
                    case BattleSound.Upgrade:
                        sample = (Mathf.Sin(t * 2 * Mathf.PI * 659.25f) * 0.45f +
                            Mathf.Sin(t * 2 * Mathf.PI * 987.77f) * 0.24f + Mathf.Sin(t * 2 * Mathf.PI * 1320f) * 0.10f) * fade;
                        break;
                    case BattleSound.Wave:
                    case BattleSound.Leak:
                        var drum = Mathf.Repeat(t, 0.25f);
                        sample = (Mathf.Sin(drum * 2 * Mathf.PI * 110f) * 0.6f + filtered * 0.7f) * Mathf.Exp(-drum * 18f) * fade;
                        break;
                    case BattleSound.Victory:
                        var note = Mathf.Min(3, (int)(t / 0.24f));
                        var frequency = note == 0 ? 392f : note == 1 ? 440f : note == 2 ? 523.25f : 659.25f;
                        sample = Mathf.Sin(t * 2 * Mathf.PI * frequency) * Mathf.Exp(-Mathf.Repeat(t, 0.24f) * 8f) * fade * 0.6f;
                        break;
                    case BattleSound.Defeat:
                        sample = (Mathf.Sin(t * 2 * Mathf.PI * 146.83f) + Mathf.Sin(t * 2 * Mathf.PI * 220f) * 0.35f) * fade * 0.45f;
                        break;
                    case BattleSound.Skyfire:
                        var boomT = Mathf.Max(0f, t - 0.12f);
                        var descend = Mathf.Sin(2f * Mathf.PI * (520f * t - 260f * t * t)) * Mathf.Exp(-t * 5.5f) * 0.38f;
                        var sealSlam = t >= 0.12f
                            ? (Mathf.Sin(2f * Mathf.PI * 116.5f * boomT) * 0.62f + filtered * 1.65f) * Mathf.Exp(-boomT * 7.5f)
                            : 0f;
                        sample = (descend + sealSlam) * fade;
                        break;
                    case BattleSound.Militia:
                        var callStep = t < 0.18f ? 293.66f : 440f;
                        var horn = (Mathf.Sin(t * 2f * Mathf.PI * callStep) * 0.46f +
                                    Mathf.Sin(t * 2f * Mathf.PI * callStep * 1.5f) * 0.22f) *
                                   Mathf.Exp(-Mathf.Repeat(t, 0.18f) * 7f);
                        var spearTap = filtered * Mathf.Exp(-t * 18f) * 0.55f;
                        sample = (horn + spearTap) * fade;
                        break;
                    case BattleSound.ArmorBreak:
                        sample = (Mathf.Sin(t * 2f * Mathf.PI * 880f) * 0.44f +
                                  Mathf.Sin(t * 2f * Mathf.PI * 1318.5f) * 0.34f +
                                  noise * Mathf.Exp(-t * 36f) * 0.42f) * Mathf.Exp(-t * 8f) * fade;
                        break;
                    default:
                        var pitch = cue == BattleSound.Build ? 240f : cue == BattleSound.Death ? 100f : 175f;
                        sample = (Mathf.Sin(t * 2 * Mathf.PI * pitch) * Mathf.Exp(-t * 24f) +
                            filtered * 0.6f) * fade * 0.8f;
                        break;
                }
                output[i] = Mathf.Clamp(sample * 0.72f, -0.9f, 0.9f);
            }
            return output;
        }

        private static float[] CreateAmbientSamples()
        {
            var samples = new float[22050 * 12]; uint state = 19271; var low = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                state = 1664525u * state + 1013904223u;
                var n = ((state >> 16) & 65535) / 32767.5f - 1f;
                low += (n - low) * 0.028f;
                var p = i / (float)samples.Length;
                var edge = Mathf.Min(1f, Mathf.Min(p, 1f - p) * 30f);
                samples[i] = low * (0.7f + 0.25f * Mathf.Sin(p * Mathf.PI * 8f)) * edge;
            }
            return samples;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            foreach (var source in _voices) source.Stop();
            _ambience.Stop();
            foreach (var clip in _clips) Destroy(clip);
            Destroy(_ambientClip); Destroy(_root);
        }
        private static void Destroy(Object value)
        {
            if (Application.isPlaying) Object.Destroy(value); else Object.DestroyImmediate(value);
        }
    }
}
