using System;
using ShanhaiTD.Content;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShanhaiTD.Presentation
{
    /// <summary>
    /// Authored ready / load / release character-only specialist poses in unified Song-dynasty
    /// qinglv-shanshui style, scaled to true human proportion and socketed onto Lv.1-3 buildings
    /// without obscuring primary architectural centerpieces.
    /// </summary>
    public sealed class PaintedTowerCrew : IDisposable
    {
        public const string CrewResource = "Art/Production/tower_crews_p16";
        public const string BaseResource = "Art/Production/tower_bases_p16";
        public const string SpecializationResource = "Art/Production/tower_specializations_p24";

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
            ResolveTowerPlacement(parent != null ? parent.parent : null, out var level, out var specBranch);
            _socket = ResolveSocket(kind, level, specBranch);
            _height = 0.21f;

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

            var windup = attacking && phase < release
                ? Mathf.Sin(Mathf.Clamp01(phase / Mathf.Max(0.01f, release)) * Mathf.PI * 0.5f)
                : 0f;
            var recoil = attacking && phase >= release
                ? Mathf.Sin(Mathf.Clamp01((phase - release) / Mathf.Max(0.01f, 1f - release)) * Mathf.PI)
                : 0f;

            var motionAllowed = !ExperienceSettings.ReducedMotion;
            var idleY = motionAllowed ? Mathf.Sin(now * 2.8f) * 0.004f : 0f;
            var shiftX = motionAllowed ? (0.010f * windup) - (0.020f * recoil) : (-0.010f * recoil);
            var hopY = motionAllowed ? (0.008f * recoil) - (0.003f * windup) : 0f;
            var tiltZ = motionAllowed ? (-2.0f * windup) + (4.2f * recoil) : 0f;

            _root.transform.localPosition = _socket + new Vector3(shiftX, idleY + hopY, 0f);
            // Only the crew recoils; the stone foundation and every footing remain fixed.
            _root.transform.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
            Muzzle.localPosition = _kind switch
            {
                TowerArchetype.JiNu => new Vector3(0.11f, 0.13f, -0.02f),
                TowerArchetype.SuiHuo => new Vector3(0.10f, 0.13f, -0.02f),
                TowerArchetype.SiLing => new Vector3(pose == 2 ? 0.11f : 0.08f, 0.15f, -0.02f),
                _ => new Vector3(0.10f, 0.15f, -0.02f)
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

        public static Rect GetSpecializationUvRect(TowerArchetype kind, TowerSpecializationBranch branch)
        {
            var column = Mathf.Clamp((int)kind, 0, 3);
            var isBranchB = branch == TowerSpecializationBranch.BranchB;
            return new Rect(column * 0.25f, isBranchB ? 0.0f : 0.5f, 0.25f, 0.5f);
        }

        public static void BindBaseCard(Mesh mesh, TowerArchetype kind, int level = 1)
        {
            ApplyAtlasRect(mesh, GetBaseUvRect(kind, level));
        }

        public static void BindSpecializationCard(Mesh mesh, TowerArchetype kind, TowerSpecializationBranch branch)
        {
            ApplyAtlasRect(mesh, GetSpecializationUvRect(kind, branch));
        }

        private static void ApplyAtlasRect(Mesh mesh, Rect rect)
        {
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

        private static void ResolveTowerPlacement(
            Transform towerRoot,
            out int level,
            out TowerSpecializationBranch branch)
        {
            level = 1;
            branch = TowerSpecializationBranch.None;
            if (towerRoot == null) return;
            for (var i = 0; i < towerRoot.childCount; i++)
            {
                var name = towerRoot.GetChild(i).name;
                if (name.EndsWith("_L4A_A", StringComparison.Ordinal))
                {
                    level = 4;
                    branch = TowerSpecializationBranch.BranchA;
                    return;
                }
                if (name.EndsWith("_L4B_A", StringComparison.Ordinal))
                {
                    level = 4;
                    branch = TowerSpecializationBranch.BranchB;
                    return;
                }
                if (name.EndsWith("_L3_A", StringComparison.Ordinal)) { level = 3; return; }
                if (name.EndsWith("_L2_A", StringComparison.Ordinal)) { level = 2; return; }
                if (name.EndsWith("_L1_A", StringComparison.Ordinal)) { level = 1; return; }
            }
        }

        private static Vector3 ResolveSocket(
            TowerArchetype kind,
            int level,
            TowerSpecializationBranch branch)
        {
            if (level >= 4 && branch != TowerSpecializationBranch.None)
            {
                var isA = branch == TowerSpecializationBranch.BranchA;
                switch (kind)
                {
                    case TowerArchetype.JiNu:
                        return isA ? new Vector3(-0.02f, 0.14f, -0.05f) : new Vector3(-0.02f, 0.19f, -0.05f);
                    case TowerArchetype.SuiHuo:
                        return isA ? new Vector3(0.00f, -0.09f, -0.05f) : new Vector3(-0.04f, -0.09f, -0.05f);
                    case TowerArchetype.SiLing:
                        return isA ? new Vector3(0.00f, -0.05f, -0.05f) : new Vector3(0.02f, 0.09f, -0.05f);
                    default:
                        return isA ? new Vector3(-0.04f, -0.07f, -0.06f) : new Vector3(0.02f, -0.03f, -0.06f);
                }
            }

            var tier = Mathf.Clamp(level, 1, 3);
            switch (kind)
            {
                case TowerArchetype.JiNu:
                    return tier == 1 ? new Vector3(0.00f, 0.23f, -0.05f) :
                           tier == 2 ? new Vector3(-0.04f, 0.23f, -0.05f) :
                                       new Vector3(0.00f, 0.16f, -0.05f);
                case TowerArchetype.SuiHuo:
                    return tier == 1 ? new Vector3(-0.03f, -0.06f, -0.05f) :
                           tier == 2 ? new Vector3(-0.03f, -0.05f, -0.05f) :
                                       new Vector3(-0.02f, 0.10f, -0.05f);
                case TowerArchetype.SiLing:
                    return tier == 1 ? new Vector3(-0.03f, -0.06f, -0.05f) :
                           tier == 2 ? new Vector3(0.00f, -0.03f, -0.05f) :
                                       new Vector3(0.00f, -0.07f, -0.05f);
                default:
                    return tier == 1 ? new Vector3(0.02f, -0.07f, -0.06f) :
                           tier == 2 ? new Vector3(0.03f, -0.08f, -0.06f) :
                                       new Vector3(0.02f, -0.09f, -0.06f);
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
