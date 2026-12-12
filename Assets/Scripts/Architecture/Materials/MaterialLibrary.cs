using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Creates and caches textured, physically plausible materials matching the 11 reference photos
    /// of Módulo 236 (coral-red frame, white concrete, porcelain tiles, brick plaza, pleated curtains, etc.).
    /// </summary>
    public sealed class MaterialLibrary
    {
        private readonly Dictionary<string, Material> _cache = new Dictionary<string, Material>();
        private readonly Shader _opaqueShader;
        public TextureGenerator Textures { get; } = new TextureGenerator();

        public IReadOnlyDictionary<string, Material> CachedMaterials => _cache;

        public MaterialLibrary()
        {
            _opaqueShader = DetectLitShader();
        }

        public Material CoralRed => GetOrCreateTextured("CoralRed",
            Textures.GetNoiseSurfaceTexture("Tex_CoralRed", new Color(0.84f, 0.31f, 0.26f), 0.04f),
            new Vector2(2f, 2f), 0.16f, 0.0f);

        public Material WhiteConcrete => GetOrCreateTextured("WhiteConcrete",
            Textures.GetNoiseSurfaceTexture("Tex_WhiteConcrete", new Color(0.92f, 0.91f, 0.88f), 0.03f),
            new Vector2(2f, 2f), 0.14f, 0.0f);

        public Material WarmWall => GetOrCreateTextured("WarmWall",
            Textures.GetNoiseSurfaceTexture("Tex_WarmWall", new Color(0.95f, 0.95f, 0.93f), 0.02f),
            new Vector2(2f, 2f), 0.12f, 0.0f);

        public Material CeilingWhite => GetEmissive("CeilingWhite", new Color(0.95f, 0.95f, 0.94f), new Color(0.24f, 0.24f, 0.24f));

        public Material CharcoalGray => GetOrCreate("CharcoalGray", new Color(0.21f, 0.23f, 0.25f), 0.22f, 0.05f);
        public Material PorticoGray => GetOrCreate("PorticoGray", new Color(0.28f, 0.30f, 0.32f), 0.20f, 0.02f);

        public Material TileFloor => GetOrCreateTextured("TileFloor",
            Textures.GetPorcelainTileTexture(), new Vector2(8f, 20f), 0.24f, 0.02f);

        public Material BathroomTile => GetOrCreateTextured("BathroomTile",
            Textures.GetPorcelainTileTexture(), new Vector2(4f, 4f), 0.38f, 0.02f);

        public Material AluminumMetal => GetOrCreate("AluminumMetal", new Color(0.82f, 0.84f, 0.86f), 0.65f, 0.35f);
        public Material BalconyRailingAluminum => GetOrCreate("BalconyRailingAluminum", new Color(0.82f, 0.84f, 0.86f), 0.65f, 0.35f);
        public Material DarkMetal => GetOrCreate("DarkMetal", new Color(0.16f, 0.17f, 0.19f), 0.48f, 0.68f);
        public Material EntranceDoorSteelFrame => GetOrCreate("EntranceDoorSteelFrame", new Color(0.16f, 0.17f, 0.19f), 0.48f, 0.68f);
        public Material WoodBrown => GetOrCreate("WoodBrown", new Color(0.36f, 0.21f, 0.12f), 0.35f, 0.0f);
        public Material DarkWoodDoor => GetOrCreate("DarkWoodDoor", new Color(0.28f, 0.16f, 0.10f), 0.32f, 0.0f);
        public Material CreamElevatorDoor => GetOrCreate("CreamElevatorDoor", new Color(0.84f, 0.83f, 0.77f), 0.42f, 0.28f);
        public Material RoyalBlue => GetOrCreate("RoyalBlue", new Color(0.10f, 0.28f, 0.66f), 0.20f, 0.0f);
        public Material HandicapBlue => GetOrCreate("HandicapBlue", new Color(0.12f, 0.52f, 0.88f), 0.25f, 0.0f);
        public Material LimeGreen => GetOrCreate("LimeGreen", new Color(0.60f, 0.80f, 0.20f), 0.30f, 0.0f);

        public Material RoyalBlueCurtain => GetOrCreateTextured("RoyalBlueCurtain",
            Textures.GetCurtainPleatTexture(), new Vector2(8f, 1f), 0.15f, 0.0f);

        public Material VelvetRedCurtain => GetOrCreateTextured("VelvetRedCurtain",
            Textures.GetCurtainPleatTexture(), new Vector2(8f, 1f), 0.12f, 0.0f, new Color(0.60f, 0.08f, 0.12f));

        public Material CampusBlueRoof => GetOrCreateTextured("CampusBlueRoof",
            Textures.GetCorrugatedRoofTexture(), new Vector2(12f, 4f), 0.38f, 0.30f, new Color(0.22f, 0.56f, 0.88f));

        public Material DeskWhite => GetOrCreate("DeskWhite", new Color(0.93f, 0.94f, 0.96f), 0.35f, 0.04f);

        public Material MonitorScreen => GetOrCreateTextured("MonitorScreen",
            Textures.GetMonitorScreenTexture(), Vector2.one, 0.75f, 0.08f, Color.white);

        public Material BlackboardGreen => GetOrCreate("BlackboardGreen", new Color(0.12f, 0.28f, 0.19f), 0.25f, 0.0f);
        public Material Whiteboard => GetOrCreate("Whiteboard", new Color(0.96f, 0.97f, 0.98f), 0.72f, 0.0f);
        public Material CeramicWhite => GetOrCreate("CeramicWhite", new Color(0.95f, 0.96f, 0.97f), 0.75f, 0.04f);

        public Material CorrugatedRoof => GetOrCreateTextured("CorrugatedRoof",
            Textures.GetCorrugatedRoofTexture(), new Vector2(18f, 12f), 0.28f, 0.35f, new Color(0.74f, 0.75f, 0.74f));

        public Material RedBrickPlaza => GetOrCreateTextured("RedBrickPlaza",
            Textures.GetBrickPaverTexture(), new Vector2(16f, 48f), 0.14f, 0.0f);

        public Material DirtParking => GetOrCreateTextured("DirtParking",
            Textures.GetNoiseSurfaceTexture("Tex_DirtParking", new Color(0.49f, 0.38f, 0.28f), 0.09f),
            new Vector2(10f, 24f), 0.06f, 0.0f);

        public Material AsphaltRoad => GetOrCreateTextured("AsphaltRoad",
            Textures.GetNoiseSurfaceTexture("Tex_Asphalt", new Color(0.23f, 0.24f, 0.25f), 0.05f),
            new Vector2(8f, 24f), 0.15f, 0.0f);

        public Material YellowCurb => GetOrCreate("YellowCurb", new Color(0.90f, 0.72f, 0.16f), 0.18f, 0.0f);

        public Material CampusRoadSurface => GetOrCreateTextured("CampusRoadSurface",
            Textures.GetNoiseSurfaceTexture("Tex_CampusRoad", new Color(0.20f, 0.21f, 0.22f), 0.05f),
            Vector2.one, 0.16f, 0.0f);

        public Material CampusPavement => GetOrCreateTextured("CampusPavement",
            Textures.GetNoiseSurfaceTexture("Tex_CampusPavement", new Color(0.65f, 0.66f, 0.64f), 0.035f),
            Vector2.one, 0.18f, 0.0f);

        public Material GrassGreen => GetOrCreateWorldGrass(
            "GrassGreenWorld",
            "Assets/Game Buffs/Free Stylized Textures/Textures/Grass_37/Grass_37.mat",
            0.45f);

        public Material CampusLandscapeGrass => GetOrCreateWorldGrass(
            "ForestGroundAntiTile",
            "Assets/Game Buffs/Free Stylized Textures/Textures/Forest_Ground_38/Forest_Ground_38.mat",
            0.28f);

        private Material GetOrCreateWorldGrass(string cacheKey, string srcMatPath, float worldScale)
        {
            if (_cache.TryGetValue(cacheKey, out var cached) && cached != null)
                return cached;

            Shader shader = Shader.Find("Universal Render Pipeline/Custom/ForestGroundAntiTile");
            if (shader != null)
            {
                var mat = new Material(shader) { name = cacheKey };
#if UNITY_EDITOR
                var srcMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(srcMatPath);
                if (srcMat != null && srcMat.GetTexture("_BaseMap") != null)
                    mat.SetTexture("_BaseMap", srcMat.GetTexture("_BaseMap"));
                else
                    mat.SetTexture("_BaseMap", Textures.GetGrassTexture());
#else
                mat.SetTexture("_BaseMap", Textures.GetGrassTexture());
#endif
                mat.SetFloat("_WorldScale", worldScale);
                mat.SetFloat("_MacroScale", 0.035f);
                mat.SetFloat("_MacroStrength", 0.22f);
                _cache[cacheKey] = mat;
                return mat;
            }
            return GetOrCreateTextured(cacheKey, Textures.GetGrassTexture(), new Vector2(8f, 8f), 0.12f, 0.0f);
        }

        public Material LagoonBedRock => LoadAssetOrFallback(
            "Assets/Game Buffs/Free Stylized Textures/Textures/Underwater_Rock_Surface_3/Underwater_Rock_Surface_3.mat",
            () => GrassGreen);

        private static Material LoadAssetOrFallback(string assetPath, System.Func<Material> fallback)
        {
#if UNITY_EDITOR
            var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat != null) return mat;
#endif
            return fallback();
        }

        public Material ForestSoilPath => GetOrCreateTextured("ForestSoilPath",
            Textures.GetNoiseSurfaceTexture("Tex_ForestSoil", new Color(0.28f, 0.21f, 0.14f), 0.04f),
            new Vector2(0.4f, 0.4f), 0.08f, 0.0f);

        public Material CampusLagoonWater
        {
            get
            {
                var mat = GetOrCreate("CampusLagoonWater",
                    new Color(0.14f, 0.34f, 0.30f, 0.58f), 0.85f, 0.05f);
                mat.SetColor("_BaseColor", new Color(0.14f, 0.34f, 0.30f, 0.58f));
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetFloat("_Smoothness", 0.85f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                return mat;
            }
        }

        public Material LagoonShoreSand => LoadAssetOrFallback(
            "Assets/Game Buffs/Free Stylized Textures/Textures/Muddy_Cracked_Sand_6/Muddy_Cracked_Sand_6.mat",
            () => GetOrCreate("LagoonShoreSand", new Color(0.32f, 0.28f, 0.21f), 0.12f, 0.0f));

        public Material FoliageGreen => GetOrCreateTextured("FoliageGreen",
            Textures.GetFoliageTexture(),
            new Vector2(4f, 4f), 0.20f, 0.0f);

        public Material FoliageDark => GetOrCreateTextured("FoliageDark",
            Textures.GetFoliageTexture(),
            new Vector2(4f, 4f), 0.18f, 0.0f, new Color(0.60f, 0.75f, 0.55f));

        public Material FoliageSunlit => GetOrCreateTextured("FoliageSunlit",
            Textures.GetFoliageTexture(),
            new Vector2(4f, 4f), 0.22f, 0.0f, new Color(1.15f, 1.25f, 0.78f));

        public Material TreeTrunk => GetOrCreateTextured("TreeTrunk",
            Textures.GetCraggyBarkTexture(),
            new Vector2(1f, 3f), 0.08f, 0.0f);

        public Material WildflowerWhite => GetOrCreate("WildflowerWhite", new Color(0.96f, 0.96f, 0.92f), 0.30f, 0.0f);
        public Material WildflowerYellow => GetOrCreate("WildflowerYellow", new Color(0.98f, 0.88f, 0.20f), 0.30f, 0.0f);

        public Material SoilBed => GetOrCreateTextured("SoilBed",
            Textures.GetSoilBedTexture(),
            new Vector2(4f, 4f), 0.05f, 0.0f);

        public Material GardenBushVariegated => GetOrCreateTextured("GardenBushVariegated",
            Textures.GetFoliageTexture(),
            new Vector2(3f, 3f), 0.22f, 0.0f, new Color(0.85f, 0.95f, 0.45f));

        public Material GardenBushFlowering => GetOrCreateTextured("GardenBushFlowering",
            Textures.GetFoliageTexture(),
            new Vector2(3f, 3f), 0.24f, 0.0f, new Color(0.92f, 0.45f, 0.48f));
        public Material LightGreyConcrete => GetOrCreate("LightGreyConcrete", new Color(0.82f, 0.83f, 0.84f), 0.15f, 0.0f);
        public Material StudyTableTerracotta => GetOrCreate("StudyTableTerracotta", new Color(0.76f, 0.45f, 0.33f), 0.12f, 0.0f);
        public Material WroughtIron => GetOrCreate("WroughtIron", new Color(0.12f, 0.13f, 0.14f), 0.45f, 0.65f);
        public Material OldBuildingWall => GetOrCreate("OldBuildingWall", new Color(0.85f, 0.82f, 0.77f), 0.10f, 0.0f);
        public Material Building225Grey => GetOrCreate("Building225Grey", new Color(0.25f, 0.27f, 0.30f), 0.20f, 0.02f);
        public Material FulBannerGreen => GetOrCreate("FulBannerGreen", new Color(0.12f, 0.50f, 0.22f), 0.25f, 0.0f);
        public Material SatelliteDishBlue => GetOrCreate("SatelliteDishBlue", new Color(0.15f, 0.38f, 0.75f), 0.55f, 0.25f);
        public Material MetalGrate => GetOrCreate("MetalGrate", new Color(0.18f, 0.19f, 0.20f), 0.35f, 0.50f);
        public Material CorkBoard => GetOrCreate("CorkBoard", new Color(0.72f, 0.54f, 0.35f), 0.10f, 0.0f);
        public Material BolivianRed => GetOrCreate("BolivianRed", new Color(0.82f, 0.13f, 0.14f), 0.2f, 0f);
        public Material BolivianYellow => GetOrCreate("BolivianYellow", new Color(0.96f, 0.81f, 0.14f), 0.2f, 0f);
        public Material BolivianGreen => GetOrCreate("BolivianGreen", new Color(0.08f, 0.48f, 0.22f), 0.2f, 0f);
        public Material SantaCruzGreen => GetOrCreate("SantaCruzGreen", new Color(0.08f, 0.58f, 0.24f), 0.25f, 0.0f);
        public Material WaterFountainSteel => GetOrCreate("WaterFountainSteel", new Color(0.78f, 0.80f, 0.82f), 0.78f, 0.70f);

        public Material BronzePlaque => GetOrCreateTextured("BronzePlaque",
            Textures.GetBronzePlaqueTexture(), Vector2.one, 0.45f, 0.40f);

        public Material StudentTv => GetOrCreateTextured("StudentTv",
            Textures.GetStudentTvTexture(), Vector2.one, 0.82f, 0.08f);

        public Material DrinkCooler => GetOrCreateTextured("DrinkCooler",
            Textures.GetDrinkCoolerTexture(), Vector2.one, 0.65f, 0.15f);

        public Material FireCabinet => GetOrCreateTextured("FireCabinet",
            Textures.GetFireCabinetTexture(), Vector2.one, 0.50f, 0.10f);

        public Material GraniteSpeckled => GetOrCreateTextured("GraniteSpeckled",
            Textures.GetGraniteTexture(), new Vector2(4f, 4f), 0.75f, 0.10f);

        public Material ElevatorInterior => GetOrCreateTextured("ElevatorInterior",
            Textures.GetElevatorInteriorTexture(), Vector2.one, 0.68f, 0.60f);

        public Material ElevatorButtons => GetOrCreateTextured("ElevatorButtons",
            Textures.GetElevatorButtonsTexture(), Vector2.one, 0.55f, 0.35f);

        public Material LibrarySign => GetOrCreateTextured("LibrarySign",
            Textures.GetLibrarySignTexture(), Vector2.one, 0.35f, 0.15f);

        public Material WhiteboardDrawn => GetOrCreateTextured("WhiteboardDrawn",
            Textures.GetWhiteboardTexture(), Vector2.one, 0.78f, 0.0f);

        public Material AccordionGrille => GetTransparentTextured("AccordionGrille",
            Textures.GetAccordionGrilleTexture(), new Vector2(6f, 1f), 0.55f);

        private Material GetTransparentTextured(string key, Texture2D tex, Vector2 tiling, float smoothness)
        {
            if (_cache.TryGetValue(key, out Material existing)) return existing;
            var mat = new Material(_opaqueShader) { name = key };
            SetColor(mat, Color.white);
            if (mat.HasProperty("_MainTex")) { mat.SetTexture("_MainTex", tex); mat.SetTextureScale("_MainTex", tiling); }
            if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", tex); mat.SetTextureScale("_BaseMap", tiling); }
            SetSurfaceParams(mat, smoothness, 0.5f);
            ConfigureTransparency(mat);
            _cache[key] = mat;
            return mat;
        }

        public Material MuralFront => GetOrCreateTextured("MuralFront",
            Textures.GetMuralTexture(), Vector2.one, 0.20f, 0.0f);

        public Material ClearGlass => GetTransparent("ClearGlass", new Color(0.56f, 0.72f, 0.82f, 0.38f), 0.88f);
        public Material ChromeMetal => GetOrCreate("ChromeMetal", new Color(0.92f, 0.94f, 0.96f), 0.88f, 0.45f);
        public Material Mirror
        {
            get
            {
                if (_cache.TryGetValue("Mirror", out Material existing))
                    return existing;
                var mat = new Material(_opaqueShader) { name = "Mirror" };
                var tex = Textures.GetMirrorTexture();
                SetColor(mat, new Color(0.94f, 0.97f, 1.0f));
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                SetSurfaceParams(mat, 0.96f, 0.20f);
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor"))
                    mat.SetColor("_EmissionColor", new Color(0.42f, 0.46f, 0.50f));
                _cache["Mirror"] = mat;
                return mat;
            }
        }
        public Material GreenGlass => GetTransparent("GreenGlass", new Color(0.32f, 0.58f, 0.52f, 0.52f), 0.86f);
        public Material FluorescentGlow => GetEmissive("FluorescentGlow", new Color(0.98f, 0.99f, 1.0f), new Color(1.0f, 1.0f, 0.98f) * 2.2f);

        public Material GetSignMaterial(string text, Color bg, Color fg)
        {
            string safe = text.Replace(" ", "_")
                              .Replace("-", "_")
                              .Replace("\n", "_")
                              .Replace("\r", "")
                              .Replace("/", "_")
                              .Replace(":", "_")
                              .Replace(".", "_");
            string matKey = $"Sign_{safe}_{bg.r:0.0}_{fg.r:0.0}";
            if (_cache.TryGetValue(matKey, out Material existing)) return existing;

            Texture2D tex = Textures.GetSignTexture($"Tex_{matKey}", text, bg, fg);
            return GetOrCreateTextured(matKey, tex, Vector2.one, 0.22f, 0.0f, Color.white);
        }

        private Material GetOrCreateTextured(string key, Texture2D tex, Vector2 tiling, float smoothness, float metallic, Color? tint = null)
        {
            if (_cache.TryGetValue(key, out Material existing))
                return existing;

            var mat = new Material(_opaqueShader) { name = key };
            SetColor(mat, tint ?? Color.white);
            if (mat.HasProperty("_MainTex"))
            {
                mat.SetTexture("_MainTex", tex);
                mat.SetTextureScale("_MainTex", tiling);
            }
            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            SetSurfaceParams(mat, smoothness, metallic);
            _cache[key] = mat;
            return mat;
        }

        private Material GetOrCreate(string key, Color color, float smoothness, float metallic)
        {
            if (_cache.TryGetValue(key, out Material existing))
                return existing;

            var mat = new Material(_opaqueShader) { name = key };
            SetColor(mat, color);
            SetSurfaceParams(mat, smoothness, metallic);
            _cache[key] = mat;
            return mat;
        }

        private Material GetTransparent(string key, Color color, float smoothness)
        {
            if (_cache.TryGetValue(key, out Material existing))
                return existing;

            var mat = new Material(_opaqueShader) { name = key };
            SetColor(mat, color);
            SetSurfaceParams(mat, smoothness, 0.08f);
            ConfigureTransparency(mat);
            _cache[key] = mat;
            return mat;
        }

        private Material GetEmissive(string key, Color color, Color emission)
        {
            if (_cache.TryGetValue(key, out Material existing))
                return existing;

            var mat = new Material(_opaqueShader) { name = key };
            SetColor(mat, color);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", emission);
            _cache[key] = mat;
            return mat;
        }

        private static Shader DetectLitShader()
        {
            if (GraphicsSettings.currentRenderPipeline != null)
            {
                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
                if (urpLit != null) return urpLit;
            }
            Shader standard = Shader.Find("Standard");
            return standard != null ? standard : Shader.Find("Diffuse");
        }

        private static void SetColor(Material mat, Color color)
        {
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        }

        private static void SetSurfaceParams(Material mat, float smoothness, float metallic)
        {
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        }

        private static void ConfigureTransparency(Material mat)
        {
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.DisableKeyword("_ALPHATEST_ON");
            }
            if (mat.HasProperty("_Mode"))
            {
                mat.SetFloat("_Mode", 3f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            mat.renderQueue = (int)RenderQueue.Transparent;
        }
    }
}
