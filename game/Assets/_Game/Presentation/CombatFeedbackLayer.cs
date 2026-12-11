using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShanhaiTD.Presentation
{
    /// <summary>
    /// Lightweight, manually-ticked cartoon combat effects for the battle RenderTexture.
    /// All visuals are collider-free meshes parented to the supplied 3D model-layer root.
    /// The layer owns its runtime material, meshes and a bounded pool, so callers must Dispose it.
    /// </summary>
    public sealed class CombatFeedbackLayer : IDisposable
    {
        public enum ProjectileStyle
        {
            Bolt,
            Arrow,
            Orb,
            Arcane
        }

        private enum EffectKind
        {
            Projectile,
            Impact,
            BodyImpact,
            Explosion,
            Death,
            Particle,
            Smoke,
            Trail
        }

        private sealed class EffectSlot
        {
            public GameObject Root;
            public MeshFilter Filter;
            public MeshRenderer Renderer;
            public readonly MaterialPropertyBlock PropertyBlock = new MaterialPropertyBlock();
            public EffectKind Kind;
            public ProjectileStyle ProjectileStyle;
            public Vector3 From;
            public Vector3 To;
            public Transform Target;
            public Vector3 TargetOffset;
            public Color Color;
            public float Age;
            public float Duration;
            public float ArcHeight;
            public float Size;
            public float Delay;
            public float Stretch;
            public Quaternion Rotation;
        }

        private const float GroundLift = 0.025f;
        private const int DefaultCapacity = 128;
        private const float MinimumDuration = 0.04f;

        private readonly GameObject _root;
        private readonly int _capacity;
        private readonly List<EffectSlot> _active;
        private readonly Stack<EffectSlot> _pool;
        private readonly Mesh _orbMesh;
        private readonly Mesh _arrowMesh;
        private readonly Mesh _boltMesh;
        private readonly Mesh _arcaneMesh;
        private readonly Mesh _ringMesh;
        private readonly Mesh _softMesh;
        private readonly Mesh _sparkMesh;
        private readonly Mesh _runeRingMesh;
        private readonly Material _material;

        private int _slotCount;
        private bool _disposed;

        public CombatFeedbackLayer(Transform parent, int capacity = DefaultCapacity)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            _capacity = Mathf.Max(8, capacity);
            _active = new List<EffectSlot>(_capacity);
            _pool = new Stack<EffectSlot>(_capacity);

            _root = new GameObject("Combat Feedback Layer");
            _root.transform.SetParent(parent, false);

            _material = CreateEffectMaterial();
            _orbMesh = CreateOctahedronMesh("Combat FX Orb");
            _arrowMesh = CreateArrowMesh("Combat FX Arrow", false);
            _boltMesh = CreateArrowMesh("Combat FX Bolt", true);
            _arcaneMesh = CreateRadialMesh("Combat FX Arcane", 6, 0.45f, 1f);
            _ringMesh = CreateRingMesh("Combat FX Ring", 24, 0.62f);
            _softMesh = CreateSoftDisc();
            _sparkMesh = CreateRadialMesh("Combat FX Spark", 4, 0.12f, 1f);
            _runeRingMesh = CreateRingMesh("Combat FX Jade Ring", 32, 0.90f);
            foreach (var mesh in new[] { _orbMesh, _arrowMesh, _boltMesh, _arcaneMesh, _ringMesh, _sparkMesh, _runeRingMesh })
            {
                var colors = new Color[mesh.vertexCount];
                for (var i = 0; i < colors.Length; i++) colors[i] = Color.white;
                mesh.colors = colors;
            }

            if (_material == null)
            {
                Debug.LogWarning("[CombatFeedback] No compatible shader found; combat effects are disabled.");
            }
        }

        public int ActiveCount => _active.Count;

        public Quaternion BodyImpactRotation { get; set; } = Quaternion.Euler(-30f, 0f, 0f);

        public bool IsAvailable => !_disposed && _root != null && _material != null;

        /// <summary>
        /// Spawns a pooled projectile. The supplied points are world-space positions, so callers
        /// can pass an elevated tower muzzle and a low enemy contact point directly.
        /// </summary>
        public void SpawnProjectile(Vector3 from, Vector3 to, ProjectileStyle style, Color color,
            float duration = 0.28f, float arcHeight = 0.35f, float size = 0.22f,
            Transform target = null, Vector3 targetOffset = default)
        {
            if (!IsAvailable)
            {
                return;
            }

            var slot = Acquire();
            slot.Kind = EffectKind.Projectile;
            slot.ProjectileStyle = style;
            slot.From = from;
            slot.Target = target;
            slot.TargetOffset = targetOffset;
            slot.To = target != null ? target.position + targetOffset : to;
            slot.Color = color;
            slot.Age = 0f;
            slot.Duration = Mathf.Max(MinimumDuration, duration);
            slot.ArcHeight = Mathf.Max(0f, arcHeight);
            slot.Size = Mathf.Max(0.02f, size);
            slot.Filter.sharedMesh = ProjectileMesh(style);
            slot.Renderer.sortingOrder = 32;
            slot.Root.transform.position = from;
            slot.Root.transform.rotation = Quaternion.identity;
            slot.Root.transform.localScale = Vector3.one * slot.Size;
            ApplyColor(slot, color);
            slot.Root.SetActive(true);
            _active.Add(slot);
            UpdateProjectile(slot, 0f);
            // Three short, clock-driven afterimages: no realtime particle system or
            // unbounded allocation, and no emissions while iterating the active pool.
            for (var i = 1; i <= 3; i++)
            {
                var trail = Acquire();
                trail.Kind = EffectKind.Trail;
                trail.ProjectileStyle = style;
                trail.From = from;
                trail.To = to;
                trail.Target = target;
                trail.TargetOffset = targetOffset;
                trail.Color = WithAlpha(color, 0.48f - i * 0.09f);
                trail.Age = 0f;
                trail.Duration = Mathf.Max(MinimumDuration, duration);
                trail.Delay = i * 0.10f;
                trail.ArcHeight = Mathf.Max(0f, arcHeight);
                trail.Size = size * (1.15f - i * 0.17f);
                trail.Filter.sharedMesh = style == ProjectileStyle.Arrow ? _sparkMesh : _softMesh;
                trail.Renderer.sortingOrder = 31;
                trail.Root.SetActive(true);
                _active.Add(trail);
                UpdateTrail(trail, 0f);
            }
            SpawnParticle(from, Vector3.zero, new Color(1f, 0.93f, 0.69f, 0.85f),
                style == ProjectileStyle.Arrow ? 0.11f : 0.20f, 0.10f, true);
        }

        /// <summary>
        /// Spawns a ground-locked contact ring or a stronger radial explosion.
        /// </summary>
        public void SpawnImpact(Vector3 position, Color color, float radius = 0.42f,
            bool explosive = false)
        {
            if (!IsAvailable)
            {
                return;
            }

            var slot = Acquire();
            slot.Kind = explosive ? EffectKind.Explosion : EffectKind.Impact;
            slot.Target = null;
            slot.Color = color;
            slot.Age = 0f;
            slot.Duration = explosive ? 0.42f : 0.25f;
            slot.Size = Mathf.Max(0.05f, radius);
            slot.Filter.sharedMesh = explosive ? _runeRingMesh : _ringMesh;
            slot.Renderer.sortingOrder = explosive ? 29 : 27;
            slot.Root.transform.position = GroundPosition(position);
            slot.Root.transform.rotation = Quaternion.identity;
            slot.Root.transform.localScale = Vector3.one * slot.Size * 0.12f;
            ApplyColor(slot, color);
            slot.Root.SetActive(true);
            _active.Add(slot);
            if (explosive)
            {
                SpawnParticle(position + Vector3.up * 0.10f, Vector3.zero,
                    new Color(1f, 0.88f, 0.48f, 0.96f), radius * 0.55f, 0.16f, true);
                for (var i = 0; i < 6; i++)
                {
                    var angle = (i * 60f + 17f) * Mathf.Deg2Rad;
                    var drift = BodyImpactRotation * new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
                    SpawnParticle(position, drift, new Color(1f, 0.52f + (i % 2) * 0.2f, 0.10f, 0.95f),
                        radius * 0.12f, 0.26f + (i % 3) * 0.05f, false, 2.8f, i * 60f);
                }
                for (var i = 0; i < 4; i++)
                {
                    var drift = new Vector3((i - 1.5f) * radius * 0.33f, 0.25f + (i % 2) * 0.12f, 0f);
                    SpawnParticle(position, drift, new Color(0.49f, 0.42f, 0.31f, 0.38f),
                        radius * 0.37f, 0.50f, true, smoke: true);
                }
            }
        }

        /// <summary>
        /// Spawns a short, readable ground burst for a unit death without obscuring nearby units.
        /// </summary>
        public void SpawnDeath(Vector3 position, Color color, float size = 0.65f)
        {
            if (!IsAvailable)
            {
                return;
            }

            var slot = Acquire();
            slot.Kind = EffectKind.Death;
            slot.Target = null;
            slot.Color = new Color(0.25f, 0.23f, 0.26f, 0.38f);
            slot.Age = 0f;
            slot.Duration = 0.52f;
            slot.Size = Mathf.Max(0.08f, size);
            slot.Filter.sharedMesh = _softMesh;
            slot.Renderer.sortingOrder = 30;
            slot.Root.transform.position = GroundPosition(position);
            slot.Root.transform.rotation = BodyImpactRotation;
            slot.Root.transform.localScale = Vector3.one * slot.Size * 0.16f;
            ApplyColor(slot, slot.Color);
            slot.Root.SetActive(true);
            _active.Add(slot);
            for (var i = 0; i < 4; i++)
                SpawnParticle(position, new Vector3((i - 1.5f) * 0.13f, 0.16f + i * 0.06f, 0f),
                    new Color(0.31f, 0.29f, 0.28f, 0.38f), size * 0.22f, 0.44f, true, smoke: true);
        }

        /// <summary>A body contact spark uses the supplied anchor, separate from ground explosions.</summary>
        public void SpawnBodyImpact(Vector3 position, Color color, float size = 0.30f,
            ProjectileStyle style = ProjectileStyle.Arrow)
        {
            if (!IsAvailable) return;
            SpawnImpact(position, color, size);
            var slot = _active[_active.Count - 1];
            slot.Kind = EffectKind.BodyImpact;
            slot.ProjectileStyle = style;
            slot.Filter.sharedMesh = style == ProjectileStyle.Arcane ? _runeRingMesh : _sparkMesh;
            slot.Root.transform.position = position;
            slot.Root.transform.rotation = BodyImpactRotation;
            slot.Duration = style == ProjectileStyle.Arcane ? 0.30f : 0.14f;
            slot.Renderer.sortingOrder = 34;
            SpawnParticle(position, Vector3.zero, new Color(1f, 0.97f, 0.79f, 0.90f),
                size * 0.38f, 0.09f, true);
            var count = style == ProjectileStyle.Arcane ? 4 : 2;
            for (var i = 0; i < count; i++)
            {
                var angle = (i * 137.5f + 30f) * Mathf.Deg2Rad;
                var drift = BodyImpactRotation * new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * size * 1.7f;
                SpawnParticle(position, drift, color, size * 0.16f,
                    style == ProjectileStyle.Arcane ? 0.30f : 0.20f, false, 2.4f, i * 137.5f);
            }
        }

        /// <summary>
        /// Spawns a descending imperial cinnabar-gold skyfire meteor seal and double radial shockwave.
        /// </summary>
        public void SpawnSkyfireStrike(Vector3 groundCenter, float worldRadius = 1.10f)
        {
            if (!IsAvailable) return;
            var radius = Mathf.Clamp(worldRadius, 0.55f, 1.85f);
            var skyOrigin = groundCenter + new Vector3(-0.32f, 3.15f, -0.18f);
            SpawnProjectile(
                skyOrigin,
                groundCenter + Vector3.up * 0.06f,
                ProjectileStyle.Orb,
                new Color(1f, 0.78f, 0.24f, 0.98f),
                duration: 0.14f,
                arcHeight: 0.04f,
                size: 0.42f);
            SpawnImpact(groundCenter, new Color(0.98f, 0.78f, 0.28f, 0.92f), radius * 0.96f, explosive: false);
            SpawnImpact(groundCenter, new Color(0.94f, 0.31f, 0.14f, 0.96f), radius, explosive: true);
            for (var i = 0; i < 8; i++)
            {
                var angle = (i * 45f + 12f) * Mathf.Deg2Rad;
                var drift = new Vector3(Mathf.Cos(angle) * radius * 0.65f, 0.48f + (i % 2) * 0.18f, Mathf.Sin(angle) * radius * 0.45f);
                SpawnParticle(
                    groundCenter + Vector3.up * 0.08f,
                    drift,
                    i % 2 == 0 ? new Color(1f, 0.84f, 0.34f, 0.95f) : new Color(0.92f, 0.32f, 0.16f, 0.92f),
                    radius * 0.15f,
                    0.42f,
                    false,
                    2.4f,
                    i * 45f);
            }
        }

        /// <summary>
        /// Spawns a jade-and-gold mountain shrine rally seal when temporary militia arrive on a road.
        /// </summary>
        public void SpawnMilitiaSummon(Vector3 groundCenter)
        {
            if (!IsAvailable) return;
            SpawnImpact(groundCenter, new Color(0.24f, 0.88f, 0.78f, 0.92f), 0.82f, explosive: false);
            SpawnImpact(groundCenter, new Color(0.95f, 0.78f, 0.32f, 0.88f), 0.48f, explosive: false);
            for (var i = 0; i < 5; i++)
            {
                var angle = (i * 72f) * Mathf.Deg2Rad;
                var offset = new Vector3(Mathf.Cos(angle) * 0.22f, 0.04f, Mathf.Sin(angle) * 0.16f);
                SpawnParticle(
                    groundCenter + offset,
                    new Vector3(0f, 0.34f + (i % 2) * 0.10f, 0f),
                    new Color(0.56f, 0.94f, 0.84f, 0.72f),
                    0.16f,
                    0.40f,
                    true);
            }
        }

        /// <summary>
        /// Kingdom-Rush-style lively tower construction / upgrade dust cloud ring and rising golden sparks.
        /// </summary>
        public void SpawnConstructionBurst(Vector3 siteGroundPos, bool upgraded)
        {
            if (!IsAvailable) return;
            var ringColor = upgraded
                ? new Color(0.98f, 0.80f, 0.30f, 0.94f)
                : new Color(0.54f, 0.88f, 0.72f, 0.90f);
            SpawnImpact(siteGroundPos, ringColor, upgraded ? 0.82f : 0.72f, explosive: false);
            for (var i = 0; i < 6; i++)
            {
                var angle = (i * 60f + 15f) * Mathf.Deg2Rad;
                var radial = new Vector3(Mathf.Cos(angle) * 0.42f, 0.14f + (i % 2) * 0.08f, Mathf.Sin(angle) * 0.28f);
                SpawnParticle(
                    siteGroundPos + new Vector3(Mathf.Cos(angle) * 0.16f, 0.03f, Mathf.Sin(angle) * 0.10f),
                    radial,
                    new Color(0.86f, 0.79f, 0.64f, 0.56f),
                    0.22f,
                    0.38f,
                    true,
                    smoke: true);
            }

            var sparkCount = upgraded ? 6 : 4;
            for (var i = 0; i < sparkCount; i++)
            {
                var angle = (i * (360f / sparkCount) + 32f) * Mathf.Deg2Rad;
                var drift = new Vector3(Mathf.Cos(angle) * 0.36f, 0.52f + (i % 2) * 0.16f, Mathf.Sin(angle) * 0.22f);
                SpawnParticle(
                    siteGroundPos + Vector3.up * 0.12f,
                    drift,
                    upgraded ? new Color(1f, 0.86f, 0.36f, 0.95f) : new Color(0.76f, 0.96f, 0.82f, 0.92f),
                    0.12f,
                    0.36f,
                    false,
                    2.1f,
                    i * 57f);
            }
        }

        /// <summary>Warm cannon smoke puff and ember flash at SuiHuo's furnace mouth on mortar launch.</summary>
        public void SpawnCannonMuzzleSmoke(Vector3 muzzlePos)
        {
            if (!IsAvailable) return;
            SpawnParticle(muzzlePos, new Vector3(0f, 0.22f, 0f),
                new Color(1f, 0.72f, 0.28f, 0.92f), 0.24f, 0.14f, true);
            for (var i = 0; i < 3; i++)
            {
                var drift = new Vector3((i - 1) * 0.14f, 0.26f + i * 0.07f, 0f);
                SpawnParticle(muzzlePos, drift, new Color(0.62f, 0.55f, 0.46f, 0.48f),
                    0.20f, 0.36f, true, smoke: true);
            }
        }

        /// <summary>Jade-cyan arcane pulse ring at SiLing's spire when launching an armor-piercing bolt.</summary>
        public void SpawnArcaneCastPulse(Vector3 muzzlePos)
        {
            if (!IsAvailable) return;
            SpawnBodyImpact(muzzlePos, new Color(0.28f, 0.94f, 0.96f, 0.90f), 0.24f, ProjectileStyle.Arcane);
        }

        /// <summary>Crisp metallic spear-clash spark and slash streak at melee contact midpoint.</summary>
        public void SpawnMeleeClash(Vector3 midpoint, bool heavy = false)
        {
            if (!IsAvailable) return;
            var size = heavy ? 0.26f : 0.20f;
            SpawnParticle(midpoint, Vector3.zero, new Color(1f, 0.96f, 0.76f, 0.95f), size, 0.10f, false, 2.8f, 32f);
            for (var i = 0; i < 2; i++)
            {
                var dir = i == 0 ? 1f : -1f;
                SpawnParticle(
                    midpoint,
                    new Vector3(dir * 0.18f, 0.14f, 0f),
                    heavy ? new Color(1f, 0.64f, 0.24f, 0.92f) : new Color(1f, 0.88f, 0.48f, 0.90f),
                    0.09f,
                    0.18f,
                    false,
                    2.2f,
                    dir * 48f);
            }
        }

        /// <summary>Subtle road dust puff kicked up by running soldiers or heavy stomping brutes.</summary>
        public void SpawnFootstepDust(Vector3 feetPos, float size = 0.13f)
        {
            if (!IsAvailable) return;
            SpawnParticle(
                feetPos + new Vector3(0f, 0.02f, 0f),
                new Vector3(0f, 0.12f, 0f),
                new Color(0.80f, 0.73f, 0.58f, 0.40f),
                size,
                0.28f,
                true,
                smoke: true);
        }

        /// <summary>Bounded ink droplets, not blood or fire; shares the existing pool/clock.</summary>
        public void SpawnInkScatter(Vector3 position, bool death = false)
        {
            if (!IsAvailable) return;
            for (var i = 0; i < 4; i++)
                SpawnParticle(position, new Vector3((i - 1.5f) * 0.12f,
                    (death ? 0.06f : 0.12f) + (i % 2) * 0.05f, 0f),
                    new Color(0.10f, 0.17f, 0.15f, 0.78f), death ? 0.075f : 0.055f,
                    death ? 0.40f : 0.22f, true, 1.4f, i * 31f);
        }

        private void SpawnParticle(Vector3 position, Vector3 drift, Color color, float size,
            float duration, bool soft, float stretch = 1f, float angle = 0f, bool smoke = false)
        {
            var slot = Acquire();
            slot.Kind = smoke ? EffectKind.Smoke : EffectKind.Particle;
            slot.Target = null;
            slot.From = position;
            slot.To = position + drift;
            slot.Color = color;
            slot.Age = 0f;
            slot.Duration = duration;
            slot.Size = size;
            slot.Stretch = stretch;
            slot.Rotation = BodyImpactRotation * Quaternion.AngleAxis(angle, Vector3.up);
            slot.Filter.sharedMesh = soft ? _softMesh : _sparkMesh;
            slot.Renderer.sortingOrder = smoke ? 28 : 35;
            slot.Root.SetActive(true);
            _active.Add(slot);
            UpdateParticle(slot, 0f);
        }

        /// <summary>
        /// Advances active effects. Pass the battle's scaled simulation delta so pause and 2x
        /// speed affect combat feedback exactly like units and towers.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (!IsAvailable || deltaTime <= 0f)
            {
                return;
            }

            for (var index = _active.Count - 1; index >= 0; index--)
            {
                var slot = _active[index];
                slot.Age += deltaTime;
                var progress = Mathf.Clamp01(slot.Age / slot.Duration);

                switch (slot.Kind)
                {
                    case EffectKind.Projectile:
                        UpdateProjectile(slot, progress);
                        break;
                    case EffectKind.Impact:
                        UpdateImpact(slot, progress, false);
                        break;
                    case EffectKind.BodyImpact:
                        UpdateImpact(slot, progress, false);
                        slot.Root.transform.rotation = BodyImpactRotation * Quaternion.AngleAxis(progress * 90f, Vector3.up);
                        if (slot.ProjectileStyle == ProjectileStyle.Bolt)
                        {
                            var scale = slot.Root.transform.localScale.x;
                            slot.Root.transform.localScale = new Vector3(scale * 0.28f, scale, scale * 1.65f);
                            slot.Root.transform.rotation = BodyImpactRotation * Quaternion.AngleAxis(55f, Vector3.up);
                        }
                        break;
                    case EffectKind.Explosion:
                        UpdateImpact(slot, progress, true);
                        break;
                    case EffectKind.Death:
                        UpdateDeath(slot, progress);
                        break;
                    case EffectKind.Particle:
                    case EffectKind.Smoke:
                        UpdateParticle(slot, progress);
                        break;
                    case EffectKind.Trail:
                        UpdateTrail(slot, progress);
                        break;
                }

                if (progress >= 1f)
                {
                    ReleaseAt(index);
                }
            }
        }

        public void Clear()
        {
            if (_disposed)
            {
                return;
            }

            for (var index = _active.Count - 1; index >= 0; index--)
            {
                var slot = _active[index];
                slot.Target = null;
                slot.Root.SetActive(false);
                _pool.Push(slot);
            }
            _active.Clear();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            Clear();
            _disposed = true;
            DestroyRuntimeObject(_root);
            DestroyRuntimeObject(_material);
            DestroyRuntimeObject(_orbMesh);
            DestroyRuntimeObject(_arrowMesh);
            DestroyRuntimeObject(_boltMesh);
            DestroyRuntimeObject(_arcaneMesh);
            DestroyRuntimeObject(_ringMesh);
            DestroyRuntimeObject(_softMesh);
            DestroyRuntimeObject(_sparkMesh);
            DestroyRuntimeObject(_runeRingMesh);
        }

        private EffectSlot Acquire()
        {
            if (_pool.Count > 0)
            {
                return _pool.Pop();
            }

            if (_slotCount < _capacity)
            {
                _slotCount++;
                var effectObject = new GameObject("Combat FX");
                effectObject.transform.SetParent(_root.transform, false);
                var filter = effectObject.AddComponent<MeshFilter>();
                var renderer = effectObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = _material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                effectObject.SetActive(false);
                return new EffectSlot
                {
                    Root = effectObject,
                    Filter = filter,
                    Renderer = renderer
                };
            }

            // The pool is intentionally bounded. Under extreme overlap, recycle the effect
            // closest to completion rather than allocating more GameObjects on a hot frame.
            var recycleIndex = 0;
            var greatestProgress = -1f;
            for (var index = 0; index < _active.Count; index++)
            {
                var candidate = _active[index];
                var progress = candidate.Duration > 0f ? candidate.Age / candidate.Duration : 1f;
                if (progress > greatestProgress)
                {
                    greatestProgress = progress;
                    recycleIndex = index;
                }
            }

            var recycled = _active[recycleIndex];
            RemoveActiveAt(recycleIndex);
            recycled.Root.SetActive(false);
            return recycled;
        }

        private void ReleaseAt(int index)
        {
            var slot = _active[index];
            slot.Target = null;
            slot.Root.SetActive(false);
            RemoveActiveAt(index);
            _pool.Push(slot);
        }

        private void RemoveActiveAt(int index)
        {
            var lastIndex = _active.Count - 1;
            _active[index] = _active[lastIndex];
            _active.RemoveAt(lastIndex);
        }

        private void UpdateProjectile(EffectSlot slot, float progress)
        {
            if (slot.Target != null)
            {
                slot.To = slot.Target.position + slot.TargetOffset;
            }

            var arc = 4f * slot.ArcHeight * progress * (1f - progress);
            slot.Root.transform.position = Vector3.LerpUnclamped(slot.From, slot.To, progress) +
                                           Vector3.up * arc;

            var pulse = 1f + Mathf.Sin(progress * Mathf.PI) * 0.16f;
            slot.Root.transform.localScale = Vector3.one * slot.Size * pulse;
            var tangent = slot.To - slot.From +
                          Vector3.up * (4f * slot.ArcHeight * (1f - 2f * progress));

            switch (slot.ProjectileStyle)
            {
                case ProjectileStyle.Arrow:
                    if (tangent.sqrMagnitude > 0.0001f)
                    {
                        slot.Root.transform.rotation = Quaternion.LookRotation(tangent.normalized, Vector3.up);
                    }
                    break;
                case ProjectileStyle.Bolt:
                    if (tangent.sqrMagnitude > 0.0001f)
                    {
                        slot.Root.transform.rotation = Quaternion.LookRotation(tangent.normalized, Vector3.up) *
                                                       Quaternion.AngleAxis(progress * 180f, Vector3.forward);
                    }
                    break;
                case ProjectileStyle.Orb:
                    slot.Root.transform.rotation = Quaternion.Euler(progress * 420f, progress * 620f, 0f);
                    break;
                case ProjectileStyle.Arcane:
                    slot.Root.transform.rotation = Quaternion.Euler(0f, progress * 540f, 0f);
                    break;
            }

            // A newly spawned projectile must be visible for at least its birth frame. A
            // catch-up frame can advance more than the whole 0.18-0.24s flight duration.
            var fadeIn = Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(progress * 8f));
            var fadeOut = Mathf.Clamp01((1f - progress) * 8f);
            ApplyColor(slot, WithAlpha(slot.Color, slot.Color.a * Mathf.Min(fadeIn, fadeOut)));
        }

        private static void UpdateImpact(EffectSlot slot, float progress, bool explosive)
        {
            var eased = 1f - (1f - progress) * (1f - progress);
            var overshoot = explosive ? 1f + Mathf.Sin(progress * Mathf.PI) * 0.22f : 1f;
            var scale = slot.Size * Mathf.Lerp(0.12f, 1f, eased) * overshoot;
            slot.Root.transform.localScale = Vector3.one * scale;
            slot.Root.transform.rotation = Quaternion.Euler(0f,
                (explosive ? -110f : 70f) * progress, 0f);
            var alpha = slot.Color.a * (1f - progress) * (explosive ? 0.92f : 0.72f);
            ApplyColor(slot, WithAlpha(slot.Color, alpha));
        }

        private void UpdateDeath(EffectSlot slot, float progress)
        {
            var expand = Mathf.Sin(Mathf.Clamp01(progress * 1.35f) * Mathf.PI * 0.5f);
            var settle = 1f - Mathf.Max(0f, progress - 0.72f) * 0.35f;
            slot.Root.transform.localScale = Vector3.one * slot.Size *
                                             Mathf.Lerp(0.16f, 1.08f, expand) * settle;
            slot.Root.transform.rotation = BodyImpactRotation * Quaternion.Euler(0f, progress * 35f, 0f);
            var alpha = slot.Color.a * Mathf.Clamp01((1f - progress) * 1.65f);
            ApplyColor(slot, WithAlpha(slot.Color, alpha));
        }

        private static void UpdateParticle(EffectSlot slot, float progress)
        {
            var smoke = slot.Kind == EffectKind.Smoke;
            var eased = 1f - (1f - progress) * (1f - progress);
            slot.Root.transform.position = Vector3.Lerp(slot.From, slot.To, eased);
            slot.Root.transform.rotation = slot.Rotation;
            var scale = slot.Size * (smoke ? Mathf.Lerp(0.6f, 1.8f, eased) : Mathf.Lerp(1f, 0.12f, progress));
            slot.Root.transform.localScale = new Vector3(scale, scale, scale * slot.Stretch);
            var opacity = smoke ? Mathf.Sin(progress * Mathf.PI) : 1f - progress;
            ApplyColor(slot, WithAlpha(slot.Color, slot.Color.a * opacity));
        }

        private void UpdateTrail(EffectSlot slot, float progress)
        {
            if (slot.Target != null) slot.To = slot.Target.position + slot.TargetOffset;
            var lag = Mathf.Clamp01(progress - slot.Delay);
            slot.Root.transform.position = Vector3.Lerp(slot.From, slot.To, lag) +
                Vector3.up * (4f * slot.ArcHeight * lag * (1f - lag));
            slot.Root.transform.rotation = BodyImpactRotation;
            slot.Root.transform.localScale = Vector3.one * slot.Size;
            if (slot.ProjectileStyle == ProjectileStyle.Arrow)
            {
                var tangent = slot.To - slot.From + Vector3.up * (4f * slot.ArcHeight * (1f - 2f * lag));
                if (tangent.sqrMagnitude > 0.0001f)
                    slot.Root.transform.rotation = Quaternion.LookRotation(tangent.normalized, Vector3.up);
                slot.Root.transform.localScale = new Vector3(slot.Size * 0.18f, slot.Size, slot.Size * 1.7f);
            }
            var opacity = Mathf.Clamp01(progress / slot.Delay) * Mathf.Clamp01((1f - progress) * 5f);
            ApplyColor(slot, WithAlpha(slot.Color, slot.Color.a * opacity));
        }

        private Mesh ProjectileMesh(ProjectileStyle style)
        {
            switch (style)
            {
                case ProjectileStyle.Arrow:
                    return _arrowMesh;
                case ProjectileStyle.Orb:
                    return _orbMesh;
                case ProjectileStyle.Arcane:
                    return _arcaneMesh;
                default:
                    return _boltMesh;
            }
        }

        private static Vector3 GroundPosition(Vector3 position)
        {
            position.y += GroundLift;
            return position;
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = Mathf.Clamp01(alpha);
            return color;
        }

        private static void ApplyColor(EffectSlot slot, Color color)
        {
            slot.PropertyBlock.Clear();
            slot.PropertyBlock.SetColor("_White", color);
            slot.PropertyBlock.SetColor("_BaseColor", color);
            slot.PropertyBlock.SetColor("_Color", color);
            slot.Renderer.SetPropertyBlock(slot.PropertyBlock);
        }

        private static Material CreateEffectMaterial()
        {
            var shader = Resources.Load<Shader>("Art/Production/BattlePaint") ??
                         Shader.Find("Universal Render Pipeline/2D/Mesh2D-Lit-Default");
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
                return null;
            }

            var material = new Material(shader)
            {
                name = "Combat Feedback Shared Material",
                renderQueue = 3000
            };
            if (material.HasProperty("_MainTex"))
            {
                material.SetTexture("_MainTex", Texture2D.whiteTexture);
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
            return material;
        }

        private static Mesh CreateSoftDisc()
        {
            const int segments = 24;
            var vertices = new Vector3[segments * 2 + 1];
            var colors = new Color[vertices.Length];
            var triangles = new int[segments * 9];
            var uv = new Vector2[vertices.Length];
            colors[0] = Color.white;
            for (var i = 0; i < segments; i++)
            {
                var angle = i * Mathf.PI * 2f / segments;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                vertices[i + 1] = direction * 0.35f;
                vertices[i + 1 + segments] = direction;
                colors[i + 1] = new Color(1, 1, 1, 0.74f);
                colors[i + 1 + segments] = new Color(1, 1, 1, 0);
                var next = (i + 1) % segments + 1;
                var current = i + 1;
                var t = i * 9;
                triangles[t] = 0; triangles[t + 1] = next; triangles[t + 2] = current;
                triangles[t + 3] = current; triangles[t + 4] = next + segments; triangles[t + 5] = current + segments;
                triangles[t + 6] = current; triangles[t + 7] = next; triangles[t + 8] = next + segments;
            }
            var mesh = new Mesh { name = "Combat FX Feathered Disc" };
            mesh.vertices = vertices; mesh.colors = colors; mesh.uv = uv; mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateOctahedronMesh(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.vertices = new[]
            {
                new Vector3(0f, 0.72f, 0f),
                new Vector3(0f, -0.36f, 0f),
                new Vector3(-0.55f, 0f, 0f),
                new Vector3(0f, 0f, 0.55f),
                new Vector3(0.55f, 0f, 0f),
                new Vector3(0f, 0f, -0.55f)
            };
            mesh.triangles = new[]
            {
                0, 2, 3, 0, 3, 4, 0, 4, 5, 0, 5, 2,
                1, 3, 2, 1, 4, 3, 1, 5, 4, 1, 2, 5
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateArrowMesh(string name, bool jagged)
        {
            var mesh = new Mesh { name = name };
            if (jagged)
            {
                mesh.vertices = new[]
                {
                    new Vector3(-0.12f, 0f, -1f),
                    new Vector3(0.25f, 0f, -0.20f),
                    new Vector3(0.02f, 0f, -0.20f),
                    new Vector3(0.34f, 0f, 0.35f),
                    new Vector3(-0.04f, 0f, 1f),
                    new Vector3(0.02f, 0f, 0.23f),
                    new Vector3(-0.31f, 0f, 0.23f)
                };
                mesh.triangles = new[] { 0, 2, 1, 0, 6, 2, 6, 3, 2, 6, 5, 3, 5, 4, 3 };
            }
            else
            {
                mesh.vertices = new[]
                {
                    new Vector3(-0.16f, 0f, -0.90f),
                    new Vector3(0.16f, 0f, -0.90f),
                    new Vector3(0.16f, 0f, 0.25f),
                    new Vector3(0.52f, 0f, 0.18f),
                    new Vector3(0f, 0f, 1f),
                    new Vector3(-0.52f, 0f, 0.18f),
                    new Vector3(-0.16f, 0f, 0.25f)
                };
                mesh.triangles = new[] { 0, 2, 1, 0, 6, 2, 6, 3, 2, 6, 5, 3, 5, 4, 3 };
            }
            SetUpFacingMeshData(mesh);
            return mesh;
        }

        private static Mesh CreateRingMesh(string name, int segments, float innerRadius)
        {
            var vertices = new Vector3[segments * 2];
            var triangles = new int[segments * 6];
            var uv = new Vector2[vertices.Length];
            var normals = new Vector3[vertices.Length];
            for (var index = 0; index < segments; index++)
            {
                var angle = index * Mathf.PI * 2f / segments;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                vertices[index * 2] = direction * innerRadius;
                vertices[index * 2 + 1] = direction;
                uv[index * 2] = new Vector2(0.5f + direction.x * innerRadius * 0.5f,
                    0.5f + direction.z * innerRadius * 0.5f);
                uv[index * 2 + 1] = new Vector2(0.5f + direction.x * 0.5f,
                    0.5f + direction.z * 0.5f);
                normals[index * 2] = Vector3.up;
                normals[index * 2 + 1] = Vector3.up;

                var next = (index + 1) % segments;
                var triangle = index * 6;
                triangles[triangle] = index * 2;
                triangles[triangle + 1] = next * 2 + 1;
                triangles[triangle + 2] = index * 2 + 1;
                triangles[triangle + 3] = index * 2;
                triangles[triangle + 4] = next * 2;
                triangles[triangle + 5] = next * 2 + 1;
            }

            var mesh = new Mesh { name = name };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uv;
            mesh.normals = normals;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateRadialMesh(string name, int points, float innerRadius, float outerRadius)
        {
            var vertices = new Vector3[points * 2 + 1];
            var triangles = new int[points * 6];
            var uv = new Vector2[vertices.Length];
            var normals = new Vector3[vertices.Length];
            vertices[0] = Vector3.zero;
            uv[0] = new Vector2(0.5f, 0.5f);
            normals[0] = Vector3.up;

            for (var index = 0; index < points * 2; index++)
            {
                var radius = (index & 1) == 0 ? outerRadius : innerRadius;
                var angle = index * Mathf.PI / points;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                vertices[index + 1] = direction * radius;
                uv[index + 1] = new Vector2(0.5f + direction.x * radius * 0.5f,
                    0.5f + direction.z * radius * 0.5f);
                normals[index + 1] = Vector3.up;
            }

            for (var index = 0; index < points * 2; index++)
            {
                var triangle = index * 3;
                triangles[triangle] = 0;
                triangles[triangle + 1] = (index + 1) % (points * 2) + 1;
                triangles[triangle + 2] = index + 1;
            }

            var mesh = new Mesh { name = name };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uv;
            mesh.normals = normals;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void SetUpFacingMeshData(Mesh mesh)
        {
            var vertices = mesh.vertices;
            var normals = new Vector3[vertices.Length];
            var uv = new Vector2[vertices.Length];
            for (var index = 0; index < vertices.Length; index++)
            {
                normals[index] = Vector3.up;
                uv[index] = new Vector2(vertices[index].x + 0.5f,
                    vertices[index].z * 0.5f + 0.5f);
            }
            mesh.normals = normals;
            mesh.uv = uv;
            mesh.RecalculateBounds();
        }

        private static void DestroyRuntimeObject(UnityEngine.Object runtimeObject)
        {
            if (runtimeObject == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(runtimeObject);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(runtimeObject);
            }
        }
    }
}
