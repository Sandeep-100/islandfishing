using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace IslandFishing.Editor
{
    /// <summary>
    /// Builds and verifies the stylized cozy IslandEnvironment scene with lightweight procedural meshes for Android.
    /// </summary>
    public static class IslandEnvironmentBuilder
    {
        private const string ScenePath = "Assets/Scenes/IslandEnvironment.unity";
        private const string MaterialsFolder = "Assets/Materials/Environment";
        private const string TerrainFolder = "Assets/Terrain/Environment";
        private const string TexturesFolder = "Assets/Textures/Environment";
        private const string MeshesFolder = "Assets/Meshes/Environment";

        private const float TerrainSize = 160f;
        private const float TerrainHeight = 22f;
        private const int HeightmapResolution = 257;
        private const int AlphamapResolution = 256;

        private const float OceanWaterY = 3.0f;
        private const float PondWaterY = 4.25f;
        private static readonly Vector2 PondCenterXZ = new Vector2(15.5f, -5.5f);
        private const float PondBaseRadius = 10.0f;

        [MenuItem("IslandFishing/Build Island Environment Scene")]
        public static void BuildScene()
        {
            EnsureFolders();

            // Open existing scene if present, otherwise create a new one, and clear old generated children
            Scene scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            ClearSceneObjects(scene);

            // Lighting & Sky
            SetupLighting();

            // Stylized URP Materials
            Material terrainMat = CreateTerrainMaterial();
            Material oceanMat = CreateSimpleLitMaterial("M_OceanWater", new Color(0.18f, 0.58f, 0.74f, 0.84f), 0.82f, transparent: true);
            Material pondMat = CreateSimpleLitMaterial("M_PondWater", new Color(0.24f, 0.72f, 0.72f, 0.76f), 0.88f, transparent: true);

            Material trunkOakMat = CreateSimpleLitMaterial("M_TreeTrunk", new Color(0.46f, 0.32f, 0.22f, 1.0f), 0.08f, transparent: false);
            Material trunkBirchMat = CreateSimpleLitMaterial("M_TreeTrunk_Warm", new Color(0.58f, 0.45f, 0.33f, 1.0f), 0.08f, transparent: false);

            Material canopyDeepMat = CreateSimpleLitMaterial("M_TreeCanopyA", new Color(0.27f, 0.53f, 0.25f, 1.0f), 0.12f, transparent: false);
            Material canopyMidMat = CreateSimpleLitMaterial("M_TreeCanopyB", new Color(0.38f, 0.65f, 0.30f, 1.0f), 0.12f, transparent: false);
            Material canopyWarmMat = CreateSimpleLitMaterial("M_TreeCanopyC", new Color(0.49f, 0.69f, 0.31f, 1.0f), 0.12f, transparent: false);

            Material bushMat = CreateSimpleLitMaterial("M_Bush", new Color(0.33f, 0.60f, 0.28f, 1.0f), 0.12f, transparent: false);
            Material plantMat = CreateSimpleLitMaterial("M_SmallPlant", new Color(0.40f, 0.68f, 0.32f, 1.0f), 0.05f, transparent: false, doubleSided: true);
            Material reedMat = CreateSimpleLitMaterial("M_PondReed", new Color(0.45f, 0.62f, 0.28f, 1.0f), 0.05f, transparent: false, doubleSided: true);

            Material flowerYellowMat = CreateSimpleLitMaterial("M_Flower_Yellow", new Color(0.95f, 0.82f, 0.30f, 1.0f), 0.05f, transparent: false, doubleSided: true);
            Material flowerBlueMat = CreateSimpleLitMaterial("M_Flower_Blue", new Color(0.48f, 0.74f, 0.94f, 1.0f), 0.05f, transparent: false, doubleSided: true);
            Material flowerCoralMat = CreateSimpleLitMaterial("M_Flower_Coral", new Color(0.93f, 0.55f, 0.52f, 1.0f), 0.05f, transparent: false, doubleSided: true);

            Material rockWarmMat = CreateSimpleLitMaterial("M_RockWarm", new Color(0.54f, 0.51f, 0.47f, 1.0f), 0.14f, transparent: false);
            Material rockSandMat = CreateSimpleLitMaterial("M_RockSandstone", new Color(0.67f, 0.59f, 0.49f, 1.0f), 0.12f, transparent: false);
            Material rockMossyMat = CreateSimpleLitMaterial("M_RockMossy", new Color(0.47f, 0.52f, 0.43f, 1.0f), 0.14f, transparent: false);
            Material driftwoodMat = CreateSimpleLitMaterial("M_Driftwood", new Color(0.68f, 0.59f, 0.48f, 1.0f), 0.08f, transparent: false);

            // Lightweight Stylized Meshes (saved as assets for clean references & GPU instancing)
            Mesh trunkOakMesh = CreateStylizedTrunkMesh("Mesh_Trunk_Oak", 0.36f, 0.16f, 2.8f, 0.22f, seed: 11);
            Mesh trunkTallMesh = CreateStylizedTrunkMesh("Mesh_Trunk_Tall", 0.30f, 0.12f, 3.6f, 0.16f, seed: 23);
            Mesh canopyBroadMesh = CreateStylizedCanopyClusterMesh("Mesh_Canopy_Broad", 1.75f, seed: 101);
            Mesh canopyPuffMesh = CreateStylizedCanopyClusterMesh("Mesh_Canopy_Puff", 1.35f, seed: 202);
            Mesh canopyPineMesh = CreateStylizedPineCanopyMesh("Mesh_Canopy_Pine", 1.65f, 3.8f, seed: 303);

            Mesh rockMeshA = CreateStylizedRockMesh("Mesh_Rock_A", 1.0f, seed: 41);
            Mesh rockMeshB = CreateStylizedRockMesh("Mesh_Rock_B", 1.0f, seed: 57);
            Mesh rockMeshC = CreateStylizedRockMesh("Mesh_Rock_C", 1.0f, seed: 73);

            Mesh bushMesh = CreateStylizedCanopyClusterMesh("Mesh_Bush", 0.72f, seed: 404);
            Mesh plantMesh = CreateStylizedPlantClusterMesh("Mesh_PlantCluster", seed: 505);
            Mesh reedMesh = CreateStylizedReedTuftMesh("Mesh_ReedTuft", seed: 606);
            Mesh flowerMesh = CreateStylizedFlowerMesh("Mesh_Flower");
            Mesh pondWaterMesh = CreateIrregularPondMesh("Mesh_PondWater");

            // Hierarchy groups
            GameObject environmentRoot = new GameObject("Environment");
            GameObject terrainGroup = CreateGroup("Terrain", environmentRoot.transform);
            GameObject beachGroup = CreateGroup("Beach", environmentRoot.transform);
            GameObject waterGroup = CreateGroup("Water", environmentRoot.transform);
            GameObject vegetationGroup = CreateGroup("Vegetation", environmentRoot.transform);
            GameObject rocksGroup = CreateGroup("Rocks", environmentRoot.transform);

            // Terrain
            Terrain terrain = CreateIslandTerrain(terrainGroup.transform, terrainMat);

            // Water
            CreateOceanWater(waterGroup.transform, oceanMat);
            CreateFreshwaterPond(waterGroup.transform, pondWaterMesh, pondMat);

            // Beach props (driftwood & irregular pebbles)
            PopulateBeachProps(beachGroup.transform, terrain, rockMeshB, rockSandMat, driftwoodMat);

            // Vegetation (natural stylized trees, bushes, pond reeds, small plants, scattered flowers)
            PopulateVegetation(
                vegetationGroup.transform,
                terrain,
                trunkOakMesh,
                trunkTallMesh,
                canopyBroadMesh,
                canopyPuffMesh,
                canopyPineMesh,
                bushMesh,
                plantMesh,
                reedMesh,
                flowerMesh,
                trunkOakMat,
                trunkBirchMat,
                canopyDeepMat,
                canopyMidMat,
                canopyWarmMat,
                bushMat,
                plantMat,
                reedMat,
                new[] { flowerYellowMat, flowerBlueMat, flowerCoralMat }
            );

            // Rocks (organic clusters along headland, coast, forest, and pond)
            PopulateRocks(rocksGroup.transform, terrain, new[] { rockMeshA, rockMeshB, rockMeshC }, rockWarmMat, rockSandMat, rockMossyMat);

            // Camera positioned for a pleasant overview of the island
            SetupMainCamera();

            // Save scene & update build settings
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[IslandEnvironmentBuilder] Successfully updated and saved '{ScenePath}'.");
        }

        [MenuItem("IslandFishing/Verify Island Environment Scene")]
        public static void VerifyScene()
        {
            if (!File.Exists(ScenePath))
            {
                throw new FileNotFoundException($"Scene not found at {ScenePath}");
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new InvalidOperationException($"Failed to open scene '{ScenePath}'.");
            }

            string[] requiredGroups = { "Environment", "Terrain", "Beach", "Water", "Vegetation", "Rocks" };
            foreach (string groupName in requiredGroups)
            {
                if (GameObject.Find(groupName) == null)
                {
                    throw new InvalidOperationException($"Missing required hierarchy group '{groupName}' in '{ScenePath}'.");
                }
            }

            Terrain terrain = UnityEngine.Object.FindFirstObjectByType<Terrain>();
            if (terrain == null || terrain.terrainData == null)
            {
                throw new InvalidOperationException("Terrain or TerrainData is missing in IslandEnvironment.");
            }

            if (terrain.materialTemplate == null || !terrain.materialTemplate.shader.name.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal))
            {
                string shaderName = terrain.materialTemplate != null ? terrain.materialTemplate.shader.name : "null";
                throw new InvalidOperationException($"Terrain material is not using a URP shader (found: {shaderName}).");
            }

            // Check for missing scripts
            GameObject[] allObjects = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            foreach (GameObject go in allObjects)
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go) > 0)
                {
                    throw new InvalidOperationException($"GameObject '{go.name}' has missing script references.");
                }
            }

            // Check all MeshFilters have valid meshes
            MeshFilter[] meshFilters = UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);
            foreach (MeshFilter mf in meshFilters)
            {
                if (mf.sharedMesh == null)
                {
                    throw new InvalidOperationException($"MeshFilter on '{mf.gameObject.name}' has a null mesh.");
                }
            }

            // Check all MeshRenderers have valid URP materials
            MeshRenderer[] renderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            int checkedMaterials = 0;
            foreach (MeshRenderer mr in renderers)
            {
                if (mr.sharedMaterials == null || mr.sharedMaterials.Length == 0)
                {
                    throw new InvalidOperationException($"Renderer '{mr.gameObject.name}' has no materials.");
                }

                foreach (Material mat in mr.sharedMaterials)
                {
                    if (mat == null || mat.shader == null)
                    {
                        throw new InvalidOperationException($"Renderer '{mr.gameObject.name}' has a null material or shader.");
                    }

                    if (!mat.shader.name.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException($"Material '{mat.name}' on '{mr.gameObject.name}' uses non-URP shader '{mat.shader.name}'.");
                    }
                    checkedMaterials++;
                }
            }

            Debug.Log($"[IslandEnvironmentBuilder] Verification PASSED. Scene '{ScenePath}' opened cleanly. {meshFilters.Length} MeshFilters, Terrain + {checkedMaterials} MeshRenderer materials verified as URP-compatible, 0 missing scripts.");
        }

        private static void ClearSceneObjects(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == "Environment" || root.name == "Directional Light")
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Scenes");
            EnsureFolder("Assets/Materials");
            EnsureFolder(MaterialsFolder);
            EnsureFolder("Assets/Terrain");
            EnsureFolder(TerrainFolder);
            EnsureFolder("Assets/Textures");
            EnsureFolder(TexturesFolder);
            EnsureFolder("Assets/Meshes");
            EnsureFolder(MeshesFolder);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
            string folderName = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, folderName);
        }

        private static GameObject CreateGroup(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void SetupLighting()
        {
            GameObject lightGo = new GameObject("Directional Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.0f, 0.94f, 0.83f);
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;
            lightGo.AddComponent<UniversalAdditionalLightData>();
            lightGo.transform.rotation = Quaternion.Euler(40f, -38f, 0f);

            RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.64f, 0.82f, 0.96f);
            RenderSettings.ambientEquatorColor = new Color(0.77f, 0.79f, 0.71f);
            RenderSettings.ambientGroundColor = new Color(0.46f, 0.43f, 0.37f);
            RenderSettings.fog = false;
            DynamicGI.UpdateEnvironment();
        }

        private static void SetupMainCamera()
        {
            if (Camera.main != null)
                return;

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.64f, 0.84f, 0.96f);
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 320f;
            cam.fieldOfView = 48f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();

            camGo.transform.position = new Vector3(36f, 30f, -56f);
            camGo.transform.LookAt(new Vector3(-1f, 4.5f, 1f));
        }

        private static Terrain CreateIslandTerrain(Transform parent, Material terrainMat)
        {
            TerrainData terrainData = new TerrainData
            {
                heightmapResolution = HeightmapResolution,
                alphamapResolution = AlphamapResolution,
                size = new Vector3(TerrainSize, TerrainHeight, TerrainSize)
            };

            TerrainLayer sandLayer = CreateTerrainLayer("TL_Sand", new Color(0.92f, 0.83f, 0.62f), 11f, 0.04f);
            TerrainLayer grassLayer = CreateTerrainLayer("TL_Grass", new Color(0.45f, 0.71f, 0.32f), 10f, 0.05f);
            TerrainLayer forestLayer = CreateTerrainLayer("TL_ForestGrass", new Color(0.32f, 0.55f, 0.25f), 10f, 0.05f);
            TerrainLayer rockLayer = CreateTerrainLayer("TL_Rock", new Color(0.55f, 0.51f, 0.46f), 9f, 0.08f);

            terrainData.terrainLayers = new[] { sandLayer, grassLayer, forestLayer, rockLayer };

            // Generate organic heightmap
            float[,] heights = new float[HeightmapResolution, HeightmapResolution];
            for (int z = 0; z < HeightmapResolution; z++)
            {
                for (int x = 0; x < HeightmapResolution; x++)
                {
                    float nx = (float)x / (HeightmapResolution - 1);
                    float nz = (float)z / (HeightmapResolution - 1);
                    float worldX = (nx - 0.5f) * TerrainSize;
                    float worldZ = (nz - 0.5f) * TerrainSize;

                    float worldY = EvaluateIslandHeight(worldX, worldZ);
                    heights[z, x] = Mathf.Clamp01(worldY / TerrainHeight);
                }
            }
            terrainData.SetHeights(0, 0, heights);

            // Generate natural blended splatmap
            float[,,] splatmap = new float[AlphamapResolution, AlphamapResolution, 4];
            for (int z = 0; z < AlphamapResolution; z++)
            {
                for (int x = 0; x < AlphamapResolution; x++)
                {
                    float nx = (float)x / (AlphamapResolution - 1);
                    float nz = (float)z / (AlphamapResolution - 1);
                    float worldX = (nx - 0.5f) * TerrainSize;
                    float worldZ = (nz - 0.5f) * TerrainSize;

                    float worldY = terrainData.GetInterpolatedHeight(nx, nz);
                    float steepness = terrainData.GetSteepness(nx, nz);

                    // Noise-modulated beach boundary for organic sand-to-grass transitions
                    float transitionNoise = (Mathf.PerlinNoise((worldX + 200f) * 0.09f, (worldZ + 200f) * 0.09f) - 0.5f) * 0.85f;
                    float localBeachTop = OceanWaterY + 1.35f + transitionNoise;

                    float sandWeight = 0f;
                    float grassWeight = 0f;
                    float forestWeight = 0f;
                    float rockWeight = 0f;

                    // Northern rocky headland has rocky bluffs rather than wide sand
                    bool isNorthBluff = worldZ > 17f && worldX > 3f;

                    float pondEffectiveDist = EvaluatePondNormalizedDistance(worldX, worldZ);
                    if (pondEffectiveDist < 1.25f)
                    {
                        // Pond basin & natural shoreline rim
                        float pondBedBlend = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.70f, 1.25f, pondEffectiveDist));
                        sandWeight = pondBedBlend * 0.58f;
                        rockWeight = pondBedBlend * 0.42f;
                        grassWeight = 1f - pondBedBlend;
                    }
                    else if (worldY < localBeachTop && !isNorthBluff)
                    {
                        // Smooth organic sand-to-grass blend
                        float tBeach = Mathf.InverseLerp(localBeachTop, OceanWaterY + 0.20f, worldY);
                        sandWeight = Mathf.SmoothStep(0f, 1f, tBeach);
                        grassWeight = 1f - sandWeight;
                    }
                    else
                    {
                        // Central meadow & northwest forest
                        float forestNoise = (Mathf.PerlinNoise((worldX + 50f) * 0.07f, (worldZ + 50f) * 0.07f) - 0.5f) * 0.25f;
                        float forestMask = Mathf.InverseLerp(12f, -3f, worldX) * Mathf.InverseLerp(-5f, 14f, worldZ) + forestNoise;
                        forestMask = Mathf.Clamp01(forestMask);

                        forestWeight = forestMask * 0.85f;
                        grassWeight = 1f - forestWeight;

                        // North bluff shoreline transitions to rock/sand
                        if (worldY < OceanWaterY + 0.55f)
                        {
                            float shoreRock = Mathf.InverseLerp(OceanWaterY + 0.55f, OceanWaterY - 0.1f, worldY);
                            rockWeight = shoreRock * 0.72f;
                            sandWeight = shoreRock * 0.28f;
                            grassWeight *= (1f - shoreRock);
                            forestWeight *= (1f - shoreRock);
                        }
                    }

                    // Steep slopes blend into warm rock
                    if (steepness > 17f)
                    {
                        float slopeRock = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(17f, 34f, steepness));
                        rockWeight = Mathf.Max(rockWeight, slopeRock);
                    }

                    float total = sandWeight + grassWeight + forestWeight + rockWeight;
                    if (total <= 0.0001f)
                    {
                        grassWeight = 1f;
                        total = 1f;
                    }

                    splatmap[z, x, 0] = sandWeight / total;
                    splatmap[z, x, 1] = grassWeight / total;
                    splatmap[z, x, 2] = forestWeight / total;
                    splatmap[z, x, 3] = rockWeight / total;
                }
            }
            terrainData.SetAlphamaps(0, 0, splatmap);

            string terrainDataPath = $"{TerrainFolder}/TD_Island.asset";
            SaveOrReplaceAsset(terrainData, terrainDataPath);

            GameObject terrainGo = Terrain.CreateTerrainGameObject(terrainData);
            terrainGo.name = "IslandTerrain";
            terrainGo.transform.SetParent(parent, false);
            terrainGo.transform.position = new Vector3(-TerrainSize * 0.5f, 0f, -TerrainSize * 0.5f);

            Terrain terrain = terrainGo.GetComponent<Terrain>();
            terrain.materialTemplate = terrainMat;
            terrain.heightmapPixelError = 6f;
            terrain.basemapDistance = 2000f;
            terrain.drawTreesAndFoliage = false;

            return terrain;
        }

        private static float EvaluateIslandRadiusAtAngle(float angle)
        {
            // Irregular organic coastline with coves, bays, and a northeast headland
            return 43.5f
                + 6.2f * Mathf.Cos(2f * angle - 0.55f)
                + 4.1f * Mathf.Sin(3f * angle + 0.90f)
                + 2.6f * Mathf.Cos(5f * angle + 1.40f)
                + 1.5f * Mathf.Sin(7f * angle - 0.35f);
        }

        private static float EvaluateIslandHeight(float x, float z)
        {
            float angle = Mathf.Atan2(z, x);
            float dist = Mathf.Sqrt(x * x + z * z);

            float radius = EvaluateIslandRadiusAtAngle(angle);
            float coastNoise = (Mathf.PerlinNoise((x + 410f) * 0.055f, (z + 410f) * 0.055f) - 0.5f) * 5.0f;
            float t = dist / Mathf.Max(18f, radius + coastNoise);

            float baseElevation;
            if (t < 1.0f)
            {
                float dome = Mathf.Pow(1f - t * t, 0.78f);
                baseElevation = OceanWaterY - 0.25f + dome * 3.9f;
            }
            else
            {
                float outside = Mathf.Clamp01((t - 1.0f) / 0.38f);
                baseElevation = Mathf.Lerp(OceanWaterY - 0.25f, 0.25f, outside);
            }

            // Rolling hills & gentle micro-undulation
            float hillNoise = Mathf.PerlinNoise((x + 120f) * 0.030f, (z + 120f) * 0.030f);
            float detailNoise = Mathf.PerlinNoise((x + 300f) * 0.085f, (z + 300f) * 0.085f);
            float islandMask = Mathf.Clamp01(1.12f - t);
            baseElevation += (hillNoise * 1.9f + detailNoise * 0.55f) * islandMask;

            // Elevated forest ridge in northwest
            float forestHillDist = Vector2.Distance(new Vector2(x, z), new Vector2(-19f, 16f));
            float forestHill = Mathf.Exp(-(forestHillDist * forestHillDist) / (2f * 15f * 15f)) * 4.8f;
            baseElevation += forestHill * islandMask;

            // Secondary gentle knoll in southwest meadow
            float knollDist = Vector2.Distance(new Vector2(x, z), new Vector2(-16f, -15f));
            float knoll = Mathf.Exp(-(knollDist * knollDist) / (2f * 9f * 9f)) * 1.7f;
            baseElevation += knoll * islandMask;

            // Rocky headland bluff in northeast
            float overlookDist = Vector2.Distance(new Vector2(x, z), new Vector2(19f, 21f));
            float overlook = Mathf.Exp(-(overlookDist * overlookDist) / (2f * 10.5f * 10.5f)) * 3.4f;
            baseElevation += overlook * islandMask;

            // Carve irregular freshwater pond
            float pondNorm = EvaluatePondNormalizedDistance(x, z);
            if (pondNorm < 1.30f)
            {
                float pondFactor = Mathf.SmoothStep(1f, 0f, pondNorm / 1.15f);
                float pondBedY = PondWaterY - 1.65f;
                baseElevation = Mathf.Lerp(baseElevation, pondBedY, pondFactor);
            }

            return Mathf.Clamp(baseElevation, 0.2f, TerrainHeight - 0.5f);
        }

        private static float EvaluatePondNormalizedDistance(float worldX, float worldZ)
        {
            Vector2 delta = new Vector2(worldX - PondCenterXZ.x, worldZ - PondCenterXZ.y);
            float angle = Mathf.Atan2(delta.y, delta.x);
            float irregularRadius = PondBaseRadius * EvaluatePondRadiusMultiplier(angle);
            return delta.magnitude / irregularRadius;
        }

        private static float EvaluatePondRadiusMultiplier(float angle)
        {
            return 1.0f
                + 0.18f * Mathf.Cos(2f * angle - 0.4f)
                + 0.12f * Mathf.Sin(3f * angle + 1.1f)
                + 0.07f * Mathf.Cos(5f * angle + 0.3f);
        }

        private static TerrainLayer CreateTerrainLayer(string name, Color baseColor, float tileSize, float smoothness)
        {
            Texture2D tex = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: true);
            tex.name = $"{name}_Tex";
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float n1 = Mathf.PerlinNoise(x * 0.16f, y * 0.16f);
                    float n2 = Mathf.PerlinNoise(x * 0.42f + 13f, y * 0.42f + 13f);
                    float shade = Mathf.Lerp(0.91f, 1.08f, n1 * 0.7f + n2 * 0.3f);
                    Color c = new Color(
                        Mathf.Clamp01(baseColor.r * shade),
                        Mathf.Clamp01(baseColor.g * shade),
                        Mathf.Clamp01(baseColor.b * shade),
                        1f
                    );
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();

            string texPath = $"{TexturesFolder}/{name}_Albedo.png";
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
            Texture2D importedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

            TerrainLayer layer = new TerrainLayer
            {
                diffuseTexture = importedTex,
                tileSize = new Vector2(tileSize, tileSize),
                smoothness = smoothness,
                metallic = 0f
            };

            string layerPath = $"{TerrainFolder}/{name}.terrainlayer";
            SaveOrReplaceAsset(layer, layerPath);
            return layer;
        }

        private static void CreateOceanWater(Transform parent, Material oceanMat)
        {
            GameObject ocean = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ocean.name = "OceanWater";
            ocean.transform.SetParent(parent, false);
            ocean.transform.position = new Vector3(0f, OceanWaterY, 0f);
            ocean.transform.localScale = new Vector3(120f, 1f, 120f);
            ocean.GetComponent<MeshRenderer>().sharedMaterial = oceanMat;
            UnityEngine.Object.DestroyImmediate(ocean.GetComponent<Collider>());
        }

        private static void CreateFreshwaterPond(Transform parent, Mesh pondWaterMesh, Material pondMat)
        {
            GameObject pond = new GameObject("FreshwaterPond");
            pond.transform.SetParent(parent, false);
            pond.transform.position = new Vector3(PondCenterXZ.x, PondWaterY, PondCenterXZ.y);
            pond.AddComponent<MeshFilter>().sharedMesh = pondWaterMesh;
            pond.AddComponent<MeshRenderer>().sharedMaterial = pondMat;
        }

        private static void PopulateBeachProps(Transform parent, Terrain terrain, Mesh pebbleMesh, Material pebbleMat, Material driftwoodMat)
        {
            PlaceDriftwood(parent, terrain, "Driftwood_01", new Vector2(-13.5f, -34.5f), 24f, new Vector3(0.26f, 1.75f, 0.26f), driftwoodMat);
            PlaceDriftwood(parent, terrain, "Driftwood_02", new Vector2(19.5f, -31.0f), -51f, new Vector3(0.20f, 1.35f, 0.20f), driftwoodMat);
            PlaceDriftwood(parent, terrain, "Driftwood_03", new Vector2(-33.0f, -15.5f), 72f, new Vector3(0.22f, 1.45f, 0.22f), driftwoodMat);

            Vector2[] pebblePositions =
            {
                new Vector2(-22.5f, -29.5f),
                new Vector2(-21.2f, -30.8f),
                new Vector2(5.4f, -35.8f),
                new Vector2(27.8f, -23.5f),
                new Vector2(-34.2f, -11.5f),
                new Vector2(-32.8f, -10.3f)
            };

            for (int i = 0; i < pebblePositions.Length; i++)
            {
                Vector2 pos = pebblePositions[i];
                float y = SampleTerrainY(terrain, pos);
                GameObject pebble = new GameObject($"BeachPebble_{i + 1:00}");
                pebble.transform.SetParent(parent, false);
                pebble.transform.position = new Vector3(pos.x, y + 0.05f, pos.y);
                pebble.transform.rotation = Quaternion.Euler(4f, i * 63f + 15f, -3f);
                float scale = 0.38f + (i % 3) * 0.16f;
                pebble.transform.localScale = new Vector3(scale * 1.35f, scale * 0.55f, scale);
                pebble.AddComponent<MeshFilter>().sharedMesh = pebbleMesh;
                pebble.AddComponent<MeshRenderer>().sharedMaterial = pebbleMat;
            }
        }

        private static void PlaceDriftwood(Transform parent, Terrain terrain, string name, Vector2 xz, float yaw, Vector3 scale, Material mat)
        {
            float y = SampleTerrainY(terrain, xz);
            GameObject log = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            log.name = name;
            log.transform.SetParent(parent, false);
            log.transform.position = new Vector3(xz.x, y + scale.x * 0.42f, xz.y);
            log.transform.rotation = Quaternion.Euler(84f, yaw, 0f);
            log.transform.localScale = scale;
            log.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void PopulateVegetation(
            Transform parent,
            Terrain terrain,
            Mesh trunkOakMesh,
            Mesh trunkTallMesh,
            Mesh canopyBroadMesh,
            Mesh canopyPuffMesh,
            Mesh canopyPineMesh,
            Mesh bushMesh,
            Mesh plantMesh,
            Mesh reedMesh,
            Mesh flowerMesh,
            Material trunkOakMat,
            Material trunkBirchMat,
            Material canopyDeepMat,
            Material canopyMidMat,
            Material canopyWarmMat,
            Material bushMat,
            Material plantMat,
            Material reedMat,
            Material[] flowerMats)
        {
            GameObject forestGroup = CreateGroup("ForestTrees", parent);
            GameObject bushesGroup = CreateGroup("Bushes", parent);
            GameObject plantsGroup = CreateGroup("PlantsAndReeds", parent);
            GameObject flowersGroup = CreateGroup("Wildflowers", parent);

            // Organic, non-grid forest placement with varied archetypes (0=Broadleaf, 1=Pine, 2=Airy/Birch)
            (Vector2 pos, float scale, int archetype, float yaw, int canopyColorIdx)[] trees =
            {
                (new Vector2(-24.5f, 18.2f), 1.18f, 0, 18f, 0),
                (new Vector2(-17.8f, 24.4f), 1.25f, 1, 74f, 0),
                (new Vector2(-11.4f, 19.6f), 1.05f, 0, 142f, 1),
                (new Vector2(-28.2f, 10.5f), 0.92f, 1, 210f, 1),
                (new Vector2(-19.2f, 10.8f), 1.15f, 2, 39f, 2),
                (new Vector2(-9.6f, 11.4f), 0.86f, 0, 265f, 1),
                (new Vector2(-29.5f, 21.8f), 1.32f, 1, 112f, 0),
                (new Vector2(-3.8f, 22.6f), 1.10f, 2, 190f, 2),
                (new Vector2(3.6f, 18.5f), 0.94f, 0, 52f, 1),
                (new Vector2(-14.6f, 2.8f), 1.02f, 2, 305f, 2),
                (new Vector2(-24.8f, -2.6f), 0.85f, 0, 160f, 1),
                (new Vector2(-22.0f, 29.0f), 1.08f, 1, 15f, 0),
                // Accent trees near pond and meadow
                (new Vector2(26.5f, 3.2f), 1.06f, 2, 88f, 2),
                (new Vector2(24.8f, -15.8f), 0.92f, 0, 225f, 1),
                (new Vector2(-17.5f, -16.5f), 0.88f, 2, 128f, 2)
            };

            Material[] canopyMats = { canopyDeepMat, canopyMidMat, canopyWarmMat };

            for (int i = 0; i < trees.Length; i++)
            {
                var t = trees[i];
                CreateStylizedTree(
                    forestGroup.transform,
                    terrain,
                    $"Tree_{i + 1:00}",
                    t.pos,
                    t.scale,
                    t.yaw,
                    t.archetype,
                    t.archetype == 2 ? trunkBirchMat : trunkOakMat,
                    canopyMats[t.canopyColorIdx],
                    t.archetype == 1 ? trunkTallMesh : trunkOakMesh,
                    canopyBroadMesh,
                    canopyPuffMesh,
                    canopyPineMesh
                );
            }

            // Natural bush clusters around forest, meadow, and pond
            (Vector2 pos, float scale, float yaw)[] bushes =
            {
                (new Vector2(-8.2f, 6.4f), 1.05f, 20f),
                (new Vector2(-7.0f, 7.6f), 0.72f, 145f),
                (new Vector2(-20.5f, 4.1f), 0.92f, 80f),
                (new Vector2(6.4f, 13.8f), 1.15f, 210f),
                (new Vector2(5.2f, -11.4f), 0.95f, 45f),
                (new Vector2(22.8f, -12.6f), 0.84f, 175f),
                (new Vector2(18.6f, 6.2f), 1.08f, 300f),
                (new Vector2(-3.2f, -18.5f), 0.90f, 110f),
                (new Vector2(-15.0f, -14.2f), 0.78f, 250f),
                (new Vector2(11.8f, 15.2f), 0.88f, 65f)
            };

            for (int i = 0; i < bushes.Length; i++)
            {
                var b = bushes[i];
                float y = SampleTerrainY(terrain, b.pos);
                GameObject bush = new GameObject($"Bush_{i + 1:00}");
                bush.transform.SetParent(bushesGroup.transform, false);
                bush.transform.position = new Vector3(b.pos.x, y + 0.25f * b.scale, b.pos.y);
                bush.transform.rotation = Quaternion.Euler(0f, b.yaw, 0f);
                bush.transform.localScale = new Vector3(1.15f, 0.85f, 1.05f) * b.scale;
                bush.AddComponent<MeshFilter>().sharedMesh = bushMesh;
                bush.AddComponent<MeshRenderer>().sharedMaterial = bushMat;
            }

            // Pond reeds along the irregular pond shoreline
            System.Random rng = new System.Random(2026);
            int reedCount = 0;
            for (int i = 0; i < 18; i++)
            {
                float angle = (i / 18f) * Mathf.PI * 2f + (float)(rng.NextDouble() - 0.5) * 0.24f;
                // Skip a small open gap on the south-west bank for a natural viewing/fishing spot
                if (angle > -2.5f && angle < -1.7f)
                    continue;

                float r = PondBaseRadius * EvaluatePondRadiusMultiplier(angle) * (0.95f + (float)rng.NextDouble() * 0.14f);
                Vector2 pos = PondCenterXZ + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
                float y = SampleTerrainY(terrain, pos);
                if (y < PondWaterY - 0.35f || y > PondWaterY + 0.85f)
                    continue;

                reedCount++;
                GameObject reed = new GameObject($"PondReed_{reedCount:00}");
                reed.transform.SetParent(plantsGroup.transform, false);
                reed.transform.position = new Vector3(pos.x, y - 0.05f, pos.y);
                reed.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                float s = 0.85f + (float)rng.NextDouble() * 0.45f;
                reed.transform.localScale = Vector3.one * s;
                reed.AddComponent<MeshFilter>().sharedMesh = reedMesh;
                reed.AddComponent<MeshRenderer>().sharedMaterial = reedMat;
            }

            // Small leafy plants scattered near forest, rocks, and pond
            int plantCount = 0;
            for (int i = 0; i < 36; i++)
            {
                float x = Mathf.Lerp(-32f, 28f, (float)rng.NextDouble());
                float z = Mathf.Lerp(-24f, 26f, (float)rng.NextDouble());
                Vector2 pos = new Vector2(x, z);
                if (!IsValidGrassSpot(terrain, pos))
                    continue;

                plantCount++;
                float y = SampleTerrainY(terrain, pos);
                GameObject plant = new GameObject($"SmallPlant_{plantCount:00}");
                plant.transform.SetParent(plantsGroup.transform, false);
                plant.transform.position = new Vector3(pos.x, y - 0.02f, pos.y);
                plant.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                float s = 0.7f + (float)rng.NextDouble() * 0.5f;
                plant.transform.localScale = Vector3.one * s;
                plant.AddComponent<MeshFilter>().sharedMesh = plantMesh;
                plant.AddComponent<MeshRenderer>().sharedMaterial = plantMat;
            }

            // Scattered wildflowers in natural meadow patches
            Vector2[] flowerPatchCenters =
            {
                new Vector2(-4f, -8f),
                new Vector2(4f, -15f),
                new Vector2(-12f, -14f),
                new Vector2(6f, 6f),
                new Vector2(21f, -13f),
                new Vector2(-6f, 15f)
            };

            int flowerCount = 0;
            foreach (Vector2 center in flowerPatchCenters)
            {
                int inPatch = 5 + rng.Next(4);
                for (int j = 0; j < inPatch; j++)
                {
                    float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                    float rad = (float)rng.NextDouble() * 4.5f;
                    Vector2 pos = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * rad;
                    if (!IsValidGrassSpot(terrain, pos))
                        continue;

                    flowerCount++;
                    float y = SampleTerrainY(terrain, pos);
                    GameObject flower = new GameObject($"Flower_{flowerCount:00}");
                    flower.transform.SetParent(flowersGroup.transform, false);
                    flower.transform.position = new Vector3(pos.x, y, pos.y);
                    flower.transform.rotation = Quaternion.Euler(
                        (float)(rng.NextDouble() - 0.5) * 10f,
                        (float)rng.NextDouble() * 360f,
                        (float)(rng.NextDouble() - 0.5) * 10f
                    );
                    float s = 0.75f + (float)rng.NextDouble() * 0.45f;
                    flower.transform.localScale = Vector3.one * s;
                    flower.AddComponent<MeshFilter>().sharedMesh = flowerMesh;
                    flower.AddComponent<MeshRenderer>().sharedMaterial = flowerMats[rng.Next(flowerMats.Length)];
                }
            }
        }

        private static bool IsValidGrassSpot(Terrain terrain, Vector2 xz)
        {
            float y = SampleTerrainY(terrain, xz);
            if (y < OceanWaterY + 1.35f)
                return false;

            if (EvaluatePondNormalizedDistance(xz.x, xz.y) < 1.08f)
                return false;

            return true;
        }

        private static void CreateStylizedTree(
            Transform parent,
            Terrain terrain,
            string name,
            Vector2 xz,
            float scale,
            float yaw,
            int archetype,
            Material trunkMat,
            Material canopyMat,
            Mesh trunkMesh,
            Mesh canopyBroadMesh,
            Mesh canopyPuffMesh,
            Mesh canopyPineMesh)
        {
            float y = SampleTerrainY(terrain, xz);
            GameObject tree = new GameObject(name);
            tree.transform.SetParent(parent, false);
            tree.transform.position = new Vector3(xz.x, y - 0.12f, xz.y);
            tree.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            tree.transform.localScale = Vector3.one * scale;

            GameObject trunk = new GameObject("Trunk");
            trunk.transform.SetParent(tree.transform, false);
            trunk.AddComponent<MeshFilter>().sharedMesh = trunkMesh;
            trunk.AddComponent<MeshRenderer>().sharedMaterial = trunkMat;

            if (archetype == 1)
            {
                // Stylized Pine
                GameObject pineCanopy = new GameObject("Canopy_Pine");
                pineCanopy.transform.SetParent(tree.transform, false);
                pineCanopy.transform.localPosition = new Vector3(0f, 1.55f, 0f);
                pineCanopy.AddComponent<MeshFilter>().sharedMesh = canopyPineMesh;
                pineCanopy.AddComponent<MeshRenderer>().sharedMaterial = canopyMat;
            }
            else if (archetype == 2)
            {
                // Airy asymmetric multi-puff tree
                GameObject mainCanopy = new GameObject("Canopy_Main");
                mainCanopy.transform.SetParent(tree.transform, false);
                mainCanopy.transform.localPosition = new Vector3(0.08f, 3.35f, 0.05f);
                mainCanopy.AddComponent<MeshFilter>().sharedMesh = canopyPuffMesh;
                mainCanopy.AddComponent<MeshRenderer>().sharedMaterial = canopyMat;

                GameObject sideCanopy = new GameObject("Canopy_Side");
                sideCanopy.transform.SetParent(tree.transform, false);
                sideCanopy.transform.localPosition = new Vector3(-0.75f, 2.75f, -0.35f);
                sideCanopy.transform.localScale = Vector3.one * 0.68f;
                sideCanopy.transform.localRotation = Quaternion.Euler(0f, 95f, 0f);
                sideCanopy.AddComponent<MeshFilter>().sharedMesh = canopyPuffMesh;
                sideCanopy.AddComponent<MeshRenderer>().sharedMaterial = canopyMat;
            }
            else
            {
                // Cozy Broadleaf
                GameObject mainCanopy = new GameObject("Canopy_Broad");
                mainCanopy.transform.SetParent(tree.transform, false);
                mainCanopy.transform.localPosition = new Vector3(0f, 2.95f, 0f);
                mainCanopy.AddComponent<MeshFilter>().sharedMesh = canopyBroadMesh;
                mainCanopy.AddComponent<MeshRenderer>().sharedMaterial = canopyMat;

                GameObject topPuff = new GameObject("Canopy_Crown");
                topPuff.transform.SetParent(tree.transform, false);
                topPuff.transform.localPosition = new Vector3(0.32f, 3.75f, -0.22f);
                topPuff.transform.localScale = Vector3.one * 0.62f;
                topPuff.transform.localRotation = Quaternion.Euler(0f, 130f, 0f);
                topPuff.AddComponent<MeshFilter>().sharedMesh = canopyPuffMesh;
                topPuff.AddComponent<MeshRenderer>().sharedMaterial = canopyMat;
            }
        }

        private static void PopulateRocks(Transform parent, Terrain terrain, Mesh[] rockMeshes, Material rockWarmMat, Material rockSandMat, Material rockMossyMat)
        {
            (Vector2 pos, Vector3 scale, float yaw, int meshIdx, int matIdx)[] rocks =
            {
                // Northeast rocky headland cluster
                (new Vector2(21.5f, 24.5f), new Vector3(2.8f, 1.9f, 2.4f), 22f, 0, 0),
                (new Vector2(24.6f, 22.0f), new Vector3(1.6f, 1.1f, 1.4f), 85f, 1, 1),
                (new Vector2(17.2f, 27.8f), new Vector3(2.2f, 1.5f, 1.9f), 140f, 2, 2),
                (new Vector2(26.2f, 25.4f), new Vector3(1.1f, 0.8f, 1.0f), 195f, 1, 0),

                // Pond edge rock accents
                (new Vector2(7.2f, -0.8f), new Vector3(1.35f, 0.85f, 1.15f), 38f, 1, 2),
                (new Vector2(8.6f, 0.9f), new Vector3(0.75f, 0.55f, 0.70f), 110f, 2, 0),
                (new Vector2(23.5f, -8.8f), new Vector3(1.55f, 0.95f, 1.30f), 155f, 0, 2),

                // Western & southern coastal rock outcrops
                (new Vector2(-36.5f, 4.2f), new Vector3(2.3f, 1.4f, 1.9f), 50f, 0, 0),
                (new Vector2(-34.6f, 7.1f), new Vector3(1.3f, 0.9f, 1.1f), 18f, 2, 1),
                (new Vector2(31.5f, -18.0f), new Vector3(2.0f, 1.2f, 1.7f), 95f, 1, 1),
                (new Vector2(33.2f, -15.8f), new Vector3(1.0f, 0.7f, 0.9f), 220f, 2, 0),

                // Forest edge mossy boulders
                (new Vector2(-14.2f, 14.5f), new Vector3(1.4f, 0.9f, 1.2f), 70f, 2, 2),
                (new Vector2(-26.0f, 6.2f), new Vector3(1.2f, 0.8f, 1.1f), 135f, 1, 2)
            };

            Material[] mats = { rockWarmMat, rockSandMat, rockMossyMat };

            for (int i = 0; i < rocks.Length; i++)
            {
                var r = rocks[i];
                float y = SampleTerrainY(terrain, r.pos);
                GameObject rock = new GameObject($"Rock_{i + 1:00}");
                rock.transform.SetParent(parent, false);
                rock.transform.position = new Vector3(r.pos.x, y + r.scale.y * 0.18f, r.pos.y);
                rock.transform.rotation = Quaternion.Euler(4f, r.yaw, -3f);
                rock.transform.localScale = r.scale;
                rock.AddComponent<MeshFilter>().sharedMesh = rockMeshes[r.meshIdx];
                rock.AddComponent<MeshRenderer>().sharedMaterial = mats[r.matIdx];
            }
        }

        private static float SampleTerrainY(Terrain terrain, Vector2 xz)
        {
            return terrain.SampleHeight(new Vector3(xz.x, 0f, xz.y)) + terrain.transform.position.y;
        }

        #region Procedural Lightweight Stylized Meshes

        private static Mesh CreateStylizedTrunkMesh(string name, float baseRadius, float topRadius, float height, float leanX, int seed)
        {
            const int radial = 8;
            const int rings = 5;
            System.Random rng = new System.Random(seed);

            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                float t = (float)r / rings;
                float y = t * height;
                float flare = r == 0 ? 1.35f : 1.0f;
                float radius = Mathf.Lerp(baseRadius, topRadius, t) * flare;
                float offsetX = Mathf.Sin(t * Mathf.PI * 0.85f) * leanX;
                float offsetZ = Mathf.Cos(t * Mathf.PI * 0.6f) * (leanX * 0.4f);

                for (int i = 0; i < radial; i++)
                {
                    float a = (i / (float)radial) * Mathf.PI * 2f;
                    float jitter = 1.0f + (float)(rng.NextDouble() - 0.5) * 0.12f;
                    float vx = offsetX + Mathf.Cos(a) * radius * jitter;
                    float vz = offsetZ + Mathf.Sin(a) * radius * jitter;
                    verts.Add(new Vector3(vx, y, vz));
                }
            }

            for (int r = 0; r < rings; r++)
            {
                for (int i = 0; i < radial; i++)
                {
                    int next = (i + 1) % radial;
                    int a = r * radial + i;
                    int b = r * radial + next;
                    int c = (r + 1) * radial + i;
                    int d = (r + 1) * radial + next;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            SaveOrReplaceAsset(mesh, $"{MeshesFolder}/{name}.asset");
            return mesh;
        }

        private static Mesh CreateStylizedCanopyClusterMesh(string name, float radius, int seed)
        {
            // Perturbed low-poly sphere for soft, organic cozy foliage
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Mesh src = temp.GetComponent<MeshFilter>().sharedMesh;
            Mesh mesh = UnityEngine.Object.Instantiate(src);
            mesh.name = name;
            UnityEngine.Object.DestroyImmediate(temp);

            Vector3[] verts = mesh.vertices;
            float offset = seed * 1.37f;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 v = verts[i].normalized;
                float n = Mathf.PerlinNoise(v.x * 2.1f + offset, v.y * 2.1f + v.z * 1.7f + offset);
                float r = radius * Mathf.Lerp(0.82f, 1.18f, n);
                // Slightly flatter bottom for cozy stylized canopy silhouette
                float yScale = v.y < 0f ? 0.78f : 0.96f;
                verts[i] = new Vector3(v.x * r, v.y * r * yScale, v.z * r);
            }
            mesh.vertices = verts;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            SaveOrReplaceAsset(mesh, $"{MeshesFolder}/{name}.asset");
            return mesh;
        }

        private static Mesh CreateStylizedPineCanopyMesh(string name, float baseRadius, float height, int seed)
        {
            const int radial = 9;
            const int tiers = 3;
            System.Random rng = new System.Random(seed);

            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            for (int tier = 0; tier < tiers; tier++)
            {
                float t0 = tier / (float)tiers;
                float yBottom = t0 * (height * 0.62f);
                float yTop = yBottom + (height * 0.48f) * (1.0f - t0 * 0.2f);
                float r = baseRadius * (1.0f - t0 * 0.28f);

                int baseIdx = verts.Count;
                for (int i = 0; i < radial; i++)
                {
                    float a = (i / (float)radial) * Mathf.PI * 2f;
                    float jitter = 0.92f + (float)rng.NextDouble() * 0.16f;
                    verts.Add(new Vector3(Mathf.Cos(a) * r * jitter, yBottom, Mathf.Sin(a) * r * jitter));
                }
                int tipIdx = verts.Count;
                verts.Add(new Vector3(0f, yTop, 0f));

                int centerBottomIdx = verts.Count;
                verts.Add(new Vector3(0f, yBottom + 0.08f, 0f));

                for (int i = 0; i < radial; i++)
                {
                    int next = (i + 1) % radial;
                    tris.Add(baseIdx + i);
                    tris.Add(tipIdx);
                    tris.Add(baseIdx + next);

                    tris.Add(baseIdx + next);
                    tris.Add(centerBottomIdx);
                    tris.Add(baseIdx + i);
                }
            }

            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            SaveOrReplaceAsset(mesh, $"{MeshesFolder}/{name}.asset");
            return mesh;
        }

        private static Mesh CreateStylizedRockMesh(string name, float radius, int seed)
        {
            // Low-poly perturbed icosphere-like rock with flat base
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Mesh src = temp.GetComponent<MeshFilter>().sharedMesh;
            Mesh mesh = UnityEngine.Object.Instantiate(src);
            mesh.name = name;
            UnityEngine.Object.DestroyImmediate(temp);

            Vector3[] verts = mesh.vertices;
            float ox = seed * 3.1f;
            float oz = seed * 1.9f;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 dir = verts[i].normalized;
                float n1 = Mathf.PerlinNoise(dir.x * 1.8f + ox, dir.z * 1.8f + oz);
                float n2 = Mathf.PerlinNoise(dir.y * 2.4f + ox, dir.x * 2.4f - oz);
                float r = radius * Mathf.Lerp(0.72f, 1.16f, n1 * 0.65f + n2 * 0.35f);
                Vector3 p = dir * r;
                if (p.y < -0.35f * radius)
                {
                    p.y = -0.35f * radius;
                }
                verts[i] = p;
            }

            mesh.vertices = verts;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            SaveOrReplaceAsset(mesh, $"{MeshesFolder}/{name}.asset");
            return mesh;
        }

        private static Mesh CreateStylizedPlantClusterMesh(string name, int seed)
        {
            // 5 radiating curved blades/leaves
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            System.Random rng = new System.Random(seed);

            const int blades = 5;
            for (int b = 0; b < blades; b++)
            {
                float angle = (b / (float)blades) * Mathf.PI * 2f + (float)(rng.NextDouble() - 0.5) * 0.35f;
                float len = 0.48f + (float)rng.NextDouble() * 0.22f;
                float height = 0.34f + (float)rng.NextDouble() * 0.16f;
                float width = 0.13f;

                Vector3 forward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 right = new Vector3(-forward.z, 0f, forward.x);

                int idx = verts.Count;
                verts.Add(Vector3.zero - right * (width * 0.35f));
                verts.Add(Vector3.zero + right * (width * 0.35f));
                verts.Add(forward * (len * 0.55f) + Vector3.up * (height * 0.78f) - right * width);
                verts.Add(forward * (len * 0.55f) + Vector3.up * (height * 0.78f) + right * width);
                verts.Add(forward * len + Vector3.up * (height * 0.35f));

                // Single-sided triangles (rendered double-sided via material CullMode.Off for clean normals)
                tris.Add(idx + 0); tris.Add(idx + 2); tris.Add(idx + 1);
                tris.Add(idx + 1); tris.Add(idx + 2); tris.Add(idx + 3);
                tris.Add(idx + 2); tris.Add(idx + 4); tris.Add(idx + 3);
            }

            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            SaveOrReplaceAsset(mesh, $"{MeshesFolder}/{name}.asset");
            return mesh;
        }

        private static Mesh CreateStylizedReedTuftMesh(string name, int seed)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            System.Random rng = new System.Random(seed);

            const int stalks = 6;
            for (int s = 0; s < stalks; s++)
            {
                float angle = (s / (float)stalks) * Mathf.PI * 2f + (float)(rng.NextDouble() - 0.5) * 0.4f;
                Vector3 basePos = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (0.06f + (float)rng.NextDouble() * 0.14f);
                Vector3 lean = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (0.14f + (float)rng.NextDouble() * 0.12f);
                float h = 0.85f + (float)rng.NextDouble() * 0.55f;
                float w = 0.045f;
                Vector3 side = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * w;

                int idx = verts.Count;
                verts.Add(basePos - side);
                verts.Add(basePos + side);
                verts.Add(basePos + lean * 0.45f + Vector3.up * (h * 0.55f) - side * 0.7f);
                verts.Add(basePos + lean * 0.45f + Vector3.up * (h * 0.55f) + side * 0.7f);
                verts.Add(basePos + lean + Vector3.up * h);

                tris.Add(idx + 0); tris.Add(idx + 2); tris.Add(idx + 1);
                tris.Add(idx + 1); tris.Add(idx + 2); tris.Add(idx + 3);
                tris.Add(idx + 2); tris.Add(idx + 4); tris.Add(idx + 3);
            }

            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            SaveOrReplaceAsset(mesh, $"{MeshesFolder}/{name}.asset");
            return mesh;
        }

        private static Mesh CreateStylizedFlowerMesh(string name)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            // Tiny blossom star/cup at y = 0.22
            const int petals = 5;
            float centerY = 0.24f;
            verts.Add(new Vector3(0f, centerY - 0.02f, 0f)); // 0: center
            verts.Add(new Vector3(0f, 0f, 0f));              // 1: stem base

            for (int i = 0; i < petals; i++)
            {
                float a = (i / (float)petals) * Mathf.PI * 2f;
                float aMid = a + Mathf.PI / petals;
                verts.Add(new Vector3(Mathf.Cos(a) * 0.16f, centerY + 0.03f, Mathf.Sin(a) * 0.16f));
                verts.Add(new Vector3(Mathf.Cos(aMid) * 0.06f, centerY, Mathf.Sin(aMid) * 0.06f));
            }

            for (int i = 0; i < petals; i++)
            {
                int p = 2 + i * 2;
                int m = 2 + i * 2 + 1;
                int pNext = 2 + ((i + 1) % petals) * 2;
                tris.Add(0); tris.Add(p); tris.Add(m);
                tris.Add(0); tris.Add(m); tris.Add(pNext);
            }

            // Simple stem triangle
            verts.Add(new Vector3(-0.02f, 0f, 0f));
            verts.Add(new Vector3(0.02f, 0f, 0f));
            int sBase = verts.Count - 2;
            tris.Add(sBase); tris.Add(0); tris.Add(sBase + 1);

            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            SaveOrReplaceAsset(mesh, $"{MeshesFolder}/{name}.asset");
            return mesh;
        }

        private static Mesh CreateIrregularPondMesh(string name)
        {
            const int segments = 32;
            List<Vector3> verts = new List<Vector3> { Vector3.zero };
            List<int> tris = new List<int>();

            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                float r = PondBaseRadius * 1.08f * EvaluatePondRadiusMultiplier(angle);
                verts.Add(new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r));
            }

            for (int i = 0; i < segments; i++)
            {
                int current = 1 + i;
                int next = 1 + ((i + 1) % segments);
                tris.Add(0);
                tris.Add(next);
                tris.Add(current);
            }

            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            SaveOrReplaceAsset(mesh, $"{MeshesFolder}/{name}.asset");
            return mesh;
        }

        #endregion

        private static Material CreateTerrainMaterial()
        {
            Material defaultUrpTerrainMat = GraphicsSettings.defaultRenderPipeline != null
                ? GraphicsSettings.defaultRenderPipeline.defaultTerrainMaterial
                : null;

            Material mat;
            if (defaultUrpTerrainMat != null)
            {
                mat = new Material(defaultUrpTerrainMat);
            }
            else
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
                if (shader == null)
                {
                    throw new InvalidOperationException("Could not find 'Universal Render Pipeline/Terrain/Lit' shader.");
                }
                mat = new Material(shader);
            }

            mat.name = "M_IslandTerrain";
            mat.enableInstancing = true;
            mat.SetFloat("_Glossiness", 0f);
            mat.SetFloat("_Smoothness0", 0f);
            mat.SetFloat("_Smoothness1", 0f);
            mat.SetFloat("_Smoothness2", 0f);
            mat.SetFloat("_Smoothness3", 0f);
            mat.SetFloat("_EnvironmentReflections", 0f);
            mat.SetFloat("_SpecularHighlights", 0f);
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");

            string path = $"{MaterialsFolder}/M_IslandTerrain.mat";
            SaveOrReplaceAsset(mat, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static Material CreateSimpleLitMaterial(string name, Color color, float smoothness, bool transparent, bool doubleSided = false)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null)
            {
                throw new InvalidOperationException("Could not find 'Universal Render Pipeline/Simple Lit' shader.");
            }

            Material mat = new Material(shader);
            mat.name = name;
            mat.enableInstancing = true;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Cull", doubleSided ? (float)CullMode.Off : (float)CullMode.Back);

            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                mat.SetFloat("_Surface", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.One);
                mat.SetInt("_DstBlend", (int)BlendMode.Zero);
                mat.SetInt("_ZWrite", 1);
                mat.SetFloat("_SpecularHighlights", 0f);
                mat.SetColor("_SpecColor", Color.black);
                mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Geometry;
            }

            string path = $"{MaterialsFolder}/{name}.mat";
            SaveOrReplaceAsset(mat, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static void SaveOrReplaceAsset(UnityEngine.Object asset, string path)
        {
            if (File.Exists(path))
            {
                AssetDatabase.DeleteAsset(path);
            }
            AssetDatabase.CreateAsset(asset, path);
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (EditorBuildSettingsScene s in scenes)
            {
                if (s.path == scenePath)
                {
                    s.enabled = true;
                    EditorBuildSettings.scenes = scenes.ToArray();
                    return;
                }
            }
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
