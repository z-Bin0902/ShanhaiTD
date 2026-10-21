using System;
using ShanhaiTD.Content;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShanhaiTD.Presentation
{
    /// <summary>Authored ready / load / release poses. The building never deforms.</summary>
    public sealed class PaintedTowerCrew : IDisposable
    {
        public const string CrewResource = "Art/Production/tower_crews_p9";
        public const string BaseResource = "Art/Production/tower_bases_p9";
        private readonly GameObject _root;
        private readonly Mesh _mesh;
        private readonly Material _material;
        private readonly TowerArchetype _kind;
        private readonly Vector3 _socket;
        private readonly float _height;
        private readonly Vector3[] _vertices = new Vector3[4];
        private readonly Vector2[] _uv = new Vector2[4];
        private static readonly float[] ColumnEdges = { 0f, 376f, 758f, 1080f, 1448f };
        private static readonly float[] RowEdges = { 0f, 389f, 735f, 1086f };
        private static readonly float[] FootLines = { 376f, 724f, 1061f };
        private static readonly float[] Centers = { 181f, 559f, 917f, 1264f };
        private bool _disposed;
        public Transform Actor => _root.transform;
        public Transform Muzzle { get; }
        public int Pose { get; private set; } = -1;

        public PaintedTowerCrew(Transform parent, TowerArchetype kind, Texture2D texture)
        {
            _kind = kind;
            _socket = kind switch {
                TowerArchetype.JiNu => new Vector3(0f, 0.54f, -0.05f),
                TowerArchetype.SuiHuo => new Vector3(0.025f, 0.31f, -0.05f),
                TowerArchetype.SiLing => new Vector3(0f, 0.24f, -0.05f),
                _ => new Vector3(-0.08f, 0.045f, -0.06f)
            };
            _height = kind == TowerArchetype.SuiHuo ? 0.38f : 0.43f;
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
            _material.SetFloat("_Saturation", 0.93f);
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
            var idle = ExperienceSettings.ReducedMotion ? 0f : Mathf.Sin(now * 2.1f) * 0.002f;
            _root.transform.localPosition = _socket + new Vector3(-0.015f * recoil, idle, 0f);
            // Only the crew recoils; the stone foundation and every footing remain fixed.
            _root.transform.localRotation = Quaternion.Euler(0, 0,
                ExperienceSettings.ReducedMotion ? 0f : recoil * 2.5f);
            Muzzle.localPosition = _kind switch {
                TowerArchetype.JiNu => new Vector3(0.18f, 0.18f, -0.02f),
                TowerArchetype.SuiHuo => new Vector3(0.12f, 0.17f, -0.02f),
                TowerArchetype.SiLing => new Vector3(pose == 2 ? 0.14f : 0.055f, 0.27f, -0.02f),
                _ => new Vector3(0.14f, 0.27f, -0.02f)
            };
        }

        private void ApplyPose(int pose)
        {
            if (Pose == pose) return;
            Pose = pose;
            // Calibrated to the generated 1448 x 1086 sheet, including the long spear.
            var column = (int)_kind;
            var x0 = ColumnEdges[column]; var x1 = ColumnEdges[column + 1];
            var y0 = RowEdges[pose]; var y1 = RowEdges[pose + 1];
            // One source pixel density across poses avoids a scale jump at release.
            var density = 350f / _height;
            _vertices[0] = new Vector3((x0 - Centers[column]) / density, (FootLines[pose] - y1) / density, 0);
            _vertices[1] = new Vector3((x1 - Centers[column]) / density, (FootLines[pose] - y1) / density, 0);
            _vertices[2] = new Vector3((x0 - Centers[column]) / density, (FootLines[pose] - y0) / density, 0);
            _vertices[3] = new Vector3((x1 - Centers[column]) / density, (FootLines[pose] - y0) / density, 0);
            _uv[0] = new Vector2(x0 / 1448f, 1f - y1 / 1086f);
            _uv[1] = new Vector2(x1 / 1448f, 1f - y1 / 1086f);
            _uv[2] = new Vector2(x0 / 1448f, 1f - y0 / 1086f);
            _uv[3] = new Vector2(x1 / 1448f, 1f - y0 / 1086f);
            _mesh.vertices = _vertices; _mesh.uv = _uv; _mesh.RecalculateBounds();
        }

        public static void BindBaseCard(Mesh mesh, TowerArchetype kind)
        {
            var column = (int)kind % 2; var row = (int)kind / 2;
            var uv = mesh.uv;
            for (var i = 0; i < uv.Length; i++)
                uv[i] = new Vector2((column + uv[i].x) * 0.5f, (1 - row + uv[i].y) * 0.5f);
            mesh.uv = uv;
            var colors = new Color[mesh.vertexCount];
            for (var i = 0; i < colors.Length; i++) colors[i] = Color.white;
            mesh.colors = colors;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Destroy(_mesh); Destroy(_material); Destroy(_root);
        }
        private static void Destroy(UnityEngine.Object value)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(value);
            else UnityEngine.Object.DestroyImmediate(value);
        }
    }
}
