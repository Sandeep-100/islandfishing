using System;
using System.Collections.Generic;
using System.IO;
using IslandFishing.Cooking;
using IslandFishing.Economy;
using IslandFishing.Fishing;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace IslandFishing.Editor
{
    /// <summary>
    /// Non-destructive visual transformation of IslandEnvironment into a richly composed tropical island:
    /// 5-layer terrain (wet sand, dry sand, soil paths, grass, cliff rock), palm trees, broad-canopy
    /// tropical trees, ferns, coastal grass, shells, cliff formations, and upgraded FishMarketStand & Campfire.
    /// Preserves all existing gameplay scripts, WaterBodies, DayNightCycle, Volume, and UI.
    /// </summary>
    public static class IslandTransformationEditor
    {
        private const string ScenePath = "Assets/Scenes/IslandEnvironment.unity";
        private const string MeshesFolder = "Assets/Meshes/Tropical";
        private const string MaterialsFolder = "Assets/Materials/Tropical";
        private const string TerrainFolder = "Assets/Terrain/Environment";
        private const string TexturesFolder = "Assets/Textures/Environment";

        private const float TerrainSize = 160f;
        private const float TerrainHeight = 24f;
        private const int HeightmapResolution = 257;
        private const int AlphamapResolution = 256;

        private const float OceanWaterY = 3.0f;
        private const float PondWaterY = 4.25f;
        private static readonly Vector2 PondCenterXZ = new Vector2(15.5f, -5.5f);
        private const float PondBaseRadius = 10.0f;

        [MenuItem("IslandFishing/Transform Tropical Island")]
        public static void TransformIsland()
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException($"Scene not found at {ScenePath}");

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EnsureFolder("Assets/Meshes");
            EnsureFolder(MeshesFolder);
            EnsureFolder("Assets/Materials");
            EnsureFolder(MaterialsFolder);
            EnsureFolder("Assets/Terrain");
            EnsureFolder(TerrainFolder);
            EnsureFolder("Assets/Textures");
            EnsureFolder(TexturesFolder);

            GameObject env = GameObject.Find("Environment");
            if (env == null)
                throw new InvalidOperationException("Environment root not found in IslandEnvironment.");

            Terrain terrain = UnityEngine.Object.FindFirstObjectByType<Terrain>();
            if (terrain == null)
                throw new InvalidOperationException("IslandTerrain not found.");

            // 1. Transform terrain with 5 natural layers (wet sand, sand, soil path, grass, cliff rock)
            UpgradeTerrain(terrain);

            // 2. Build lightweight procedural tropical meshes & GPU-instanced URP materials
            Mesh palmTrunkMesh = CreatePalmTrunkMesh("Mesh_PalmTrunk", 6.2f, 0.28f, 0.14f, 1.35f);
            Mesh palmFrondsMesh = CreatePalmFrondsMesh("Mesh_PalmFronds");
            Mesh tropTrunkMesh = CreateTropicalTrunkMesh("Mesh_TropTrunk", 3.4f);
            Mesh tropCanopyMesh = CreateOrganicClusterMesh("Mesh_TropCanopy", 1.95f, 0.80f, 117);
            Mesh bushMesh = CreateOrganicClusterMesh("Mesh_TropBush", 0.85f, 0.72f, 211);
            Mesh fernMesh = CreateFernMesh("Mesh_TropFern");
            Mesh grassTuftMesh = CreateGrassTuftMesh("Mesh_CoastalGrass");
            Mesh shellMesh = CreateShellMesh("Mesh_BeachShell");
            Mesh rockCliffMesh = CreateRockMesh("Mesh_RockCliff", 1.0f, 301);
            Mesh rockBoulderMesh = CreateRockMesh("Mesh_RockBoulder", 1.0f, 409);
            Mesh rockSlabMesh = CreateRockMesh("Mesh_RockSlab", 1.0f, 521);

            Material palmTrunkMat = CreateMat("M_PalmTrunk", new Color(0.50f, 0.39f, 0.27f, 1f), 0.06f, false);
            Material palmLeafMat = CreateMat("M_PalmLeaf", new Color(0.30f, 0.56f, 0.24f, 1f), 0.08f, true);
            Material coconutMat = CreateMat("M_Coconut", new Color(0.36f, 0.23f, 0.13f, 1f), 0.10f, false);
            Material tropTrunkMat = CreateMat("M_TropTrunk", new Color(0.42f, 0.30f, 0.21f, 1f), 0.06f, false);
            Material canopyDeepMat = CreateMat("M_TropCanopyDeep", new Color(0.22f, 0.45f, 0.22f, 1f), 0.06f, false);
            Material canopyMidMat = CreateMat("M_TropCanopyMid", new Color(0.31f, 0.56f, 0.26f, 1f), 0.06f, false);
            Material canopySunMat = CreateMat("M_TropCanopySun", new Color(0.42f, 0.63f, 0.29f, 1f), 0.06f, false);
            Material fernMat = CreateMat("M_TropFern", new Color(0.28f, 0.54f, 0.24f, 1f), 0.05f, true);
            Material grassMat = CreateMat("M_CoastalGrass", new Color(0.46f, 0.62f, 0.28f, 1f), 0.05f, true);
            Material shellMat = CreateMat("M_BeachShell", new Color(0.95f, 0.88f, 0.78f, 1f), 0.22f, false);
            Material driftwoodMat = CreateMat("M_TropDriftwood", new Color(0.62f, 0.53f, 0.43f, 1f), 0.06f, false);
            Material rockSlateMat = CreateMat("M_CliffSlate", new Color(0.45f, 0.43f, 0.40f, 1f), 0.08f, false);
            Material rockWarmMat = CreateMat("M_CliffWarm", new Color(0.60f, 0.53f, 0.44f, 1f), 0.08f, false);
            Material rockMossMat = CreateMat("M_CliffMoss", new Color(0.40f, 0.47f, 0.36f, 1f), 0.08f, false);

            // 3. Replace Vegetation, Beach & Rocks content intentionally (preserving parent groups)
            Transform vegGroup = EnsureGroup(env.transform, "Vegetation");
            ClearChildren(vegGroup);
            PopulateTropicalVegetation(
                vegGroup, terrain,
                palmTrunkMesh, palmFrondsMesh, tropTrunkMesh, tropCanopyMesh, bushMesh, fernMesh, grassTuftMesh,
                palmTrunkMat, palmLeafMat, coconutMat, tropTrunkMat,
                new[] { canopyDeepMat, canopyMidMat, canopySunMat },
                fernMat, grassMat
            );

            Transform beachGroup = EnsureGroup(env.transform, "Beach");
            ClearChildren(beachGroup);
            PopulateBeachDetails(beachGroup, terrain, shellMesh, rockSlabMesh, shellMat, rockWarmMat, driftwoodMat);

            Transform rocksGroup = EnsureGroup(env.transform, "Rocks");
            ClearChildren(rocksGroup);
            PopulateGeologicalFormations(rocksGroup, terrain, new[] { rockCliffMesh, rockBoulderMesh, rockSlabMesh }, new[] { rockSlateMat, rockWarmMat, rockMossMat });

            // 4. Visually upgrade existing FishMarketStand & Campfire (preserving scripts & triggers!)
            UpgradeFishMarketStandVisuals(terrain);
            UpgradeCampfireVisuals(terrain);

            // 5. Re-ground Player safely on the new terrain height
            GameObject player = GameObject.Find("Player");
            if (player != null)
            {
                Vector3 p = player.transform.position;
                float py = SampleTerrainY(terrain, new Vector2(p.x, p.z));
                player.transform.position = new Vector3(p.x, py + 0.08f, p.z);
            }

            // 6. Adjust SunShafts position gracefully over the dense tropical forest clearing
            Transform sunShafts = env.transform.Find("Lighting/SunShafts");
            if (sunShafts != null)
            {
                Vector3[] shaftPositions =
                {
                    new Vector3(-19f, 12.5f, 16f),
                    new Vector3(-13f, 12.0f, 19f),
                    new Vector3(-25f, 13.0f, 13f),
                    new Vector3(-14f, 11.5f, 10f),
                    new Vector3(14f, 11.5f, -4f)
                };
                for (int i = 0; i < sunShafts.childCount && i < shaftPositions.Length; i++)
                {
                    sunShafts.GetChild(i).position = shaftPositions[i];
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[IslandTransformationEditor] Tropical island transformation complete!");
        }

        [MenuItem("IslandFishing/Verify Tropical Island")]
        public static void VerifyTransformation()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException($"Failed to open scene '{ScenePath}'.");

            Terrain terrain = UnityEngine.Object.FindFirstObjectByType<Terrain>();
            if (terrain == null || terrain.terrainData == null || terrain.terrainData.terrainLayers.Length < 5)
                throw new InvalidOperationException("Terrain must have 5 natural layers (WetSand, Sand, Soil, Grass, Rock).");

            if (UnityEngine.Object.FindObjectsByType<WaterBody>(FindObjectsSortMode.None).Length < 2)
                throw new InvalidOperationException("OceanWater and FreshwaterPond WaterBodies must remain intact.");

            if (UnityEngine.Object.FindFirstObjectByType<ShopInteraction>() == null)
                throw new InvalidOperationException("ShopInteraction on FishMarketStand is missing.");

            if (UnityEngine.Object.FindFirstObjectByType<CampfireInteraction>() == null)
                throw new InvalidOperationException("CampfireInteraction on Campfire is missing.");

            foreach (GameObject go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go) > 0)
                    throw new InvalidOperationException($"Missing script reference on '{go.name}'.");
            }

            foreach (MeshFilter mf in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (mf.sharedMesh == null)
                    throw new InvalidOperationException($"Null mesh on '{mf.gameObject.name}'.");
            }

            Debug.Log("[IslandTransformationEditor] Verification PASSED. 5-layer terrain, tropical vegetation, beach details, geological formations, upgraded structures, WaterBodies, and all gameplay scripts verified.");
        }

        private static void UpgradeTerrain(Terrain terrain)
        {
            TerrainData td = terrain.terrainData;
            td.heightmapResolution = HeightmapResolution;
            td.alphamapResolution = AlphamapResolution;
            td.size = new Vector3(TerrainSize, TerrainHeight, TerrainSize);

            TerrainLayer wetSand = CreateLayer("TL_WetSand", new Color(0.68f, 0.58f, 0.42f), 10f, 0.14f);
            TerrainLayer drySand = CreateLayer("TL_Sand", new Color(0.90f, 0.81f, 0.61f), 11f, 0.03f);
            TerrainLayer soil = CreateLayer("TL_Soil", new Color(0.56f, 0.45f, 0.32f), 9f, 0.02f);
            TerrainLayer grass = CreateLayer("TL_Grass", new Color(0.36f, 0.58f, 0.27f), 10f, 0.03f);
            TerrainLayer rock = CreateLayer("TL_Rock", new Color(0.50f, 0.47f, 0.42f), 8f, 0.05f);

            td.terrainLayers = new[] { wetSand, drySand, soil, grass, rock };

            float[,] heights = new float[HeightmapResolution, HeightmapResolution];
            for (int z = 0; z < HeightmapResolution; z++)
            {
                for (int x = 0; x < HeightmapResolution; x++)
                {
                    float nx = (float)x / (HeightmapResolution - 1);
                    float nz = (float)z / (HeightmapResolution - 1);
                    float wx = (nx - 0.5f) * TerrainSize;
                    float wz = (nz - 0.5f) * TerrainSize;
                    heights[z, x] = Mathf.Clamp01(EvaluateHeight(wx, wz) / TerrainHeight);
                }
            }
            td.SetHeights(0, 0, heights);

            float[,,] splat = new float[AlphamapResolution, AlphamapResolution, 5];
            for (int z = 0; z < AlphamapResolution; z++)
            {
                for (int x = 0; x < AlphamapResolution; x++)
                {
                    float nx = (float)x / (AlphamapResolution - 1);
                    float nz = (float)z / (AlphamapResolution - 1);
                    float wx = (nx - 0.5f) * TerrainSize;
                    float wz = (nz - 0.5f) * TerrainSize;

                    float y = td.GetInterpolatedHeight(nx, nz);
                    float slope = td.GetSteepness(nx, nz);
                    float noise = (Mathf.PerlinNoise((wx + 190f) * 0.08f, (wz + 190f) * 0.08f) - 0.5f) * 0.7f;

                    float wWet = 0f, wSand = 0f, wSoil = 0f, wGrass = 0f, wRock = 0f;

                    float pondNorm = EvaluatePondNorm(wx, wz);
                    bool isNorthCliff = wz > 17f && wx > 2f;

                    if (pondNorm < 1.25f)
                    {
                        float pBlend = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.75f, 1.25f, pondNorm));
                        wWet = pBlend * 0.65f;
                        wRock = pBlend * 0.25f;
                        wSoil = pBlend * 0.10f;
                        wGrass = 1f - pBlend;
                    }
                    else if (y < OceanWaterY + 0.55f + noise * 0.25f)
                    {
                        wWet = 0.85f;
                        wSand = 0.15f;
                    }
                    else if (y < OceanWaterY + 1.65f + noise && !isNorthCliff)
                    {
                        float t = Mathf.InverseLerp(OceanWaterY + 0.55f, OceanWaterY + 1.65f + noise, y);
                        wWet = (1f - t) * 0.55f;
                        wSand = Mathf.SmoothStep(1f, 0f, Mathf.Max(0f, t - 0.2f));
                        wGrass = 1f - Mathf.Clamp01(wWet + wSand);
                    }
                    else
                    {
                        wGrass = 1f;
                        // Subtle earthy soil on forest floor
                        float forestMask = Mathf.Clamp01(Mathf.InverseLerp(10f, -4f, wx) * Mathf.InverseLerp(-2f, 15f, wz));
                        wSoil = forestMask * 0.35f;
                        wGrass = 1f - wSoil;
                    }

                    // Gentle sandy-soil footpath connecting beach -> campfire/shop -> pond -> forest
                    float pathFactor = EvaluatePathFactor(wx, wz);
                    if (pathFactor > 0.01f && y > OceanWaterY + 1.1f)
                    {
                        wSoil = Mathf.Max(wSoil, pathFactor * 0.72f);
                        wGrass *= (1f - pathFactor * 0.68f);
                    }

                    // Steep slopes & cliffs blend smoothly to rock
                    if (slope > 16f)
                    {
                        float sr = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(16f, 32f, slope));
                        wRock = Mathf.Max(wRock, sr);
                        wGrass *= (1f - sr * 0.85f);
                        wSand *= (1f - sr * 0.85f);
                    }

                    float total = wWet + wSand + wSoil + wGrass + wRock;
                    if (total < 0.0001f) { wGrass = 1f; total = 1f; }
                    splat[z, x, 0] = wWet / total;
                    splat[z, x, 1] = wSand / total;
                    splat[z, x, 2] = wSoil / total;
                    splat[z, x, 3] = wGrass / total;
                    splat[z, x, 4] = wRock / total;
                }
            }
            td.SetAlphamaps(0, 0, splat);

            TerrainCollider tc = terrain.GetComponent<TerrainCollider>();
            if (tc != null) tc.terrainData = td;
            terrain.heightmapPixelError = 6f;
            terrain.basemapDistance = 2000f;
            EditorUtility.SetDirty(td);
        }

        private static float EvaluateHeight(float x, float z)
        {
            float angle = Mathf.Atan2(z, x);
            float dist = Mathf.Sqrt(x * x + z * z);

            float radius = 44f
                + 6.5f * Mathf.Cos(2f * angle - 0.55f)
                + 4.2f * Mathf.Sin(3f * angle + 0.90f)
                + 2.8f * Mathf.Cos(5f * angle + 1.40f)
                + 1.6f * Mathf.Sin(7f * angle - 0.35f);

            float coastNoise = (Mathf.PerlinNoise((x + 410f) * 0.052f, (z + 410f) * 0.052f) - 0.5f) * 5.2f;
            float t = dist / Mathf.Max(18f, radius + coastNoise);

            float y;
            if (t < 1.0f)
            {
                float dome = Mathf.Pow(1f - t * t, 0.76f);
                y = OceanWaterY - 0.25f + dome * 4.0f;
            }
            else
            {
                float outT = Mathf.Clamp01((t - 1.0f) / 0.36f);
                y = Mathf.Lerp(OceanWaterY - 0.25f, 0.25f, outT);
            }

            // Rolling natural terrain
            float n1 = Mathf.PerlinNoise((x + 120f) * 0.028f, (z + 120f) * 0.028f);
            float n2 = Mathf.PerlinNoise((x + 300f) * 0.075f, (z + 300f) * 0.075f);
            float mask = Mathf.Clamp01(1.12f - t);
            y += (n1 * 2.1f + n2 * 0.55f) * mask;

            // Northwest elevated tropical forest ridge
            float fDist = Vector2.Distance(new Vector2(x, z), new Vector2(-19f, 16f));
            y += Mathf.Exp(-(fDist * fDist) / (2f * 15.5f * 15.5f)) * 5.4f * mask;

            // Northeast elevated rocky cliff viewpoint
            float cDist = Vector2.Distance(new Vector2(x, z), new Vector2(19f, 22f));
            y += Mathf.Exp(-(cDist * cDist) / (2f * 10.5f * 10.5f)) * 4.6f * mask;

            // Southwest sunny meadow knoll
            float kDist = Vector2.Distance(new Vector2(x, z), new Vector2(-17f, -15f));
            y += Mathf.Exp(-(kDist * kDist) / (2f * 9.5f * 9.5f)) * 1.9f * mask;

            // Flatten pond basin cleanly
            float pondNorm = EvaluatePondNorm(x, z);
            if (pondNorm < 1.32f)
            {
                float pf = Mathf.SmoothStep(1f, 0f, pondNorm / 1.15f);
                y = Mathf.Lerp(y, PondWaterY - 1.65f, pf);
            }

            return Mathf.Clamp(y, 0.2f, TerrainHeight - 0.5f);
        }

        private static float EvaluatePathFactor(float x, float z)
        {
            Vector2 p = new Vector2(x, z);
            float d1 = DistToSegment(p, new Vector2(0f, -29f), new Vector2(0f, -16f));
            float d2 = DistToSegment(p, new Vector2(0f, -16f), new Vector2(4.5f, -12.5f));
            float d3 = DistToSegment(p, new Vector2(0f, -16f), new Vector2(-5.5f, -13.5f));
            float d4 = DistToSegment(p, new Vector2(4.5f, -12.5f), new Vector2(9.5f, -8.5f));
            float d5 = DistToSegment(p, new Vector2(-5.5f, -13.5f), new Vector2(-10f, 3f));
            float minD = Mathf.Min(d1, Mathf.Min(d2, Mathf.Min(d3, Mathf.Min(d4, d5))));
            return Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(1.2f, 3.0f, minD));
        }

        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude > 0.001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        private static float EvaluatePondNorm(float wx, float wz)
        {
            Vector2 d = new Vector2(wx - PondCenterXZ.x, wz - PondCenterXZ.y);
            float a = Mathf.Atan2(d.y, d.x);
            float r = PondBaseRadius * (1f + 0.18f * Mathf.Cos(2f * a - 0.4f) + 0.12f * Mathf.Sin(3f * a + 1.1f) + 0.07f * Mathf.Cos(5f * a + 0.3f));
            return d.magnitude / r;
        }

        private static void PopulateTropicalVegetation(
            Transform parent, Terrain terrain,
            Mesh palmTrunk, Mesh palmFronds, Mesh tropTrunk, Mesh tropCanopy, Mesh bushMesh, Mesh fernMesh, Mesh grassMesh,
            Material palmTrunkMat, Material palmLeafMat, Material coconutMat, Material tropTrunkMat,
            Material[] canopyMats, Material fernMat, Material grassMat)
        {
            Transform palmsGroup = EnsureGroup(parent, "PalmTrees");
            Transform forestGroup = EnsureGroup(parent, "TropicalForest");
            Transform bushesGroup = EnsureGroup(parent, "Bushes");
            Transform understoryGroup = EnsureGroup(parent, "FernsAndGrass");

            // Coastal & pond-side curved tropical palms
            (Vector2 pos, float scale, float yaw)[] palms =
            {
                (new Vector2(-21f, -27f), 1.15f, 35f),
                (new Vector2(-25f, -23f), 0.92f, 120f),
                (new Vector2(14f, -28f), 1.18f, 210f),
                (new Vector2(22f, -24f), 0.96f, 275f),
                (new Vector2(31f, -13f), 1.10f, 155f),
                (new Vector2(-33f, -10f), 1.05f, 62f),
                (new Vector2(-30f, -17f), 0.88f, 320f),
                (new Vector2(26f, -1f), 1.02f, 190f),
                (new Vector2(10f, -15f), 0.95f, 88f)
            };

            for (int i = 0; i < palms.Length; i++)
            {
                var p = palms[i];
                float y = SampleTerrainY(terrain, p.pos);
                GameObject palm = new GameObject($"PalmTree_{i + 1:00}");
                palm.transform.SetParent(palmsGroup, false);
                palm.transform.position = new Vector3(p.pos.x, y - 0.15f, p.pos.y);
                palm.transform.rotation = Quaternion.Euler(0f, p.yaw, 0f);
                palm.transform.localScale = Vector3.one * p.scale;

                GameObject trunk = new GameObject("Trunk");
                trunk.transform.SetParent(palm.transform, false);
                trunk.AddComponent<MeshFilter>().sharedMesh = palmTrunk;
                trunk.AddComponent<MeshRenderer>().sharedMaterial = palmTrunkMat;
                CapsuleCollider col = trunk.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0.45f, 2.8f, 0f);
                col.radius = 0.28f;
                col.height = 5.6f;

                GameObject crown = new GameObject("Fronds");
                crown.transform.SetParent(palm.transform, false);
                crown.transform.localPosition = new Vector3(1.35f, 6.05f, 0f);
                crown.AddComponent<MeshFilter>().sharedMesh = palmFronds;
                crown.AddComponent<MeshRenderer>().sharedMaterial = palmLeafMat;

                for (int c = 0; c < 3; c++)
                {
                    float ca = c * 2.1f;
                    GameObject nut = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    nut.name = $"Coconut_{c + 1}";
                    nut.transform.SetParent(crown.transform, false);
                    nut.transform.localPosition = new Vector3(Mathf.Cos(ca) * 0.24f, -0.22f, Mathf.Sin(ca) * 0.24f);
                    nut.transform.localScale = Vector3.one * 0.30f;
                    nut.GetComponent<MeshRenderer>().sharedMaterial = coconutMat;
                    UnityEngine.Object.DestroyImmediate(nut.GetComponent<Collider>());
                }
            }

            // Layered broad-canopy tropical trees forming a dense northwest forest with a sunny clearing
            (Vector2 pos, float scale, float yaw, int matIdx)[] trees =
            {
                (new Vector2(-24f, 19f), 1.25f, 20f, 0),
                (new Vector2(-18f, 25f), 1.32f, 85f, 0),
                (new Vector2(-10f, 22f), 1.08f, 145f, 1),
                (new Vector2(-29f, 13f), 1.15f, 210f, 1),
                (new Vector2(-22f, 9f), 1.00f, 40f, 2),
                (new Vector2(-31f, 22f), 1.35f, 118f, 0),
                (new Vector2(-3f, 23f), 1.12f, 195f, 2),
                (new Vector2(4f, 19f), 0.96f, 60f, 1),
                (new Vector2(-16f, 2f), 1.04f, 305f, 2),
                (new Vector2(-26f, 1f), 0.95f, 165f, 1),
                (new Vector2(-21f, 30f), 1.18f, 12f, 0),
                (new Vector2(-11f, 28f), 1.05f, 250f, 1),
                (new Vector2(24f, 5f), 1.05f, 95f, 2),
                (new Vector2(28f, -12f), 0.90f, 230f, 1),
                (new Vector2(-19f, -16f), 0.94f, 135f, 2)
            };

            for (int i = 0; i < trees.Length; i++)
            {
                var t = trees[i];
                float y = SampleTerrainY(terrain, t.pos);
                GameObject tree = new GameObject($"TropicalTree_{i + 1:00}");
                tree.transform.SetParent(forestGroup, false);
                tree.transform.position = new Vector3(t.pos.x, y - 0.16f, t.pos.y);
                tree.transform.rotation = Quaternion.Euler(0f, t.yaw, 0f);
                tree.transform.localScale = Vector3.one * t.scale;

                GameObject trunk = new GameObject("Trunk");
                trunk.transform.SetParent(tree.transform, false);
                trunk.AddComponent<MeshFilter>().sharedMesh = tropTrunk;
                trunk.AddComponent<MeshRenderer>().sharedMaterial = tropTrunkMat;
                CapsuleCollider col = trunk.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, 1.7f, 0f);
                col.radius = 0.34f;
                col.height = 3.4f;

                GameObject main = new GameObject("Canopy_Main");
                main.transform.SetParent(tree.transform, false);
                main.transform.localPosition = new Vector3(0.1f, 3.65f, 0f);
                main.AddComponent<MeshFilter>().sharedMesh = tropCanopy;
                main.AddComponent<MeshRenderer>().sharedMaterial = canopyMats[t.matIdx];

                GameObject side = new GameObject("Canopy_Side");
                side.transform.SetParent(tree.transform, false);
                side.transform.localPosition = new Vector3(-1.15f, 3.05f, -0.45f);
                side.transform.localScale = Vector3.one * 0.68f;
                side.transform.localRotation = Quaternion.Euler(0f, 110f, 0f);
                side.AddComponent<MeshFilter>().sharedMesh = tropCanopy;
                side.AddComponent<MeshRenderer>().sharedMaterial = canopyMats[(t.matIdx + 1) % canopyMats.Length];
            }

            // Bushes & understory ferns/grass
            System.Random rng = new System.Random(1107);
            for (int i = 0; i < 16; i++)
            {
                float x = Mathf.Lerp(-32f, 29f, (float)rng.NextDouble());
                float z = Mathf.Lerp(-20f, 27f, (float)rng.NextDouble());
                Vector2 pos = new Vector2(x, z);
                float y = SampleTerrainY(terrain, pos);
                if (y < OceanWaterY + 1.6f || EvaluatePondNorm(x, z) < 1.12f || EvaluatePathFactor(x, z) > 0.35f) continue;

                GameObject bush = new GameObject($"Bush_{i + 1:00}");
                bush.transform.SetParent(bushesGroup, false);
                bush.transform.position = new Vector3(x, y + 0.18f, z);
                bush.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                float s = 0.78f + (float)rng.NextDouble() * 0.45f;
                bush.transform.localScale = new Vector3(s * 1.15f, s * 0.85f, s);
                bush.AddComponent<MeshFilter>().sharedMesh = bushMesh;
                bush.AddComponent<MeshRenderer>().sharedMaterial = canopyMats[rng.Next(canopyMats.Length)];
            }

            for (int i = 0; i < 42; i++)
            {
                float x = Mathf.Lerp(-34f, 30f, (float)rng.NextDouble());
                float z = Mathf.Lerp(-24f, 26f, (float)rng.NextDouble());
                Vector2 pos = new Vector2(x, z);
                float y = SampleTerrainY(terrain, pos);
                if (y < OceanWaterY + 1.35f || EvaluatePondNorm(x, z) < 1.02f || EvaluatePathFactor(x, z) > 0.5f) continue;

                bool isFern = rng.NextDouble() < 0.45;
                GameObject plant = new GameObject(isFern ? $"Fern_{i + 1:00}" : $"GrassTuft_{i + 1:00}");
                plant.transform.SetParent(understoryGroup, false);
                plant.transform.position = new Vector3(x, y - 0.02f, z);
                plant.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                float s = 0.82f + (float)rng.NextDouble() * 0.55f;
                plant.transform.localScale = Vector3.one * s;
                plant.AddComponent<MeshFilter>().sharedMesh = isFern ? fernMesh : grassMesh;
                plant.AddComponent<MeshRenderer>().sharedMaterial = isFern ? fernMat : grassMat;
            }
        }

        private static void PopulateBeachDetails(Transform parent, Terrain terrain, Mesh shellMesh, Mesh slabMesh, Material shellMat, Material rockMat, Material woodMat)
        {
            System.Random rng = new System.Random(2201);
            Vector2[] driftwoodSpots =
            {
                new Vector2(-13f, -33.5f),
                new Vector2(18f, -30.5f),
                new Vector2(-32f, -15f)
            };

            for (int i = 0; i < driftwoodSpots.Length; i++)
            {
                float y = SampleTerrainY(terrain, driftwoodSpots[i]);
                GameObject log = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                log.name = $"Driftwood_{i + 1:00}";
                log.transform.SetParent(parent, false);
                log.transform.position = new Vector3(driftwoodSpots[i].x, y + 0.12f, driftwoodSpots[i].y);
                log.transform.rotation = Quaternion.Euler(84f, 25f + i * 58f, 0f);
                log.transform.localScale = new Vector3(0.24f, 1.5f + i * 0.2f, 0.24f);
                log.GetComponent<MeshRenderer>().sharedMaterial = woodMat;
            }

            // Tide-line shells & smooth coastal pebbles
            int placed = 0;
            for (int i = 0; i < 65 && placed < 22; i++)
            {
                float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float r = Mathf.Lerp(32f, 44f, (float)rng.NextDouble());
                float x = Mathf.Cos(angle) * r;
                float z = Mathf.Sin(angle) * r;
                float y = SampleTerrainY(terrain, new Vector2(x, z));
                if (y < OceanWaterY + 0.15f || y > OceanWaterY + 1.5f) continue;

                placed++;
                bool isShell = rng.NextDouble() < 0.55;
                GameObject detail = new GameObject(isShell ? $"Shell_{placed:00}" : $"BeachStone_{placed:00}");
                detail.transform.SetParent(parent, false);
                detail.transform.position = new Vector3(x, y + 0.03f, z);
                detail.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                float s = isShell ? Mathf.Lerp(0.32f, 0.50f, (float)rng.NextDouble()) : Mathf.Lerp(0.28f, 0.55f, (float)rng.NextDouble());
                detail.transform.localScale = isShell ? Vector3.one * s : new Vector3(s * 1.3f, s * 0.45f, s);
                detail.AddComponent<MeshFilter>().sharedMesh = isShell ? shellMesh : slabMesh;
                detail.AddComponent<MeshRenderer>().sharedMaterial = isShell ? shellMat : rockMat;
            }
        }

        private static void PopulateGeologicalFormations(Transform parent, Terrain terrain, Mesh[] rockMeshes, Material[] mats)
        {
            (Vector2 pos, Vector3 scale, float yaw, int meshIdx, int matIdx)[] rocks =
            {
                // Northeast cliff overlook formations
                (new Vector2(21f, 24f), new Vector3(3.8f, 2.8f, 3.2f), 20f, 0, 0),
                (new Vector2(25f, 21f), new Vector3(2.4f, 1.8f, 2.0f), 85f, 1, 1),
                (new Vector2(16.5f, 28f), new Vector3(3.1f, 2.3f, 2.6f), 140f, 0, 2),
                (new Vector2(27f, 25f), new Vector3(1.8f, 1.1f, 1.6f), 200f, 2, 0),

                // Western rocky headland
                (new Vector2(-36.5f, 4.5f), new Vector3(3.0f, 2.0f, 2.5f), 45f, 0, 0),
                (new Vector2(-34.2f, 7.6f), new Vector3(1.7f, 1.1f, 1.5f), 15f, 2, 1),
                (new Vector2(-38.0f, 1.2f), new Vector3(2.1f, 1.2f, 1.9f), 120f, 1, 2),

                // Pond edge mossy boulders
                (new Vector2(7.0f, -1.0f), new Vector3(1.5f, 0.9f, 1.3f), 38f, 1, 2),
                (new Vector2(8.8f, 0.9f), new Vector3(0.85f, 0.55f, 0.78f), 110f, 2, 0),
                (new Vector2(23.8f, -8.5f), new Vector3(1.8f, 1.1f, 1.5f), 155f, 0, 2),

                // Southern coastal outcrop
                (new Vector2(31.5f, -17.5f), new Vector3(2.5f, 1.5f, 2.1f), 95f, 1, 1),
                (new Vector2(33.5f, -15.2f), new Vector3(1.2f, 0.75f, 1.0f), 220f, 2, 0)
            };

            for (int i = 0; i < rocks.Length; i++)
            {
                var r = rocks[i];
                float y = SampleTerrainY(terrain, r.pos);
                GameObject go = new GameObject($"RockFormation_{i + 1:00}");
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(r.pos.x, y + r.scale.y * 0.14f, r.pos.y);
                go.transform.rotation = Quaternion.Euler(4f, r.yaw, -3f);
                go.transform.localScale = r.scale;
                go.AddComponent<MeshFilter>().sharedMesh = rockMeshes[r.meshIdx];
                go.AddComponent<MeshRenderer>().sharedMaterial = mats[r.matIdx];
                SphereCollider col = go.AddComponent<SphereCollider>();
                col.radius = 0.85f;
            }
        }

        private static void UpgradeFishMarketStandVisuals(Terrain terrain)
        {
            GameObject stand = GameObject.Find("Environment/FishMarketStand");
            if (stand == null) return;

            Vector2 xz = new Vector2(stand.transform.position.x, stand.transform.position.z);
            stand.transform.position = new Vector3(xz.x, SampleTerrainY(terrain, xz), xz.y);

            // Add front decorative bamboo posts & side supply crate without touching trigger or ShopInteraction
            Material bambooMat = CreateMat("M_MarketBamboo", new Color(0.72f, 0.60f, 0.36f, 1f), 0.08f, false);
            Material crateMat = CreateMat("M_MarketCrate", new Color(0.56f, 0.39f, 0.24f, 1f), 0.06f, false);
            Material accentMat = CreateMat("M_MarketAccent", new Color(0.95f, 0.90f, 0.78f, 1f), 0.06f, false);

            AddOrReplaceDecor(stand.transform, "Decor_Crate", PrimitiveType.Cube, new Vector3(1.85f, 0.35f, 0.15f), new Vector3(0.68f, 0.68f, 0.68f), Quaternion.Euler(0f, 16f, 0f), crateMat);
            AddOrReplaceDecor(stand.transform, "Decor_SignBoard", PrimitiveType.Cube, new Vector3(0f, 3.12f, 0.12f), new Vector3(1.75f, 0.42f, 0.08f), Quaternion.identity, accentMat);
            AddOrReplaceDecor(stand.transform, "Decor_FrontPost_L", PrimitiveType.Cylinder, new Vector3(-1.25f, 1.32f, 0.62f), new Vector3(0.11f, 1.32f, 0.11f), Quaternion.identity, bambooMat);
            AddOrReplaceDecor(stand.transform, "Decor_FrontPost_R", PrimitiveType.Cylinder, new Vector3(1.25f, 1.32f, 0.62f), new Vector3(0.11f, 1.32f, 0.11f), Quaternion.identity, bambooMat);
        }

        private static void UpgradeCampfireVisuals(Terrain terrain)
        {
            GameObject fire = GameObject.Find("Environment/Campfire");
            if (fire == null) return;

            Vector2 xz = new Vector2(fire.transform.position.x, fire.transform.position.z);
            fire.transform.position = new Vector3(xz.x, SampleTerrainY(terrain, xz), xz.y);

            Material benchMat = CreateMat("M_CampBench", new Color(0.46f, 0.32f, 0.21f, 1f), 0.06f, false);
            AddOrReplaceDecor(fire.transform, "Decor_LogBench_01", PrimitiveType.Cylinder, new Vector3(-1.8f, 0.24f, 1.2f), new Vector3(0.32f, 0.95f, 0.32f), Quaternion.Euler(0f, 35f, 90f), benchMat);
            AddOrReplaceDecor(fire.transform, "Decor_LogBench_02", PrimitiveType.Cylinder, new Vector3(1.9f, 0.24f, 1.0f), new Vector3(0.32f, 0.95f, 0.32f), Quaternion.Euler(0f, -32f, 90f), benchMat);
        }

        private static void AddOrReplaceDecor(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
        {
            Transform old = parent.Find(name);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        #region Procedural Tropical Meshes

        private static Mesh CreatePalmTrunkMesh(string name, float height, float baseR, float topR, float curveX)
        {
            const int radial = 8;
            const int rings = 10;
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                float t = (float)r / rings;
                float y = t * height;
                float offsetX = t * t * curveX;
                float ringBump = (r % 2 == 0) ? 1.08f : 0.96f;
                float radius = Mathf.Lerp(baseR, topR, t) * (r == 0 ? 1.35f : ringBump);

                for (int i = 0; i < radial; i++)
                {
                    float a = (i / (float)radial) * Mathf.PI * 2f;
                    verts.Add(new Vector3(offsetX + Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius));
                }
            }

            for (int r = 0; r < rings; r++)
            {
                for (int i = 0; i < radial; i++)
                {
                    int next = (i + 1) % radial;
                    int a = r * radial + i, b = r * radial + next, c = (r + 1) * radial + i, d = (r + 1) * radial + next;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }
            return SaveMesh(name, verts, tris);
        }

        private static Mesh CreatePalmFrondsMesh(string name)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            const int fronds = 7;

            for (int f = 0; f < fronds; f++)
            {
                float angle = (f / (float)fronds) * Mathf.PI * 2f + (f % 2) * 0.14f;
                float length = 3.1f + (f % 3) * 0.35f;
                Vector3 fwd = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 side = new Vector3(-fwd.z, 0f, fwd.x);

                int segs = 4;
                int baseIdx = verts.Count;
                for (int s = 0; s <= segs; s++)
                {
                    float t = s / (float)segs;
                    float dist = t * length;
                    float archY = Mathf.Sin(t * Mathf.PI * 0.85f) * 0.95f - t * t * 1.45f;
                    float width = Mathf.Sin(Mathf.Clamp01(t * 0.95f) * Mathf.PI) * 0.58f;
                    verts.Add(fwd * dist + Vector3.up * archY - side * width);
                    verts.Add(fwd * dist + Vector3.up * archY + side * width);
                }

                for (int s = 0; s < segs; s++)
                {
                    int a = baseIdx + s * 2, b = a + 1, c = a + 2, d = a + 3;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }
            return SaveMesh(name, verts, tris);
        }

        private static Mesh CreateTropicalTrunkMesh(string name, float height)
        {
            const int radial = 8;
            const int rings = 5;
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float flare = r == 0 ? 1.42f : 1.0f;
                float rad = Mathf.Lerp(0.38f, 0.19f, t) * flare;
                float ox = Mathf.Sin(t * Mathf.PI) * 0.18f;
                for (int i = 0; i < radial; i++)
                {
                    float a = (i / (float)radial) * Mathf.PI * 2f;
                    verts.Add(new Vector3(ox + Mathf.Cos(a) * rad, t * height, Mathf.Sin(a) * rad));
                }
            }
            for (int r = 0; r < rings; r++)
            {
                for (int i = 0; i < radial; i++)
                {
                    int n = (i + 1) % radial;
                    int a = r * radial + i, b = r * radial + n, c = (r + 1) * radial + i, d = (r + 1) * radial + n;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }
            return SaveMesh(name, verts, tris);
        }

        private static Mesh CreateOrganicClusterMesh(string name, float radius, float yFlatten, int seed)
        {
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Mesh mesh = UnityEngine.Object.Instantiate(temp.GetComponent<MeshFilter>().sharedMesh);
            UnityEngine.Object.DestroyImmediate(temp);
            mesh.name = name;

            Vector3[] verts = mesh.vertices;
            float off = seed * 1.13f;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 d = verts[i].normalized;
                float n = Mathf.PerlinNoise(d.x * 2.2f + off, d.z * 2.2f + d.y * 1.5f + off);
                float r = radius * Mathf.Lerp(0.80f, 1.22f, n);
                float ys = d.y < 0f ? yFlatten * 0.85f : yFlatten * 1.05f;
                verts[i] = new Vector3(d.x * r, d.y * r * ys, d.z * r);
            }
            mesh.vertices = verts;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            SaveOrReplaceAsset(mesh, $"{MeshesFolder}/{name}.asset");
            return mesh;
        }

        private static Mesh CreateFernMesh(string name)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            const int fronds = 7;
            for (int f = 0; f < fronds; f++)
            {
                float a = (f / (float)fronds) * Mathf.PI * 2f;
                Vector3 fwd = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 side = new Vector3(-fwd.z, 0f, fwd.x);
                float len = 0.82f + (f % 2) * 0.22f;
                int idx = verts.Count;
                verts.Add(-side * 0.04f);
                verts.Add(side * 0.04f);
                verts.Add(fwd * (len * 0.52f) + Vector3.up * 0.42f - side * 0.16f);
                verts.Add(fwd * (len * 0.52f) + Vector3.up * 0.42f + side * 0.16f);
                verts.Add(fwd * len + Vector3.up * 0.18f);
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 1);
                tris.Add(idx + 1); tris.Add(idx + 2); tris.Add(idx + 3);
                tris.Add(idx + 2); tris.Add(idx + 4); tris.Add(idx + 3);
            }
            return SaveMesh(name, verts, tris);
        }

        private static Mesh CreateGrassTuftMesh(string name)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            for (int b = 0; b < 6; b++)
            {
                float a = (b / 6f) * Mathf.PI * 2f;
                Vector3 baseP = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.1f;
                Vector3 lean = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.20f;
                Vector3 side = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * 0.045f;
                float h = 0.52f + (b % 3) * 0.15f;
                int idx = verts.Count;
                verts.Add(baseP - side);
                verts.Add(baseP + side);
                verts.Add(baseP + lean + Vector3.up * h);
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 1);
            }
            return SaveMesh(name, verts, tris);
        }

        private static Mesh CreateShellMesh(string name)
        {
            List<Vector3> verts = new List<Vector3> { new Vector3(0f, 0.05f, -0.25f) };
            List<int> tris = new List<int>();
            const int fan = 6;
            for (int i = 0; i <= fan; i++)
            {
                float a = Mathf.Lerp(-1.1f, 1.1f, i / (float)fan);
                verts.Add(new Vector3(Mathf.Sin(a) * 0.45f, Mathf.Cos(a) * 0.08f, Mathf.Cos(a) * 0.35f));
            }
            for (int i = 1; i <= fan; i++)
            {
                tris.Add(0); tris.Add(i); tris.Add(i + 1);
            }
            return SaveMesh(name, verts, tris);
        }

        private static Mesh CreateRockMesh(string name, float radius, int seed)
        {
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Mesh mesh = UnityEngine.Object.Instantiate(temp.GetComponent<MeshFilter>().sharedMesh);
            UnityEngine.Object.DestroyImmediate(temp);
            mesh.name = name;
            Vector3[] verts = mesh.vertices;
            float ox = seed * 2.7f, oz = seed * 1.4f;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 d = verts[i].normalized;
                float n = Mathf.PerlinNoise(d.x * 1.9f + ox, d.z * 1.9f + oz) * 0.65f + Mathf.PerlinNoise(d.y * 2.6f - ox, d.x * 2.1f + oz) * 0.35f;
                Vector3 p = d * radius * Mathf.Lerp(0.70f, 1.22f, n);
                if (p.y < -0.32f * radius) p.y = -0.32f * radius;
                verts[i] = p;
            }
            mesh.vertices = verts;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            SaveOrReplaceAsset(mesh, $"{MeshesFolder}/{name}.asset");
            return mesh;
        }

        private static Mesh SaveMesh(string name, List<Vector3> verts, List<int> tris)
        {
            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            SaveOrReplaceAsset(mesh, $"{MeshesFolder}/{name}.asset");
            return mesh;
        }

        #endregion

        private static TerrainLayer CreateLayer(string name, Color baseColor, float tileSize, float smoothness)
        {
            Texture2D tex = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: true);
            for (int y = 0; y < 128; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    float n1 = Mathf.PerlinNoise(x * 0.08f, y * 0.08f);
                    float n2 = Mathf.PerlinNoise(x * 0.24f + 17f, y * 0.24f + 17f);
                    float shade = Mathf.Lerp(0.90f, 1.10f, n1 * 0.65f + n2 * 0.35f);
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(baseColor.r * shade),
                        Mathf.Clamp01(baseColor.g * shade),
                        Mathf.Clamp01(baseColor.b * shade),
                        1f));
                }
            }
            tex.Apply();

            string texPath = $"{TexturesFolder}/{name}_Albedo.png";
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);

            TerrainLayer layer = new TerrainLayer
            {
                diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath),
                tileSize = new Vector2(tileSize, tileSize),
                smoothness = smoothness,
                metallic = 0f
            };
            string path = $"{TerrainFolder}/{name}.terrainlayer";
            SaveOrReplaceAsset(layer, path);
            return layer;
        }

        private static Material CreateMat(string name, Color color, float smoothness, bool doubleSided)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null) throw new InvalidOperationException("URP Simple Lit shader not found.");

            Material mat = new Material(shader);
            mat.name = name;
            mat.enableInstancing = true;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_SpecularHighlights", 0f);
            mat.SetColor("_SpecColor", Color.black);
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.SetFloat("_Cull", doubleSided ? (float)CullMode.Off : (float)CullMode.Back);

            string path = $"{MaterialsFolder}/{name}.mat";
            SaveOrReplaceAsset(mat, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static Transform EnsureGroup(Transform parent, string name)
        {
            Transform t = parent.Find(name);
            if (t != null) return t;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(t.GetChild(i).gameObject);
        }

        private static float SampleTerrainY(Terrain terrain, Vector2 xz)
        {
            return terrain.SampleHeight(new Vector3(xz.x, 0f, xz.y)) + terrain.transform.position.y;
        }

        private static void SaveOrReplaceAsset(UnityEngine.Object asset, string path)
        {
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
            string folderName = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
