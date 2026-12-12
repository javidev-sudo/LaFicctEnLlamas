using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ShadowResolution = UnityEngine.Rendering.Universal.ShadowResolution;

namespace FicctModulo236.Editor
{
    /// <summary>
    /// Creates, configures, and activates the balanced Universal Render Pipeline (URP) asset,
    /// renderer data, and Global Volume post-processing profile, with a clean fallback to Built-in.
    /// </summary>
    public static class FicctUrpPipelineSetup
    {
        public const string UrpFolder = "Assets/Settings/URP";
        public const string RendererAssetPath = UrpFolder + "/URP_Balanced_Renderer.asset";
        public const string PipelineAssetPath = UrpFolder + "/URP_Balanced_Pipeline.asset";
        public const string VolumeProfilePath = UrpFolder + "/FICCT_PostProcess_Profile.asset";

        [MenuItem("FICCT/Rendering/Enable URP Balanced Pipeline")]
        public static UniversalRenderPipelineAsset EnsureUrpPipelineConfigured()
        {
            EnsureFolder(UrpFolder);

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererAssetPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, RendererAssetPath);
            }

            var pipelineAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelineAssetPath);
            if (pipelineAsset == null)
            {
                pipelineAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(pipelineAsset, PipelineAssetPath);
            }

            // Configure balanced PBR profile (HDR for ACES/Bloom, 2x MSAA, 2-cascade shadows)
            pipelineAsset.supportsHDR = true;
            pipelineAsset.msaaSampleCount = 2;
            pipelineAsset.shadowDistance = 55f;
            pipelineAsset.shadowCascadeCount = 2;
            pipelineAsset.mainLightShadowmapResolution = (int)ShadowResolution._2048;
            pipelineAsset.additionalLightsShadowmapResolution = (int)ShadowResolution._1024;
            pipelineAsset.supportsCameraOpaqueTexture = true;
            pipelineAsset.supportsCameraDepthTexture = true;
            EditorUtility.SetDirty(pipelineAsset);

            EnsureWebGpuWaterRendererFeatures(rendererData);

            GraphicsSettings.defaultRenderPipeline = pipelineAsset;
            QualitySettings.renderPipeline = pipelineAsset;
            UpgradeGeneratedMaterialsToUrp();
            AssetDatabase.SaveAssets();

            Debug.Log($"[FICCT-URP] Active render pipeline set to {PipelineAssetPath}");
            return pipelineAsset;
        }

        public static int UpgradeGeneratedMaterialsToUrp()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return 0;

            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Generated/Materials" });
            int upgraded = 0;
            foreach (string guid in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null || mat.shader == urpLit) continue;

                Color color = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
                Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                Vector2 texScale = mat.HasProperty("_MainTex") ? mat.GetTextureScale("_MainTex") : Vector2.one;
                float smoothness = mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.25f;
                float metallic = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0f;
                bool isTransparent = mat.HasProperty("_Mode") && mat.GetFloat("_Mode") >= 2.5f;
                bool hasEmission = mat.IsKeywordEnabled("_EMISSION") && mat.HasProperty("_EmissionColor");
                Color emission = hasEmission ? mat.GetColor("_EmissionColor") : Color.black;

                mat.shader = urpLit;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mainTex != null && mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", mainTex);
                    mat.SetTextureScale("_BaseMap", texScale);
                }
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

                if (isTransparent && mat.HasProperty("_Surface"))
                {
                    mat.SetFloat("_Surface", 1f);
                    mat.SetFloat("_Blend", 0f);
                    mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = (int)RenderQueue.Transparent;
                }

                if (hasEmission && mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", emission);
                }

                EditorUtility.SetDirty(mat);
                upgraded++;
            }

            if (upgraded > 0)
                Debug.Log($"[FICCT-URP] Upgraded {upgraded} material(s) in Assets/Generated/Materials to URP/Lit.");
            return upgraded;
        }

        [MenuItem("FICCT/Rendering/Switch to Built-in Pipeline (Fallback)")]
        public static void SwitchToBuiltInFallback()
        {
            int downgraded = RevertGeneratedMaterialsToBuiltIn();
            if (downgraded < 0)
                return;

            ClearQualityPipelineOverrides();
            GraphicsSettings.defaultRenderPipeline = null;
            AssetDatabase.SaveAssets();
            Debug.Log($"[FICCT-URP] Switched to Built-in and restored {downgraded} generated material(s) to Standard.");
        }

        public static int RevertGeneratedMaterialsToBuiltIn()
        {
            Shader standardShader = Shader.Find("Standard");
            if (standardShader == null)
            {
                Debug.LogError("[FICCT-URP] Built-in fallback canceled: the Standard shader is unavailable.");
                return -1;
            }

            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Generated/Materials" });
            foreach (string guid in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null || mat.shader.name != "Universal Render Pipeline/Lit") continue;

                if (!CanRevertMaterialToBuiltIn(mat, out string reason))
                {
                    Debug.LogError($"[FICCT-URP] Built-in fallback canceled: {path} {reason}");
                    return -1;
                }
            }

            int reverted = 0;
            foreach (string guid in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null || mat.shader.name != "Universal Render Pipeline/Lit") continue;

                RevertMaterialToBuiltIn(mat, standardShader);
                EditorUtility.SetDirty(mat);
                reverted++;
            }

            AssetDatabase.SaveAssets();
            return reverted;
        }

        private static bool CanRevertMaterialToBuiltIn(Material mat, out string reason)
        {
            reason = string.Empty;
            if (!mat.HasProperty("_Surface") || mat.GetFloat("_Surface") < 0.5f)
                return true;

            if (!mat.HasProperty("_Blend"))
            {
                reason = "has a transparent surface but no URP blend mode.";
                return false;
            }

            float blend = mat.GetFloat("_Blend");
            if (Mathf.Approximately(blend, 0f) || Mathf.Approximately(blend, 1f))
                return true;

            reason = $"uses unsupported URP transparent blend mode {blend}; no Built-in conversion was applied.";
            return false;
        }

        internal static bool TryRevertMaterialToBuiltIn(Material mat, out string reason)
        {
            reason = string.Empty;
            if (mat == null || mat.shader == null || mat.shader.name != "Universal Render Pipeline/Lit")
            {
                reason = "does not use Universal Render Pipeline/Lit.";
                return false;
            }

            Shader standardShader = Shader.Find("Standard");
            if (standardShader == null)
            {
                reason = "cannot be converted because the Standard shader is unavailable.";
                return false;
            }

            if (!CanRevertMaterialToBuiltIn(mat, out reason))
                return false;

            RevertMaterialToBuiltIn(mat, standardShader);
            return true;
        }

        private static void RevertMaterialToBuiltIn(Material mat, Shader standardShader)
        {
            Color color = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
            Texture baseMap = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
            Vector2 texScale = mat.HasProperty("_BaseMap") ? mat.GetTextureScale("_BaseMap") : Vector2.one;
            Vector2 texOffset = mat.HasProperty("_BaseMap") ? mat.GetTextureOffset("_BaseMap") : Vector2.zero;
            float smoothness = mat.HasProperty("_Smoothness") ? mat.GetFloat("_Smoothness") : 0.25f;
            float metallic = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0f;
            bool isTransparent = mat.HasProperty("_Surface") && mat.GetFloat("_Surface") >= 0.5f;
            float blend = isTransparent && mat.HasProperty("_Blend") ? mat.GetFloat("_Blend") : 0f;
            bool alphaClip = !isTransparent && mat.HasProperty("_AlphaClip") && mat.GetFloat("_AlphaClip") >= 0.5f;
            float cutoff = mat.HasProperty("_Cutoff") ? mat.GetFloat("_Cutoff") : 0.5f;
            bool hasEmission = mat.IsKeywordEnabled("_EMISSION") && mat.HasProperty("_EmissionColor");
            Color emission = hasEmission ? mat.GetColor("_EmissionColor") : Color.black;

            mat.shader = standardShader;
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_MainTex"))
            {
                mat.SetTexture("_MainTex", baseMap);
                mat.SetTextureScale("_MainTex", texScale);
                mat.SetTextureOffset("_MainTex", texOffset);
            }
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", cutoff);

            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");

            if (isTransparent)
            {
                // URP Alpha and Premultiply map to the equivalent Standard Fade and Transparent modes.
                bool premultiply = Mathf.Approximately(blend, 1f);
                mat.SetFloat("_Mode", premultiply ? 3f : 2f);
                mat.SetInt("_SrcBlend", (int)(premultiply ? BlendMode.One : BlendMode.SrcAlpha));
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.EnableKeyword(premultiply ? "_ALPHAPREMULTIPLY_ON" : "_ALPHABLEND_ON");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            else if (alphaClip)
            {
                mat.SetFloat("_Mode", 1f);
                mat.SetInt("_SrcBlend", (int)BlendMode.One);
                mat.SetInt("_DstBlend", (int)BlendMode.Zero);
                mat.SetInt("_ZWrite", 1);
                mat.SetOverrideTag("RenderType", "TransparentCutout");
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.renderQueue = (int)RenderQueue.AlphaTest;
            }
            else
            {
                mat.SetFloat("_Mode", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.One);
                mat.SetInt("_DstBlend", (int)BlendMode.Zero);
                mat.SetInt("_ZWrite", 1);
                mat.SetOverrideTag("RenderType", "Opaque");
                mat.renderQueue = -1;
            }

            if (hasEmission && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            else if (mat.HasProperty("_EmissionColor"))
            {
                mat.DisableKeyword("_EMISSION");
            }
        }

        private static void ClearQualityPipelineOverrides()
        {
            string[] qualityNames = QualitySettings.names;
            if (qualityNames == null || qualityNames.Length == 0)
                return;

            int activeQuality = QualitySettings.GetQualityLevel();
            for (int i = 0; i < qualityNames.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = null;
            }

            QualitySettings.SetQualityLevel(Mathf.Clamp(activeQuality, 0, qualityNames.Length - 1), false);
        }

        [MenuItem("FICCT/Rendering/Aplicar Filtro Atmosferico de Terror")]
        public static VolumeProfile ApplyHorrorPostProcessFilter()
        {
            EnsureFolder(UrpFolder);

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            ConfigureHorrorPostProcessProfile(profile);
            AssetDatabase.SaveAssets();
            Debug.Log($"[FICCT-URP] Filtro de terror aplicado en {VolumeProfilePath} (solo post-proceso, geometría e iluminación 100% visibles).");
            return profile;
        }

        public static void ConfigureHorrorPostProcessProfile(VolumeProfile profile)
        {
            if (profile == null) return;

            var tonemapping = GetOrAddVolumeComponent<Tonemapping>(profile);
            tonemapping.mode.Override(TonemappingMode.ACES);

            var bloom = GetOrAddVolumeComponent<Bloom>(profile);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.45f);
            bloom.scatter.Override(0.65f);

            var vignette = GetOrAddVolumeComponent<Vignette>(profile);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.45f);

            var colorAdj = GetOrAddVolumeComponent<ColorAdjustments>(profile);
            colorAdj.postExposure.Override(0.20f);
            colorAdj.contrast.Override(8f);
            colorAdj.saturation.Override(-5f);
            colorAdj.colorFilter.Override(new Color(0.94f, 0.96f, 0.98f));

            var grain = GetOrAddVolumeComponent<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.22f);
            grain.response.Override(0.8f);

            var chromAberr = GetOrAddVolumeComponent<ChromaticAberration>(profile);
            chromAberr.intensity.Override(0.12f);

            EditorUtility.SetDirty(tonemapping);
            EditorUtility.SetDirty(bloom);
            EditorUtility.SetDirty(vignette);
            EditorUtility.SetDirty(colorAdj);
            EditorUtility.SetDirty(grain);
            EditorUtility.SetDirty(chromAberr);
            EditorUtility.SetDirty(profile);
        }

        public static Volume EnsureGlobalPostProcessVolume(Transform parent)
        {
            EnsureFolder(UrpFolder);

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            ConfigureHorrorPostProcessProfile(profile);
            AssetDatabase.SaveAssets();

            var volObj = new GameObject("GlobalPostProcessVolume");
            volObj.transform.SetParent(parent, false);
            var volume = volObj.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;
            return volume;
        }

        private static T GetOrAddVolumeComponent<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T component) && component != null)
                return component;

            component = profile.Add<T>(true);
            component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        public static void ConfigureCameraForUrp(Camera cam)
        {
            if (cam == null) return;
            var camData = cam.GetComponent<UniversalAdditionalCameraData>()
                          ?? cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.None;
        }

        public static bool EnsureWebGpuWaterRendererFeatures(UniversalRendererData rendererData)
        {
            if (rendererData == null) return false;
            var installerType = typeof(AbstractOcclusion.WebGpuWater.WaterVolume).Assembly.GetType("AbstractOcclusion.WebGpuWater.Editor.WaterRendererFeatureInstaller")
                                ?? System.Type.GetType("AbstractOcclusion.WebGpuWater.Editor.WaterRendererFeatureInstaller, AbstractOcclusion.WebGpuWater.Editor");
            if (installerType == null)
            {
                foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (asm.FullName.Contains("WebGpuWater.Editor"))
                    {
                        installerType = asm.GetType("AbstractOcclusion.WebGpuWater.Editor.WaterRendererFeatureInstaller");
                        break;
                    }
                }
            }
            if (installerType == null) return false;

            var method = installerType.GetMethod("TryInstallOrRepair", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (method == null) return false;

            object[] args = new object[] { rendererData, null, null };
            bool ok = (bool)method.Invoke(null, args);
            if (ok)
            {
                EditorUtility.SetDirty(rendererData);
            }
            return ok;
        }

        private static void EnsureFolder(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder)) return;
            string[] parts = assetFolder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
