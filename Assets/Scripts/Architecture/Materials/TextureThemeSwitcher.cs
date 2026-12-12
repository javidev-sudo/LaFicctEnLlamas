using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FicctModulo236.Architecture
{
    public enum TextureThemeProfile
    {
        ProceduralOriginal = 0,
        PbrOpenSource = 1
    }

    /// <summary>
    /// Architectural runtime Strategy switcher for material texture profiles.
    /// Enables live in-game A/B comparison between procedural baseline textures and
    /// open-source PBR photographic textures without reloading the scene.
    /// </summary>
    public sealed class TextureThemeSwitcher : MonoBehaviour
    {
        public static TextureThemeSwitcher Instance { get; private set; }

        public static event Action<TextureThemeProfile> OnProfileChanged;

        [SerializeField]
        private TextureThemeProfile _currentProfile = TextureThemeProfile.ProceduralOriginal;

        public TextureThemeProfile CurrentProfile => _currentProfile;

        private sealed class MaterialSnapshot
        {
            public Material Target;
            public Texture BaseMap;
            public Vector2 Tiling;
            public Vector2 Offset;
            public Color BaseColor;
            public float Smoothness;
            public float Metallic;
            public Texture BumpMap;
            public Texture MetallicMap;
            public Texture OcclusionMap;
            public bool NormalKeyword;
            public bool MetallicKeyword;
            public float Surface;
            public float AlphaClip;
            public float AlphaCutoff;
            public bool AlphaTestKeyword;
            public int RenderQueue;
            public string RenderTypeTag;
            public bool AlphaClipChanged;
        }

        private sealed class PbrDefinition
        {
            public string ResourcePath;
            public Vector2 Tiling;
            public Color? Tint;
            public bool AlphaClip;
            public float AlphaCutoff = 0.5f;
        }

        private readonly Dictionary<string, MaterialSnapshot> _snapshots = new Dictionary<string, MaterialSnapshot>();
        private readonly Dictionary<string, Texture2D> _pbrTexCache = new Dictionary<string, Texture2D>();
        private bool _initialized;

        private static readonly Dictionary<string, PbrDefinition> SurfaceMapping = new Dictionary<string, PbrDefinition>
        {
            { "WhiteConcrete", new PbrDefinition { ResourcePath = "PBR/Concrete014_AmbientCG", Tiling = new Vector2(2f, 2f) } },
            { "WarmWall", new PbrDefinition { ResourcePath = "PBR/Concrete014_AmbientCG", Tiling = new Vector2(2f, 2f), Tint = new Color(0.96f, 0.95f, 0.93f) } },
            { "LightGreyConcrete", new PbrDefinition { ResourcePath = "PBR/Concrete014_AmbientCG", Tiling = new Vector2(2f, 2f), Tint = new Color(0.85f, 0.85f, 0.85f) } },
            { "PorticoGray", new PbrDefinition { ResourcePath = "PBR/Concrete014_AmbientCG", Tiling = new Vector2(2f, 2f), Tint = new Color(0.69f, 0.70f, 0.74f) } },
            { "GraniteSpeckled", new PbrDefinition { ResourcePath = "PBR/Granite002A_AmbientCG", Tiling = new Vector2(4f, 4f), Tint = new Color(0.530973f, 0.548114f, 0.584664f) } },
            { "OldBuildingWall", new PbrDefinition { ResourcePath = "PBR/Plaster001_AmbientCG", Tiling = new Vector2(4f, 4f), Tint = new Color(1.008389f, 0.990165f, 0.944876f) } },
            { "Building225Grey", new PbrDefinition { ResourcePath = "PBR/Concrete014_AmbientCG", Tiling = new Vector2(4f, 4f), Tint = new Color(0.612307f, 0.629534f, 0.689937f) } },
            { "CorkBoard", new PbrDefinition { ResourcePath = "PBR/Cork001_AmbientCG", Tiling = new Vector2(4f, 4f), Tint = new Color(0.956766f, 1.063511f, 0.859731f) } },
            { "StudyTableTerracotta", new PbrDefinition { ResourcePath = "PBR/BrushedConcrete03_PolyHaven", Tiling = Vector2.one, Tint = new Color(1.815645f, 1.230222f, 1.099053f) } },
            { "RedBrickPlaza", new PbrDefinition { ResourcePath = "PBR/Brick_Plaza", Tiling = new Vector2(16f, 48f) } },
            { "TileFloor", new PbrDefinition { ResourcePath = "PBR/Tiles001_AmbientCG", Tiling = new Vector2(8f, 20f) } },
            { "BathroomTile", new PbrDefinition { ResourcePath = "PBR/Tiles001_AmbientCG", Tiling = new Vector2(4f, 4f) } },
            { "AsphaltRoad", new PbrDefinition { ResourcePath = "PBR/Clean_Asphalt", Tiling = new Vector2(8f, 24f) } },
            { "CampusRoadSurface", new PbrDefinition { ResourcePath = "PBR/Clean_Asphalt", Tiling = new Vector2(1.90f, 1.90f) } },
            { "CampusPavement", new PbrDefinition { ResourcePath = "PBR/Concrete_Pavement_02", Tiling = new Vector2(1.67f, 1.67f) } },
            { "CampusLandscapeGrass", new PbrDefinition { ResourcePath = "PBR/Grass001_AmbientCG", Tiling = Vector2.one } },
            { "DirtParking", new PbrDefinition { ResourcePath = "PBR/Dirt_PolyHaven", Tiling = new Vector2(10f, 24f) } },
            { "WoodBrown", new PbrDefinition { ResourcePath = "PBR/Wood051_AmbientCG", Tiling = new Vector2(2f, 2f) } },
            { "DarkWoodDoor", new PbrDefinition { ResourcePath = "PBR/Wood051_AmbientCG", Tiling = new Vector2(1f, 1f), Tint = new Color(0.75f, 0.72f, 0.70f) } },
            { "CorrugatedRoof", new PbrDefinition { ResourcePath = "PBR/CorrugatedSteel007A_AmbientCG", Tiling = new Vector2(18f, 12f) } },
            { "CampusBlueRoof", new PbrDefinition { ResourcePath = "PBR/CorrugatedSteel007A_AmbientCG", Tiling = new Vector2(12f, 4f), Tint = new Color(0.25f, 0.58f, 0.90f) } },
            { "ChromeMetal", new PbrDefinition { ResourcePath = "PBR/Metal045A_AmbientCG", Tiling = Vector2.one } },
            { "BalconyRailingAluminum", new PbrDefinition { ResourcePath = "PBR/Metal045A_AmbientCG", Tiling = Vector2.one, Tint = new Color(1.044f, 1.113f, 1.215f) } },
            { "WroughtIron", new PbrDefinition { ResourcePath = "PBR/Metal041A_AmbientCG", Tiling = Vector2.one, Tint = new Color(0.168f, 0.178f, 0.191f) } },
            { "EntranceDoorSteelFrame", new PbrDefinition { ResourcePath = "PBR/Metal041A_AmbientCG", Tiling = Vector2.one, Tint = new Color(0.224f, 0.233f, 0.259f) } },
            { "WaterFountainSteel", new PbrDefinition { ResourcePath = "PBR/Metal045A_AmbientCG", Tiling = Vector2.one, Tint = new Color(0.993f, 1.060f, 1.159f) } },
            { "BronzePlaque", new PbrDefinition { ResourcePath = "PBR/Metal008_AmbientCG", Tiling = Vector2.one, Tint = new Color(0.634f, 0.668f, 0.313f) } },
            { "GrassGreen", new PbrDefinition { ResourcePath = "PBR/Grass001_AmbientCG", Tiling = new Vector2(24f, 24f) } },
            { "FoliageGreen", new PbrDefinition { ResourcePath = "PBR/LeafSet018_AmbientCG", Tiling = new Vector2(4f, 4f), AlphaClip = true } },
            { "FoliageDark", new PbrDefinition { ResourcePath = "PBR/LeafSet018_AmbientCG", Tiling = new Vector2(4f, 4f), Tint = new Color(0.65f, 0.80f, 0.60f), AlphaClip = true } },
            { "FoliageSunlit", new PbrDefinition { ResourcePath = "PBR/LeafSet018_AmbientCG", Tiling = new Vector2(4f, 4f), Tint = new Color(1.15f, 1.25f, 0.78f), AlphaClip = true } },
            { "TreeTrunk", new PbrDefinition { ResourcePath = "PBR/Bark_Brown_02_PolyHaven", Tiling = new Vector2(1f, 4f), Tint = new Color(0.55f, 0.42f, 0.32f) } },
            { "SoilBed", new PbrDefinition { ResourcePath = "PBR/Dirt_PolyHaven", Tiling = new Vector2(4f, 4f) } },
            { "GardenBushVariegated", new PbrDefinition { ResourcePath = "PBR/LeafSet018_AmbientCG", Tiling = new Vector2(3f, 3f), Tint = new Color(0.85f, 0.95f, 0.45f), AlphaClip = true } },
            { "GardenBushFlowering", new PbrDefinition { ResourcePath = "PBR/LeafSet018_AmbientCG", Tiling = new Vector2(3f, 3f), Tint = new Color(0.92f, 0.45f, 0.48f), AlphaClip = true } }
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            InitializeSnapshots();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void InitializeSnapshots()
        {
            if (_initialized) return;

            var renderers = FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var r in renderers)
            {
                if (r == null || r.sharedMaterials == null) continue;
                foreach (var mat in r.sharedMaterials)
                {
                    if (mat == null) continue;
                    string matName = CleanMaterialName(mat.name);
                    if (SurfaceMapping.ContainsKey(matName) && !_snapshots.ContainsKey(matName))
                    {
                        _snapshots[matName] = CaptureSnapshot(mat);
                    }
                }
            }

            _initialized = true;
        }

        public void ToggleProfile()
        {
            var next = _currentProfile == TextureThemeProfile.ProceduralOriginal
                ? TextureThemeProfile.PbrOpenSource
                : TextureThemeProfile.ProceduralOriginal;
            ApplyTheme(next);
        }

        public void ApplyTheme(TextureThemeProfile profile)
        {
            InitializeSnapshots();
            _currentProfile = profile;

            if (profile == TextureThemeProfile.ProceduralOriginal)
            {
                RestoreProcedural();
            }
            else
            {
                ApplyPbr();
            }

            OnProfileChanged?.Invoke(_currentProfile);
            Debug.Log($"[FICCT-Theme] Material Texture Profile switched to: {profile}");
        }

        private void RestoreProcedural()
        {
            foreach (var kvp in _snapshots)
            {
                var snap = kvp.Value;
                var mat = snap.Target;
                if (mat == null) continue;

                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", snap.BaseMap);
                    mat.SetTextureScale("_BaseMap", snap.Tiling);
                    mat.SetTextureOffset("_BaseMap", snap.Offset);
                }
                if (mat.HasProperty("_MainTex"))
                {
                    mat.SetTexture("_MainTex", snap.BaseMap);
                    mat.SetTextureScale("_MainTex", snap.Tiling);
                }

                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", snap.BaseColor);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", snap.BaseColor);

                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", snap.Smoothness);
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", snap.Smoothness);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", snap.Metallic);

                if (mat.HasProperty("_BumpMap"))
                {
                    mat.SetTexture("_BumpMap", snap.BumpMap);
                    if (!snap.NormalKeyword) mat.DisableKeyword("_NORMALMAP");
                    else mat.EnableKeyword("_NORMALMAP");
                }

                if (mat.HasProperty("_MetallicGlossMap"))
                {
                    mat.SetTexture("_MetallicGlossMap", snap.MetallicMap);
                    if (!snap.MetallicKeyword) mat.DisableKeyword("_METALLICSPECGLOSSMAP");
                    else mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                }

                if (mat.HasProperty("_OcclusionMap"))
                {
                    mat.SetTexture("_OcclusionMap", snap.OcclusionMap);
                }

                if (snap.AlphaClipChanged)
                {
                    RestoreAlphaClipState(mat, snap);
                    snap.AlphaClipChanged = false;
                }
            }
        }

        private void ApplyPbr()
        {
            foreach (var kvp in _snapshots)
            {
                string matName = kvp.Key;
                var snap = kvp.Value;
                var mat = snap.Target;
                if (mat == null || !SurfaceMapping.TryGetValue(matName, out var def)) continue;

                Texture2D albedo = LoadPbrTexture($"{def.ResourcePath}/albedo");
                Texture2D normal = LoadPbrTexture($"{def.ResourcePath}/normal");
                Texture2D mask = LoadPbrTexture($"{def.ResourcePath}/mask");

                if (albedo != null)
                {
                    if (mat.HasProperty("_BaseMap"))
                    {
                        mat.SetTexture("_BaseMap", albedo);
                        mat.SetTextureScale("_BaseMap", def.Tiling);
                        mat.SetTextureOffset("_BaseMap", Vector2.zero);
                    }
                    if (mat.HasProperty("_MainTex"))
                    {
                        mat.SetTexture("_MainTex", albedo);
                        mat.SetTextureScale("_MainTex", def.Tiling);
                    }
                }

                Color tint = def.Tint ?? Color.white;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);

                if (def.AlphaClip)
                {
                    EnableAlphaClip(mat, def.AlphaCutoff);
                    snap.AlphaClipChanged = true;
                }

                if (normal != null && mat.HasProperty("_BumpMap"))
                {
                    mat.SetTexture("_BumpMap", normal);
                    mat.SetTextureScale("_BumpMap", def.Tiling);
                    mat.EnableKeyword("_NORMALMAP");
                }

                if (mask != null)
                {
                    if (mat.HasProperty("_MetallicGlossMap"))
                    {
                        mat.SetTexture("_MetallicGlossMap", mask);
                        mat.SetTextureScale("_MetallicGlossMap", def.Tiling);
                        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                    }
                    if (mat.HasProperty("_OcclusionMap"))
                    {
                        mat.SetTexture("_OcclusionMap", mask);
                        mat.SetTextureScale("_OcclusionMap", def.Tiling);
                    }
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 1.0f);
                    if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 1.0f);
                }
            }
        }

        private Texture2D LoadPbrTexture(string resourcePath)
        {
            if (_pbrTexCache.TryGetValue(resourcePath, out Texture2D cached) && cached != null)
                return cached;

            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                _pbrTexCache[resourcePath] = tex;
            }
            else
            {
                Debug.LogWarning($"[FICCT-Theme] PBR Texture not found at: Resources/{resourcePath}");
            }
            return tex;
        }

        private static void EnableAlphaClip(Material mat, float cutoff)
        {
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 1f);
            if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", cutoff);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.renderQueue = (int)RenderQueue.AlphaTest;
        }

        private static void RestoreAlphaClipState(Material mat, MaterialSnapshot snap)
        {
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", snap.Surface);
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", snap.AlphaClip);
            if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", snap.AlphaCutoff);
            if (snap.AlphaTestKeyword) mat.EnableKeyword("_ALPHATEST_ON");
            else mat.DisableKeyword("_ALPHATEST_ON");
            mat.SetOverrideTag("RenderType", snap.RenderTypeTag);
            mat.renderQueue = snap.RenderQueue;
        }

        private static MaterialSnapshot CaptureSnapshot(Material mat)
        {
            var snap = new MaterialSnapshot
            {
                Target = mat,
                BaseMap = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : (mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null),
                Tiling = mat.HasProperty("_BaseMap") ? mat.GetTextureScale("_BaseMap") : Vector2.one,
                Offset = mat.HasProperty("_BaseMap") ? mat.GetTextureOffset("_BaseMap") : Vector2.zero,
                BaseColor = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : (mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white),
                Smoothness = mat.HasProperty("_Smoothness") ? mat.GetFloat("_Smoothness") : (mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.5f),
                Metallic = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0f,
                BumpMap = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null,
                MetallicMap = mat.HasProperty("_MetallicGlossMap") ? mat.GetTexture("_MetallicGlossMap") : null,
                OcclusionMap = mat.HasProperty("_OcclusionMap") ? mat.GetTexture("_OcclusionMap") : null,
                NormalKeyword = mat.IsKeywordEnabled("_NORMALMAP"),
                MetallicKeyword = mat.IsKeywordEnabled("_METALLICSPECGLOSSMAP"),
                Surface = mat.HasProperty("_Surface") ? mat.GetFloat("_Surface") : 0f,
                AlphaClip = mat.HasProperty("_AlphaClip") ? mat.GetFloat("_AlphaClip") : 0f,
                AlphaCutoff = mat.HasProperty("_Cutoff") ? mat.GetFloat("_Cutoff") : 0.5f,
                AlphaTestKeyword = mat.IsKeywordEnabled("_ALPHATEST_ON"),
                RenderQueue = mat.renderQueue,
                RenderTypeTag = mat.GetTag("RenderType", false, "")
            };
            return snap;
        }

        private static string CleanMaterialName(string name)
        {
            if (string.IsNullOrEmpty(name)) return string.Empty;
            string clean = name.Replace(" (Instance)", "");
            return clean;
        }
    }
}
