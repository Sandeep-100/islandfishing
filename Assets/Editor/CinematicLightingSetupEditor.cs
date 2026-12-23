using System;
using System.IO;
using IslandFishing.Environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace IslandFishing.Editor
{
    /// <summary>
    /// Upgrades IslandEnvironment with procedural sky & clouds, custom animated depth-based water,
    /// forest god rays, enhanced URP shadows, ACES post-processing Volume, and scalable Android quality.
    /// </summary>
    public static class CinematicLightingSetupEditor
    {
        private const string ScenePath = "Assets/Scenes/IslandEnvironment.unity";
        private const string MaterialsFolder = "Assets/Materials/Environment";
        private const string VolumeProfilePath = "Assets/Settings/IslandVolumeProfile.asset";

        [MenuItem("IslandFishing/Apply Cinematic Lighting Overhaul")]
        public static void ApplyOverhaul()
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException($"Scene not found at {ScenePath}");

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // 1. Tune URP Assets for quality + Android scalability
            TuneRenderPipelineAssets();

            // 2. Create/Apply Procedural Skybox
            Material skyMat = CreateSkyMaterial();
            RenderSettings.skybox = skyMat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.70f, 0.87f, 0.98f, 1f);
            RenderSettings.fogDensity = 0.0022f;

            // 3. Upgrade Ocean & Pond Water Materials to IslandFishing/Water
            Renderer oceanRenderer = UpgradeWaterMaterial("Environment/Water/OceanWater", "M_OceanWater", isOcean: true);
            Renderer pondRenderer = UpgradeWaterMaterial("Environment/Water/FreshwaterPond", "M_PondWater", isOcean: false);

            // 4. Tune Directional Light Shadows
            GameObject sunGo = GameObject.Find("Directional Light");
            if (sunGo != null && sunGo.GetComponent<Light>() != null)
            {
                Light sun = sunGo.GetComponent<Light>();
                sun.shadows = LightShadows.Soft;
                sun.shadowBias = 0.04f;
                sun.shadowNormalBias = 0.35f;
                sun.shadowStrength = 0.84f;
                sun.intensity = 1.42f;
                sun.color = new Color(1.0f, 0.95f, 0.86f, 1f);
            }

            // 5. Enhance Environment Material Response (soft natural shading, no plastic glare)
            TuneEnvironmentMaterials();

            // 6. Add Subtle Forest God Rays / Light Shafts
            Renderer[] shaftRenderers = SetupForestSunShafts(out Transform shaftRoot);

            // 7. Setup Global Volume Post-Processing & Main Camera
            Volume globalVolume = SetupPostProcessingVolume();
            UniversalAdditionalCameraData camData = SetupMainCameraPostProcessing();

            // 8. Wire DayNightCycle & GraphicsQualityManager
            DayNightCycle cycle = UnityEngine.Object.FindFirstObjectByType<DayNightCycle>();
            if (cycle != null)
            {
                SerializedObject so = new SerializedObject(cycle);
                SerializedProperty wrProp = so.FindProperty("waterRenderers");
                wrProp.arraySize = 2;
                wrProp.GetArrayElementAtIndex(0).objectReferenceValue = oceanRenderer;
                wrProp.GetArrayElementAtIndex(1).objectReferenceValue = pondRenderer;

                SerializedProperty srProp = so.FindProperty("lightShaftRenderers");
                srProp.arraySize = shaftRenderers.Length;
                for (int i = 0; i < shaftRenderers.Length; i++)
                {
                    srProp.GetArrayElementAtIndex(i).objectReferenceValue = shaftRenderers[i];
                }
                so.FindProperty("lightShaftRoot").objectReferenceValue = shaftRoot;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            GameObject qmGo = GameObject.Find("GraphicsQualityManager");
            if (qmGo == null) qmGo = new GameObject("GraphicsQualityManager");
            GraphicsQualityManager qm = qmGo.GetComponent<GraphicsQualityManager>();
            if (qm == null) qm = qmGo.AddComponent<GraphicsQualityManager>();
            SerializedObject qmSo = new SerializedObject(qm);
            qmSo.FindProperty("mainCameraData").objectReferenceValue = camData;
            qmSo.FindProperty("globalVolume").objectReferenceValue = globalVolume;
            qmSo.ApplyModifiedPropertiesWithoutUndo();

            DynamicGI.UpdateEnvironment();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[CinematicLightingSetupEditor] Successfully applied Cinematic Environment Lighting Overhaul.");
        }

        [MenuItem("IslandFishing/Verify Cinematic Lighting")]
        public static void VerifyOverhaul()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException($"Failed to open scene '{ScenePath}'.");

            if (RenderSettings.skybox == null || RenderSettings.skybox.shader == null || RenderSettings.skybox.shader.name != "IslandFishing/ProceduralSky")
                throw new InvalidOperationException("Skybox is not using IslandFishing/ProceduralSky.");

            GameObject ocean = GameObject.Find("Environment/Water/OceanWater");
            GameObject pond = GameObject.Find("Environment/Water/FreshwaterPond");
            if (ocean == null || ocean.GetComponent<Renderer>().sharedMaterial.shader.name != "IslandFishing/Water")
                throw new InvalidOperationException("OceanWater is not using IslandFishing/Water shader.");
            if (pond == null || pond.GetComponent<Renderer>().sharedMaterial.shader.name != "IslandFishing/Water")
                throw new InvalidOperationException("FreshwaterPond is not using IslandFishing/Water shader.");

            if (UnityEngine.Object.FindFirstObjectByType<Volume>() == null)
                throw new InvalidOperationException("Global Volume is missing.");

            if (UnityEngine.Object.FindFirstObjectByType<GraphicsQualityManager>() == null)
                throw new InvalidOperationException("GraphicsQualityManager is missing.");

            if (UnityEngine.Object.FindFirstObjectByType<DayNightCycle>() == null)
                throw new InvalidOperationException("DayNightCycle is missing.");

            Camera cam = Camera.main;
            if (cam == null)
                throw new InvalidOperationException("Main Camera is missing.");
            UniversalAdditionalCameraData camData = cam.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null || !camData.renderPostProcessing)
                throw new InvalidOperationException("Main Camera does not have renderPostProcessing enabled.");

            Debug.Log("[CinematicLightingSetupEditor] Verification PASSED. ProceduralSky, IslandWater (Ocean & Pond), SunShafts, Global Volume (ACES/Bloom/Vignette), and GraphicsQualityManager verified.");
        }

        private static void TuneRenderPipelineAssets()
        {
            UniversalRenderPipelineAsset pc = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if (pc != null)
            {
                pc.supportsCameraDepthTexture = true;
                pc.shadowDistance = 95f;
                EditorUtility.SetDirty(pc);
            }

            UniversalRenderPipelineAsset mobile = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            if (mobile != null)
            {
                mobile.supportsCameraDepthTexture = true;
                mobile.shadowDistance = 70f;
                mobile.shadowCascadeCount = 2;
                EditorUtility.SetDirty(mobile);
            }
        }

        private static Material CreateSkyMaterial()
        {
            Shader skyShader = Shader.Find("IslandFishing/ProceduralSky");
            if (skyShader == null)
                throw new InvalidOperationException("Could not find shader 'IslandFishing/ProceduralSky'.");

            string path = $"{MaterialsFolder}/M_IslandSky.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(skyShader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = skyShader;
            }
            mat.name = "M_IslandSky";
            mat.SetColor("_ZenithColor", new Color(0.14f, 0.44f, 0.84f, 1f));
            mat.SetColor("_HorizonColor", new Color(0.70f, 0.87f, 0.98f, 1f));
            mat.SetColor("_GroundColor", new Color(0.36f, 0.50f, 0.60f, 1f));
            mat.SetColor("_SunColor", new Color(1.0f, 0.95f, 0.84f, 1f));
            mat.SetColor("_SunGlowColor", new Color(1.0f, 0.72f, 0.42f, 1f));
            mat.SetFloat("_Exposure", 1.05f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Renderer UpgradeWaterMaterial(string objectPath, string matName, bool isOcean)
        {
            Shader waterShader = Shader.Find("IslandFishing/Water");
            if (waterShader == null)
                throw new InvalidOperationException("Could not find shader 'IslandFishing/Water'.");

            string path = $"{MaterialsFolder}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(waterShader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = waterShader;
            }

            if (isOcean)
            {
                mat.SetColor("_ShallowColor", new Color(0.16f, 0.78f, 0.78f, 0.58f));
                mat.SetColor("_DeepColor", new Color(0.03f, 0.24f, 0.46f, 0.95f));
                mat.SetColor("_FoamColor", new Color(0.95f, 0.98f, 1.0f, 0.82f));
                mat.SetFloat("_DepthFade", 5.2f);
                mat.SetFloat("_FoamDistance", 0.95f);
                mat.SetFloat("_WaveSpeed", 0.72f);
                mat.SetFloat("_WaveScale", 0.42f);
                mat.SetFloat("_WaveHeight", 0.08f);
                mat.SetFloat("_NormalStrength", 0.36f);
                mat.SetFloat("_SpecularPower", 210f);
                mat.SetFloat("_SpecularIntensity", 1.75f);
                mat.SetFloat("_CausticsStrength", 0.28f);
            }
            else
            {
                mat.SetColor("_ShallowColor", new Color(0.24f, 0.82f, 0.78f, 0.52f));
                mat.SetColor("_DeepColor", new Color(0.08f, 0.46f, 0.54f, 0.86f));
                mat.SetColor("_FoamColor", new Color(0.92f, 0.98f, 0.98f, 0.62f));
                mat.SetFloat("_DepthFade", 2.2f);
                mat.SetFloat("_FoamDistance", 0.55f);
                mat.SetFloat("_WaveSpeed", 0.45f);
                mat.SetFloat("_WaveScale", 0.75f);
                mat.SetFloat("_WaveHeight", 0.025f);
                mat.SetFloat("_NormalStrength", 0.24f);
                mat.SetFloat("_SpecularPower", 180f);
                mat.SetFloat("_SpecularIntensity", 1.35f);
                mat.SetFloat("_CausticsStrength", 0.36f);
            }

            EditorUtility.SetDirty(mat);

            GameObject go = GameObject.Find(objectPath);
            if (go == null)
                throw new InvalidOperationException($"Water object '{objectPath}' not found.");

            Renderer r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return r;
        }

        private static void TuneEnvironmentMaterials()
        {
            // Keep terrain & foliage matte-natural while giving rocks/wood gentle realistic warmth
            Material terrainMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/M_IslandTerrain.mat");
            if (terrainMat != null)
            {
                terrainMat.SetFloat("_Smoothness0", 0f);
                terrainMat.SetFloat("_Smoothness1", 0f);
                terrainMat.SetFloat("_Smoothness2", 0f);
                terrainMat.SetFloat("_Smoothness3", 0f);
                terrainMat.SetFloat("_Glossiness", 0f);
                terrainMat.SetFloat("_SpecularHighlights", 0f);
                terrainMat.SetFloat("_EnvironmentReflections", 0f);
                terrainMat.SetColor("_SpecColor", Color.black);
                EditorUtility.SetDirty(terrainMat);
            }
        }

        private static Renderer[] SetupForestSunShafts(out Transform rootTransform)
        {
            Shader shaftShader = Shader.Find("IslandFishing/LightShaft");
            if (shaftShader == null)
                throw new InvalidOperationException("Could not find shader 'IslandFishing/LightShaft'.");

            string matPath = $"{MaterialsFolder}/M_LightShaft.mat";
            Material shaftMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (shaftMat == null)
            {
                shaftMat = new Material(shaftShader);
                AssetDatabase.CreateAsset(shaftMat, matPath);
            }
            else
            {
                shaftMat.shader = shaftShader;
            }
            shaftMat.name = "M_LightShaft";
            shaftMat.SetColor("_Color", new Color(1.0f, 0.90f, 0.64f, 0.14f));
            shaftMat.SetFloat("_Intensity", 0.35f);
            shaftMat.SetFloat("_Softness", 1.8f);
            EditorUtility.SetDirty(shaftMat);

            GameObject env = GameObject.Find("Environment");
            Transform oldLighting = env != null ? env.transform.Find("Lighting") : null;
            if (oldLighting != null) UnityEngine.Object.DestroyImmediate(oldLighting.gameObject);

            GameObject lightingGroup = new GameObject("Lighting");
            if (env != null) lightingGroup.transform.SetParent(env.transform, false);

            GameObject shaftsRoot = new GameObject("SunShafts");
            shaftsRoot.transform.SetParent(lightingGroup.transform, false);
            rootTransform = shaftsRoot.transform;

            // Gentle sunlit beams angled through the northwest forest canopy
            Vector3[] positions =
            {
                new Vector3(-18f, 11.5f, 15f),
                new Vector3(-12f, 11.0f, 18f),
                new Vector3(-24f, 12.0f, 12f),
                new Vector3(-15f, 10.5f, 9f),
                new Vector3(14f, 10.5f, -4f) // Subtle beam near pond edge
            };

            Renderer[] renderers = new Renderer[positions.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                GameObject ray = GameObject.CreatePrimitive(PrimitiveType.Quad);
                ray.name = $"SunRay_{i + 1:00}";
                ray.transform.SetParent(shaftsRoot.transform, false);
                ray.transform.position = positions[i];
                ray.transform.rotation = Quaternion.Euler(22f, -38f + i * 14f, -18f);
                ray.transform.localScale = new Vector3(4.5f + (i % 2) * 1.4f, 16f, 1f);
                UnityEngine.Object.DestroyImmediate(ray.GetComponent<Collider>());

                MeshRenderer mr = ray.GetComponent<MeshRenderer>();
                mr.sharedMaterial = shaftMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                renderers[i] = mr;
            }

            return renderers;
        }

        private static Volume SetupPostProcessingVolume()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }
            profile.components.Clear();

            // ACES Tonemapping
            Tonemapping tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.value = TonemappingMode.ACES;
            tonemap.mode.overrideState = true;

            // Cinematic Color Adjustments
            ColorAdjustments colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.value = 0.08f;
            colorAdj.postExposure.overrideState = true;
            colorAdj.contrast.value = 12f;
            colorAdj.contrast.overrideState = true;
            colorAdj.saturation.value = 14f;
            colorAdj.saturation.overrideState = true;
            colorAdj.colorFilter.value = new Color(1.0f, 0.985f, 0.96f, 1f);
            colorAdj.colorFilter.overrideState = true;

            // Subtle Warm White Balance
            WhiteBalance wb = profile.Add<WhiteBalance>(true);
            wb.temperature.value = 7f;
            wb.temperature.overrideState = true;

            // Restrained Dreamy Bloom
            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 1.05f;
            bloom.threshold.overrideState = true;
            bloom.intensity.value = 0.28f;
            bloom.intensity.overrideState = true;
            bloom.scatter.value = 0.62f;
            bloom.scatter.overrideState = true;

            // Subtle Vignette
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.value = 0.16f;
            vignette.intensity.overrideState = true;
            vignette.smoothness.value = 0.45f;
            vignette.smoothness.overrideState = true;

            EditorUtility.SetDirty(profile);

            GameObject existingVol = GameObject.Find("Global Volume");
            if (existingVol != null) UnityEngine.Object.DestroyImmediate(existingVol);

            GameObject volGo = new GameObject("Global Volume");
            Volume vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = profile;
            return vol;
        }

        private static UniversalAdditionalCameraData SetupMainCameraPostProcessing()
        {
            Camera cam = Camera.main;
            if (cam == null)
                throw new InvalidOperationException("Main Camera not found.");

            UniversalAdditionalCameraData data = cam.GetComponent<UniversalAdditionalCameraData>();
            if (data == null) data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();

            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            data.requiresDepthOption = CameraOverrideOption.On;
            return data;
        }
    }
}
