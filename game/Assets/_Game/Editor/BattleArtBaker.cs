using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.U2D;

namespace ShanhaiTD.Editor
{
    /// <summary>Deterministic offline conversion of source paintings to alpha sprites. Never runs in a player.</summary>
    public static class BattleArtBaker
    {
        private const string Units = "Assets/_Game/Resources/Art/Units/";
        private const string ArchivedUnits = "Assets/_Game/ArtSource/ArchivedResources/Art/Units/";
        private const string Output = "Assets/_Game/Resources/Art/Production/";
        private const string ArchivedTowerOutput = "Assets/_Game/ArtSource/ArchivedResources/Art/Production/";
        private const int Cell = 256;

        [MenuItem("ShanhaiTD/Bake M0 Battle Art")]
        public static void Bake()
        {
            Directory.CreateDirectory(Output);
            Directory.CreateDirectory(ArchivedTowerOutput);
            BakeEnemyAtlas();
            BakeTower("jinutai", 0.64f);
            BakeTower("silingtai", 0.35f);
            BakeTower("shebingying", 0.65f);
            BakeTower("suihuotai", 0.48f);
            AssetDatabase.SaveAssets();
            Debug.Log("[BattleArt] Offline alpha sprites, fixed feet pivots and EnemyWalkP7 SpriteAtlas baked.");
        }

        private static string ResolveUnitSource(string fileName)
        {
            var archived = ArchivedUnits + fileName;
            return File.Exists(archived) ? archived : Units + fileName;
        }

        private static Texture2D Read(string path)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(File.ReadAllBytes(path))) throw new InvalidOperationException(path);
            return texture;
        }

        private static void BakeEnemyAtlas()
        {
            var source = Read(ResolveUnitSource("enemy_walk_atlas_v2.bytes"));
            var names = new[] { "mokui", "shanzao", "jiaxiao", "jiyuan", "moya" };
            var rows = new[] { 0, 1, 2, 4 };
            var boundaries = new[] { 0, 300, 585, 868, 1178, 1536 };
            var sheet = new Texture2D(Cell * 4, Cell * 5, TextureFormat.RGBA32, false);
            var output = new Color32[sheet.width * sheet.height];
            var slices = new List<SpriteMetaData>();
            try
            {
                for (var row = 0; row < names.Length; row++)
                {
                    var count = row == 4 ? 1 : 4;
                    var frames = new Color32[count][];
                    var bounds = new RectInt[count];
                    var widths = new int[count];
                    var heights = new int[count];
                    var maxHeight = 1;
                    var maxWidth = 1;
                    for (var column = 0; column < count; column++)
                    {
                        if (row == 4)
                        {
                            var bird = Read(ResolveUnitSource("sprite_enemy_moya.png"));
                            frames[column] = bird.GetPixels32(); widths[column] = bird.width; heights[column] = bird.height;
                            UnityEngine.Object.DestroyImmediate(bird);
                        }
                        else
                        {
                            var top = boundaries[rows[row]];
                            var bottom = boundaries[rows[row] + 1];
                            widths[column] = source.width / 4; heights[column] = bottom - top;
                            var colors = source.GetPixels(column * widths[column], source.height - bottom,
                                widths[column], heights[column]);
                            frames[column] = Array.ConvertAll(colors, c => (Color32)c);
                        }
                        RemoveConnectedCheckerboard(frames[column], widths[column], heights[column]);
                        KeepMainSilhouette(frames[column], widths[column], heights[column]);
                        bounds[column] = OpaqueBounds(frames[column], widths[column], heights[column]);
                        maxHeight = Math.Max(maxHeight, bounds[column].height);
                        maxWidth = Math.Max(maxWidth, bounds[column].width);
                    }
                    // One scale per creature; changing silhouettes never changes character scale.
                    var scale = Math.Min(240f / maxHeight, 240f / maxWidth);
                    for (var column = 0; column < count; column++)
                    {
                        var boundsNow = bounds[column];
                        for (var y = 8; y < Cell - 8; y++)
                            for (var x = 8; x < Cell - 8; x++)
                            {
                                var sx = (int)Math.Floor((x - Cell * 0.5f) / scale + widths[column] * 0.5f);
                                var sy = (int)Math.Floor((y - 8) / scale + boundsNow.yMin);
                                if (sx >= 0 && sx < widths[column] && sy >= 0 && sy < heights[column])
                                    output[(row * Cell + y) * sheet.width + column * Cell + x] = frames[column][sy * widths[column] + sx];
                            }
                        slices.Add(new SpriteMetaData { name = "sprite_enemy_" + names[row] + "_walk_" + column,
                            rect = new Rect(column * Cell, row * Cell, Cell, Cell),
                            alignment = (int)SpriteAlignment.Custom, pivot = new Vector2(0.5f, 8f / Cell) });
                    }
                }
                sheet.SetPixels32(output); sheet.Apply();
                const string sheetPath = "Assets/_Game/Content/Art/EnemyWalkP7.png";
                Directory.CreateDirectory(Path.GetDirectoryName(sheetPath));
                File.WriteAllBytes(sheetPath, sheet.EncodeToPNG());
                ImportSprite(sheetPath, Vector2.zero, slices.ToArray());
                var atlasPath = Output + "EnemyWalkP7.spriteatlas";
                var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
                if (atlas == null) { atlas = new SpriteAtlas(); AssetDatabase.CreateAsset(atlas, atlasPath); }
                atlas.Remove(atlas.GetPackables());
                atlas.Add(new UnityEngine.Object[] { AssetDatabase.LoadAssetAtPath<Texture2D>(sheetPath) });
                atlas.SetPackingSettings(new SpriteAtlasPackingSettings { padding = 4, enableRotation = false,
                    enableTightPacking = false });
                atlas.SetTextureSettings(new SpriteAtlasTextureSettings { readable = false, generateMipMaps = false,
                    sRGB = true, filterMode = FilterMode.Bilinear });
                atlas.SetPlatformSettings(new TextureImporterPlatformSettings { name = "DefaultTexturePlatform",
                    maxTextureSize = 2048, format = TextureImporterFormat.RGBA32,
                    textureCompression = TextureImporterCompression.Uncompressed });
                atlas.SetPlatformSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true,
                    maxTextureSize = 2048, format = TextureImporterFormat.RGBA32,
                    textureCompression = TextureImporterCompression.Uncompressed });
                EditorUtility.SetDirty(atlas);
                SpriteAtlasUtility.PackAtlases(new[] { atlas }, EditorUserBuildSettings.activeBuildTarget);
            }
            finally { UnityEngine.Object.DestroyImmediate(sheet); UnityEngine.Object.DestroyImmediate(source); }
        }

        private static void BakeTower(string name, float frontHeight)
        {
            var sourcePath = name == "suihuotai" ? ResolveUnitSource("sprite_tower_" + name + ".png") :
                "Assets/_Game/ArtSource/TowerBases/" + name + "_p7.png";
            var source = Read(sourcePath);
            var pixels = source.GetPixels32();
            RemoveConnectedCheckerboard(pixels, source.width, source.height);
            // The empty barracks has an enclosed open window; seed its known background aperture.
            if (name == "shebingying")
                FloodBackground(pixels, source.width, source.height,
                    new[] { (int)(source.height * 0.49f) * source.width + (int)(source.width * 0.36f),
                        (int)(source.height * 0.596f) * source.width + (int)(source.width * 0.36f) });
            KeepMainSilhouette(pixels, source.width, source.height);
            var bounds = OpaqueBounds(pixels, source.width, source.height);
            double xSum = 0, ySum = 0, weight = 0;
            var bandTop = bounds.yMin + Math.Max(1, (int)(bounds.height * 0.16f));
            for (var y = bounds.yMin; y < bandTop; y++)
                for (var x = bounds.xMin; x < bounds.xMax; x++)
                {
                    var a = pixels[y * source.width + x].a;
                    xSum += x * a; ySum += y * a; weight += a;
                }
            var pivot = new Vector2((float)(xSum / weight / source.width), (float)(ySum / weight / source.height));
            source.SetPixels32(pixels); source.Apply();
            var path = ArchivedTowerOutput + "tower_" + name + "_base.png";
            File.WriteAllBytes(path, source.EncodeToPNG()); ImportSprite(path, pivot);
            for (var y = (int)(source.height * frontHeight); y < source.height; y++)
                Array.Clear(pixels, y * source.width, source.width);
            source.SetPixels32(pixels); source.Apply();
            path = ArchivedTowerOutput + "tower_" + name + "_front.png";
            File.WriteAllBytes(path, source.EncodeToPNG()); ImportSprite(path, pivot);
            UnityEngine.Object.DestroyImmediate(source);
        }

        private static void ImportSprite(string path, Vector2 pivot, SpriteMetaData[] slices = null)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = slices == null ? SpriteImportMode.Single : SpriteImportMode.Multiple;
            if (slices == null) { importer.spritePivot = pivot; var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings); settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot; importer.SetTextureSettings(settings); }
            importer.spritePixelsPerUnit = Cell; importer.mipmapEnabled = false; importer.isReadable = false;
            importer.alphaIsTransparency = true; importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android",
                overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.RGBA32,
                textureCompression = TextureImporterCompression.Uncompressed });
            importer.SaveAndReimport();
            if (slices != null)
            {
                var factory = new SpriteDataProviderFactories(); factory.Init();
                var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
                provider.InitSpriteEditorDataProvider();
                var rects = new SpriteRect[slices.Length];
                var identifiers = new List<SpriteNameFileIdPair>();
                for (var i = 0; i < slices.Length; i++)
                {
                    var id = new GUID(Hash128.Compute(slices[i].name).ToString());
                    rects[i] = new SpriteRect { name = slices[i].name, rect = slices[i].rect,
                        pivot = slices[i].pivot, alignment = SpriteAlignment.Custom, spriteID = id };
                    identifiers.Add(new SpriteNameFileIdPair(slices[i].name, id));
                }
                provider.SetSpriteRects(rects);
                provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(identifiers);
                provider.Apply(); importer.SaveAndReimport();
            }
        }

        public static void RemoveConnectedCheckerboard(Color32[] pixels, int width, int height)
        {
            var seeds = new List<int>();
            for (var x = 0; x < width; x++) { seeds.Add(x); seeds.Add((height - 1) * width + x); }
            for (var y = 0; y < height; y++) { seeds.Add(y * width); seeds.Add(y * width + width - 1); }
            FloodBackground(pixels, width, height, seeds);
        }

        private static void FloodBackground(Color32[] pixels, int width, int height, IEnumerable<int> seeds)
        {
            var visited = new bool[pixels.Length]; var queue = new Queue<int>();
            void Add(int i)
            {
                if (i < 0 || i >= pixels.Length || visited[i]) return;
                var p = pixels[i]; var min = Math.Min(p.r, Math.Min(p.g, p.b));
                var max = Math.Max(p.r, Math.Max(p.g, p.b));
                if (p.a != 0 && (min < 168 || max - min > 40)) return;
                visited[i] = true; queue.Enqueue(i);
            }
            foreach (var seed in seeds) Add(seed);
            while (queue.Count > 0)
            {
                var i = queue.Dequeue(); var x = i % width; var y = i / width;
                pixels[i] = new Color32(0, 0, 0, 0);
                for (var dy = -1; dy <= 1; dy++) for (var dx = -1; dx <= 1; dx++)
                    if (x + dx >= 0 && x + dx < width && y + dy >= 0 && y + dy < height)
                        Add((y + dy) * width + x + dx);
            }
        }

        private static void KeepMainSilhouette(Color32[] pixels, int width, int height)
        {
            var seen = new bool[pixels.Length]; var components = new List<List<int>>();
            var queue = new Queue<int>(); var largest = 0;
            for (var seed = 0; seed < pixels.Length; seed++)
            {
                if (seen[seed] || pixels[seed].a < 16) continue;
                var component = new List<int>(); queue.Enqueue(seed); seen[seed] = true;
                while (queue.Count > 0)
                {
                    var i = queue.Dequeue(); component.Add(i); var x = i % width; var y = i / width;
                    for (var dy = -1; dy <= 1; dy++) for (var dx = -1; dx <= 1; dx++)
                    {
                        var nx = x + dx; var ny = y + dy;
                        if (nx < 0 || nx >= width || ny < 0 || ny >= height) continue;
                        var n = ny * width + nx;
                        if (seen[n] || pixels[n].a < 16) continue;
                        seen[n] = true; queue.Enqueue(n);
                    }
                }
                largest = Math.Max(largest, component.Count); components.Add(component);
            }
            foreach (var component in components)
                if (component.Count < largest * 0.04f)
                    foreach (var i in component) pixels[i] = new Color32(0, 0, 0, 0);
            for (var i = 0; i < pixels.Length; i++) if (pixels[i].a < 16) pixels[i] = new Color32(0, 0, 0, 0);
        }

        private static RectInt OpaqueBounds(Color32[] pixels, int width, int height)
        {
            var x0 = width; var y0 = height; var x1 = 0; var y1 = 0;
            for (var y = 0; y < height; y++) for (var x = 0; x < width; x++)
                if (pixels[y * width + x].a >= 16) { x0 = Math.Min(x0, x); y0 = Math.Min(y0, y);
                    x1 = Math.Max(x1, x); y1 = Math.Max(y1, y); }
            if (x1 < x0 || y1 < y0) throw new InvalidOperationException("Empty silhouette after cleanup.");
            return new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        }
    }
}
