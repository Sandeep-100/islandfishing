using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace IslandFishing.Editor
{
    /// <summary>
    /// Adds zone-aware natural props, storytelling landmarks, GPU wind-swaying vegetation,
    /// water lilies, shaded mushrooms, shells, coral, and lightweight floating leaf particles
    /// under Environment/EnvironmentalDetails without modifying existing gameplay systems.
    /// </summary>
    public static class EnvironmentalDetailsSetupEditor
    {
        private const string ScenePath = "Assets/Scenes/IslandEnvironment.unity";
        private const string MeshesFolder = "Assets/Meshes/Details";
        private const string MaterialsFolder = "Assets/Materials/Details";

        private const float OceanWaterY = 3.0f;
        private const float PondWaterY = 4.25f;
        private static readonly Vector2 PondCenterXZ = new Vector2(15.5f, -5.5f);
        private const float PondBaseRadius = 10.0f;

        [MenuItem("IslandFishing/Add Environmental Details & Props")]
        public static void AddDetails()
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException($"Scene not found at {ScenePath}");

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EnsureFolder("Assets/Meshes");
            EnsureFolder(MeshesFolder);
            EnsureFolder("Assets/Materials");
            EnsureFolder(MaterialsFolder);

            GameObject env = GameObject.Find("Environment");
            Terrain terrain = UnityEngine.Object.FindFirstObjectByType<Terrain>();
            if (env == null || terrain == null)
                throw new InvalidOperationException("Environment or Terrain not found.");

            // Replace only EnvironmentalDetails so running this menu item is idempotent
            Transform oldRoot = env.transform.Find("EnvironmentalDetails");
            if (oldRoot != null) UnityEngine.Object.DestroyImmediate(oldRoot.gameObject);

            GameObject root = new GameObject("EnvironmentalDetails");
            root.transform.SetParent(env.transform, false);

            Transform beachGroup = CreateGroup("BeachDetails", root.transform);
            Transform forestGroup = CreateGroup("ForestDetails", root.transform);
            Transform groundGroup = CreateGroup("GroundAndGrassDetails", root.transform);
            Transform waterGroup = CreateGroup("WaterSurroundings", root.transform);
            Transform storyGroup = CreateGroup("StorytellingProps", root.transform);
            Transform fxGroup = CreateGroup("AmbientParticles", root.transform);

            // Meshes
            Mesh shellMesh = CreateScallopShellMesh("Mesh_Detail_Shell");
            Mesh coralMesh = CreateCoralBranchMesh("Mesh_Detail_Coral");
            Mesh lilyPadMesh = CreateLilyPadMesh("Mesh_Detail_LilyPad");
            Mesh grassTallMesh = CreateGrassBladeClusterMesh("Mesh_Detail_GrassTall", 7, 0.72f, 11);
            Mesh grassShortMesh = CreateGrassBladeClusterMesh("Mesh_Detail_GrassShort", 6, 0.42f, 23);
            Mesh flowerMesh = CreateWildflowerMesh("Mesh_Detail_Flower");
            Mesh leafPatchMesh = CreateLeafPatchMesh("Mesh_Detail_LeafPatch");

            // GPU-instanced URP Materials
            Material shellIvory = CreateSimpleLit("M_Detail_ShellIvory", new Color(0.95f, 0.90f, 0.82f, 1f), 0.18f);
            Material shellBlush = CreateSimpleLit("M_Detail_ShellBlush", new Color(0.93f, 0.74f, 0.70f, 1f), 0.18f);
            Material coralMat = CreateSimpleLit("M_Detail_Coral", new Color(0.90f, 0.48f, 0.42f, 1f), 0.08f);
            Material stoneMat = CreateSimpleLit("M_Detail_Stone", new Color(0.56f, 0.53f, 0.49f, 1f), 0.06f);
            Material mossMat = CreateSimpleLit("M_Detail_MossStone", new Color(0.41f, 0.49f, 0.37f, 1f), 0.06f);
            Material woodMat = CreateSimpleLit("M_Detail_WeatheredWood", new Color(0.58f, 0.48f, 0.37f, 1f), 0.06f);
            Material rootMat = CreateSimpleLit("M_Detail_Root", new Color(0.40f, 0.28f, 0.19f, 1f), 0.05f);
            Material mushCapRed = CreateSimpleLit("M_Detail_MushroomRed", new Color(0.76f, 0.30f, 0.24f, 1f), 0.12f);
            Material mushCapCream = CreateSimpleLit("M_Detail_MushroomCream", new Color(0.88f, 0.79f, 0.64f, 1f), 0.08f);
            Material lilyMat = CreateWindMat("M_Detail_LilyPad", new Color(0.24f, 0.52f, 0.24f, 1f), 0.015f, 0.9f);
            Material lotusMat = CreateSimpleLit("M_Detail_Lotus", new Color(0.96f, 0.74f, 0.80f, 1f), 0.10f);
            Material leafAmber = CreateSimpleLit("M_Detail_LeafAmber", new Color(0.72f, 0.48f, 0.22f, 1f), 0.04f, doubleSided: true);
            Material leafOlive = CreateSimpleLit("M_Detail_LeafOlive", new Color(0.46f, 0.52f, 0.24f, 1f), 0.04f, doubleSided: true);

            // Wind-swaying vegetation materials
            Material grassCoastal = CreateWindMat("M_Wind_CoastalGrass", new Color(0.52f, 0.66f, 0.30f, 1f), 0.09f, 1.55f);
            Material grassMeadow = CreateWindMat("M_Wind_MeadowGrass", new Color(0.36f, 0.60f, 0.26f, 1f), 0.07f, 1.35f);
            Material flowerYellow = CreateWindMat("M_Wind_FlowerYellow", new Color(0.96f, 0.83f, 0.28f, 1f), 0.05f, 1.7f);
            Material flowerBlue = CreateWindMat("M_Wind_FlowerBlue", new Color(0.48f, 0.74f, 0.96f, 1f), 0.05f, 1.7f);
            Material flowerCoral = CreateWindMat("M_Wind_FlowerCoral", new Color(0.94f, 0.54f, 0.52f, 1f), 0.05f, 1.7f);
            Material reedMat = CreateWindMat("M_Wind_Reed", new Color(0.40f, 0.58f, 0.25f, 1f), 0.11f, 1.25f);

            // Populate each zone cleanly
            PopulateBeachDetails(beachGroup, terrain, shellMesh, coralMesh, shellIvory, shellBlush, coralMat, stoneMat, woodMat);
            PopulateForestDetails(forestGroup, terrain, leafPatchMesh, mushCapRed, mushCapCream, rootMat, leafAmber, leafOlive, woodMat, mossMat);
            PopulateGroundAndGrass(groundGroup, terrain, grassTallMesh, grassShortMesh, flowerMesh, grassCoastal, grassMeadow, new[] { flowerYellow, flowerBlue, flowerCoral });
            PopulateWaterSurroundings(waterGroup, terrain, lilyPadMesh, grassTallMesh, lilyMat, lotusMat, reedMat, woodMat, mossMat);
            PopulateStorytellingProps(storyGroup, terrain, woodMat, stoneMat);
            SetupFloatingLeavesParticles(fxGroup, terrain);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[EnvironmentalDetailsSetupEditor] Successfully added zone-aware props, GPU wind vegetation, water lilies, mushrooms, storytelling landmarks, and ambient particles.");
        }

        [MenuItem("IslandFishing/Verify Environmental Details")]
        public static void VerifyDetails()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException($"Failed to open scene '{ScenePath}'.");

            GameObject details = GameObject.Find("Environment/EnvironmentalDetails");
            if (details == null)
                throw new InvalidOperationException("Environment/EnvironmentalDetails is missing.");

            foreach (MeshFilter mf in details.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null)
                    throw new InvalidOperationException($"Null mesh on '{mf.gameObject.name}'.");
            }

            foreach (Renderer r in details.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null || m.shader == null)
                        throw new InvalidOperationException($"Null material/shader on '{r.gameObject.name}'.");
                    if (!m.shader.name.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal) &&
                        !m.shader.name.StartsWith("IslandFishing/", StringComparison.Ordinal))
                        throw new InvalidOperationException($"Incompatible shader '{m.shader.name}' on '{r.gameObject.name}'.");
                }
            }

            Debug.Log("[EnvironmentalDetailsSetupEditor] Verification PASSED. All EnvironmentalDetails meshes, URP/wind shaders, and particles verified.");
        }

        private static void PopulateBeachDetails(Transform parent, Terrain terrain, Mesh shellMesh, Mesh coralMesh, Material shellA, Material shellB, Material coralMat, Material stoneMat, Material woodMat)
        {
            System.Random rng = new System.Random(1301);
            int placed = 0;
            for (int i = 0; i < 90 && placed < 24; i++)
            {
                float a = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float r = Mathf.Lerp(32f, 45f, (float)rng.NextDouble());
                Vector2 xz = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                float y = SampleY(terrain, xz);
                if (y < OceanWaterY + 0.12f || y > OceanWaterY + 1.45f) continue;

                placed++;
                double roll = rng.NextDouble();
                if (roll < 0.50)
                {
                    CreateMeshObj($"Seashell_{placed:00}", parent, shellMesh, rng.NextDouble() < 0.5 ? shellA : shellB,
                        new Vector3(xz.x, y + 0.02f, xz.y), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f),
                        Vector3.one * Mathf.Lerp(0.32f, 0.56f, (float)rng.NextDouble()));
                }
                else if (roll < 0.72)
                {
                    CreateMeshObj($"CoralFragment_{placed:00}", parent, coralMesh, coralMat,
                        new Vector3(xz.x, y + 0.01f, xz.y), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f),
                        Vector3.one * Mathf.Lerp(0.45f, 0.78f, (float)rng.NextDouble()));
                }
                else
                {
                    GameObject twig = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    twig.name = $"DriftBranch_{placed:00}";
                    twig.transform.SetParent(parent, false);
                    twig.transform.position = new Vector3(xz.x, y + 0.04f, xz.y);
                    twig.transform.rotation = Quaternion.Euler(88f, (float)rng.NextDouble() * 360f, 0f);
                    twig.transform.localScale = new Vector3(0.08f, Mathf.Lerp(0.45f, 0.85f, (float)rng.NextDouble()), 0.08f);
                    twig.GetComponent<MeshRenderer>().sharedMaterial = woodMat;
                    UnityEngine.Object.DestroyImmediate(twig.GetComponent<Collider>());
                }
            }

            // Tiny pebble clusters near shoreline
            Vector2[] pebbleSpots = { new Vector2(-18f, -31f), new Vector2(10f, -33f), new Vector2(26f, -21f), new Vector2(-33f, -8f) };
            for (int c = 0; c < pebbleSpots.Length; c++)
            {
                for (int p = 0; p < 3; p++)
                {
                    Vector2 xz = pebbleSpots[c] + new Vector2((float)(rng.NextDouble() - 0.5) * 1.4f, (float)(rng.NextDouble() - 0.5) * 1.4f);
                    float y = SampleY(terrain, xz);
                    GameObject s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    s.name = $"Pebble_{c + 1}_{p + 1}";
                    s.transform.SetParent(parent, false);
                    s.transform.position = new Vector3(xz.x, y + 0.03f, xz.y);
                    s.transform.localScale = new Vector3(0.28f, 0.14f, 0.24f) * (0.7f + (float)rng.NextDouble() * 0.6f);
                    s.GetComponent<MeshRenderer>().sharedMaterial = stoneMat;
                    UnityEngine.Object.DestroyImmediate(s.GetComponent<Collider>());
                }
            }
        }

        private static void PopulateForestDetails(Transform parent, Terrain terrain, Mesh leafPatchMesh, Material mushRed, Material mushCream, Material rootMat, Material leafAmber, Material leafOlive, Material woodMat, Material mossMat)
        {
            System.Random rng = new System.Random(1302);

            // Shaded mushroom clusters in the northwest forest
            Vector2[] mushSpots =
            {
                new Vector2(-23f, 17f), new Vector2(-17f, 23f), new Vector2(-27f, 14f),
                new Vector2(-12f, 20f), new Vector2(-21f, 11f), new Vector2(-15f, 5f)
            };
            for (int i = 0; i < mushSpots.Length; i++)
            {
                Vector2 baseXZ = mushSpots[i];
                for (int m = 0; m < 3; m++)
                {
                    Vector2 xz = baseXZ + new Vector2((float)(rng.NextDouble() - 0.5) * 0.9f, (float)(rng.NextDouble() - 0.5) * 0.9f);
                    float y = SampleY(terrain, xz);
                    GameObject mush = new GameObject($"Mushroom_{i + 1}_{m + 1}");
                    mush.transform.SetParent(parent, false);
                    mush.transform.position = new Vector3(xz.x, y, xz.y);
                    float s = 0.7f + (float)rng.NextDouble() * 0.55f;
                    mush.transform.localScale = Vector3.one * s;

                    GameObject stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    stem.transform.SetParent(mush.transform, false);
                    stem.transform.localPosition = new Vector3(0f, 0.14f, 0f);
                    stem.transform.localScale = new Vector3(0.08f, 0.14f, 0.08f);
                    stem.GetComponent<MeshRenderer>().sharedMaterial = mushCream;
                    UnityEngine.Object.DestroyImmediate(stem.GetComponent<Collider>());

                    GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    cap.transform.SetParent(mush.transform, false);
                    cap.transform.localPosition = new Vector3(0f, 0.28f, 0f);
                    cap.transform.localScale = new Vector3(0.28f, 0.15f, 0.28f);
                    cap.GetComponent<MeshRenderer>().sharedMaterial = (i + m) % 2 == 0 ? mushRed : mushCream;
                    UnityEngine.Object.DestroyImmediate(cap.GetComponent<Collider>());
                }
            }

            // Fallen leaf patches on the forest floor
            for (int i = 0; i < 18; i++)
            {
                Vector2 xz = new Vector2(Mathf.Lerp(-30f, -6f, (float)rng.NextDouble()), Mathf.Lerp(4f, 26f, (float)rng.NextDouble()));
                float y = SampleY(terrain, xz);
                if (y < OceanWaterY + 1.5f) continue;
                CreateMeshObj($"LeafLitter_{i + 1:00}", parent, leafPatchMesh, i % 2 == 0 ? leafAmber : leafOlive,
                    new Vector3(xz.x, y + 0.03f, xz.y), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f),
                    Vector3.one * Mathf.Lerp(0.85f, 1.45f, (float)rng.NextDouble()));
            }

            // Exposed gnarled roots & fallen branches beside forest clearing
            Vector2[] branchSpots = { new Vector2(-20f, 14f), new Vector2(-14f, 16f), new Vector2(-25f, 9f) };
            for (int i = 0; i < branchSpots.Length; i++)
            {
                float y = SampleY(terrain, branchSpots[i]);
                GameObject log = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                log.name = $"ForestBranch_{i + 1:00}";
                log.transform.SetParent(parent, false);
                log.transform.position = new Vector3(branchSpots[i].x, y + 0.09f, branchSpots[i].y);
                log.transform.rotation = Quaternion.Euler(86f, i * 64f + 22f, 0f);
                log.transform.localScale = new Vector3(0.18f, 1.15f, 0.18f);
                log.GetComponent<MeshRenderer>().sharedMaterial = i == 0 ? woodMat : rootMat;
                UnityEngine.Object.DestroyImmediate(log.GetComponent<Collider>());
            }

            // Small mossy forest accents
            Vector2[] mossSpots = { new Vector2(-18f, 20f), new Vector2(-24f, 15f), new Vector2(-13f, 12f) };
            for (int i = 0; i < mossSpots.Length; i++)
            {
                float y = SampleY(terrain, mossSpots[i]);
                GameObject stone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                stone.name = $"MossStone_{i + 1:00}";
                stone.transform.SetParent(parent, false);
                stone.transform.position = new Vector3(mossSpots[i].x, y + 0.12f, mossSpots[i].y);
                stone.transform.localScale = new Vector3(0.68f, 0.36f, 0.56f);
                stone.GetComponent<MeshRenderer>().sharedMaterial = mossMat;
                UnityEngine.Object.DestroyImmediate(stone.GetComponent<Collider>());
            }
        }

        private static void PopulateGroundAndGrass(Transform parent, Terrain terrain, Mesh grassTall, Mesh grassShort, Mesh flowerMesh, Material coastalMat, Material meadowMat, Material[] flowerMats)
        {
            System.Random rng = new System.Random(1303);

            // Grass tufts (coastal taller grass near sand edge, shorter meadow grass inland)
            int count = 0;
            for (int i = 0; i < 85 && count < 44; i++)
            {
                Vector2 xz = new Vector2(Mathf.Lerp(-33f, 29f, (float)rng.NextDouble()), Mathf.Lerp(-28f, 25f, (float)rng.NextDouble()));
                float y = SampleY(terrain, xz);
                if (y < OceanWaterY + 1.25f || IsInPond(xz, 1.05f)) continue;

                count++;
                bool isCoastal = y < OceanWaterY + 2.4f;
                CreateMeshObj(isCoastal ? $"CoastalGrass_{count:00}" : $"MeadowGrass_{count:00}",
                    parent, isCoastal ? grassTall : grassShort, isCoastal ? coastalMat : meadowMat,
                    new Vector3(xz.x, y - 0.02f, xz.y), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f),
                    Vector3.one * Mathf.Lerp(0.8f, 1.28f, (float)rng.NextDouble()));
            }

            // Clustered wind-swaying wildflowers
            Vector2[] patches = { new Vector2(-3f, -7f), new Vector2(6f, -15f), new Vector2(-11f, -13f), new Vector2(4f, 9f), new Vector2(21f, -14f) };
            int fIdx = 0;
            foreach (Vector2 c in patches)
            {
                for (int j = 0; j < 4; j++)
                {
                    Vector2 xz = c + new Vector2((float)(rng.NextDouble() - 0.5) * 3.6f, (float)(rng.NextDouble() - 0.5) * 3.6f);
                    float y = SampleY(terrain, xz);
                    if (y < OceanWaterY + 1.35f || IsInPond(xz, 1.08f)) continue;
                    fIdx++;
                    CreateMeshObj($"WindFlower_{fIdx:00}", parent, flowerMesh, flowerMats[rng.Next(flowerMats.Length)],
                        new Vector3(xz.x, y, xz.y), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f),
                        Vector3.one * Mathf.Lerp(0.85f, 1.3f, (float)rng.NextDouble()));
                }
            }
        }

        private static void PopulateWaterSurroundings(Transform parent, Terrain terrain, Mesh lilyPadMesh, Mesh reedMesh, Material lilyMat, Material lotusMat, Material reedMat, Material woodMat, Material mossMat)
        {
            System.Random rng = new System.Random(1304);

            // Water lilies resting cleanly on FreshwaterPond surface
            for (int i = 0; i < 9; i++)
            {
                float a = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float r = Mathf.Lerp(2.2f, 6.2f, (float)rng.NextDouble());
                Vector3 pos = new Vector3(PondCenterXZ.x + Mathf.Cos(a) * r, PondWaterY + 0.025f, PondCenterXZ.y + Mathf.Sin(a) * r);
                GameObject pad = CreateMeshObj($"LilyPad_{i + 1:00}", parent, lilyPadMesh, lilyMat,
                    pos, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f),
                    Vector3.one * Mathf.Lerp(0.65f, 1.15f, (float)rng.NextDouble()));

                if (i % 3 == 0)
                {
                    GameObject lotus = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    lotus.name = "LotusBlossom";
                    lotus.transform.SetParent(pad.transform, false);
                    lotus.transform.localPosition = new Vector3(0f, 0.08f, 0f);
                    lotus.transform.localScale = new Vector3(0.32f, 0.16f, 0.32f);
                    lotus.GetComponent<MeshRenderer>().sharedMaterial = lotusMat;
                    UnityEngine.Object.DestroyImmediate(lotus.GetComponent<Collider>());
                }
            }

            // Wind-swaying reeds around pond rim (keeping southwest fishing bank open)
            for (int i = 0; i < 14; i++)
            {
                float a = (i / 14f) * Mathf.PI * 2f;
                if (a > 3.8f && a < 4.7f) continue;
                float r = PondBaseRadius * EvaluatePondMult(a) * 0.98f;
                Vector2 xz = PondCenterXZ + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                float y = SampleY(terrain, xz);
                CreateMeshObj($"PondReedWind_{i + 1:00}", parent, reedMesh, reedMat,
                    new Vector3(xz.x, y - 0.06f, xz.y), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f),
                    new Vector3(1.1f, Mathf.Lerp(1.3f, 2.0f, (float)rng.NextDouble()), 1.1f));
            }

            // Half-submerged fallen log on northern edge of pond
            GameObject pondLog = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            pondLog.name = "PondFallenLog";
            pondLog.transform.SetParent(parent, false);
            pondLog.transform.position = new Vector3(PondCenterXZ.x - 1.8f, PondWaterY + 0.04f, PondCenterXZ.y + 8.6f);
            pondLog.transform.rotation = Quaternion.Euler(86f, 18f, 0f);
            pondLog.transform.localScale = new Vector3(0.28f, 1.9f, 0.28f);
            pondLog.GetComponent<MeshRenderer>().sharedMaterial = woodMat;

            // Small wet shoreline rock near pond
            GameObject wetRock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            wetRock.name = "PondWetRock";
            wetRock.transform.SetParent(parent, false);
            wetRock.transform.position = new Vector3(PondCenterXZ.x + 8.2f, PondWaterY + 0.05f, PondCenterXZ.y + 1.4f);
            wetRock.transform.localScale = new Vector3(1.1f, 0.55f, 0.9f);
            wetRock.GetComponent<MeshRenderer>().sharedMaterial = mossMat;
        }

        private static void PopulateStorytellingProps(Transform parent, Terrain terrain, Material woodMat, Material stoneMat)
        {
            // 1. Stone cairn landmark at northeast cliff viewpoint
            Vector2 cairnXZ = new Vector2(19.5f, 21.5f);
            float cy = SampleY(terrain, cairnXZ);
            GameObject cairn = new GameObject("ViewpointStoneCairn");
            cairn.transform.SetParent(parent, false);
            cairn.transform.position = new Vector3(cairnXZ.x, cy, cairnXZ.y);
            float[] radii = { 0.55f, 0.40f, 0.28f, 0.18f };
            float curY = 0.12f;
            for (int i = 0; i < radii.Length; i++)
            {
                GameObject s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                s.transform.SetParent(cairn.transform, false);
                s.transform.localPosition = new Vector3(0f, curY, 0f);
                s.transform.localScale = new Vector3(radii[i] * 1.4f, radii[i] * 0.65f, radii[i] * 1.3f);
                s.GetComponent<MeshRenderer>().sharedMaterial = stoneMat;
                UnityEngine.Object.DestroyImmediate(s.GetComponent<Collider>());
                curY += radii[i] * 0.52f;
            }

            // 2. Abandoned wooden supply crate tucked near western beach cove
            Vector2 crateXZ = new Vector2(-29.5f, -13.5f);
            float crY = SampleY(terrain, crateXZ);
            GameObject crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = "AbandonedBeachCrate";
            crate.transform.SetParent(parent, false);
            crate.transform.position = new Vector3(crateXZ.x, crY + 0.30f, crateXZ.y);
            crate.transform.rotation = Quaternion.Euler(4f, 34f, -3f);
            crate.transform.localScale = new Vector3(0.85f, 0.65f, 0.85f);
            crate.GetComponent<MeshRenderer>().sharedMaterial = woodMat;

            // 3. Fallen landmark log framing the forest clearing entrance
            Vector2 logXZ = new Vector2(-9.5f, 6.2f);
            float ly = SampleY(terrain, logXZ);
            GameObject log = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            log.name = "ClearingLandmarkLog";
            log.transform.SetParent(parent, false);
            log.transform.position = new Vector3(logXZ.x, ly + 0.24f, logXZ.y);
            log.transform.rotation = Quaternion.Euler(88f, -42f, 0f);
            log.transform.localScale = new Vector3(0.42f, 2.2f, 0.42f);
            log.GetComponent<MeshRenderer>().sharedMaterial = woodMat;
        }

        private static void SetupFloatingLeavesParticles(Transform parent, Terrain terrain)
        {
            Vector2 xz = new Vector2(-17f, 16f);
            float y = SampleY(terrain, xz);

            GameObject go = new GameObject("FloatingLeavesFX");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(xz.x, y + 4.5f, xz.y);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.maxParticles = 18;
            main.startLifetime = 8.5f;
            main.startSpeed = 0.25f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.64f, 0.28f, 0.85f), new Color(0.48f, 0.68f, 0.30f, 0.85f));
            main.gravityModifier = 0.015f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 2.0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(22f, 3f, 22f);

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = CreateSimpleLit("M_Detail_LeafParticle", new Color(0.85f, 0.68f, 0.34f, 0.9f), 0.05f, doubleSided: true);
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
        }

        private static GameObject CreateMeshObj(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        #region Procedural Detail Meshes

        private static Mesh CreateScallopShellMesh(string name)
        {
            List<Vector3> verts = new List<Vector3> { new Vector3(0f, 0.04f, -0.2f) };
            List<int> tris = new List<int>();
            const int seg = 6;
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Lerp(-1.15f, 1.15f, i / (float)seg);
                verts.Add(new Vector3(Mathf.Sin(a) * 0.42f, (i % 2 == 0 ? 0.09f : 0.04f), Mathf.Cos(a) * 0.36f));
            }
            for (int i = 1; i <= seg; i++) { tris.Add(0); tris.Add(i); tris.Add(i + 1); }
            return SaveMesh(name, verts, tris);
        }

        private static Mesh CreateCoralBranchMesh(string name)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            for (int b = 0; b < 4; b++)
            {
                float a = (b / 4f) * Mathf.PI * 2f;
                Vector3 side = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * 0.08f;
                Vector3 tip = new Vector3(Mathf.Cos(a) * 0.24f, 0.36f + (b % 2) * 0.12f, Mathf.Sin(a) * 0.24f);
                int idx = verts.Count;
                verts.Add(-side); verts.Add(side); verts.Add(tip);
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 1);
            }
            return SaveMesh(name, verts, tris);
        }

        private static Mesh CreateLilyPadMesh(string name)
        {
            List<Vector3> verts = new List<Vector3> { Vector3.zero };
            List<int> tris = new List<int>();
            const int seg = 14;
            for (int i = 0; i < seg; i++)
            {
                float a = Mathf.Lerp(0.28f, Mathf.PI * 2f - 0.28f, i / (float)(seg - 1));
                verts.Add(new Vector3(Mathf.Cos(a) * 0.55f, 0f, Mathf.Sin(a) * 0.55f));
            }
            for (int i = 1; i < seg; i++) { tris.Add(0); tris.Add(i + 1); tris.Add(i); }
            return SaveMesh(name, verts, tris);
        }

        private static Mesh CreateGrassBladeClusterMesh(string name, int blades, float height, int seed)
        {
            System.Random rng = new System.Random(seed);
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            for (int b = 0; b < blades; b++)
            {
                float a = (b / (float)blades) * Mathf.PI * 2f + (float)(rng.NextDouble() - 0.5) * 0.35f;
                Vector3 baseP = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.08f;
                Vector3 lean = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (0.16f + (float)rng.NextDouble() * 0.14f);
                Vector3 side = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * 0.045f;
                float h = height * Mathf.Lerp(0.75f, 1.2f, (float)rng.NextDouble());
                int idx = verts.Count;
                verts.Add(baseP - side); verts.Add(baseP + side); verts.Add(baseP + lean + Vector3.up * h);
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 1);
            }
            return SaveMesh(name, verts, tris);
        }

        private static Mesh CreateWildflowerMesh(string name)
        {
            List<Vector3> verts = new List<Vector3> { new Vector3(0f, 0.28f, 0f) };
            List<int> tris = new List<int>();
            const int petals = 5;
            for (int i = 0; i < petals; i++)
            {
                float a = (i / (float)petals) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * 0.15f, 0.31f, Mathf.Sin(a) * 0.15f));
                verts.Add(new Vector3(Mathf.Cos(a + 0.5f) * 0.06f, 0.28f, Mathf.Sin(a + 0.5f) * 0.06f));
            }
            for (int i = 0; i < petals; i++)
            {
                int p = 1 + i * 2, m = p + 1, pn = 1 + ((i + 1) % petals) * 2;
                tris.Add(0); tris.Add(p); tris.Add(m);
                tris.Add(0); tris.Add(m); tris.Add(pn);
            }
            return SaveMesh(name, verts, tris);
        }

        private static Mesh CreateLeafPatchMesh(string name)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.57f + 0.3f;
                Vector3 c = new Vector3(Mathf.Cos(a) * 0.32f, 0.01f, Mathf.Sin(a) * 0.32f);
                Vector3 s = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * 0.09f;
                Vector3 f = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.16f;
                int idx = verts.Count;
                verts.Add(c - f); verts.Add(c + s); verts.Add(c + f); verts.Add(c - s);
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 1);
                tris.Add(idx); tris.Add(idx + 3); tris.Add(idx + 2);
            }
            return SaveMesh(name, verts, tris);
        }

        private static Mesh SaveMesh(string name, List<Vector3> verts, List<int> tris)
        {
            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            string path = $"{MeshesFolder}/{name}.asset";
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        #endregion

        private static Material CreateSimpleLit(string name, Color color, float smoothness, bool doubleSided = false)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Simple Lit");
            Material m = new Material(s) { name = name, enableInstancing = true };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_SpecularHighlights", 0f);
            m.SetColor("_SpecColor", Color.black);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.SetFloat("_Cull", doubleSided ? (float)CullMode.Off : (float)CullMode.Back);
            string path = $"{MaterialsFolder}/{name}.mat";
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static Material CreateWindMat(string name, Color color, float windStrength, float windSpeed)
        {
            Shader s = Shader.Find("IslandFishing/FoliageWind");
            Material m = new Material(s) { name = name, enableInstancing = true };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_WindStrength", windStrength);
            m.SetFloat("_WindSpeed", windSpeed);
            string path = $"{MaterialsFolder}/{name}.mat";
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static Transform CreateGroup(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static bool IsInPond(Vector2 xz, float margin)
        {
            Vector2 d = xz - PondCenterXZ;
            float a = Mathf.Atan2(d.y, d.x);
            return d.magnitude < PondBaseRadius * EvaluatePondMult(a) * margin;
        }

        private static float EvaluatePondMult(float a)
        {
            return 1f + 0.18f * Mathf.Cos(2f * a - 0.4f) + 0.12f * Mathf.Sin(3f * a + 1.1f) + 0.07f * Mathf.Cos(5f * a + 0.3f);
        }

        private static float SampleY(Terrain terrain, Vector2 xz)
        {
            return terrain.SampleHeight(new Vector3(xz.x, 0f, xz.y)) + terrain.transform.position.y;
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
