using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using ShanhaiTD.Content;
using ShanhaiTD.Presentation;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace ShanhaiTD.Tests.PlayMode
{
    public class P9ExperienceTests
    {
        [UnityTest]
        public IEnumerator FourPaintedCrews_PoseClockFacingAndCleanup()
        {
            var initialMeshes = Resources.FindObjectsOfTypeAll<Mesh>().Count(m => m.name.StartsWith("P9 Crew Pose"));
            var initialMaterials = Resources.FindObjectsOfTypeAll<Material>().Count(m => m.name.StartsWith("P9 Painted Crew"));
            foreach (TowerArchetype kind in Enum.GetValues(typeof(TowerArchetype)))
            {
                var root = new GameObject("P9 Tower Test");
                new GameObject("P9 Painted Base").transform.SetParent(root.transform, false);
                var rig = TowerActionRig.Create(root, kind);
                try
                {
                    Assert.That(rig.UsesPaintedCrew, Is.True);
                    Assert.That(rig.PaintedPose, Is.Zero);
                    rig.TriggerAttack(2f);
                    Assert.That(rig.PaintedPose, Is.EqualTo(1));
                    var duration = CombatVisualTimeline.AttackDuration(kind);
                    rig.ShowReleaseFrame(2f + duration * CombatVisualTimeline.ReleasePhase(kind));
                    Assert.That(rig.PaintedPose, Is.EqualTo(2));
                    var foundation = root.transform.position;
                    rig.Tick(2f + duration + 0.1f);
                    Assert.That(rig.PaintedPose, Is.Zero);
                    var position = rig.OperatorAnchor.position;
                    rig.Tick(2f + duration + 0.1f);
                    Assert.That(rig.OperatorAnchor.position, Is.EqualTo(position), "Paused clock must not drift.");
                    rig.AimAt(Vector3.right * 3);
                    Assert.That(rig.MuzzleAnchor.position.x, Is.GreaterThan(root.transform.position.x));
                    rig.AimAt(Vector3.left * 3);
                    Assert.That(rig.MuzzleAnchor.position.x, Is.LessThan(root.transform.position.x));
                    Assert.That(root.transform.position, Is.EqualTo(foundation));
                }
                finally { rig.Dispose(); Object.Destroy(root); }
            }
            yield return null;
            Assert.That(Resources.FindObjectsOfTypeAll<Mesh>().Count(m => m.name.StartsWith("P9 Crew Pose")), Is.EqualTo(initialMeshes));
            Assert.That(Resources.FindObjectsOfTypeAll<Material>().Count(m => m.name.StartsWith("P9 Painted Crew")), Is.EqualTo(initialMaterials));
        }

        [Test]
        public void OriginalAudio_IsFiniteBoundedAndDeterministic()
        {
            foreach (BattleSound cue in Enum.GetValues(typeof(BattleSound)))
            {
                var samples = BattleSoundscape.CreateCueSamples(cue);
                Assert.That(samples.Length, Is.GreaterThan(1000));
                Assert.That(samples.All(s => !float.IsNaN(s) && !float.IsInfinity(s) && Mathf.Abs(s) <= 0.9f), Is.True);
                Assert.That(samples.Any(s => Mathf.Abs(s) > 0.02f), Is.True, "Cue must not be silent.");
                Assert.That(samples[0], Is.Zero);
                Assert.That(Mathf.Abs(samples[samples.Length - 1]), Is.LessThan(0.001f));
                CollectionAssert.AreEqual(samples, BattleSoundscape.CreateCueSamples(cue));
            }
        }

        [UnityTest]
        public IEnumerator Soundscape_SuspendResetDisposeReleaseOwnedClips()
        {
            var before = Resources.FindObjectsOfTypeAll<AudioClip>().Count(c => c.name.StartsWith("Original "));
            var root = new GameObject("P9 Sound Test");
            var audio = new BattleSoundscape(root.transform);
            try
            {
                Assert.That(root.GetComponentsInChildren<AudioSource>().Length, Is.EqualTo(BattleSoundscape.VoiceLimit + 1));
                for (var i = 0; i < 50; i++) audio.Play(BattleSound.Arrow);
                audio.Update(true);
                Assert.That(root.GetComponentsInChildren<AudioSource>().All(s => !s.isPlaying), Is.True);
                audio.Update(false); audio.Reset();
            }
            finally { audio.Dispose(); audio.Dispose(); Object.Destroy(root); }
            yield return null;
            Assert.That(Resources.FindObjectsOfTypeAll<AudioClip>().Count(c => c.name.StartsWith("Original ")), Is.EqualTo(before));
        }

        [Test]
        public void SharedChineseFont_ContainsGameTitleGlyph()
        {
            Assert.That(ChineseGameFont.Shared, Is.Not.Null);
            Assert.That(ChineseGameFont.Shared.HasCharacter('山'), Is.True);
            Assert.That(ChineseGameFont.Shared.HasCharacter('海'), Is.True);
        }

        [Test]
        public void ExperienceSettings_RoundTripAndBoundsDoNotTouchCampaign()
        {
            var soundExists = PlayerPrefs.HasKey(ExperienceSettings.SoundKey);
            var ambienceExists = PlayerPrefs.HasKey(ExperienceSettings.AmbienceKey);
            var motionExists = PlayerPrefs.HasKey(ExperienceSettings.MotionKey);
            var sound = PlayerPrefs.GetFloat(ExperienceSettings.SoundKey);
            var ambience = PlayerPrefs.GetFloat(ExperienceSettings.AmbienceKey);
            var motion = PlayerPrefs.GetInt(ExperienceSettings.MotionKey);
            try
            {
                ExperienceSettings.SoundVolume = 3f;
                ExperienceSettings.AmbienceVolume = -2f;
                ExperienceSettings.ReducedMotion = true;
                ExperienceSettings.Save(); ExperienceSettings.Reload();
                Assert.That(ExperienceSettings.SoundVolume, Is.EqualTo(1f));
                Assert.That(ExperienceSettings.AmbienceVolume, Is.Zero);
                Assert.That(ExperienceSettings.ReducedMotion, Is.True);
                ExperienceSettings.SoundVolume = float.NaN;
                Assert.That(ExperienceSettings.SoundVolume, Is.Zero);
            }
            finally
            {
                if (soundExists) PlayerPrefs.SetFloat(ExperienceSettings.SoundKey, sound); else PlayerPrefs.DeleteKey(ExperienceSettings.SoundKey);
                if (ambienceExists) PlayerPrefs.SetFloat(ExperienceSettings.AmbienceKey, ambience); else PlayerPrefs.DeleteKey(ExperienceSettings.AmbienceKey);
                if (motionExists) PlayerPrefs.SetInt(ExperienceSettings.MotionKey, motion); else PlayerPrefs.DeleteKey(ExperienceSettings.MotionKey);
                PlayerPrefs.Save(); ExperienceSettings.Reload();
            }
        }
    }
}
