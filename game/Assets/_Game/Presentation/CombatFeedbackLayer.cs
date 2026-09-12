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
            Death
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
        }

        private const float GroundLift = 0.025f;
        private const int DefaultCapacity = 64;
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
        private readonly Mesh _impactBurstMesh;
        private readonly Mesh _deathBurstMesh;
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
            _impactBurstMesh = CreateRadialMesh("Combat FX Impact", 10, 0.42f, 1f);
            _deathBurstMesh = CreateRadialMesh("Combat FX Death", 8, 0.28f, 1f);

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
            slot.Filter.sharedMesh = explosive ? _impactBurstMesh : _ringMesh;
            slot.Renderer.sortingOrder = explosive ? 29 : 27;
            slot.Root.transform.position = GroundPosition(position);
            slot.Root.transform.rotation = Quaternion.identity;
            slot.Root.transform.localScale = Vector3.one * slot.Size * 0.12f;
            ApplyColor(slot, color);
            slot.Root.SetActive(true);
            _active.Add(slot);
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
            slot.Color = color;
            slot.Age = 0f;
            slot.Duration = 0.52f;
            slot.Size = Mathf.Max(0.08f, size);
            slot.Filter.sharedMesh = _deathBurstMesh;
            slot.Renderer.sortingOrder = 30;
            slot.Root.transform.position = GroundPosition(position);
            slot.Root.transform.rotation = Quaternion.identity;
            slot.Root.transform.localScale = Vector3.one * slot.Size * 0.16f;
            ApplyColor(slot, color);
            slot.Root.SetActive(true);
            _active.Add(slot);
        }

        /// <summary>A body contact spark uses the supplied anchor, separate from ground explosions.</summary>
        public void SpawnBodyImpact(Vector3 position, Color color, float size = 0.30f)
        {
            if (!IsAvailable) return;
            SpawnImpact(position, color, size);
            var slot = _active[_active.Count - 1];
            slot.Kind = EffectKind.BodyImpact;
            slot.Filter.sharedMesh = _impactBurstMesh;
            slot.Root.transform.position = position;
            slot.Root.transform.rotation = BodyImpactRotation;
            slot.Duration = 0.16f;
            slot.Renderer.sortingOrder = 34;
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
                        break;
                    case EffectKind.Explosion:
                        UpdateImpact(slot, progress, true);
                        break;
                    case EffectKind.Death:
                        UpdateDeath(slot, progress);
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
            DestroyRuntimeObject(_impactBurstMesh);
            DestroyRuntimeObject(_deathBurstMesh);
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

        private static void UpdateDeath(EffectSlot slot, float progress)
        {
            var expand = Mathf.Sin(Mathf.Clamp01(progress * 1.35f) * Mathf.PI * 0.5f);
            var settle = 1f - Mathf.Max(0f, progress - 0.72f) * 0.35f;
            slot.Root.transform.localScale = Vector3.one * slot.Size *
                                             Mathf.Lerp(0.16f, 1.08f, expand) * settle;
            slot.Root.transform.rotation = Quaternion.Euler(0f, progress * 125f, 0f);
            var alpha = slot.Color.a * Mathf.Clamp01((1f - progress) * 1.65f);
            ApplyColor(slot, WithAlpha(slot.Color, alpha));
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
