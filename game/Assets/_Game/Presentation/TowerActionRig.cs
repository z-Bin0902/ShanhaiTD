using System;
using System.Collections.Generic;
using ShanhaiTD.Content;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShanhaiTD.Presentation
{
    /// <summary>
    /// Small, collider-free cartoon action layer that can be attached to an existing tower
    /// billboard root. The authored building portrait and its ground shadow are never moved;
    /// only the characters, weapons and energy parts created below are animated.
    /// </summary>
    public sealed class TowerActionRig : IDisposable
    {
        private enum Shape
        {
            Quad,
            Disc,
            Triangle,
            Arrow,
            Bow,
            Flame,
            Rune
        }

        private const float ForegroundZ = -0.038f;

        private static readonly Dictionary<Shape, Mesh> MeshCache = new Dictionary<Shape, Mesh>();
        private static Material _sharedMaterial;
        private static bool _warnedAboutShader;

        private GameObject _rigObject;
        private Transform _actor;
        private Transform _head;
        private Transform _leftArm;
        private Transform _rightArm;
        private Transform _weapon;
        private Transform _accentA;
        private Transform _accentB;
        private Transform _accentC;
        private Transform _projectile;
        private TowerArchetype _archetype;
        private float _attackStartedAt = float.NegativeInfinity;
        private bool _disposed;
        private PaintedTowerCrew _painted;
        public bool UsesPaintedCrew => _painted != null;
        public int PaintedPose => _painted?.Pose ?? -1;

        private TowerActionRig()
        {
        }

        public TowerArchetype Archetype => _archetype;

        public bool IsAvailable => !_disposed && _rigObject != null;

        public Transform OperatorAnchor => _actor;
        public Transform MuzzleAnchor { get; private set; }
        public float AttackStartedAt => _attackStartedAt;

        public void AimAt(Vector3 target)
        {
            if (_painted == null || !IsAvailable) return;
            var local = _rigObject.transform.parent.InverseTransformPoint(target);
            if (Mathf.Abs(local.x) > 0.01f)
                _rigObject.transform.localScale = new Vector3(local.x < 0f ? -1f : 1f, 1f, 1f);
        }

        public void AlignToBaseArt(float basePivotY)
        {
            if (_painted != null) return;
            // Sockets are authored once in the source sprite's normalized coordinates.
            // Root, pad and shadows remain at the shared map projection.
            var socket = _archetype == TowerArchetype.JiNu ? 0.64f :
                _archetype == TowerArchetype.SiLing ? 0.40f :
                _archetype == TowerArchetype.SheBing ? 0.69f : 0.62f;
            var actorY = _archetype == TowerArchetype.JiNu ? 0.695f :
                _archetype == TowerArchetype.SiLing ? 0.690f :
                _archetype == TowerArchetype.SheBing ? 0.630f : 0.620f;
            _rigObject.transform.localPosition = Vector3.up * (socket - basePivotY - actorY);
        }

        /// <summary>Creates and configures a rig below an existing tower billboard root.</summary>
        public static TowerActionRig Create(Transform root, TowerArchetype archetype)
        {
            var rig = new TowerActionRig();
            rig.Configure(root, archetype);
            return rig;
        }

        /// <summary>Convenience overload for callers that retain the billboard GameObject.</summary>
        public static TowerActionRig Create(GameObject root, TowerArchetype archetype)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            return Create(root.transform, archetype);
        }

        /// <summary>
        /// Rebuilds this helper below <paramref name="root"/>. Reconfiguration destroys only
        /// the previous helper-owned children and leaves the supplied tower hierarchy intact.
        /// </summary>
        public void Configure(Transform root, TowerArchetype archetype)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(TowerActionRig));
            }
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }
            if (!Enum.IsDefined(typeof(TowerArchetype), archetype))
            {
                throw new ArgumentOutOfRangeException(nameof(archetype));
            }

            DestroyOwnedHierarchy();
            ClearPartReferences();
            _archetype = archetype;
            _attackStartedAt = float.NegativeInfinity;

            _rigObject = new GameObject("Tower Action Rig - " + archetype);
            _rigObject.transform.SetParent(root, false);
            _rigObject.transform.localPosition = Vector3.zero;
            _rigObject.transform.localRotation = Quaternion.identity;
            _rigObject.transform.localScale = Vector3.one;

            var crewTexture = Resources.Load<Texture2D>(PaintedTowerCrew.CrewResource);
            if (root.Find("P9 Painted Base") != null && crewTexture != null)
            {
                _painted = new PaintedTowerCrew(_rigObject.transform, archetype, crewTexture);
                _actor = _painted.Actor;
                MuzzleAnchor = _painted.Muzzle;
                Tick(0f);
                return;
            }

            switch (archetype)
            {
                case TowerArchetype.JiNu:
                    BuildJiNu();
                    break;
                case TowerArchetype.SuiHuo:
                    BuildSuiHuo();
                    break;
                case TowerArchetype.SiLing:
                    BuildSiLing();
                    break;
                case TowerArchetype.SheBing:
                    BuildSheBing();
                    break;
            }

            MuzzleAnchor = CreateNode(_weapon, "MuzzleAnchor", Vector3.zero);
            Tick(0f);
        }

        /// <summary>
        /// Starts the tower-specific wind-up/release/recovery pose. Pass the same absolute,
        /// scaled battle time that is supplied to <see cref="Tick"/>.
        /// </summary>
        public void TriggerAttack(float now)
        {
            if (!IsAvailable || !IsFinite(now))
            {
                return;
            }

            // Multiple guards share a barracks rig. Coalesce their attacks until recovery;
            // high-rate JiNu completes its 0.30s action before its shortest 10-tick cooldown.
            if (now >= _attackStartedAt &&
                now - _attackStartedAt < CombatVisualTimeline.AttackDuration(_archetype))
            {
                return;
            }
            _attackStartedAt = now;
            Tick(now);
        }

        /// <summary>Advances idle motion and any attack pose using absolute battle time.</summary>
        public void Tick(float now)
        {
            if (!IsAvailable || !IsFinite(now))
            {
                return;
            }

            var elapsed = now - _attackStartedAt;
            var duration = CombatVisualTimeline.AttackDuration(_archetype);
            var attacking = elapsed >= 0f && elapsed < duration;
            var phase = attacking ? Mathf.Clamp01(elapsed / duration) : 1f;
            SamplePose(now, phase, attacking);
        }

        /// <summary>Hold the actual release pose for the frame that creates the projectile.</summary>
        public void ShowReleaseFrame(float now)
        {
            if (IsAvailable && IsFinite(now))
                SamplePose(now, CombatVisualTimeline.ReleasePhase(_archetype), true);
        }

        private void SamplePose(float now, float phase, bool attacking)
        {
            if (_painted != null) { _painted.Sample(now, phase, attacking); return; }
            switch (_archetype)
            {
                case TowerArchetype.JiNu:
                    TickJiNu(now, phase, attacking);
                    break;
                case TowerArchetype.SuiHuo:
                    TickSuiHuo(now, phase, attacking);
                    break;
                case TowerArchetype.SiLing:
                    TickSiLing(now, phase, attacking);
                    break;
                case TowerArchetype.SheBing:
                    TickSheBing(now, phase, attacking);
                    break;
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            DestroyOwnedHierarchy();
            ClearPartReferences();
        }

        private void BuildJiNu()
        {
            var root = _rigObject.transform;
            _actor = CreateNode(root, "JiNu Archer", new Vector3(0.015f, 0.695f, ForegroundZ));
            CreatePart(_actor, "Archer Tunic", Shape.Quad, new Color(0.20f, 0.43f, 0.24f),
                new Vector3(0f, 0.055f, 0f), new Vector3(0.090f, 0.130f, 1f), 23);
            _head = CreatePart(_actor, "Archer Head", Shape.Disc, new Color(1f, 0.72f, 0.42f),
                new Vector3(0f, 0.145f, -0.002f), new Vector3(0.077f, 0.077f, 1f), 26);
            CreatePart(_head, "Archer Hood", Shape.Triangle, new Color(0.12f, 0.31f, 0.17f),
                new Vector3(0f, 0.025f, -0.002f), new Vector3(0.100f, 0.064f, 1f), 27);

            _leftArm = CreatePivotPart(_actor, "Bow Arm", new Vector3(0.032f, 0.105f, -0.004f),
                new Vector3(0.052f, 0f, 0f), new Vector3(0.105f, 0.024f, 1f),
                new Color(0.90f, 0.58f, 0.30f), 25);
            _rightArm = CreatePivotPart(_actor, "Draw Arm", new Vector3(0.015f, 0.100f, -0.005f),
                new Vector3(-0.040f, 0f, 0f), new Vector3(0.082f, 0.025f, 1f),
                new Color(0.90f, 0.58f, 0.30f), 25);
            _weapon = CreatePart(_actor, "Draw Bow", Shape.Bow, new Color(0.54f, 0.26f, 0.09f),
                new Vector3(0.132f, 0.103f, -0.007f), new Vector3(0.145f, 0.190f, 1f), 27);
            _accentB = CreatePivotPart(_actor, "Upper Bow String", new Vector3(0.128f, 0.105f, -0.009f),
                new Vector3(-0.028f, 0.042f, 0f), new Vector3(0.010f, 0.105f, 1f),
                new Color(0.96f, 0.88f, 0.65f, 0.92f), 28);
            _accentC = CreatePivotPart(_actor, "Lower Bow String", new Vector3(0.128f, 0.101f, -0.009f),
                new Vector3(-0.028f, -0.042f, 0f), new Vector3(0.010f, 0.105f, 1f),
                new Color(0.96f, 0.88f, 0.65f, 0.92f), 28);
            _projectile = CreatePart(_actor, "Nocked Arrow", Shape.Arrow, new Color(0.95f, 0.78f, 0.24f),
                new Vector3(0.125f, 0.103f, -0.012f), new Vector3(0.180f, 0.055f, 1f), 30);
            _projectile.gameObject.SetActive(false);
        }

        private void BuildSuiHuo()
        {
            var root = _rigObject.transform;
            _actor = CreateNode(root, "SuiHuo Stoker", new Vector3(-0.095f, 0.620f, ForegroundZ));
            CreatePart(_actor, "Stoker Apron", Shape.Quad, new Color(0.40f, 0.19f, 0.10f),
                new Vector3(0f, 0.055f, 0f), new Vector3(0.100f, 0.125f, 1f), 23);
            _head = CreatePart(_actor, "Stoker Head", Shape.Disc, new Color(0.98f, 0.65f, 0.34f),
                new Vector3(0f, 0.143f, -0.002f), new Vector3(0.078f, 0.078f, 1f), 26);
            CreatePart(_head, "Stoker Cap", Shape.Triangle, new Color(0.62f, 0.12f, 0.07f),
                new Vector3(0f, 0.027f, -0.002f), new Vector3(0.110f, 0.065f, 1f), 27);
            _leftArm = CreatePivotPart(_actor, "Bellows Arm", new Vector3(0.035f, 0.105f, -0.004f),
                new Vector3(0.050f, 0f, 0f), new Vector3(0.105f, 0.028f, 1f),
                new Color(0.92f, 0.52f, 0.25f), 25);

            _weapon = CreatePart(root, "Furnace Core", Shape.Disc, new Color(1f, 0.34f, 0.04f, 0.96f),
                new Vector3(0.070f, 0.665f, ForegroundZ - 0.006f), new Vector3(0.105f, 0.075f, 1f), 27);
            _accentA = CreatePart(root, "Furnace Flame", Shape.Flame, new Color(1f, 0.74f, 0.08f, 0.96f),
                new Vector3(0.070f, 0.725f, ForegroundZ - 0.009f), new Vector3(0.105f, 0.160f, 1f), 29);
            _accentB = CreatePart(root, "Smoke Puff A", Shape.Disc, new Color(0.27f, 0.25f, 0.24f, 0.62f),
                new Vector3(0.145f, 0.805f, ForegroundZ), new Vector3(0.075f, 0.055f, 1f), 20);
            _accentC = CreatePart(root, "Smoke Puff B", Shape.Disc, new Color(0.38f, 0.31f, 0.26f, 0.48f),
                new Vector3(0.190f, 0.845f, ForegroundZ + 0.001f), new Vector3(0.065f, 0.045f, 1f), 19);
        }

        private void BuildSiLing()
        {
            var root = _rigObject.transform;
            _actor = CreateNode(root, "SiLing Caster", new Vector3(0f, 0.690f, ForegroundZ));
            CreatePart(_actor, "Caster Robe", Shape.Triangle, new Color(0.08f, 0.36f, 0.43f),
                new Vector3(0f, 0.060f, 0f), new Vector3(0.135f, 0.155f, 1f), 23);
            _head = CreatePart(_actor, "Caster Head", Shape.Disc, new Color(0.95f, 0.66f, 0.38f),
                new Vector3(0f, 0.155f, -0.002f), new Vector3(0.076f, 0.076f, 1f), 26);
            CreatePart(_head, "Caster Hat", Shape.Triangle, new Color(0.05f, 0.25f, 0.34f),
                new Vector3(0f, 0.035f, -0.003f), new Vector3(0.130f, 0.085f, 1f), 28);
            _leftArm = CreatePivotPart(_actor, "Caster Left Hand", new Vector3(-0.035f, 0.110f, -0.005f),
                new Vector3(-0.045f, 0f, 0f), new Vector3(0.090f, 0.026f, 1f),
                new Color(0.22f, 0.67f, 0.71f), 26);
            _rightArm = CreatePivotPart(_actor, "Caster Right Hand", new Vector3(0.035f, 0.110f, -0.005f),
                new Vector3(0.045f, 0f, 0f), new Vector3(0.090f, 0.026f, 1f),
                new Color(0.22f, 0.67f, 0.71f), 26);

            _weapon = CreatePart(root, "Spirit Orb", Shape.Disc, new Color(0.18f, 0.92f, 1f, 0.92f),
                new Vector3(0f, 0.905f, ForegroundZ - 0.012f), new Vector3(0.095f, 0.095f, 1f), 31);
            _accentA = CreatePart(root, "Left Talisman", Shape.Rune, new Color(1f, 0.82f, 0.18f, 0.94f),
                new Vector3(-0.135f, 0.820f, ForegroundZ - 0.006f), new Vector3(0.052f, 0.105f, 1f), 29);
            _accentB = CreatePart(root, "Right Talisman", Shape.Rune, new Color(1f, 0.52f, 0.12f, 0.94f),
                new Vector3(0.135f, 0.820f, ForegroundZ - 0.006f), new Vector3(0.052f, 0.105f, 1f), 29);
            _accentC = CreatePart(root, "Spell Halo", Shape.Rune, new Color(0.30f, 0.93f, 1f, 0.58f),
                new Vector3(0f, 0.905f, ForegroundZ - 0.008f), new Vector3(0.165f, 0.165f, 1f), 28);
        }

        private void BuildSheBing()
        {
            var root = _rigObject.transform;
            _actor = CreateNode(root, "SheBing Guard", new Vector3(-0.035f, 0.630f, ForegroundZ));
            CreatePart(_actor, "Guard Armour", Shape.Quad, new Color(0.52f, 0.18f, 0.10f),
                new Vector3(0f, 0.065f, 0f), new Vector3(0.110f, 0.145f, 1f), 23);
            _head = CreatePart(_actor, "Guard Head", Shape.Disc, new Color(0.94f, 0.62f, 0.34f),
                new Vector3(0f, 0.165f, -0.002f), new Vector3(0.078f, 0.078f, 1f), 26);
            CreatePart(_head, "Guard Helmet", Shape.Triangle, new Color(0.20f, 0.34f, 0.35f),
                new Vector3(0f, 0.035f, -0.003f), new Vector3(0.120f, 0.080f, 1f), 28);
            _rightArm = CreatePivotPart(_actor, "Spear Arm", new Vector3(0.040f, 0.120f, -0.006f),
                new Vector3(0.045f, 0f, 0f), new Vector3(0.095f, 0.030f, 1f),
                new Color(0.78f, 0.38f, 0.18f), 26);
            _weapon = CreatePivotPart(_actor, "Raised Spear", new Vector3(0.085f, 0.115f, -0.010f),
                new Vector3(0.150f, 0f, 0f), new Vector3(0.310f, 0.018f, 1f),
                new Color(0.55f, 0.30f, 0.12f), 29);
            CreatePart(_weapon, "Spear Head", Shape.Triangle, new Color(0.82f, 0.88f, 0.84f),
                new Vector3(0.310f, 0f, -0.002f), new Vector3(0.060f, 0.052f, 1f), 31,
                Quaternion.Euler(0f, 0f, -90f));

            _accentA = CreatePivotPart(root, "Barracks Flag Pole", new Vector3(-0.145f, 0.630f, ForegroundZ),
                new Vector3(0f, 0.155f, 0f), new Vector3(0.018f, 0.320f, 1f),
                new Color(0.40f, 0.22f, 0.10f), 22);
            _accentB = CreatePart(_accentA, "Barracks Flag", Shape.Triangle, new Color(0.82f, 0.16f, 0.08f),
                new Vector3(0.075f, 0.270f, -0.005f), new Vector3(0.155f, 0.110f, 1f), 27,
                Quaternion.Euler(0f, 0f, -90f));
            _accentC = CreatePart(_actor, "Guard Shield", Shape.Disc, new Color(0.15f, 0.39f, 0.42f),
                new Vector3(-0.065f, 0.075f, -0.008f), new Vector3(0.100f, 0.125f, 1f), 28);
        }

        private void TickJiNu(float now, float phase, bool attacking)
        {
            var idle = Mathf.Sin(now * 3.4f) * 0.006f;
            var draw = attacking ? WindupRelease(phase, 0.46f, 0.60f) : 0f;
            var recoil = attacking ? Bell(phase, 0.53f, 0.79f) : 0f;

            _actor.localPosition = new Vector3(0.015f - draw * 0.018f + recoil * 0.025f,
                0.695f + idle - recoil * 0.008f, ForegroundZ);
            _actor.localRotation = Quaternion.Euler(0f, 0f, draw * 7f - recoil * 10f);
            _head.localRotation = Quaternion.Euler(0f, 0f, -draw * 7f + idle * 65f);
            _leftArm.localRotation = Quaternion.Euler(0f, 0f, draw * 10f - 4f);
            _rightArm.localRotation = Quaternion.Euler(0f, 0f, 180f - draw * 32f);
            _weapon.localPosition = new Vector3(0.132f - draw * 0.012f, 0.103f, -0.007f);
            _weapon.localScale = new Vector3(0.145f - draw * 0.025f, 0.190f, 1f);
            _accentB.localRotation = Quaternion.Euler(0f, 0f, 34f + draw * 18f);
            _accentC.localRotation = Quaternion.Euler(0f, 0f, -34f - draw * 18f);

            var arrowVisible = attacking && phase >= 0.34f &&
                phase < CombatVisualTimeline.ReleasePhase(_archetype);
            _projectile.gameObject.SetActive(arrowVisible);
            if (arrowVisible)
            {
                _projectile.localPosition = new Vector3(0.070f - draw * 0.060f, 0.103f, -0.012f);
                _projectile.localScale = new Vector3(0.180f, 0.055f, 1f);
            }
        }

        private void TickSuiHuo(float now, float phase, bool attacking)
        {
            var idle = Mathf.Sin(now * 3.1f);
            var pump = attacking ? WindupRelease(phase, 0.52f, 0.70f) : 0f;
            var blast = attacking ? Bell(phase, 0.53f, 0.91f) : 0f;

            _actor.localPosition = new Vector3(-0.095f, 0.620f + idle * 0.006f, ForegroundZ);
            _head.localRotation = Quaternion.Euler(0f, 0f, idle * 2f - pump * 7f);
            _leftArm.localRotation = Quaternion.Euler(0f, 0f, -18f - pump * 55f);

            var corePulse = 1f + Mathf.Sin(now * 8.2f) * 0.08f + pump * 0.32f;
            _weapon.localScale = new Vector3(0.105f, 0.075f, 1f) * corePulse;
            _weapon.localPosition = new Vector3(0.070f, 0.665f + pump * 0.010f,
                ForegroundZ - 0.006f);
            _accentA.localPosition = new Vector3(0.070f + idle * 0.004f,
                0.725f + blast * 0.040f, ForegroundZ - 0.009f);
            _accentA.localScale = new Vector3(0.105f + blast * 0.080f,
                0.160f + pump * 0.075f + blast * 0.085f, 1f);
            _accentA.localRotation = Quaternion.Euler(0f, 0f, idle * 4f);

            var smokeCycle = Mathf.Repeat(now * 0.72f + blast * 0.28f, 1f);
            _accentB.localPosition = new Vector3(0.145f + smokeCycle * 0.035f,
                0.805f + smokeCycle * 0.085f, ForegroundZ);
            _accentB.localScale = Vector3.one * Mathf.Lerp(0.045f, 0.090f, smokeCycle);
            var secondCycle = Mathf.Repeat(smokeCycle + 0.52f, 1f);
            _accentC.localPosition = new Vector3(0.178f + secondCycle * 0.050f,
                0.835f + secondCycle * 0.095f, ForegroundZ + 0.001f);
            _accentC.localScale = Vector3.one * Mathf.Lerp(0.035f, 0.078f, secondCycle);
        }

        private void TickSiLing(float now, float phase, bool attacking)
        {
            var idle = Mathf.Sin(now * 2.8f);
            var cast = attacking ? WindupRelease(phase, 0.54f, 0.78f) : 0f;
            var release = attacking ? Bell(phase, 0.57f, 0.96f) : 0f;

            _actor.localPosition = new Vector3(0f, 0.690f + idle * 0.009f, ForegroundZ);
            _actor.localRotation = Quaternion.Euler(0f, 0f, idle * 1.6f);
            _head.localRotation = Quaternion.Euler(0f, 0f, -idle * 2.5f);
            _leftArm.localRotation = Quaternion.Euler(0f, 0f, 198f + cast * 48f);
            _rightArm.localRotation = Quaternion.Euler(0f, 0f, -18f - cast * 48f);

            var orbit = now * 3.6f;
            _weapon.localPosition = new Vector3(Mathf.Sin(orbit) * 0.012f,
                0.905f + idle * 0.010f + cast * 0.060f + release * 0.040f,
                ForegroundZ - 0.012f);
            var orbScale = 0.095f + cast * 0.055f + release * 0.060f;
            _weapon.localScale = new Vector3(orbScale, orbScale, 1f);
            _weapon.localRotation = Quaternion.Euler(0f, 0f, now * 140f);

            _accentA.localPosition = new Vector3(-0.135f - cast * 0.025f,
                0.820f + Mathf.Sin(now * 4.0f) * 0.012f + cast * 0.045f,
                ForegroundZ - 0.006f);
            _accentA.localRotation = Quaternion.Euler(0f, 0f, -12f - cast * 22f + idle * 4f);
            _accentB.localPosition = new Vector3(0.135f + cast * 0.025f,
                0.820f + Mathf.Sin(now * 4.0f + 1.7f) * 0.012f + cast * 0.045f,
                ForegroundZ - 0.006f);
            _accentB.localRotation = Quaternion.Euler(0f, 0f, 12f + cast * 22f - idle * 4f);
            _accentC.localPosition = _weapon.localPosition + new Vector3(0f, 0f, 0.004f);
            var haloScale = 0.165f + cast * 0.085f;
            _accentC.localScale = new Vector3(haloScale, haloScale, 1f);
            _accentC.localRotation = Quaternion.Euler(0f, 0f, -now * 95f - cast * 90f);
        }

        private void TickSheBing(float now, float phase, bool attacking)
        {
            var idle = Mathf.Sin(now * 3.0f);
            var raise = attacking ? WindupRelease(phase, 0.42f, 0.72f) : 0f;
            var thrust = attacking ? Bell(phase, 0.43f, 0.76f) : 0f;

            _actor.localPosition = new Vector3(-0.035f + thrust * 0.055f,
                0.630f + Mathf.Abs(idle) * 0.006f - thrust * 0.006f, ForegroundZ);
            _actor.localRotation = Quaternion.Euler(0f, 0f, -raise * 5f + thrust * 8f);
            _head.localRotation = Quaternion.Euler(0f, 0f, idle * 2f + raise * 4f);
            _rightArm.localRotation = Quaternion.Euler(0f, 0f, -12f + raise * 42f - thrust * 36f);
            _weapon.localRotation = Quaternion.Euler(0f, 0f, -18f + raise * 56f - thrust * 61f);
            _weapon.localPosition = new Vector3(0.085f + thrust * 0.045f,
                0.115f + raise * 0.030f, -0.010f);
            _accentC.localRotation = Quaternion.Euler(0f, 0f, -idle * 3f + thrust * 8f);

            _accentA.localRotation = Quaternion.Euler(0f, 0f, idle * 2.2f - thrust * 5f);
            _accentB.localRotation = Quaternion.Euler(0f, 0f,
                -90f + Mathf.Sin(now * 5.5f) * 5f + thrust * 18f);
            _accentB.localScale = new Vector3(0.155f + Mathf.Abs(idle) * 0.012f,
                0.110f, 1f);
        }

        private static Transform CreateNode(Transform parent, string name, Vector3 localPosition)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = localPosition;
            node.localRotation = Quaternion.identity;
            node.localScale = Vector3.one;
            return node;
        }

        private static Transform CreatePivotPart(Transform parent, string name, Vector3 pivot,
            Vector3 childOffset, Vector3 scale, Color color, int sortingOrder)
        {
            var pivotTransform = CreateNode(parent, name + " Pivot", pivot);
            CreatePart(pivotTransform, name, Shape.Quad, color, childOffset, scale, sortingOrder);
            return pivotTransform;
        }

        private static Transform CreatePart(Transform parent, string name, Shape shape, Color color,
            Vector3 localPosition, Vector3 localScale, int sortingOrder,
            Quaternion? localRotation = null)
        {
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localRotation = localRotation ?? Quaternion.identity;
            part.transform.localScale = localScale;

            var filter = part.AddComponent<MeshFilter>();
            filter.sharedMesh = GetMesh(shape);
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = GetSharedMaterial();
            renderer.sortingOrder = sortingOrder;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

            var propertyBlock = new MaterialPropertyBlock();
            propertyBlock.SetColor("_White", color);
            propertyBlock.SetColor("_BaseColor", color);
            propertyBlock.SetColor("_Color", color);
            renderer.SetPropertyBlock(propertyBlock);
            renderer.enabled = renderer.sharedMaterial != null;
            return part.transform;
        }

        private static Material GetSharedMaterial()
        {
            if (_sharedMaterial != null)
            {
                return _sharedMaterial;
            }

            var shader = Shader.Find("Universal Render Pipeline/2D/Mesh2D-Lit-Default");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            }
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }
            if (shader == null)
            {
                if (!_warnedAboutShader)
                {
                    _warnedAboutShader = true;
                    Debug.LogWarning("[TowerActionRig] No compatible shader found; tower action layers are hidden.");
                }
                return null;
            }

            _sharedMaterial = new Material(shader)
            {
                name = "Tower Action Rig Shared Material",
                renderQueue = 3010
            };
            if (_sharedMaterial.HasProperty("_MainTex"))
            {
                _sharedMaterial.SetTexture("_MainTex", Texture2D.whiteTexture);
            }
            SetMaterialColor(_sharedMaterial, "_White", Color.white);
            SetMaterialColor(_sharedMaterial, "_BaseColor", Color.white);
            SetMaterialColor(_sharedMaterial, "_Color", Color.white);
            return _sharedMaterial;
        }

        private static void SetMaterialColor(Material material, string property, Color color)
        {
            if (material.HasProperty(property))
            {
                material.SetColor(property, color);
            }
        }

        private static Mesh GetMesh(Shape shape)
        {
            if (MeshCache.TryGetValue(shape, out var cached) && cached != null)
            {
                return cached;
            }

            Mesh mesh;
            switch (shape)
            {
                case Shape.Disc:
                    mesh = CreateDiscMesh("Tower Rig Disc", 14);
                    break;
                case Shape.Triangle:
                    mesh = CreatePolygonMesh("Tower Rig Triangle", new[]
                    {
                        new Vector2(-0.5f, -0.5f),
                        new Vector2(0.5f, -0.5f),
                        new Vector2(0f, 0.5f)
                    });
                    break;
                case Shape.Arrow:
                    mesh = CreatePolygonMesh("Tower Rig Arrow", new[]
                    {
                        new Vector2(-0.50f, -0.12f),
                        new Vector2(0.18f, -0.12f),
                        new Vector2(0.18f, -0.30f),
                        new Vector2(0.50f, 0f),
                        new Vector2(0.18f, 0.30f),
                        new Vector2(0.18f, 0.12f),
                        new Vector2(-0.50f, 0.12f)
                    });
                    break;
                case Shape.Bow:
                    mesh = CreateArcMesh("Tower Rig Bow", 12, -78f, 78f, 0.62f);
                    break;
                case Shape.Flame:
                    mesh = CreatePolygonMesh("Tower Rig Flame", new[]
                    {
                        new Vector2(0f, 0.5f),
                        new Vector2(0.22f, 0.15f),
                        new Vector2(0.46f, -0.10f),
                        new Vector2(0.30f, -0.48f),
                        new Vector2(0f, -0.38f),
                        new Vector2(-0.30f, -0.48f),
                        new Vector2(-0.46f, -0.10f),
                        new Vector2(-0.18f, 0.05f)
                    });
                    break;
                case Shape.Rune:
                    mesh = CreateRuneMesh();
                    break;
                default:
                    mesh = CreateQuadMesh();
                    break;
            }

            MeshCache[shape] = mesh;
            return mesh;
        }

        private static Mesh CreateQuadMesh()
        {
            var mesh = new Mesh { name = "Tower Rig Quad" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f)
            };
            mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            FinalizeFacingMesh(mesh);
            return mesh;
        }

        private static Mesh CreateDiscMesh(string name, int segments)
        {
            var vertices = new Vector3[segments + 1];
            var triangles = new int[segments * 3];
            vertices[0] = Vector3.zero;
            for (var index = 0; index < segments; index++)
            {
                var angle = index * Mathf.PI * 2f / segments;
                vertices[index + 1] = new Vector3(Mathf.Cos(angle) * 0.5f,
                    Mathf.Sin(angle) * 0.5f, 0f);
                var next = (index + 1) % segments;
                triangles[index * 3] = 0;
                triangles[index * 3 + 1] = index + 1;
                triangles[index * 3 + 2] = next + 1;
            }

            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
            FinalizeFacingMesh(mesh);
            return mesh;
        }

        private static Mesh CreatePolygonMesh(string name, IReadOnlyList<Vector2> points)
        {
            var vertices = new Vector3[points.Count + 1];
            var triangles = new int[points.Count * 3];
            vertices[0] = Vector3.zero;
            for (var index = 0; index < points.Count; index++)
            {
                vertices[index + 1] = new Vector3(points[index].x, points[index].y, 0f);
                var next = (index + 1) % points.Count;
                triangles[index * 3] = 0;
                triangles[index * 3 + 1] = index + 1;
                triangles[index * 3 + 2] = next + 1;
            }

            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
            FinalizeFacingMesh(mesh);
            return mesh;
        }

        private static Mesh CreateArcMesh(string name, int segments, float startDegrees,
            float endDegrees, float innerRadius)
        {
            var vertices = new Vector3[(segments + 1) * 2];
            var triangles = new int[segments * 6];
            for (var index = 0; index <= segments; index++)
            {
                var t = (float)index / segments;
                var angle = Mathf.Lerp(startDegrees, endDegrees, t) * Mathf.Deg2Rad;
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                vertices[index * 2] = direction * innerRadius * 0.5f;
                vertices[index * 2 + 1] = direction * 0.5f;
                if (index == segments)
                {
                    continue;
                }

                var triangle = index * 6;
                triangles[triangle] = index * 2;
                triangles[triangle + 1] = index * 2 + 3;
                triangles[triangle + 2] = index * 2 + 1;
                triangles[triangle + 3] = index * 2;
                triangles[triangle + 4] = index * 2 + 2;
                triangles[triangle + 5] = index * 2 + 3;
            }

            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
            FinalizeFacingMesh(mesh);
            return mesh;
        }

        private static Mesh CreateRuneMesh()
        {
            // A hollow-looking diamond made from four slim quads in one cached mesh.
            var vertices = new List<Vector3>(16);
            var triangles = new List<int>(24);
            var corners = new[]
            {
                new Vector2(0f, 0.50f),
                new Vector2(0.50f, 0f),
                new Vector2(0f, -0.50f),
                new Vector2(-0.50f, 0f)
            };
            for (var edge = 0; edge < 4; edge++)
            {
                var from = corners[edge];
                var to = corners[(edge + 1) % 4];
                var direction = (to - from).normalized;
                var normal = new Vector2(-direction.y, direction.x) * 0.07f;
                var first = vertices.Count;
                vertices.Add(new Vector3(from.x - normal.x, from.y - normal.y, 0f));
                vertices.Add(new Vector3(from.x + normal.x, from.y + normal.y, 0f));
                vertices.Add(new Vector3(to.x - normal.x, to.y - normal.y, 0f));
                vertices.Add(new Vector3(to.x + normal.x, to.y + normal.y, 0f));
                triangles.Add(first);
                triangles.Add(first + 1);
                triangles.Add(first + 2);
                triangles.Add(first + 2);
                triangles.Add(first + 1);
                triangles.Add(first + 3);
            }

            var mesh = new Mesh { name = "Tower Rig Rune" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            FinalizeFacingMesh(mesh);
            return mesh;
        }

        private static void FinalizeFacingMesh(Mesh mesh)
        {
            var vertices = mesh.vertices;
            // Normalize actual triangle winding, not just normals. Polygon inputs include
            // both clockwise and counterclockwise contours; URP can cull their back faces.
            var triangles = mesh.triangles;
            for (var index = 0; index < triangles.Length; index += 3)
            {
                var a = vertices[triangles[index]];
                var b = vertices[triangles[index + 1]];
                var c = vertices[triangles[index + 2]];
                if (Vector3.Cross(b - a, c - a).z > 0f)
                {
                    var swap = triangles[index + 1];
                    triangles[index + 1] = triangles[index + 2];
                    triangles[index + 2] = swap;
                }
            }
            mesh.triangles = triangles;
            var normals = new Vector3[vertices.Length];
            var uv = new Vector2[vertices.Length];
            for (var index = 0; index < vertices.Length; index++)
            {
                normals[index] = Vector3.back;
                uv[index] = new Vector2(vertices[index].x + 0.5f, vertices[index].y + 0.5f);
            }
            mesh.normals = normals;
            mesh.uv = uv;
            mesh.RecalculateBounds();
        }

        private void DestroyOwnedHierarchy()
        {
            _painted?.Dispose();
            _painted = null;
            if (_rigObject == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(_rigObject);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(_rigObject);
            }
            _rigObject = null;
        }

        private void ClearPartReferences()
        {
            _actor = null;
            _head = null;
            _leftArm = null;
            _rightArm = null;
            _weapon = null;
            _accentA = null;
            _accentB = null;
            _accentC = null;
            _projectile = null;
            MuzzleAnchor = null;
        }

        private static float WindupRelease(float phase, float releaseStart, float releaseEnd)
        {
            if (phase <= releaseStart)
            {
                return Smooth01(phase / Mathf.Max(0.001f, releaseStart));
            }
            if (phase < releaseEnd)
            {
                return 1f - Smooth01((phase - releaseStart) /
                                     Mathf.Max(0.001f, releaseEnd - releaseStart));
            }
            return 0f;
        }

        private static float Bell(float phase, float start, float end)
        {
            if (phase <= start || phase >= end)
            {
                return 0f;
            }
            return Mathf.Sin((phase - start) / Mathf.Max(0.001f, end - start) * Mathf.PI);
        }

        private static float Smooth01(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }

        private static float EaseOut(float value)
        {
            value = Mathf.Clamp01(value);
            return 1f - (1f - value) * (1f - value);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
