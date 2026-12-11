using System.IO;
using NUnit.Framework;
using ShanhaiTD.Presentation;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShanhaiTD.Tests.EditMode
{
    /// <summary>
    /// Verifies the 3D model layer's camera configuration (the exact setup used by
    /// FirstBattleController: orthographic camera at y=60, tilted 30deg from vertical with
    /// near=40 far=80) actually renders tower prefabs from Resources into a render texture.
    /// This catches the class of bug where the camera faces the wrong way and every model
    /// is clipped, which no amount of asset validation can reveal.
    /// </summary>
    public sealed class ModelLayerRenderTests
    {
        private static readonly Color PaperColor = new Color(0.906f, 0.839f, 0.690f, 1f);
        private const float CameraTilt = 30f;

        [Test]
        public void AllTowerRigShapes_HaveVisibleWindingAndRenderWithProductionMaterial()
        {
            Assert.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(GraphicsDeviceType.Null),
                "M0 rendering acceptance requires a graphics device.");
            var shapeType = typeof(TowerActionRig).GetNestedType("Shape", System.Reflection.BindingFlags.NonPublic);
            var meshMethod = typeof(TowerActionRig).GetMethod("GetMesh", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            var materialMethod = typeof(TowerActionRig).GetMethod("GetSharedMaterial", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            var subject = new GameObject("M0 Isolated Shape", typeof(MeshFilter), typeof(MeshRenderer));
            var cameraObject = new GameObject("M0 Shape Camera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            var rt = new RenderTexture(128, 128, 16);
            var sample = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            var previous = RenderTexture.active;
            try
            {
                subject.layer = 30; camera.cullingMask = 1 << 30;
                camera.transform.position = new Vector3(0, 0, -5);
                camera.orthographic = true; camera.orthographicSize = 0.65f;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
                camera.targetTexture = rt; camera.allowHDR = false; camera.allowMSAA = false;
                var renderer = subject.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = (Material)materialMethod.Invoke(null, null);
                renderer.enabled = false; camera.Render(); RenderTexture.active = rt;
                sample.ReadPixels(new Rect(0, 0, 128, 128), 0, 0); sample.Apply();
                var blank = sample.GetPixels32();
                renderer.enabled = true;
                foreach (var shape in System.Enum.GetValues(shapeType))
                {
                    var mesh = (Mesh)meshMethod.Invoke(null, new[] { shape });
                    var vertices = mesh.vertices; var triangles = mesh.triangles;
                    for (var i = 0; i < triangles.Length; i += 3)
                    {
                        var normal = Vector3.Cross(vertices[triangles[i + 1]] - vertices[triangles[i]],
                            vertices[triangles[i + 2]] - vertices[triangles[i]]);
                        Assert.That(normal.z, Is.LessThanOrEqualTo(0f), shape + " triangle " + i / 3);
                    }
                    subject.GetComponent<MeshFilter>().sharedMesh = mesh;
                    camera.Render(); sample.ReadPixels(new Rect(0, 0, 128, 128), 0, 0); sample.Apply();
                    var pixels = sample.GetPixels32(); var visible = 0;
                    for (var i = 0; i < pixels.Length; i++)
                        if (Mathf.Abs(pixels[i].r - blank[i].r) + Mathf.Abs(pixels[i].g - blank[i].g) +
                            Mathf.Abs(pixels[i].b - blank[i].b) > 20) visible++;
                    Assert.That(visible, Is.GreaterThan(80), shape + " must be visible with the real tower material.");
                }
            }
            finally
            {
                RenderTexture.active = previous; camera.targetTexture = null;
                Object.DestroyImmediate(subject); Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(sample); Object.DestroyImmediate(rt);
            }
        }

        [Test]
        public void OfflineEnemyFrames_HaveTransparentGuttersAndIdenticalFeetRows()
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.That(texture.LoadImage(File.ReadAllBytes("Assets/_Game/Content/Art/EnemyWalkP7.png")), Is.True);
                var pixels = texture.GetPixels32();
                for (var row = 0; row < 5; row++) for (var column = 0; column < (row == 4 ? 1 : 4); column++)
                {
                    var feet = 256;
                    for (var y = 0; y < 256; y++) for (var x = 0; x < 256; x++)
                    {
                        var pixel = pixels[(row * 256 + y) * texture.width + column * 256 + x];
                        if (pixel.a >= 16) feet = Mathf.Min(feet, y);
                        if (x < 8 || x >= 248 || y < 8 || y >= 248)
                            Assert.That(pixel.a, Is.Zero, "No adjacent frame fragments or background in gutters.");
                    }
                    Assert.That(feet, Is.InRange(8, 9), "Every frame must use the same authored feet pivot.");
                }
            }
            finally { Object.DestroyImmediate(texture); }
        }

        [Test]
        public void BattlefieldProjection_AspectFillsWidePhoneField()
        {
            var inner = new Rect(0f, 0f, 2593f, 992f);
            var projected = FirstBattleController.ComputeMapProjectionRect(inner);

            Assert.That(projected.width, Is.GreaterThanOrEqualTo(inner.width - 0.01f));
            Assert.That(projected.height, Is.GreaterThanOrEqualTo(inner.height - 0.01f));
            Assert.That(projected.width, Is.EqualTo(inner.width).Within(0.01f),
                "A wide phone should fill width and crop the authored map vertically.");
            Assert.That(projected.center, Is.EqualTo(inner.center));
        }

        [Test]
        public void BattlefieldProjection_TabletKeepsBothEntrancesOnScreenAtAuthoredAspect()
        {
            var viewport = new Rect(24f, 16f, 640f, 480f);
            var map = FirstBattleController.ComputeMapProjectionRect(viewport);
            Assert.That(map.xMin, Is.EqualTo(viewport.xMin));
            Assert.That(map.xMax, Is.EqualTo(viewport.xMax));
            Assert.That(map.height, Is.EqualTo(360f).Within(0.01f));
            Assert.That(map.center, Is.EqualTo(viewport.center));
        }

        [Test]
        public void ModelRenderTargetLimit_PreservesProjectionAspectRatio()
        {
            var method = typeof(FirstBattleController).GetMethod(
                "ComputeModelRenderTargetSize",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.That(method, Is.Not.Null);

            var mapRect = new Rect(0f, -200f, 7680f, 4320f);
            var size = (Vector2Int)method.Invoke(null, new object[] { mapRect });

            Assert.That(size.x, Is.LessThanOrEqualTo(4096));
            Assert.That(size.y, Is.LessThanOrEqualTo(2048));
            Assert.That((float)size.x / size.y, Is.EqualTo(16f / 9f).Within(0.001f),
                "GPU size limits must not stretch the model layer away from the map projection.");
        }

        [Test]
        public void WalkAtlasCleanup_RemovesCompressedCheckerboardButKeepsEnclosedWhiteDetail()
        {
            var method = typeof(ShanhaiTD.Editor.BattleArtBaker).GetMethod(
                "RemoveConnectedCheckerboard",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            Assert.That(method, Is.Not.Null);

            const int width = 7;
            const int height = 7;
            var pixels = new Color32[width * height];
            for (var index = 0; index < pixels.Length; index++)
            {
                // Deliberately below the old 188 threshold to model phone atlas compression.
                pixels[index] = new Color32(176, 177, 175, 255);
            }

            // An opaque outline encloses a white costume detail. Border flood-fill must not
            // erase that detail even though it is as neutral and bright as the background.
            for (var y = 2; y <= 4; y++)
            {
                for (var x = 2; x <= 4; x++)
                {
                    if (x == 2 || x == 4 || y == 2 || y == 4)
                    {
                        pixels[y * width + x] = new Color32(20, 24, 28, 255);
                    }
                }
            }
            pixels[3 * width + 3] = new Color32(248, 248, 246, 255);

            method.Invoke(null, new object[] { pixels, width, height });

            Assert.That(pixels[0].a, Is.Zero);
            Assert.That(pixels[0].r, Is.Zero, "Transparent background RGB must be cleared to stop bilinear white flash.");
            Assert.That(pixels[3 * width + 3].a, Is.EqualTo(255),
                "A white figure detail enclosed by its dark contour must remain opaque.");
        }

        [Test]
        public void TowerPrefab_RendersIntoModelLayerRenderTexture()
        {
            // Requires a real GPU device; in pure -nographics runs (graphicsDeviceType == Null)
            // rendering is a no-op and the assertion below would be meaningless.
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("Skipped: no graphics device in this run (graphicsDeviceType=Null).");
            }

            const int width = 512;
            const int height = 288;
            const float worldWidth = 16f;
            const float worldHeight = 9f;

            var prefab = Resources.Load<GameObject>("Models/Prefabs/Tower_JiNu_L1");
            Assert.That(prefab, Is.Not.Null, "Tower_JiNu_L1 prefab must exist in Resources.");

            var instance = Object.Instantiate(prefab);
            instance.transform.position = new Vector3(0f, 0f, 0f);

            var tiltedPercent = RenderIntoRt(
                Quaternion.Euler(90f - CameraTilt, 0f, 0f), 60f, 40f, 80f,
                worldWidth, worldHeight, width, height, "model-layer-test-tilted.png",
                instance.transform.position);

            Object.DestroyImmediate(instance);

            Assert.That(tiltedPercent, Is.GreaterThan(0f),
                $"Tilted camera must render the tower (non-background {tiltedPercent:F2}%).");
        }

        [Test]
        public void TiltedCamera_WorldPlusZ_ProjectsToScreenTop_NotBottom()
        {
            // Regression guard for the top-bottom mirror bug: with the tilted camera
            // (Euler(90 - tilt, 0, 0)) the world +Z axis must project toward the TOP of the
            // screen. FirstBattleController.WorldMapPoint maps 2D Y (which grows downward) to
            // z = (0.5 - Y) * worldHeight, i.e. +z corresponds to the top of the 2D map; if
            // someone flips that sign back, enemies march mirrored paths and towers land on
            // the wrong side of the field. Requires a GPU only for WorldToViewportPoint to
            // give a meaningful projection; skip on Null devices.
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("Skipped: no graphics device in this run (graphicsDeviceType=Null).");
            }

            const float worldHeight = 9f;
            var cameraObject = new GameObject("ModelLayerMirrorTestCamera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.transform.rotation = Quaternion.Euler(90f - CameraTilt, 0f, 0f);
            camera.transform.position = -camera.transform.forward * 60f;
            camera.orthographicSize = worldHeight * 0.5f;
            camera.aspect = 16f / worldHeight;

            // z = +half maps to 2D Y = 0 (top of map), z = -half maps to 2D Y = 1 (bottom).
            var top = camera.WorldToViewportPoint(new Vector3(0f, 0f, worldHeight * 0.5f));
            var bottom = camera.WorldToViewportPoint(new Vector3(0f, 0f, -worldHeight * 0.5f));
            var forward = camera.transform.forward;

            Object.DestroyImmediate(cameraObject);

            Assert.That(top.y, Is.GreaterThan(bottom.y),
                $"World +Z must project to the screen top (top.y={top.y:F2}, bottom.y={bottom.y:F2}); " +
                $"otherwise 2D Y is mirrored. Camera forward={forward}");
        }

        private static float RenderIntoRt(Quaternion rotation, float distance, float near, float far,
            float worldWidth, float worldHeight, int width, int height, string fileName,
            Vector3 towerPosition)
        {
            // The tower must be in FRONT of the camera, not behind it.
            var cameraObject = new GameObject("ModelLayerRenderTestCamera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.transform.rotation = rotation;
            camera.transform.position = -camera.transform.forward * distance;
            camera.nearClipPlane = near;
            camera.farClipPlane = far;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = PaperColor;
            camera.orthographicSize = worldHeight * 0.5f;
            camera.aspect = worldWidth / worldHeight;
            camera.allowHDR = false;
            camera.allowMSAA = false;

            var towerVp = camera.WorldToViewportPoint(towerPosition);
            Assert.That(towerVp.z, Is.GreaterThan(0f),
                $"Tower must be in front of camera (viewport.z={towerVp.z:F2}). Camera forward={camera.transform.forward}");

            var rt = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32);
            camera.targetTexture = rt;
            camera.Render();

            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            camera.targetTexture = null;

            var bgR = (byte)Mathf.RoundToInt(PaperColor.r * 255f);
            var bgG = (byte)Mathf.RoundToInt(PaperColor.g * 255f);
            var bgB = (byte)Mathf.RoundToInt(PaperColor.b * 255f);
            var nonBackground = 0;
            var total = 0;
            var pixels = texture.GetPixels32();
            foreach (var px in pixels)
            {
                var delta = Mathf.Abs((int)px.r - bgR) + Mathf.Abs((int)px.g - bgG) + Mathf.Abs((int)px.b - bgB);
                if (delta > 8)
                {
                    nonBackground++;
                }

                total++;
            }

            var percent = nonBackground * 100f / total;
            var debugPath = Path.Combine(Directory.GetParent(Application.dataPath)?.FullName ?? ".", "artifacts", fileName);
            Directory.CreateDirectory(Path.GetDirectoryName(debugPath));
            File.WriteAllBytes(debugPath, texture.EncodeToPNG());

            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(cameraObject);
            return percent;
        }
    }
}
