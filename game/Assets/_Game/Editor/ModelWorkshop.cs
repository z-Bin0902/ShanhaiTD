using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShanhaiTD.Editor
{
    /// <summary>
    /// Generates low-poly placeholder 3D models directly from the visual specs in
    /// docs/MODEL_BRIEFS.zh-CN.md and docs/BUILDING_SYSTEM.zh-CN.md. Output is real
    /// Unity assets (mesh + materials + prefab + a preview scene) so the greybox
    /// battle can eventually swap procedural 2D drawing for actual 3D placeholders.
    /// Run from the menu or via -executeMethod in batchmode.
    /// </summary>
    public static class ModelWorkshop
    {
        private const string ArtRoot = "Assets/_Game/Content/Art";
        private const string ModelsRoot = ArtRoot + "/Models";
        private const string MeshesRoot = ModelsRoot + "/Meshes";
        private const string MaterialsRoot = ModelsRoot + "/Materials";
        private const string PrefabsRoot = "Assets/_Game/Resources/Models/Prefabs";
        private const string PreviewScenePath = "Assets/_Game/Scenes/ModelPreview.unity";

        // ---- palette from BUILDING_SYSTEM / MODEL_BRIEFS (hex) ----
        private static readonly Color Stone = Hex(0x5A6B66);
        private static readonly Color WoodDark = Hex(0x4A3326);
        private static readonly Color Wood = Hex(0x6B4A34);
        private static readonly Color String = Hex(0xE7D6B0);
        private static readonly Color Clay = Hex(0x7A4A32);
        private static readonly Color Flame = Hex(0xE07A3F);
        private static readonly Color Copper = Hex(0x8C6E3A);
        private static readonly Color Jade = Hex(0xA8BFB2);
        private static readonly Color JadeLight = Hex(0xD8E4D8);
        private static readonly Color Ink = Hex(0x17282A);
        private static readonly Color Pebble = Hex(0xE7D6B0);
        private static readonly Color Earth = Hex(0xA08A5C);
        private static readonly Color FlagGreen = Hex(0x2E6E5C);
        private static readonly Color BaseTeal = Hex(0x0B3A3B);

        // tower tier + enemy colours
        private static readonly Color TileGray = Hex(0x3E5C5B);
        private static readonly Color Leather = Hex(0x8A6A4A);
        private static readonly Color GlazeJade = Hex(0x4A7A6A);
        private static readonly Color InkBlack = Hex(0x1E2A2A);
        private static readonly Color InkGray = Hex(0x3A4444);
        private static readonly Color RobeTrim = Hex(0xC7B98F);
        private static readonly Color DeerBrown = Hex(0x6E4A2E);
        private static readonly Color BellyTan = Hex(0xD8C9A0);
        private static readonly Color DarkBrown = Hex(0x3A2A1E);
        private static readonly Color ApeBrown = Hex(0x4E4440);
        private static readonly Color FacePale = Hex(0xC8D8C8);
        private static readonly Color ArmorGreen = Hex(0x4E7A5C);
        private static readonly Color Plinth = Hex(0x44504E);

        private static readonly Dictionary<uint, Material> SharedMaterials = new Dictionary<uint, Material>();

        // Unity built-in primitive meshes (correct winding, unit size).
        private static readonly Func<Mesh> Box = () => Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        private static readonly Func<Mesh> Cyl = () => Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
        private static readonly Func<Mesh> Sph = () => Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        private static readonly Func<Mesh> Quad = CreateDoubleSidedQuad;

        private static readonly Quaternion Identity = Quaternion.identity;

        private struct Part
        {
            public Func<Mesh> Mesh;
            public Vector3 Position;
            public Quaternion Rotation;
            public Vector3 Scale;
            public Color Color;
        }

        // ------------------------------------------------------------------
        // Entry points (menu + -executeMethod)
        // ------------------------------------------------------------------

        [MenuItem("ShanhaiTD/Model Workshop/Build All Models (Towers + Enemies)")]
        public static void BuildAllModels()
        {
            EnsureFolders();
            SharedMaterials.Clear();

            var built = new List<string>();
            built.AddRange(BuildTowers());
            built.AddRange(BuildEnemies());

            CreatePreviewScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[ModelWorkshop] Built " + built.Count + " models:\n  " + string.Join("\n  ", built));
        }

        [MenuItem("ShanhaiTD/Model Workshop/Build Towers Only")]
        public static void BuildTowersOnly()
        {
            EnsureFolders();
            SharedMaterials.Clear();
            var built = BuildTowers();
            AssetDatabase.SaveAssets();
            Debug.Log("[ModelWorkshop] Built " + built.Count + " towers:\n  " + string.Join("\n  ", built));
        }

        [MenuItem("ShanhaiTD/Model Workshop/Build Enemies Only")]
        public static void BuildEnemiesOnly()
        {
            EnsureFolders();
            SharedMaterials.Clear();
            var built = BuildEnemies();
            AssetDatabase.SaveAssets();
            Debug.Log("[ModelWorkshop] Built " + built.Count + " enemies:\n  " + string.Join("\n  ", built));
        }

        private static List<string> BuildTowers()
        {
            var built = new List<string>();
            var kinds = new[] { "JiNu", "SuiHuo", "SiLing", "SheBing" };
            foreach (var kind in kinds)
            {
                for (var level = 1; level <= 3; level++)
                {
                    List<Part> parts;
                    switch (kind)
                    {
                        case "JiNu": parts = JiNuParts(level); break;
                        case "SuiHuo": parts = SuiHuoParts(level); break;
                        case "SiLing": parts = SiLingParts(level); break;
                        default: parts = SheBingParts(level); break;
                    }
                    built.Add(BuildTower("Tower_" + kind + "_L" + level, parts));
                }
            }
            return built;
        }

        private static List<string> BuildEnemies()
        {
            var built = new List<string>
            {
                BuildTower("Enemy_MoKui", MoKuiParts()),
                BuildTower("Enemy_ShanZao", ShanZaoParts()),
                BuildTower("Enemy_JiYuan", JiYuanParts()),
                BuildTower("Enemy_JiaXiao", JiaXiaoParts()),
                BuildTower("Enemy_MoYa", MoYaParts())
            };
            return built;
        }

        // ------------------------------------------------------------------
        // Tower part compositions (silhouette-first, from BUILDING_SYSTEM)
        // ------------------------------------------------------------------

        private static Part PlinthPart()
        {
            return PartOf(() => FrustumMesh(0.95f, 1.05f, 24, 0.14f, true, true),
                new Vector3(0f, 0.08f, 0f), Identity, Vector3.one, Plinth);
        }

        /// <summary>One of four corner braces leaning outward (斜撑木架).</summary>
        private static Part TiltedPostPart(Vector2 corner)
        {
            var rotation = Quaternion.Euler(8f * Mathf.Sign(corner.y), 0f, -8f * Mathf.Sign(corner.x));
            return PartOf(Box, new Vector3(corner.x, 0.78f, corner.y), rotation,
                new Vector3(0.14f, 1.32f, 0.14f), WoodDark);
        }

        private static List<Part> JiNuParts(int level)
        {
            var parts = new List<Part>
            {
                PartOf(Box, new Vector3(0f, 0.14f, 0f), Identity, new Vector3(1.7f, 0.28f, 1.7f), Stone),
                PlinthPart(),
                TiltedPostPart(new Vector3(-0.68f, -0.68f)),
                TiltedPostPart(new Vector3(0.68f, -0.68f)),
                TiltedPostPart(new Vector3(-0.68f, 0.68f)),
                TiltedPostPart(new Vector3(0.68f, 0.68f)),
                PartOf(Box, new Vector3(0f, 1.47f, 0f), Identity, new Vector3(1.5f, 0.12f, 1.5f), Wood),
                PartOf(Box, new Vector3(0f, 1.72f, 0f), Identity, new Vector3(1.5f, 0.18f, 0.22f), Wood),
                PartOf(Box, new Vector3(0f, 1.72f, -0.05f), Identity, new Vector3(1.5f, 0.04f, 0.03f), String)
            };
            parts.AddRange(BowArc(new Vector3(0f, 1.72f, 0.05f), 0.75f, 7, 0.06f, WoodDark));

            if (level >= 2)
            {
                // 双层射架：小青瓦檐 + 侧挂矢匣（含箭簇）
                parts.Add(PartOf(Box, new Vector3(0f, 1.62f, 0f), Identity, new Vector3(1.95f, 0.07f, 1.95f), TileGray));
                parts.Add(PartOf(Box, new Vector3(0.9f, 1.55f, 0f), Identity, new Vector3(0.42f, 0.5f, 0.22f), Wood));
                parts.Add(PartOf(Box, new Vector3(0.9f, 1.94f, -0.07f), Identity, new Vector3(0.02f, 0.32f, 0.02f), String));
                parts.Add(PartOf(Box, new Vector3(0.9f, 1.94f, 0f), Identity, new Vector3(0.02f, 0.32f, 0.02f), String));
                parts.Add(PartOf(Box, new Vector3(0.9f, 1.94f, 0.07f), Identity, new Vector3(0.02f, 0.32f, 0.02f), String));
            }

            if (level >= 3)
            {
                // 望楼 + 测风旗（置于弩弓后方，避开弓弧）
                parts.Add(PartOf(Box, new Vector3(0f, 2.02f, -0.3f), Identity, new Vector3(0.42f, 0.55f, 0.42f), WoodDark));
                parts.Add(PartOf(Cyl, new Vector3(0f, 2.48f, -0.3f), Identity, new Vector3(0.06f, 0.4f, 0.06f), WoodDark));
                parts.Add(PartOf(Quad, new Vector3(0.18f, 2.55f, -0.3f), Identity, new Vector3(0.4f, 0.22f, 1f), FlagGreen));
            }

            return parts;
        }

        private static List<Part> SuiHuoParts(int level)
        {
            var parts = new List<Part>
            {
                PlinthPart(),
                PartOf(Box, new Vector3(0f, 0.15f, 0f), Identity, new Vector3(1.9f, 0.3f, 1.9f), Stone),
                PartOf(() => FrustumMesh(0.42f, 0.6f, 20, 0.85f, false, true), new Vector3(0f, 0.72f, 0f), Identity, Vector3.one, Clay),
                PartOf(() => FrustumMesh(0.48f, 0.46f, 20, 0.14f, false, true), new Vector3(0f, 1.19f, 0f), Identity, Vector3.one, Clay),
                // 膛内暗口
                PartOf(() => FrustumMesh(0.32f, 0.36f, 20, 0.1f, true, true), new Vector3(0f, 1.08f, 0f), Identity, Vector3.one, InkBlack),
                // fire tube pointing -Z, with copper collar at the mouth
                PartOf(() => FrustumMesh(0.1f, 0.11f, 16, 0.7f, false, true), new Vector3(0f, 0.86f, -0.35f), Quaternion.Euler(90f, 0f, 0f), Vector3.one, Clay),
                PartOf(() => FrustumMesh(0.13f, 0.13f, 16, 0.12f, false, true), new Vector3(0f, 0.86f, -0.68f), Quaternion.Euler(90f, 0f, 0f), Vector3.one, Copper),
                PartOf(() => ConeMesh(0.07f, 0.22f), new Vector3(0f, 0.9f, -0.7f), Identity, Vector3.one, Flame),
                PartOf(() => FrustumMesh(0.06f, 0.06f, 12, 0.55f, true, true), new Vector3(0.75f, 0.16f, 0.45f), Quaternion.Euler(0f, 0f, 90f), Vector3.one, WoodDark),
                PartOf(() => FrustumMesh(0.06f, 0.06f, 12, 0.55f, true, true), new Vector3(0.95f, 0.16f, 0.3f), Quaternion.Euler(0f, 0f, 90f), Vector3.one, WoodDark),
                PartOf(() => FrustumMesh(0.06f, 0.06f, 12, 0.55f, true, true), new Vector3(0.85f, 0.16f, 0.6f), Quaternion.Euler(0f, 0f, 90f), Vector3.one, WoodDark)
            };

            if (level >= 2)
            {
                // 风箱 + 储油陶缸
                parts.Add(PartOf(Box, new Vector3(0.85f, 0.5f, 0.55f), Identity, new Vector3(0.5f, 0.3f, 0.25f), Leather));
                parts.Add(PartOf(() => FrustumMesh(0.18f, 0.14f, 16, 0.42f, false, true), new Vector3(-0.78f, 0.52f, 0.5f), Identity, Vector3.one, GlazeJade));
            }

            if (level >= 3)
            {
                // 转台（膛下圆盘）+ 陶范火口（青铜火口加大）
                parts.Add(PartOf(() => FrustumMesh(0.66f, 0.58f, 20, 0.12f, true, true), new Vector3(0f, 0.37f, 0f), Identity, Vector3.one, Wood));
                parts.Add(PartOf(() => FrustumMesh(0.16f, 0.18f, 16, 0.22f, false, true), new Vector3(0f, 0.86f, -0.73f), Quaternion.Euler(90f, 0f, 0f), Vector3.one, Copper));
            }

            return parts;
        }

        private static List<Part> SiLingParts(int level)
        {
            var parts = new List<Part>
            {
                PlinthPart(),
                PartOf(Box, new Vector3(0f, 0.09f, 0f), Identity, new Vector3(2f, 0.18f, 1.5f), Jade),
                PartOf(Box, new Vector3(0f, 0.23f, 0f), Identity, new Vector3(1.7f, 0.1f, 1.1f), JadeLight),
                PartOf(Box, new Vector3(-0.32f, 0.55f, 0f), Identity, new Vector3(0.08f, 0.55f, 0.08f), Copper),
                PartOf(Box, new Vector3(0.32f, 0.55f, 0f), Identity, new Vector3(0.08f, 0.55f, 0.08f), Copper),
                PartOf(Box, new Vector3(0f, 0.85f, 0f), Identity, new Vector3(0.74f, 0.08f, 0.08f), Copper),
                PartOf(() => FrustumMesh(0.14f, 0.2f, 16, 0.45f, false, true), new Vector3(0f, 0.62f, 0f), Identity, Vector3.one, Copper),
                PartOf(Box, new Vector3(0.9f, 0.78f, 0f), Identity, new Vector3(0.5f, 1.1f, 0.06f), JadeLight),
                PartOf(Box, new Vector3(0.9f, 1.32f, 0f), Identity, new Vector3(0.5f, 0.14f, 0.07f), Ink),
                PartOf(Sph, new Vector3(0.4f, 0.24f, -0.3f), Identity, new Vector3(0.1f, 0.1f, 0.1f), Pebble),
                PartOf(Sph, new Vector3(-0.5f, 0.23f, 0.25f), Identity, new Vector3(0.08f, 0.08f, 0.08f), Pebble),
                PartOf(Sph, new Vector3(0.1f, 0.24f, 0.45f), Identity, new Vector3(0.09f, 0.09f, 0.09f), Pebble),
                PartOf(Sph, new Vector3(-0.2f, 0.22f, -0.5f), Identity, new Vector3(0.07f, 0.07f, 0.07f), Pebble),
                PartOf(Sph, new Vector3(0.55f, 0.24f, 0.4f), Identity, new Vector3(0.1f, 0.1f, 0.1f), Pebble)
            };

            if (level >= 2)
            {
                // 挂钟架（小磬 + 符文幡）
                parts.Add(PartOf(Box, new Vector3(-0.95f, 0.45f, 0f), Identity, new Vector3(0.06f, 0.45f, 0.06f), Copper));
                parts.Add(PartOf(Box, new Vector3(-0.75f, 0.45f, 0f), Identity, new Vector3(0.06f, 0.45f, 0.06f), Copper));
                parts.Add(PartOf(Box, new Vector3(-0.85f, 0.68f, 0f), Identity, new Vector3(0.26f, 0.06f, 0.06f), Copper));
                parts.Add(PartOf(() => FrustumMesh(0.07f, 0.1f, 16, 0.22f, false, true), new Vector3(-0.85f, 0.55f, 0f), Identity, Vector3.one, Copper));
                parts.Add(PartOf(Quad, new Vector3(-0.85f, 0.62f, 0.06f), Identity, new Vector3(0.1f, 0.18f, 1f), FlagGreen));
                parts.Add(PartOf(Quad, new Vector3(-0.85f, 0.62f, -0.06f), Identity, new Vector3(0.1f, 0.18f, 1f), FlagGreen));
            }

            if (level >= 3)
            {
                // 双层台（垫高底台）+ 主磬放大
                parts.Add(PartOf(Box, new Vector3(0f, -0.07f, 0f), Identity, new Vector3(2.35f, 0.14f, 1.75f), Jade));
                parts.Add(PartOf(() => FrustumMesh(0.2f, 0.28f, 16, 0.6f, false, true), new Vector3(0f, 0.55f, 0.55f), Identity, Vector3.one, Copper));
            }

            return parts;
        }

        private static List<Part> SheBingParts(int level)
        {
            var parts = new List<Part>
            {
                PlinthPart(),
                PartOf(Box, new Vector3(0f, 0.375f, 0f), Identity, new Vector3(2f, 0.75f, 0.55f), Earth)
            };
            var xs = new[] { -0.85f, -0.43f, 0f, 0.43f, 0.85f };
            foreach (var x in xs)
            {
                parts.Add(PartOf(Box, new Vector3(x, 1.075f, 0f), Identity, new Vector3(0.08f, 0.55f, 0.08f), WoodDark));
            }

            // flag pole + banner at the corner
            parts.Add(PartOf(Cyl, new Vector3(-0.65f, 1.4f, 0.28f), Identity, new Vector3(0.09f, 1.3f, 0.09f), WoodDark));
            parts.Add(PartOf(Quad, new Vector3(-0.35f, 1.62f, 0.28f), Identity, new Vector3(0.6f, 0.4f, 1f), FlagGreen));

            if (level >= 2)
            {
                // 岗楼 + 盾架
                parts.Add(PartOf(Box, new Vector3(0.85f, 1.05f, 0.28f), Identity, new Vector3(0.5f, 0.6f, 0.5f), WoodDark));
                parts.Add(PartOf(Box, new Vector3(0.85f, 1.42f, 0.28f), Identity, new Vector3(0.56f, 0.14f, 0.56f), Wood));
                parts.Add(PartOf(Box, new Vector3(-0.5f, 0.55f, 0.31f), Identity, new Vector3(0.24f, 0.5f, 0.05f), Wood));
                parts.Add(PartOf(Box, new Vector3(-0.15f, 0.55f, 0.31f), Identity, new Vector3(0.24f, 0.5f, 0.05f), Wood));
                parts.Add(PartOf(Box, new Vector3(0.2f, 0.55f, 0.31f), Identity, new Vector3(0.24f, 0.5f, 0.05f), Wood));
            }

            if (level >= 3)
            {
                // 旌旗阵列 + 烽台
                parts.Add(PartOf(Cyl, new Vector3(-0.1f, 1.35f, 0.25f), Identity, new Vector3(0.07f, 1.1f, 0.07f), WoodDark));
                parts.Add(PartOf(Quad, new Vector3(0.2f, 1.6f, 0.25f), Identity, new Vector3(0.5f, 0.32f, 1f), FlagGreen));
                parts.Add(PartOf(Cyl, new Vector3(0.5f, 1.35f, 0.25f), Identity, new Vector3(0.07f, 1.1f, 0.07f), WoodDark));
                parts.Add(PartOf(Quad, new Vector3(0.8f, 1.6f, 0.25f), Identity, new Vector3(0.5f, 0.32f, 1f), FlagGreen));
                parts.Add(PartOf(() => FrustumMesh(0.16f, 0.22f, 16, 0.4f, true, true), new Vector3(-0.85f, 1f, 0.28f), Identity, Vector3.one, WoodDark));
                parts.Add(PartOf(() => ConeMesh(0.08f, 0.2f), new Vector3(-0.85f, 1.28f, 0.28f), Identity, Vector3.one, Flame));
            }

            return parts;
        }

        // ------------------------------------------------------------------
        // Enemy part compositions (silhouette-first, from MODEL_BRIEFS)
        // ------------------------------------------------------------------

        private static List<Part> MoKuiParts()
        {
            return new List<Part>
            {
                PartOf(() => FrustumMesh(0.16f, 0.26f, 16, 0.7f, false, false), new Vector3(0f, 0.35f, 0f), Identity, Vector3.one, InkBlack),
                PartOf(Box, new Vector3(0f, 0.85f, 0f), Identity, new Vector3(0.28f, 0.3f, 0.28f), InkBlack),
                PartOf(() => ConeMesh(0.05f, 0.16f), new Vector3(0f, 1.05f, 0f), Identity, Vector3.one, InkGray),
                PartOf(Box, new Vector3(-0.18f, 0.7f, 0f), Quaternion.Euler(0f, 0f, 8f), new Vector3(0.08f, 0.45f, 0.08f), InkBlack),
                PartOf(Box, new Vector3(0.18f, 0.7f, 0f), Quaternion.Euler(0f, 0f, -8f), new Vector3(0.08f, 0.45f, 0.08f), InkBlack),
                PartOf(() => FrustumMesh(0.18f, 0.28f, 16, 0.12f, true, true), new Vector3(0f, 0.06f, 0f), Identity, Vector3.one, RobeTrim),
                // 裾边墨滴
                PartOf(() => ConeMesh(0.03f, 0.12f), new Vector3(0.08f, 0.12f, 0.06f), Quaternion.Euler(180f, 0f, 0f), Vector3.one, InkBlack),
                PartOf(() => ConeMesh(0.025f, 0.1f), new Vector3(-0.06f, 0.12f, -0.04f), Quaternion.Euler(180f, 0f, 0f), Vector3.one, InkBlack)
            };
        }

        private static List<Part> ShanZaoParts()
        {
            return new List<Part>
            {
                PartOf(Box, new Vector3(0f, 0.45f, 0f), Identity, new Vector3(0.5f, 0.28f, 0.9f), DeerBrown),
                PartOf(Box, new Vector3(0f, 0.34f, 0f), Identity, new Vector3(0.4f, 0.1f, 0.75f), BellyTan),
                PartOf(Box, new Vector3(0f, 0.68f, 0.35f), Identity, new Vector3(0.22f, 0.2f, 0.28f), DeerBrown),
                PartOf(Box, new Vector3(0f, 0.72f, 0.6f), Identity, new Vector3(0.2f, 0.18f, 0.22f), DeerBrown),
                PartOf(() => ConeMesh(0.035f, 0.14f), new Vector3(-0.07f, 0.85f, 0.58f), Quaternion.Euler(0f, 0f, -15f), Vector3.one, DarkBrown),
                PartOf(() => ConeMesh(0.035f, 0.14f), new Vector3(0.07f, 0.85f, 0.58f), Quaternion.Euler(0f, 0f, 15f), Vector3.one, DarkBrown),
                PartOf(Box, new Vector3(-0.15f, 0.18f, 0.25f), Identity, new Vector3(0.07f, 0.36f, 0.07f), DarkBrown),
                PartOf(Box, new Vector3(0.15f, 0.18f, 0.25f), Identity, new Vector3(0.07f, 0.36f, 0.07f), DarkBrown),
                PartOf(Box, new Vector3(-0.15f, 0.18f, -0.25f), Identity, new Vector3(0.07f, 0.36f, 0.07f), DarkBrown),
                PartOf(Box, new Vector3(0.15f, 0.18f, -0.25f), Identity, new Vector3(0.07f, 0.36f, 0.07f), DarkBrown),
                PartOf(Box, new Vector3(0f, 0.5f, -0.48f), Quaternion.Euler(20f, 0f, 0f), new Vector3(0.05f, 0.14f, 0.05f), DeerBrown)
            };
        }

        private static List<Part> JiYuanParts()
        {
            return new List<Part>
            {
                PartOf(Box, new Vector3(0f, 0.5f, 0f), Quaternion.Euler(-10f, 0f, 0f), new Vector3(0.42f, 0.5f, 0.32f), ApeBrown),
                PartOf(Box, new Vector3(0f, 0.82f, 0.1f), Identity, new Vector3(0.24f, 0.22f, 0.22f), ApeBrown),
                PartOf(Box, new Vector3(0f, 0.82f, 0.22f), Identity, new Vector3(0.16f, 0.14f, 0.02f), FacePale),
                PartOf(Box, new Vector3(-0.24f, 0.4f, 0.05f), Quaternion.Euler(0f, 0f, 12f), new Vector3(0.09f, 0.6f, 0.09f), ApeBrown),
                PartOf(Box, new Vector3(0.24f, 0.4f, 0.05f), Quaternion.Euler(0f, 0f, -12f), new Vector3(0.09f, 0.6f, 0.09f), ApeBrown),
                PartOf(Box, new Vector3(-0.27f, 0.12f, 0.05f), Identity, new Vector3(0.1f, 0.08f, 0.1f), Pebble),
                PartOf(Box, new Vector3(0.27f, 0.12f, 0.05f), Identity, new Vector3(0.1f, 0.08f, 0.1f), Pebble),
                PartOf(Box, new Vector3(-0.12f, 0.16f, 0f), Identity, new Vector3(0.09f, 0.32f, 0.09f), ApeBrown),
                PartOf(Box, new Vector3(0.12f, 0.16f, 0f), Identity, new Vector3(0.09f, 0.32f, 0.09f), ApeBrown),
                PartOf(Box, new Vector3(0f, 0.55f, -0.2f), Quaternion.Euler(35f, 0f, 0f), new Vector3(0.05f, 0.16f, 0.05f), ApeBrown),
                PartOf(Box, new Vector3(0f, 0.66f, -0.3f), Quaternion.Euler(70f, 0f, 0f), new Vector3(0.05f, 0.16f, 0.05f), ApeBrown),
                PartOf(Box, new Vector3(0f, 0.76f, -0.32f), Quaternion.Euler(110f, 0f, 0f), new Vector3(0.05f, 0.16f, 0.05f), ApeBrown)
            };
        }

        private static List<Part> JiaXiaoParts()
        {
            return new List<Part>
            {
                PartOf(Box, new Vector3(0f, 0.5f, 0f), Identity, new Vector3(0.75f, 0.85f, 0.55f), DarkBrown),
                PartOf(Box, new Vector3(0f, 0.55f, 0.3f), Identity, new Vector3(0.76f, 0.55f, 0.12f), ArmorGreen),
                PartOf(Box, new Vector3(-0.42f, 0.8f, 0.05f), Quaternion.Euler(0f, 0f, 10f), new Vector3(0.2f, 0.22f, 0.3f), Stone),
                PartOf(Box, new Vector3(0.42f, 0.8f, 0.05f), Quaternion.Euler(0f, 0f, -10f), new Vector3(0.2f, 0.22f, 0.3f), Stone),
                PartOf(Box, new Vector3(0f, 1.05f, 0.05f), Identity, new Vector3(0.3f, 0.28f, 0.3f), DarkBrown),
                PartOf(() => ConeMesh(0.03f, 0.14f), new Vector3(-0.09f, 0.98f, 0.2f), Quaternion.Euler(0f, 0f, 15f), Vector3.one, Pebble),
                PartOf(() => ConeMesh(0.03f, 0.14f), new Vector3(0.09f, 0.98f, 0.2f), Quaternion.Euler(0f, 0f, -15f), Vector3.one, Pebble),
                PartOf(Box, new Vector3(-0.2f, 0.2f, 0f), Identity, new Vector3(0.16f, 0.4f, 0.16f), DarkBrown),
                PartOf(Box, new Vector3(0.2f, 0.2f, 0f), Identity, new Vector3(0.16f, 0.4f, 0.16f), DarkBrown),
                // 铁盔
                PartOf(() => FrustumMesh(0.17f, 0.21f, 16, 0.16f, false, true), new Vector3(0f, 1.24f, 0.05f), Identity, Vector3.one, Stone)
            };
        }

        private static List<Part> MoYaParts()
        {
            return new List<Part>
            {
                PartOf(Box, new Vector3(0f, 0.35f, 0f), Identity, new Vector3(0.28f, 0.28f, 0.42f), InkBlack),
                PartOf(Box, new Vector3(-0.75f, 0.42f, 0f), Quaternion.Euler(0f, 0f, 12f), new Vector3(0.9f, 0.05f, 0.4f), InkBlack),
                PartOf(Box, new Vector3(0.75f, 0.42f, 0f), Quaternion.Euler(0f, 0f, -12f), new Vector3(0.9f, 0.05f, 0.4f), InkBlack),
                PartOf(Box, new Vector3(-0.75f, 0.42f, 0.2f), Quaternion.Euler(0f, 0f, 12f), new Vector3(0.9f, 0.02f, 0.02f), FlagGreen),
                PartOf(Box, new Vector3(0.75f, 0.42f, -0.2f), Quaternion.Euler(0f, 0f, -12f), new Vector3(0.9f, 0.02f, 0.02f), FlagGreen),
                PartOf(Box, new Vector3(0f, 0.52f, 0.18f), Identity, new Vector3(0.18f, 0.16f, 0.18f), InkBlack),
                PartOf(() => ConeMesh(0.04f, 0.14f), new Vector3(0f, 0.5f, 0.34f), Quaternion.Euler(90f, 0f, 0f), Vector3.one, Copper),
                PartOf(Box, new Vector3(0f, 0.3f, -0.28f), Quaternion.Euler(25f, 10f, 0f), new Vector3(0.05f, 0.2f, 0.12f), InkBlack),
                PartOf(Box, new Vector3(0f, 0.3f, -0.28f), Quaternion.Euler(25f, -10f, 0f), new Vector3(0.05f, 0.2f, 0.12f), InkBlack),
                PartOf(Box, new Vector3(-0.07f, 0.18f, 0.06f), Identity, new Vector3(0.04f, 0.08f, 0.08f), InkBlack),
                PartOf(Box, new Vector3(0.07f, 0.18f, 0.06f), Identity, new Vector3(0.04f, 0.08f, 0.08f), InkBlack)
            };
        }

        private static IEnumerable<Part> BowArc(Vector3 center, float radius, int segments, float thickness, Color color)
        {
            for (var i = 0; i < segments; i++)
            {
                var t0 = i / (float)segments;
                var t1 = (i + 1) / (float)segments;
                var a0 = (-90f + 180f * t0) * Mathf.Deg2Rad;
                var a1 = (-90f + 180f * t1) * Mathf.Deg2Rad;
                var start = center + new Vector3(Mathf.Cos(a0) * radius, Mathf.Sin(a0) * radius, 0f);
                var end = center + new Vector3(Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius, 0f);
                var direction = end - start;
                yield return new Part
                {
                    Mesh = Box,
                    Position = (start + end) * 0.5f,
                    Rotation = Quaternion.FromToRotation(Vector3.right, direction),
                    Scale = new Vector3(direction.magnitude, thickness, thickness),
                    Color = color
                };
            }
        }

        private static Part PartOf(Func<Mesh> mesh, Vector3 position, Quaternion rotation, Vector3 scale, Color color)
        {
            return new Part { Mesh = mesh, Position = position, Rotation = rotation, Scale = scale, Color = color };
        }

        // ------------------------------------------------------------------
        // Asset pipeline
        // ------------------------------------------------------------------

        private static string BuildTower(string modelName, IReadOnlyList<Part> parts)
        {
            var mesh = CombineMesh(modelName, parts, out var materials);

            var meshPath = MeshesRoot + "/" + modelName + ".asset";
            DeleteAssetIfExists(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);

            var root = new GameObject(modelName);
            root.transform.position = Vector3.zero;
            var filter = root.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials.ToArray();

            var prefabPath = PrefabsRoot + "/" + modelName + ".prefab";
            DeleteAssetIfExists(prefabPath);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);

            if (prefab == null)
            {
                throw new InvalidOperationException("Failed to save prefab: " + prefabPath);
            }

            return prefabPath;
        }

        private static Mesh CombineMesh(string name, IReadOnlyList<Part> parts, out List<Material> materials)
        {
            var colors = new List<Color>();
            var partMaterialIndex = new int[parts.Count];
            for (var i = 0; i < parts.Count; i++)
            {
                var index = colors.IndexOf(parts[i].Color);
                if (index < 0)
                {
                    colors.Add(parts[i].Color);
                    index = colors.Count - 1;
                }
                partMaterialIndex[i] = index;
            }

            materials = new List<Material>(colors.Count);
            for (var i = 0; i < colors.Count; i++)
            {
                materials.Add(GetSharedMaterial(colors[i]));
            }

            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var subTris = new List<List<int>>();
            for (var s = 0; s < colors.Count; s++)
            {
                subTris.Add(new List<int>());
            }

            for (var i = 0; i < parts.Count; i++)
            {
                var part = parts[i];
                var source = part.Mesh();
                var sourceVerts = source.vertices;
                var sourceNorms = source.normals;
                var sourceUvs = source.uv;
                var sourceTris = source.triangles;
                var baseIndex = verts.Count;

                for (var v = 0; v < sourceVerts.Length; v++)
                {
                    verts.Add(part.Position + part.Rotation * Vector3.Scale(sourceVerts[v], part.Scale));
                    var n = part.Rotation * (sourceNorms.Length == sourceVerts.Length ? sourceNorms[v] : Vector3.up);
                    norms.Add(n.sqrMagnitude < 1e-6f ? Vector3.up : n.normalized);
                    uvs.Add(sourceUvs.Length == sourceVerts.Length ? sourceUvs[v] : Vector2.zero);
                }

                var targetTris = subTris[partMaterialIndex[i]];
                for (var t = 0; t < sourceTris.Length; t++)
                {
                    targetTris.Add(baseIndex + sourceTris[t]);
                }
            }

            var combined = new Mesh { name = name };
            combined.SetVertices(verts);
            combined.SetNormals(norms);
            combined.SetUVs(0, uvs);
            combined.subMeshCount = subTris.Count;
            for (var s = 0; s < subTris.Count; s++)
            {
                combined.SetTriangles(subTris[s], s);
            }
            combined.RecalculateBounds();
            return combined;
        }

        private static Material GetSharedMaterial(Color color)
        {
            var key = Pack(color);
            if (SharedMaterials.TryGetValue(key, out var existing))
            {
                return existing;
            }

            var path = MaterialsRoot + "/mat_tower_" + key.ToString("X8") + ".asset";
            var loaded = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (loaded == null)
            {
                loaded = new Material(PickModelShader()) { name = "mat_tower_" + key.ToString("X8") };
                ApplyMaterialColor(loaded, color);
                AssetDatabase.CreateAsset(loaded, path);
            }

            // Rebind any existing asset to the project's actual shader. This project runs
            // URP 2D (QualitySettings assigns UniversalRP.asset on every quality level, using
            // the Renderer2D data), and the 2D renderer only draws passes tagged "Universal2D".
            // Built-in Standard and even URP/Lit are NOT in that pass list, so they render
            // nothing on device; the Mesh2D-Lit-Default shader (which carries the Universal2D
            // LightMode tag) is the one that works.
            var desiredShader = PickModelShader();
            if (loaded.shader != desiredShader)
            {
                loaded.shader = desiredShader;
                ApplyMaterialColor(loaded, color);
                EditorUtility.SetDirty(loaded);
            }

            SharedMaterials[key] = loaded;
            return loaded;
        }

        private static void ApplyMaterialColor(Material material, Color color)
        {
            // Mesh2D shaders output _MainTex * _White; both default to white, so set the
            // tint (_White) to the model color and leave the texture as the default white.
            if (material.HasProperty("_White"))
            {
                material.SetColor("_White", color);
            }
            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
        }

        private static Shader PickModelShader()
        {
            // URP 2D renderer only draws passes tagged "LightMode" = "Universal2D";
            // Mesh2D-Lit-Default is the one that carries that tag (the Unlit variant does
            // not, so it renders nothing under Renderer2D). Fall back to URP/Lit, then
            // Standard.
            var mesh2D = Shader.Find("Universal Render Pipeline/2D/Mesh2D-Lit-Default");
            if (mesh2D != null)
            {
                return mesh2D;
            }
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit != null)
            {
                return lit;
            }
            return Shader.Find("Standard");
        }

        [MenuItem("ShanhaiTD/Model Workshop/Capture Preview Screenshot")]
        public static void CapturePreviewScreenshot()
        {
            EditorSceneManager.OpenScene(PreviewScenePath, OpenSceneMode.Single);
            var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
            if (camera == null)
            {
                throw new InvalidOperationException("No camera in the preview scene.");
            }

            const int width = 1280;
            const int height = 720;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = rt;
            camera.aspect = width / (float)height;
            camera.Render();

            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            camera.targetTexture = null;

            var bytes = texture.EncodeToPNG();
            var projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? ".";
            var outputPath = Path.Combine(projectRoot, "artifacts", "model-preview.png");
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            File.WriteAllBytes(outputPath, bytes);

            UnityEngine.Object.DestroyImmediate(texture);
            UnityEngine.Object.DestroyImmediate(rt);
            Debug.Log("[ModelWorkshop] Preview screenshot: " + outputPath);
        }

        private static void CreatePreviewScene()
        {
            DeleteAssetIfExists(PreviewScenePath);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "ModelPreview";

            var cameraObject = new GameObject("Main Camera", typeof(Camera));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.transform.SetPositionAndRotation(new Vector3(0f, 5.5f, -16f), Quaternion.identity);
            camera.transform.LookAt(new Vector3(0f, 1.5f, 0f));
            camera.fieldOfView = 42f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = BaseTeal;
            cameraObject.AddComponent<AudioListener>();

            var lightObject = new GameObject("Directional Light", typeof(Light));
            var light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
            light.intensity = 1.15f;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.62f, 0.66f, 1f);

            // Towers: one row of L1/L2/L3 per kind
            var kinds = new[] { "JiNu", "SuiHuo", "SiLing", "SheBing" };
            var x = -11f;
            for (var k = 0; k < kinds.Length; k++)
            {
                for (var level = 1; level <= 3; level++)
                {
                    PlacePrefab("Tower_" + kinds[k] + "_L" + level, new Vector3(x, 0f, 0f));
                    x += 2f;
                }
            }

            // Enemies behind, smaller band
            var enemies = new[] { "MoKui", "ShanZao", "JiYuan", "JiaXiao", "MoYa" };
            var ex = -4f;
            foreach (var enemy in enemies)
            {
                PlacePrefab("Enemy_" + enemy, new Vector3(ex, 0f, 2.6f));
                ex += 2f;
            }

            if (!EditorSceneManager.SaveScene(scene, PreviewScenePath))
            {
                throw new InvalidOperationException("Could not save preview scene: " + PreviewScenePath);
            }
            Debug.Log("[ModelWorkshop] Preview scene saved: " + PreviewScenePath);
        }

        private static void PlacePrefab(string prefabName, Vector3 position)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsRoot + "/" + prefabName + ".prefab");
            if (prefab == null)
            {
                Debug.LogWarning("[ModelWorkshop] Missing prefab in preview scene: " + prefabName);
                return;
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position = position;
            instance.name = prefabName;
        }

        // ------------------------------------------------------------------
        // Low-level mesh helpers
        // ------------------------------------------------------------------

        private static Mesh CreateDoubleSidedQuad()
        {
            var mesh = new Mesh { name = "quad" };
            var verts = new List<Vector3>
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f)
            };
            var norms = new List<Vector3>
            {
                Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward,
                Vector3.back, Vector3.back, Vector3.back, Vector3.back
            };
            var uvs = new List<Vector2>
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f)
            };
            var tris = new List<int> { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A tapered n-sided prism (frustum), axis along Y, centered at origin.</summary>
        private static Mesh FrustumMesh(float topRadius, float bottomRadius, int sides, float height, bool closedTop, bool closedBottom)
        {
            if (sides < 3)
            {
                sides = 3;
            }

            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            var uvs = new List<Vector2>();

            var topY = height * 0.5f;
            var bottomY = -height * 0.5f;
            var bottom = new Vector3[sides];
            var top = new Vector3[sides];
            for (var i = 0; i < sides; i++)
            {
                var a = i / (float)sides * Mathf.PI * 2f;
                var ca = Mathf.Cos(a);
                var sa = Mathf.Sin(a);
                bottom[i] = new Vector3(ca * bottomRadius, bottomY, sa * bottomRadius);
                top[i] = new Vector3(ca * topRadius, topY, sa * topRadius);
            }

            for (var i = 0; i < sides; i++)
            {
                var next = (i + 1) % sides;
                var p0 = bottom[i];
                var p1 = bottom[next];
                var p2 = top[next];
                var p3 = top[i];
                var n = Vector3.Cross(p1 - p0, p3 - p0);
                var radial = new Vector3((p0.x + p1.x + p2.x + p3.x) * 0.25f, 0f, (p0.z + p1.z + p2.z + p3.z) * 0.25f);
                if (radial.sqrMagnitude > 1e-9f && Vector3.Dot(n, radial) < 0f)
                {
                    AddQuad(verts, norms, tris, uvs, p0, p3, p2, p1, -n.normalized);
                }
                else
                {
                    AddQuad(verts, norms, tris, uvs, p0, p1, p2, p3, n.normalized);
                }
            }

            if (closedBottom)
            {
                AddCap(verts, norms, tris, uvs, bottom, bottomY, -1f);
            }
            if (closedTop && topRadius > 0.001f)
            {
                AddCap(verts, norms, tris, uvs, top, topY, 1f);
            }

            var mesh = new Mesh { name = "frustum" };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh ConeMesh(float radius, float height)
        {
            return FrustumMesh(0f, radius, 16, height, false, true);
        }

        private static void AddQuad(
            List<Vector3> verts, List<Vector3> norms, List<int> tris, List<Vector2> uvs,
            Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            var index = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            verts.Add(d);
            norms.Add(normal);
            norms.Add(normal);
            norms.Add(normal);
            norms.Add(normal);
            uvs.Add(Vector2.zero);
            uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(1f, 1f));
            uvs.Add(new Vector2(0f, 1f));
            tris.Add(index);
            tris.Add(index + 1);
            tris.Add(index + 2);
            tris.Add(index);
            tris.Add(index + 2);
            tris.Add(index + 3);
        }

        private static void AddCap(
            List<Vector3> verts, List<Vector3> norms, List<int> tris, List<Vector2> uvs,
            Vector3[] ring, float y, float sign)
        {
            var centerIndex = verts.Count;
            verts.Add(new Vector3(0f, y, 0f));
            norms.Add(new Vector3(0f, sign, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));

            for (var i = 0; i < ring.Length; i++)
            {
                verts.Add(ring[i]);
                norms.Add(new Vector3(0f, sign, 0f));
                uvs.Add(new Vector2(0.5f + ring[i].x, 0.5f + ring[i].z));
            }

            for (var i = 0; i < ring.Length; i++)
            {
                var next = (i + 1) % ring.Length;
                if (sign > 0f)
                {
                    tris.Add(centerIndex);
                    tris.Add(centerIndex + 1 + i);
                    tris.Add(centerIndex + 1 + next);
                }
                else
                {
                    tris.Add(centerIndex);
                    tris.Add(centerIndex + 1 + next);
                    tris.Add(centerIndex + 1 + i);
                }
            }
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/_Game/Content", "Art");
            EnsureFolder(ArtRoot, "Models");
            EnsureFolder(ModelsRoot, "Meshes");
            EnsureFolder(ModelsRoot, "Materials");
            EnsureFolder("Assets/_Game", "Resources");
            EnsureFolder("Assets/_Game/Resources", "Models");
            EnsureFolder("Assets/_Game/Resources/Models", "Prefabs");
            DeleteLegacyPrefabFolder();
        }

        private static void DeleteLegacyPrefabFolder()
        {
            const string legacy = "Assets/_Game/Content/Art/Models/Prefabs";
            if (AssetDatabase.IsValidFolder(legacy))
            {
                AssetDatabase.DeleteAsset(legacy);
            }
        }

        private static void EnsureFolder(string parent, string name)
        {
            var path = parent + "/" + name;
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, name)))
            {
                throw new InvalidOperationException("Could not create folder: " + path);
            }
        }

        private static void DeleteAssetIfExists(string path)
        {
            if (AssetDatabase.LoadAssetAtPath(path, typeof(UnityEngine.Object)) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
        }

        private static uint Pack(Color color)
        {
            return ((uint)Mathf.RoundToInt(color.r * 255f) << 24)
                | ((uint)Mathf.RoundToInt(color.g * 255f) << 16)
                | ((uint)Mathf.RoundToInt(color.b * 255f) << 8)
                | (uint)Mathf.RoundToInt(color.a * 255f);
        }

        private static Color Hex(uint rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
        }
    }
}
