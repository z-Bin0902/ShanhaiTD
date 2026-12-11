using ShanhaiTD.Content;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShanhaiTD.Presentation
{
    /// <summary>
    /// Eight authored poses in unified Song-dynasty qinglv-shanshui style (1536x768, 4x2 grid
    /// of 384x384 cells), sampled strictly by the deterministic battle clock with facing-aware
    /// spear windup/lunge, hit knockback, active shield-brace duel footwork, foot-anchored
    /// vertex squash-and-stretch, and Lv.1-4 back-pennants.
    /// </summary>
    public sealed class PaintedGuardAnimator : MonoBehaviour
    {
        private const float AtlasWidth = 1536f;
        private const float AtlasHeight = 768f;
        private const float CellSize = 384f;
        private const float FootMarginFromBottom = 24f;
        private const float PixelsPerUnit = 304f;

        private static readonly int[] Walk = { 1, 2, 3, 2 };
        private readonly Vector3[] _baseVertices = new Vector3[4];
        private readonly Vector3[] _vertices = new Vector3[4];
        private readonly Vector2[] _uv = new Vector2[4];
        private MaterialPropertyBlock _tint;
        private Mesh _mesh;
        private MeshRenderer _renderer;
        private bool _verticesDeformed;

        // Tier visual differentiation (Song-dynasty back-pennants & armor sheen for Lv.2-4 and Militia)
        private int _visualTier = 1;
        private bool _isSummonedMilitia;
        private TowerSpecializationBranch _specialization;
        private Color _baseArmorTint = Color.white;
        private GameObject _pennantRoot;
        private Transform _primaryPennant;
        private Transform _secondaryPennant;
        private Mesh _poleMesh;
        private Mesh _flagMesh;
        private Material _poleMaterial;
        private Material _primaryFlagMaterial;
        private Material _secondaryFlagMaterial;

        public int CurrentPose { get; private set; } = -1;
        public int VisualTier => _visualTier;
        public bool HasPrimaryPennantActive => _primaryPennant != null && _primaryPennant.gameObject.activeSelf;
        public bool HasSecondaryPennantActive => _secondaryPennant != null && _secondaryPennant.gameObject.activeSelf;

        public void Initialize(Material material)
        {
            _tint = new MaterialPropertyBlock();
            _mesh = new Mesh { name = "Guard P8 pose card" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            _mesh.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
            _mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = gameObject.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = material;
            _renderer.sortingOrder = 26;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            ApplyPose(0);
        }

        /// <summary>
        /// Updates soldier heraldry so upgrading a SheBing barracks (Lv.1 -> Lv.4)
        /// or summoning 山社义勇 visibly upgrades the troops on the battlefield.
        /// </summary>
        public void SetVisualTier(
            int tier,
            bool isSummonedMilitia,
            TowerSpecializationBranch specialization = TowerSpecializationBranch.None)
        {
            var clampedTier = Mathf.Clamp(tier, 1, 4);
            if (_visualTier == clampedTier &&
                _isSummonedMilitia == isSummonedMilitia &&
                _specialization == specialization &&
                (clampedTier == 1 && !isSummonedMilitia || _pennantRoot != null))
            {
                return;
            }

            _visualTier = clampedTier;
            _isSummonedMilitia = isSummonedMilitia;
            _specialization = specialization;

            if (isSummonedMilitia)
            {
                _baseArmorTint = new Color(0.90f, 1.03f, 0.99f, 1f);
            }
            else if (clampedTier >= 4 && specialization == TowerSpecializationBranch.BranchA)
            {
                _baseArmorTint = new Color(1.10f, 1.02f, 0.84f, 1f);
            }
            else if (clampedTier >= 4 && specialization == TowerSpecializationBranch.BranchB)
            {
                _baseArmorTint = new Color(0.93f, 1.05f, 1.06f, 1f);
            }
            else
            {
                _baseArmorTint = clampedTier switch
                {
                    2 => new Color(1.03f, 0.99f, 0.94f, 1f),
                    3 => new Color(1.07f, 1.01f, 0.88f, 1f),
                    _ => Color.white
                };
            }

            EnsurePennantHierarchy();
            if (_pennantRoot == null)
            {
                return;
            }

            var showPrimary = isSummonedMilitia || clampedTier >= 2;
            var showSecondary = !isSummonedMilitia && clampedTier >= 3;
            _pennantRoot.SetActive(showPrimary);
            if (_primaryPennant != null) _primaryPennant.gameObject.SetActive(showPrimary);
            if (_secondaryPennant != null) _secondaryPennant.gameObject.SetActive(showSecondary);

            if (_primaryFlagMaterial != null)
            {
                Color primaryColor;
                if (isSummonedMilitia)
                {
                    primaryColor = new Color(0.24f, 0.62f, 0.56f, 0.96f);
                }
                else if (clampedTier >= 4 && specialization == TowerSpecializationBranch.BranchA)
                {
                    primaryColor = new Color(0.24f, 0.15f, 0.14f, 0.98f);
                }
                else if (clampedTier >= 4 && specialization == TowerSpecializationBranch.BranchB)
                {
                    primaryColor = new Color(0.16f, 0.56f, 0.64f, 0.98f);
                }
                else if (clampedTier >= 3)
                {
                    primaryColor = new Color(0.70f, 0.21f, 0.16f, 0.98f);
                }
                else
                {
                    primaryColor = new Color(0.66f, 0.26f, 0.19f, 0.95f);
                }

                ApplyMaterialColor(_primaryFlagMaterial, primaryColor);
            }

            if (_secondaryFlagMaterial != null)
            {
                var secondaryColor = (clampedTier >= 4 && specialization == TowerSpecializationBranch.BranchB)
                    ? new Color(0.84f, 0.92f, 0.95f, 0.98f)
                    : (clampedTier >= 4 && specialization == TowerSpecializationBranch.BranchA)
                        ? new Color(0.92f, 0.72f, 0.22f, 0.99f)
                        : new Color(0.78f, 0.60f, 0.23f, 0.98f);
                ApplyMaterialColor(_secondaryFlagMaterial, secondaryColor);
            }
        }

        private void EnsurePennantHierarchy()
        {
            if (_pennantRoot != null)
            {
                return;
            }

            var shader = Resources.Load<Shader>("Art/Production/BattlePaint")
                         ?? (_renderer != null && _renderer.sharedMaterial != null ? _renderer.sharedMaterial.shader : null)
                         ?? Shader.Find("Universal Render Pipeline/2D/Mesh2D-Lit-Default")
                         ?? Shader.Find("Sprites/Default")
                         ?? Shader.Find("Unlit/Color");
            if (shader == null)
            {
                return;
            }

            _poleMesh = BuildQuadMesh("GuardPennantPole", -0.012f, 0.012f, 0f, 0.48f);
            _flagMesh = BuildSwallowtailMesh("GuardSwallowtailFlag", 0f);
            _poleMaterial = new Material(shader) { name = "Guard Pennant Pole Mat" };
            ApplyMaterialColor(_poleMaterial, new Color(0.32f, 0.22f, 0.12f, 1f));
            _primaryFlagMaterial = new Material(shader) { name = "Guard Primary Flag Mat" };
            _secondaryFlagMaterial = new Material(shader) { name = "Guard Secondary Flag Mat" };

            _pennantRoot = new GameObject("BackPennants");
            _pennantRoot.transform.SetParent(transform, false);
            _pennantRoot.transform.localPosition = new Vector3(-0.08f, 0.44f, 0.018f);

            _primaryPennant = CreateSinglePennant(_pennantRoot.transform, "PrimaryPennant",
                new Vector3(0f, 0f, 0f), 19f, _primaryFlagMaterial);
            _secondaryPennant = CreateSinglePennant(_pennantRoot.transform, "SecondaryPennant",
                new Vector3(-0.045f, -0.02f, 0.005f), 32f, _secondaryFlagMaterial);
        }

        private Transform CreateSinglePennant(Transform parent, string name, Vector3 localPos, float angleDeg, Material flagMat)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = localPos;
            pivot.localRotation = Quaternion.Euler(0f, 0f, angleDeg);

            var pole = new GameObject("Pole");
            pole.transform.SetParent(pivot, false);
            pole.AddComponent<MeshFilter>().sharedMesh = _poleMesh;
            var poleRenderer = pole.AddComponent<MeshRenderer>();
            poleRenderer.sharedMaterial = _poleMaterial;
            poleRenderer.sortingOrder = 24;
            poleRenderer.shadowCastingMode = ShadowCastingMode.Off;
            poleRenderer.receiveShadows = false;

            var border = new GameObject("ClothInkBorder");
            border.transform.SetParent(pivot, false);
            border.transform.localPosition = new Vector3(-0.006f, 0.25f, 0.003f);
            border.transform.localScale = new Vector3(1.14f, 1.14f, 1f);
            border.AddComponent<MeshFilter>().sharedMesh = _flagMesh;
            var borderRenderer = border.AddComponent<MeshRenderer>();
            borderRenderer.sharedMaterial = _poleMaterial;
            borderRenderer.sortingOrder = 24;
            borderRenderer.shadowCastingMode = ShadowCastingMode.Off;
            borderRenderer.receiveShadows = false;

            var cloth = new GameObject("Cloth");
            cloth.transform.SetParent(pivot, false);
            cloth.transform.localPosition = new Vector3(-0.01f, 0.26f, 0.002f);
            cloth.AddComponent<MeshFilter>().sharedMesh = _flagMesh;
            var clothRenderer = cloth.AddComponent<MeshRenderer>();
            clothRenderer.sharedMaterial = flagMat;
            clothRenderer.sortingOrder = 25;
            clothRenderer.shadowCastingMode = ShadowCastingMode.Off;
            clothRenderer.receiveShadows = false;
            return pivot;
        }

        private static void ApplyMaterialColor(Material mat, Color color)
        {
            if (mat == null) return;
            mat.color = color;
            mat.mainTexture = Texture2D.whiteTexture;
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", Texture2D.whiteTexture);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_White")) mat.SetColor("_White", color);
        }

        private static Mesh BuildQuadMesh(string name, float x0, float x1, float y0, float y1)
        {
            var m = new Mesh { name = name };
            m.vertices = new[]
            {
                new Vector3(x0, y0, 0f), new Vector3(x1, y0, 0f),
                new Vector3(x0, y1, 0f), new Vector3(x1, y1, 0f)
            };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
            m.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
            m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildSwallowtailMesh(string name, float pad)
        {
            var m = new Mesh { name = name };
            m.vertices = new[]
            {
                new Vector3(0f + pad, 0.20f + pad, 0f),      // 0: top-hoist
                new Vector3(0f + pad, 0.00f - pad, 0f),      // 1: bottom-hoist
                new Vector3(-0.19f - pad, 0.18f + pad, 0f),  // 2: upper swallowtail tip
                new Vector3(-0.12f - pad, 0.09f, 0f),        // 3: inner notch
                new Vector3(-0.21f - pad, 0.01f - pad, 0f)   // 4: lower swallowtail tip
            };
            m.triangles = new[]
            {
                0, 2, 3,
                0, 3, 1,
                1, 3, 4
            };
            m.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
            m.uv = new[] { Vector2.up, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.right };
            m.colors = new[] { Color.white, Color.white, Color.white, Color.white, Color.white };
            m.RecalculateBounds();
            return m;
        }

        public void Sample(
            float clock,
            float attackAge,
            bool moving,
            float hitRemaining,
            bool dying,
            float deathAge,
            float deathDuration,
            bool engaged = false)
        {
            var safeClock = Mathf.Max(0f, clock);
            var walkPhase = safeClock * 8.6f;
            var pose = moving ? Walk[Mathf.FloorToInt(walkPhase) % Walk.Length] : 0;
            var attacking = attackAge >= 0f && attackAge < 0.30f;
            if (attacking)
            {
                pose = attackAge < 0.10f ? 4 : attackAge < 0.19f ? 5 : 6;
            }
            if (dying)
            {
                pose = 7;
            }

            ApplyPose(pose);

            // Transform localPosition/localRotation live in parent space, so multiply forward
            // offsets & tilts by facingSign so left-facing guards lunge INTO beasts (-X), not backward!
            var facingSign = transform.localScale.x < 0f ? -1f : 1f;
            var recoil = !dying && hitRemaining > 0f
                ? Mathf.Sin(Mathf.Clamp01(hitRemaining / 0.16f) * Mathf.PI)
                : 0f;

            var forwardOffset = -0.046f * recoil;
            var offsetY = 0f;
            var forwardTiltZ = recoil * 5.2f;
            var squashX = 1f + 0.08f * recoil;
            var stretchY = 1f - 0.08f * recoil;
            var topShearX = -0.065f * recoil;
            var shouldDeform = false;

            if (!dying && !ExperienceSettings.ReducedMotion)
            {
                if (recoil > 0.001f)
                {
                    shouldDeform = true;
                }

                if (attacking)
                {
                    shouldDeform = true;
                    if (attackAge < 0.095f)
                    {
                        var windup = Mathf.Sin((attackAge / 0.095f) * Mathf.PI * 0.5f);
                        forwardOffset -= 0.026f * windup;
                        forwardTiltZ += 4.2f * windup;
                        squashX += 0.065f * windup;
                        stretchY -= 0.070f * windup;
                        topShearX -= 0.050f * windup;
                    }
                    else if (attackAge < 0.205f)
                    {
                        var strike = Mathf.Sin(((attackAge - 0.095f) / 0.110f) * Mathf.PI);
                        forwardOffset += 0.068f * strike;
                        offsetY += 0.012f * strike;
                        forwardTiltZ -= 6.2f * strike;
                        squashX += 0.040f * strike;
                        stretchY -= 0.024f * strike;
                        topShearX += 0.088f * strike;
                    }
                    else
                    {
                        var recover = 1f - Mathf.Clamp01((attackAge - 0.205f) / 0.095f);
                        forwardOffset += 0.018f * recover;
                        forwardTiltZ -= 1.6f * recover;
                        topShearX += 0.022f * recover;
                    }
                }
                else if (moving)
                {
                    shouldDeform = true;
                    var stepSin = Mathf.Sin(walkPhase * Mathf.PI);
                    offsetY += Mathf.Abs(Mathf.Sin(walkPhase * Mathf.PI * 0.5f)) * 0.026f;
                    forwardTiltZ += -3.6f + stepSin * 1.9f;
                    squashX -= 0.036f * stepSin;
                    stretchY += 0.042f * stepSin;
                    topShearX += 0.044f;
                }
                else if (engaged)
                {
                    // Active shield-brace & spear-poise combat duel weave between thrusts.
                    shouldDeform = true;
                    var duelWave = Mathf.Sin(safeClock * 5.6f);
                    var feint = Mathf.Sin(safeClock * 2.8f + 0.7f);
                    forwardOffset += 0.016f * feint;
                    offsetY += Mathf.Abs(duelWave) * 0.012f;
                    forwardTiltZ += -2.8f + duelWave * 2.1f;
                    squashX += 0.030f * duelWave;
                    stretchY -= 0.028f * duelWave;
                    topShearX += 0.030f + 0.020f * feint;
                }
                else
                {
                    offsetY += Mathf.Sin(safeClock * 3.4f) * 0.006f;
                }
            }

            ApplyDynamicVertices(shouldDeform, squashX, stretchY, topShearX);

            transform.localPosition = dying
                ? Vector3.zero
                : new Vector3(forwardOffset * facingSign, offsetY, 0f);
            transform.localRotation = dying
                ? Quaternion.identity
                : Quaternion.Euler(0f, 0f, forwardTiltZ * facingSign);

            if (_pennantRoot != null)
            {
                var showPennant = !dying && (_isSummonedMilitia || _visualTier >= 2);
                if (_pennantRoot.activeSelf != showPennant)
                {
                    _pennantRoot.SetActive(showPennant);
                }

                if (showPennant && !ExperienceSettings.ReducedMotion)
                {
                    var flutterFreq = moving ? 12.2f : (engaged ? 8.4f : 5.2f);
                    var flutterAmp = moving ? 6.4f : (engaged ? 4.6f : 2.8f);
                    var flutter = Mathf.Sin(safeClock * flutterFreq) * flutterAmp;
                    if (_primaryPennant != null)
                    {
                        _primaryPennant.localRotation = Quaternion.Euler(0f, 0f, 19f + flutter);
                    }
                    if (_secondaryPennant != null && _secondaryPennant.gameObject.activeSelf)
                    {
                        _secondaryPennant.localRotation = Quaternion.Euler(0f, 0f, 32f - flutter * 0.85f);
                    }
                }
            }

            var color = Color.Lerp(_baseArmorTint, new Color(1f, 0.86f, 0.62f), recoil * 0.90f);
            if (dying)
            {
                var progress = Mathf.Clamp01(deathAge / Mathf.Max(0.001f, deathDuration));
                color = new Color(0.84f, 0.80f, 0.70f,
                    1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 1f, progress)));
            }
            _tint.SetColor("_White", color);
            _tint.SetColor("_Color", color);
            _renderer.SetPropertyBlock(_tint);
        }

        private void ApplyDynamicVertices(bool deform, float squashX, float stretchY, float topShearX)
        {
            if (_mesh == null) return;
            if (!deform)
            {
                if (_verticesDeformed)
                {
                    for (var i = 0; i < 4; i++)
                    {
                        _vertices[i] = _baseVertices[i];
                    }
                    _mesh.vertices = _vertices;
                    _verticesDeformed = false;
                }
                return;
            }

            for (var i = 0; i < 4; i++)
            {
                var b = _baseVertices[i];
                var heightAboveFoot = Mathf.Max(0f, b.y);
                _vertices[i] = new Vector3(
                    b.x * squashX + heightAboveFoot * topShearX,
                    b.y * stretchY,
                    0f);
            }
            _mesh.vertices = _vertices;
            _verticesDeformed = true;
        }

        private void ApplyPose(int pose)
        {
            if (CurrentPose == pose) return;
            CurrentPose = pose;

            var col = pose % 4;
            var row = pose / 4;
            var xMin = col * CellSize;
            var xMax = xMin + CellSize;
            var yMin = row * CellSize;
            var yMax = yMin + CellSize;
            var footX = xMin + CellSize * 0.5f;
            var footY = yMax - FootMarginFromBottom;

            var left = (xMin - footX) / PixelsPerUnit;
            var right = (xMax - footX) / PixelsPerUnit;
            var bottom = (footY - yMax) / PixelsPerUnit;
            var top = (footY - yMin) / PixelsPerUnit;

            _baseVertices[0] = new Vector3(left, bottom, 0f);
            _baseVertices[1] = new Vector3(right, bottom, 0f);
            _baseVertices[2] = new Vector3(left, top, 0f);
            _baseVertices[3] = new Vector3(right, top, 0f);
            for (var i = 0; i < 4; i++)
            {
                _vertices[i] = _baseVertices[i];
            }
            _verticesDeformed = false;

            _uv[0] = new Vector2(xMin / AtlasWidth, 1f - yMax / AtlasHeight);
            _uv[1] = new Vector2(xMax / AtlasWidth, 1f - yMax / AtlasHeight);
            _uv[2] = new Vector2(xMin / AtlasWidth, 1f - yMin / AtlasHeight);
            _uv[3] = new Vector2(xMax / AtlasWidth, 1f - yMin / AtlasHeight);
            _mesh.vertices = _vertices;
            _mesh.uv = _uv;
            _mesh.RecalculateBounds();
        }

        private void OnDestroy()
        {
            DestroyObj(_mesh);
            DestroyObj(_poleMesh);
            DestroyObj(_flagMesh);
            DestroyObj(_poleMaterial);
            DestroyObj(_primaryFlagMaterial);
            DestroyObj(_secondaryFlagMaterial);
        }

        private static void DestroyObj(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj); else DestroyImmediate(obj);
        }
    }
}
