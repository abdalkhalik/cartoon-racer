using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CartoonRacerEditor
{
    /// <summary>
    /// Idempotently creates and configures all lighting/post-processing template assets and URP
    /// mobile renderer settings so runtime materials, volumes, soft shadows and SSAO ship in
    /// Android builds without stripping. Safe to run on every build.
    /// </summary>
    public static class LookSetup
    {
        const string MatsDir = "Assets/Resources/CRMats";
        const string LookDir = "Assets/Resources/CRLook";
        const string SkyMatPath = MatsDir + "/CR_Sky.mat";
        const string SceneryMatPath = MatsDir + "/CR_Scenery.mat";
        const string WaterMatPath = MatsDir + "/CR_Water.mat";
        const string ProfilePath = LookDir + "/CR_LookProfile.asset";
        const string SkyShaderName = "CartoonRacer/GradientSky";
        const string SceneryShaderName = "CartoonRacer/SceneryLit";
        const string WaterShaderName = "CartoonRacer/Water";

        const string MobileRpPath = "Assets/Settings/Mobile_RPAsset.asset";
        const string MobileRendererPath = "Assets/Settings/Mobile_Renderer.asset";
        const string MobileSsaoRendererPath = "Assets/Settings/Mobile_Renderer_SSAO.asset";
        const string PcRendererPath = "Assets/Settings/PC_Renderer.asset";
        const string QualitySettingsPath = "ProjectSettings/QualitySettings.asset";
        const string MobileQualityName = "Mobile";

        [MenuItem("Cartoon Racer/Ensure Look Assets", false, 11)]
        public static void EnsureAssets()
        {
            EnsureFolder("Assets", "Resources");
            EnsureFolder("Assets/Resources", "CRMats");
            EnsureFolder("Assets/Resources", "CRLook");

            EnsureSkyMaterial();
            EnsureSceneryMaterial();
            EnsureWaterMaterial();
            EnsureLookProfile();
            var ssaoRenderer = EnsureMobileSsaoRenderer();
            ConfigureMobilePipelineAsset(ssaoRenderer);
            ConfigureMobileQualitySettings();
            RealLookSetup.Ensure();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LookSetup] Look assets and Mobile URP settings ready.");
        }

        static void EnsureFolder(string parent, string child)
        {
            string full = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(full))
                AssetDatabase.CreateFolder(parent, child);
        }

        static void EnsureSkyMaterial()
        {
            Shader shader = Shader.Find(SkyShaderName);
            if (shader == null)
            {
                Debug.LogWarning("[LookSetup] Shader not found: " + SkyShaderName);
                return;
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(SkyMatPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = "CR_Sky" };
                AssetDatabase.CreateAsset(mat, SkyMatPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
                EditorUtility.SetDirty(mat);
            }
        }

        static void EnsureSceneryMaterial()
        {
            Shader shader = Shader.Find(SceneryShaderName);
            if (shader == null)
            {
                Debug.LogWarning("[LookSetup] Shader not found: " + SceneryShaderName);
                return;
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(SceneryMatPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = "CR_Scenery" };
                mat.enableInstancing = true;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                if (mat.HasProperty("_NoiseScale")) mat.SetFloat("_NoiseScale", 0.055f);
                if (mat.HasProperty("_NoiseStrength")) mat.SetFloat("_NoiseStrength", 0f);
                AssetDatabase.CreateAsset(mat, SceneryMatPath);
            }
            else
            {
                bool dirty = false;
                if (mat.shader != shader) { mat.shader = shader; dirty = true; }
                if (!mat.enableInstancing) { mat.enableInstancing = true; dirty = true; }
                if (dirty) EditorUtility.SetDirty(mat);
            }
        }

        static void EnsureWaterMaterial()
        {
            Shader shader = Shader.Find(WaterShaderName);
            if (shader == null)
            {
                Debug.LogWarning("[LookSetup] Shader not found: " + WaterShaderName);
                return;
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(WaterMatPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = "CR_Water" };
                mat.enableInstancing = true;
                AssetDatabase.CreateAsset(mat, WaterMatPath);
            }
            else
            {
                bool dirty = false;
                if (mat.shader != shader) { mat.shader = shader; dirty = true; }
                if (!mat.enableInstancing) { mat.enableInstancing = true; dirty = true; }
                if (dirty) EditorUtility.SetDirty(mat);
            }
        }

        static void EnsureLookProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                profile.name = "CR_LookProfile";
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }

            profile.components.RemoveAll(c => c == null);

            var tonemapping = EnsureProfileComponent<Tonemapping>(profile);
            tonemapping.active = true;
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.Neutral;

            var bloom = EnsureProfileComponent<Bloom>(profile);
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.0f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.25f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.65f;
            bloom.tint.overrideState = true;
            bloom.tint.value = Color.white;
            bloom.highQualityFiltering.overrideState = true;
            bloom.highQualityFiltering.value = false;
            bloom.downscale.overrideState = true;
            bloom.downscale.value = BloomDownscaleMode.Half;

            var colorAdj = EnsureProfileComponent<ColorAdjustments>(profile);
            colorAdj.active = true;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = 0.05f;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 8f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = 10f;
            colorAdj.colorFilter.overrideState = true;
            colorAdj.colorFilter.value = Color.white;

            var wb = EnsureProfileComponent<WhiteBalance>(profile);
            wb.active = true;
            wb.temperature.overrideState = true;
            wb.temperature.value = 5f;
            wb.tint.overrideState = true;
            wb.tint.value = 0f;

            var vignette = EnsureProfileComponent<Vignette>(profile);
            vignette.active = true;
            vignette.color.overrideState = true;
            vignette.color.value = new Color(0.08f, 0.10f, 0.16f);
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.15f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.45f;
            vignette.rounded.overrideState = true;
            vignette.rounded.value = false;

            EditorUtility.SetDirty(profile);
        }

        static T EnsureProfileComponent<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T comp;
            if (profile.TryGet(out comp) && comp != null)
            {
                if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(comp)))
                    AssetDatabase.AddObjectToAsset(comp, profile);
                return comp;
            }

            comp = profile.Add<T>(true);
            if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(comp)))
                AssetDatabase.AddObjectToAsset(comp, profile);
            EditorUtility.SetDirty(comp);
            return comp;
        }

        static UniversalRendererData EnsureMobileSsaoRenderer()
        {
            var ssaoRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(MobileSsaoRendererPath);
            if (ssaoRenderer == null)
            {
                if (!AssetDatabase.CopyAsset(MobileRendererPath, MobileSsaoRendererPath))
                {
                    Debug.LogError("[LookSetup] Failed to copy " + MobileRendererPath + " to " + MobileSsaoRendererPath);
                    return null;
                }
                ssaoRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(MobileSsaoRendererPath);
            }

            if (ssaoRenderer == null)
            {
                Debug.LogError("[LookSetup] Could not load " + MobileSsaoRendererPath);
                return null;
            }

            ScreenSpaceAmbientOcclusion ssao = FindFeature<ScreenSpaceAmbientOcclusion>(ssaoRenderer);
            if (ssao == null)
            {
                var pcRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(PcRendererPath);
                var pcSsao = pcRenderer != null ? FindFeature<ScreenSpaceAmbientOcclusion>(pcRenderer) : null;

                if (pcSsao != null)
                    ssao = Object.Instantiate(pcSsao);
                else
                    ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();

                ssao.name = "ScreenSpaceAmbientOcclusion";
                ssao.hideFlags |= HideFlags.HideInHierarchy;
                if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(ssao)))
                    AssetDatabase.AddObjectToAsset(ssao, ssaoRenderer);

                long localId = 0;
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssao, out _, out localId);

                var rendererSo = new SerializedObject(ssaoRenderer);
                var featuresProp = rendererSo.FindProperty("m_RendererFeatures");
                var mapProp = rendererSo.FindProperty("m_RendererFeatureMap");
                if (featuresProp != null)
                {
                    int idx = featuresProp.arraySize;
                    featuresProp.arraySize = idx + 1;
                    featuresProp.GetArrayElementAtIndex(idx).objectReferenceValue = ssao;
                }
                if (mapProp != null)
                {
                    int mapIdx = mapProp.arraySize;
                    mapProp.arraySize = mapIdx + 1;
                    mapProp.GetArrayElementAtIndex(mapIdx).longValue = localId;
                }
                rendererSo.ApplyModifiedPropertiesWithoutUndo();
            }

            TuneSsaoForMobile(ssao);
            ssaoRenderer.SetDirty();
            EditorUtility.SetDirty(ssaoRenderer);
            return ssaoRenderer;
        }

        static void TuneSsaoForMobile(ScreenSpaceAmbientOcclusion ssao)
        {
            if (ssao == null) return;

            var so = new SerializedObject(ssao);
            SetBool(so, "m_Active", true);

            var settings = so.FindProperty("m_Settings");
            if (settings != null)
            {
                // Keep SSAO cheap on mobile: half-res downsample, low sample count (enum 2 = 4 samples),
                // Gaussian blur (enum 1) and a clearly visible cartoon-friendly contact shadow radius.
                SetBoolRelative(settings, "Downsample", true);
                SetIntRelative(settings, "Samples", 2);           // AOSampleOption.Low (4 samples)
                SetIntRelative(settings, "BlurQuality", 1);       // BlurQualityOptions.Medium (Gaussian)
                SetFloatRelative(settings, "Radius", 0.5f);
                SetFloatRelative(settings, "Intensity", 0.7f);
                SetFloatRelative(settings, "DirectLightingStrength", 0.35f);
                SetIntRelative(settings, "SampleCount", -1);      // Disable legacy sample-count migration
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ssao);
        }

        static void ConfigureMobilePipelineAsset(UniversalRendererData ssaoRenderer)
        {
            var mobileRp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(MobileRpPath);
            if (mobileRp == null)
            {
                Debug.LogError("[LookSetup] Could not load " + MobileRpPath);
                return;
            }

            var defaultRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(MobileRendererPath);
            var so = new SerializedObject(mobileRp);

            SetBool(so, "m_SoftShadowsSupported", true);
            SetInt(so, "m_SoftShadowQuality", (int)SoftShadowQuality.Low);
            SetFloat(so, "m_ShadowDistance", 70f);
            SetInt(so, "m_MainLightShadowmapResolution", (int)UnityEngine.Rendering.Universal.ShadowResolution._2048);
            SetInt(so, "m_ShadowCascadeCount", 1);
            SetInt(so, "m_DefaultRendererIndex", 0);

            var listProp = so.FindProperty("m_RendererDataList");
            if (listProp != null && ssaoRenderer != null)
            {
                if (listProp.arraySize < 2)
                    listProp.arraySize = 2;

                var elem0 = listProp.GetArrayElementAtIndex(0);
                if (elem0.objectReferenceValue == null && defaultRenderer != null)
                    elem0.objectReferenceValue = defaultRenderer;

                listProp.GetArrayElementAtIndex(1).objectReferenceValue = ssaoRenderer;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mobileRp);
        }

        static void ConfigureMobileQualitySettings()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(QualitySettingsPath);
            if (assets == null || assets.Length == 0 || assets[0] == null)
            {
                Debug.LogError("[LookSetup] Could not load " + QualitySettingsPath);
                return;
            }

            var qualityAsset = assets[0];
            var so = new SerializedObject(qualityAsset);
            var levelsProp = so.FindProperty("m_QualitySettings");
            if (levelsProp == null || !levelsProp.isArray)
            {
                Debug.LogError("[LookSetup] m_QualitySettings property not found on " + QualitySettingsPath);
                return;
            }

            bool found = false;
            for (int i = 0; i < levelsProp.arraySize; i++)
            {
                var elem = levelsProp.GetArrayElementAtIndex(i);
                var nameProp = elem.FindPropertyRelative("name");
                if (nameProp != null && nameProp.stringValue == MobileQualityName)
                {
                    var probesProp = elem.FindPropertyRelative("realtimeReflectionProbes");
                    if (probesProp != null && !probesProp.boolValue)
                    {
                        probesProp.boolValue = true;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(qualityAsset);
                    }
                    found = true;
                    break;
                }
            }

            if (!found)
                Debug.LogWarning("[LookSetup] Quality level '" + MobileQualityName + "' not found in " + QualitySettingsPath);
        }

        static T FindFeature<T>(ScriptableRendererData rendererData) where T : ScriptableRendererFeature
        {
            if (rendererData == null || rendererData.rendererFeatures == null) return null;
            for (int i = 0; i < rendererData.rendererFeatures.Count; i++)
            {
                var feat = rendererData.rendererFeatures[i] as T;
                if (feat != null) return feat;
            }
            return null;
        }

        static void SetBool(SerializedObject so, string name, bool value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.boolValue = value;
        }

        static void SetInt(SerializedObject so, string name, int value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.intValue = value;
        }

        static void SetFloat(SerializedObject so, string name, float value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.floatValue = value;
        }

        static void SetBoolRelative(SerializedProperty parent, string name, bool value)
        {
            var p = parent.FindPropertyRelative(name);
            if (p != null) p.boolValue = value;
        }

        static void SetIntRelative(SerializedProperty parent, string name, int value)
        {
            var p = parent.FindPropertyRelative(name);
            if (p != null) p.intValue = value;
        }

        static void SetFloatRelative(SerializedProperty parent, string name, float value)
        {
            var p = parent.FindPropertyRelative(name);
            if (p != null) p.floatValue = value;
        }
    }
}
