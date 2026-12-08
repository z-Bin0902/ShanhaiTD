using System;
using ShanhaiTD.Content;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShanhaiTD.Presentation
{
    /// <summary>
    /// Authored ready / load / release poses in unified 3.8-head-tall 3/4-elevated style,
    /// paired with progressive L1 / L2 / L3 qinglv-shanshui circular-pad tower bases.
    /// </summary>
    public sealed class PaintedTowerCrew : IDisposable
    {
        public const string CrewResource = "Art/Production/tower_crews_p16";
        public const string BaseResource = "Art/Production/tower_bases_p16";

        private const float CrewAtlasWidth = 1536f;
        private const float CrewAtlasHeight = 1152f;
        private const float CrewCellSize = 384f;
        private const float CrewFootMarginFromBottom = 24f;

        private readonly GameObject _root;
        private readonly Mesh _mesh;
        private readonly Material _material;
        private readonly TowerArchetype _kind;
        private readonly Vector3 _socket;
        private readonly float _height;
        private readonly Vector3[] _vertices = new Vector3[4];
        private readonly Vector2[] _uv = new Vector2[4];
        private bool _disposed;

        public Transform Actor => _root.transform;
        public Transform Muzzle { get; }
        public int Pose { get; private set; } = -1;

        public PaintedTowerCrew(Transform parent, TowerArchetype kind, Texture2D texture)
        {
            _kind = kind;
            var level = ResolveTowerLevel(parent != null ? parent.parent : null);
            _socket = ResolveSocket(kind, level);
            _height = 0.40f;

            _root = new GameObject("Painted Crew - " + kind);
            _root.transform.SetParent(parent, false);
            _mesh = new Mesh { name = "P9 Crew Pose " + kind };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            _mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            _root.AddComponent<MeshFilter>().sharedMesh = _mesh;

            _material = new Material(Resources.Load<Shader>("Art/Production/BattlePaint"));
            _material.name = "P9 Painted Crew " + kind;
            _material.SetTexture("_MainTex", texture);
            _material.SetFloat("_Saturation", 0.98f);

            var renderer = _root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.sortingOrder = 30;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            Muzzle = new GameObject("MuzzleAnchor").transform;
            Muzzle.SetParent(_root.transform, false);
            Sample(0f, 1f, false);
        }

        public void Sample(float now, float phase, bool attacking)
        {
            var release = CombatVisualTimeline.ReleasePhase(_kind);
            var pose = !attacking ? 0 : phase < release ? 1 : phase < 0.90f ? 2 : 0;
            ApplyPose(pose);
            var recoil = attacking && phase >= release
                ? Mathf.Sin(Mathf.Clamp01((phase - release) / (1f - release)) * Mathf.PI) : 0f;
            var idle = ExperienceSettings.ReducedMotion ? 0f : Mathf.Sin(now * 2.2f) * 0.0025f;
            _root.transform.localPosition = _socket + new Vector3(-0.015f * recoil, idle, 0f);
            // Only the crew recoils; the stone foundation and every footing remain fixed.
            _root.transform.localRotation = Quaternion.Euler(0f, 0f,
                ExperienceSettings.ReducedMotion ? 0f : recoil * 2.5f);
            Muzzle.localPosition = _kind switch
            {
                TowerArchetype.JiNu => new Vector3(0.18f, 0.19f, -0.02f),
                TowerArchetype.SuiHuo => new Vector3(0.14f, 0.16f, -0.02f),
                TowerArchetype.SiLing => new Vector3(pose == 2 ? 0.15f : 0.07f, 0.25f, -0.02f),
                _ => new Vector3(0.14f, 0.24f, -0.02f)
            };
        }

        private void ApplyPose(int pose)
        {
            if (Pose == pose) return;
            Pose = pose;

            // Uniform 384x384 cell grid (1536x1152), feet anchored 24px above cell bottom.
            var column = (int)_kind;
            var x0 = column * CrewCellSize;
            var x1 = x0 + CrewCellSize;
            var y0 = pose * CrewCellSize;
            var y1 = y0 + CrewCellSize;
            var centerX = x0 + CrewCellSize * 0.5f;
            var footY = y1 - CrewFootMarginFromBottom;
            var density = 300f / _height;

            _vertices[0] = new Vector3((x0 - centerX) / density, (footY - y1) / density, 0f);
            _vertices[1] = new Vector3((x1 - centerX) / density, (footY - y1) / density, 0f);
            _vertices[2] = new Vector3((x0 - centerX) / density, (footY - y0) / density, 0f);
            _vertices[3] = new Vector3((x1 - centerX) / density, (footY - y0) / density, 0f);
            _uv[0] = new Vector2(x0 / CrewAtlasWidth, 1f - y1 / CrewAtlasHeight);
            _uv[1] = new Vector2(x1 / CrewAtlasWidth, 1f - y1 / CrewAtlasHeight);
            _uv[2] = new Vector2(x0 / CrewAtlasWidth, 1f - y0 / CrewAtlasHeight);
            _uv[3] = new Vector2(x1 / CrewAtlasWidth, 1f - y0 / CrewAtlasHeight);
            _mesh.vertices = _vertices;
            _mesh.uv = _uv;
            _mesh.RecalculateBounds();
        }

        /// <summary>
        /// Returns the Unity UV rectangle in the 2048x2048 (4x4 grid of 512x512 cells)
        /// progressive building atlas for a given tower archetype and upgrade tier (1..3).
        /// </summary>
        public static Rect GetBaseUvRect(TowerArchetype kind, int level = 1)
        {
            var column = Mathf.Clamp((int)kind, 0, 3);
            var row = Mathf.Clamp(level, 1, 3) - 1;
            return new Rect(column * 0.25f, (3 - row) * 0.25f, 0.25f, 0.25f);
        }

        public static void BindBaseCard(Mesh mesh, TowerArchetype kind, int level = 1)
        {
            var rect = GetBaseUvRect(kind, level);
            var uv = mesh.uv;
            for (var i = 0; i < uv.Length; i++)
            {
                uv[i] = new Vector2(rect.x + uv[i].x * rect.width, rect.y + uv[i].y * rect.height);
            }
            mesh.uv = uv;
            var colors = new Color[mesh.vertexCount];
            for (var i = 0; i < colors.Length; i++) colors[i] = Color.white;
            mesh.colors = colors;
        }

        private static int ResolveTowerLevel(Transform towerRoot)
        {
            if (towerRoot == null) return 1;
            for (var i = 0; i < towerRoot.childCount; i++)
            {
                var name = towerRoot.GetChild(i).name;
                if (name.EndsWith("_L3_A", StringComparison.Ordinal)) return 3;
                if (name.EndsWith("_L2_A", StringComparison.Ordinal)) return 2;
                if (name.EndsWith("_L1_A", StringComparison.Ordinal)) return 1;
            }
            return 1;
        }

        private static Vector3 ResolveSocket(TowerArchetype kind, int level)
        {
            var tier = Mathf.Clamp(level, 1, 3);
            switch (kind)
            {
                case TowerArchetype.JiNu:
                    return tier == 1 ? new Vector3(0f, 0.36f, -0.05f) :
                           tier == 2 ? new Vector3(0f, 0.45f, -0.05f) :
                                       new Vector3(0f, 0.50f, -0.05f);
                case TowerArchetype.SuiHuo:
                    return tier == 1 ? new Vector3(-0.01f, 0.27f, -0.05f) :
                           tier == 2 ? new Vector3(-0.03f, 0.28f, -0.05f) :
                                       new Vector3(-0.02f, 0.31f, -0.05f);
                case TowerArchetype.SiLing:
                    return tier == 1 ? new Vector3(0f, 0.16f, -0.05f) :
                           tier == 2 ? new Vector3(0f, 0.19f, -0.05f) :
                                       new Vector3(0f, 0.22f, -0.05f);
                default:
                    return tier == 1 ? new Vector3(-0.03f, 0.04f, -0.06f) :
                           tier == 2 ? new Vector3(-0.05f, 0.01f, -0.06f) :
                                       new Vector3(-0.06f, -0.01f, -0.06f);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Destroy(_mesh);
            Destroy(_material);
            Destroy(_root);
        }

        private static void Destroy(UnityEngine.Object value)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(value);
            else UnityEngine.Object.DestroyImmediate(value);
        }
    }
}
