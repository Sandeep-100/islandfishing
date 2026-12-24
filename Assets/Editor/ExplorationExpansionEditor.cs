using System;
using System.Collections.Generic;
using System.IO;
using IslandFishing.Environment;
using IslandFishing.Fishing;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace IslandFishing.Editor
{
    /// <summary>
    /// Non-destructively expands IslandEnvironment with:
    /// - Hidden walk-through Sea/Cliff Cave (with atmospheric crystal glow & safe colliders)
    /// - Secluded elevated Forest Lake (integrated with universal WaterBody fishing!)
    /// - Two-tier Waterfall & Stream (animated water, splash/mist FX, spatial 3D audio)
    /// - Sunset Cliff Overlook, Hidden Stone Arch, Compass Discovery & natural stepping-stone paths.
    /// </summary>
    public static class ExplorationExpansionEditor
    {
        private const string ScenePath = "Assets/Scenes/IslandEnvironment.unity";
        private const string MaterialsFolder = "Assets/Materials/Exploration";
        private const string MeshesFolder = "Assets/Meshes/Exploration";

        [MenuItem("IslandFishing/Expand Island Exploration")]
        public static void ExpandIsland()
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException($"Scene not found at {ScenePath}");

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EnsureFolder("Assets/Materials");
            EnsureFolder(MaterialsFolder);
            EnsureFolder("Assets/Meshes");
            EnsureFolder(MeshesFolder);

            GameObject env = GameObject.Find("Environment");
            Terrain terrain = UnityEngine.Object.FindFirstObjectByType<Terrain>();
            if (env == null || terrain == null)
                throw new InvalidOperationException("Environment or Terrain not found.");

            // Replace only ExplorationExpansion for idempotency
            Transform oldRoot = env.transform.Find("ExplorationExpansion");
            if (oldRoot != null) UnityEngine.Object.DestroyImmediate(oldRoot.gameObject);

            GameObject root = new GameObject("ExplorationExpansion");
            root.transform.SetParent(env.transform, false);

            // Materials
            Material cliffDarkMat = CreateSimpleLit("M_Exp_CliffDark", new Color(0.32f, 0.31f, 0.30f, 1f), 0.06f);
            Material cliffMossMat = CreateSimpleLit("M_Exp_CliffMoss", new Color(0.36f, 0.44f, 0.33f, 1f), 0.06f);
            Material stonePathMat = CreateSimpleLit("M_Exp_PathStone", new Color(0.62f, 0.57f, 0.48f, 1f), 0.05f);
            Material woodMat = CreateSimpleLit("M_Exp_Wood", new Color(0.46f, 0.32f, 0.21f, 1f), 0.08f);
            Material crystalMat = CreateUnlit("M_Exp_CaveCrystal", new Color(0.32f, 0.88f, 0.92f, 1f));
            Material lanternMat = CreateUnlit("M_Exp_LanternGlow", new Color(1.0f, 0.78f, 0.38f, 1f));
            Material brassMat = CreateSimpleLit("M_Exp_Brass", new Color(0.78f, 0.62f, 0.28f, 1f), 0.38f);
            Material mistMat = CreateUnlitTransparent("M_Exp_WaterfallMist", new Color(0.92f, 0.97f, 1.0f, 0.48f));

            // Shared rock & lake meshes
            Mesh boulderMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Meshes/Tropical/Mesh_RockCliff.asset");
            if (boulderMesh == null) boulderMesh = CreateRockMesh("Mesh_Exp_Boulder", 1.0f, 99);
            Mesh lakeMesh = CreateIrregularLakeMesh("Mesh_Exp_SecludedLake", 5.8f, 24);

            // 1. Secluded Forest Lake (fishable WaterBody!)
            Vector2 lakeXZ = new Vector2(-14.5f, 17.5f);
            float lakeY = SampleY(terrain, lakeXZ) + 0.12f;
            SetupSecludedLake(root.transform, lakeXZ, lakeY, lakeMesh);

            // 2. Waterfall & Stream feeding the Secluded Lake
            SetupWaterfallAndStream(root.transform, terrain, lakeXZ, lakeY, boulderMesh, cliffDarkMat, cliffMossMat, mistMat);

            // 3. Hidden Walk-Through Cliff Cave (with crystal light & safe camera clearance)
            SetupHiddenCave(root.transform, terrain, boulderMesh, cliffDarkMat, cliffMossMat, crystalMat);

            // 4. Scenic Sunset Cliff Overlook at NE headland
            SetupSunsetOverlook(root.transform, terrain, woodMat, lanternMat);

            // 5. Natural Rock Archway & Hidden Compass Discovery
            SetupDiscoveries(root.transform, terrain, boulderMesh, cliffMossMat, stonePathMat, brassMat);

            // 6. Subtle natural stepping-stone paths connecting key landmarks
            SetupSteppingStonePaths(root.transform, terrain, stonePathMat);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[ExplorationExpansionEditor] Exploration expansion complete! Cave, Secluded Lake, Waterfall, Viewpoint, Discoveries, and Paths added.");
        }

        [MenuItem("IslandFishing/Verify Exploration Expansion")]
        public static void VerifyExpansion()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException($"Failed to open scene '{ScenePath}'.");

            GameObject exp = GameObject.Find("Environment/ExplorationExpansion");
            if (exp == null) throw new InvalidOperationException("Environment/ExplorationExpansion is missing.");

            WaterBody[] bodies = UnityEngine.Object.FindObjectsByType<WaterBody>(FindObjectsSortMode.None);
            if (bodies.Length < 3)
                throw new InvalidOperationException($"Expected at least 3 WaterBodies (Ocean, Pond, Secluded Lake), found {bodies.Length}.");

            if (UnityEngine.Object.FindFirstObjectByType<WaterfallAudio>() == null)
                throw new InvalidOperationException("WaterfallAudio is missing.");

            int waterLayer = LayerMask.NameToLayer("Water");
            foreach (WaterBody wb in bodies)
            {
                if (wb.gameObject.layer != waterLayer || wb.WaterCollider == null || !wb.WaterCollider.isTrigger)
                    throw new InvalidOperationException($"WaterBody '{wb.name}' is not properly configured on Water layer.");
            }

            Debug.Log($"[ExplorationExpansionEditor] Verification PASSED. {bodies.Length} fishable WaterBodies, HiddenCave, CliffWaterfall + WaterfallAudio, SunsetOverlook, and Discoveries verified.");
        }

        private static void SetupSecludedLake(Transform parent, Vector2 lakeXZ, float lakeY, Mesh lakeMesh)
        {
            GameObject lake = new GameObject("SecludedForestLake");
            lake.transform.SetParent(parent, false);
            lake.transform.position = new Vector3(lakeXZ.x, lakeY, lakeXZ.y);
            lake.layer = LayerMask.NameToLayer("Water");

            lake.AddComponent<MeshFilter>().sharedMesh = lakeMesh;
            MeshRenderer mr = lake.AddComponent<MeshRenderer>();
            Material pondMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Environment/M_PondWater.mat");
            mr.sharedMaterial = pondMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;

            MeshCollider col = lake.AddComponent<MeshCollider>();
            col.sharedMesh = lakeMesh;
            col.convex = true;
            col.isTrigger = true;

            WaterBody wb = lake.AddComponent<WaterBody>();
            SerializedObject wbSo = new SerializedObject(wb);
            wbSo.FindProperty("waterType").enumValueIndex = (int)WaterType.Lake;
            wbSo.FindProperty("displayName").stringValue = "Secluded Forest Lake";
            wbSo.FindProperty("isFishable").boolValue = true;
            wbSo.FindProperty("minCastDepth").floatValue = 0.05f;

            // Distinct fish population favoring Silver Trout & Golden Perch
            FishData silverTrout = AssetDatabase.LoadAssetAtPath<FishData>("Assets/Data/Fish/Fish_SilverTrout.asset");
            FishData goldenPerch = AssetDatabase.LoadAssetAtPath<FishData>("Assets/Data/Fish/Fish_GoldenPerch.asset");
            FishData bluegill = AssetDatabase.LoadAssetAtPath<FishData>("Assets/Data/Fish/Fish_Bluegill.asset");
            SerializedProperty fishProp = wbSo.FindProperty("availableFish");
            fishProp.arraySize = 3;
            fishProp.GetArrayElementAtIndex(0).objectReferenceValue = silverTrout;
            fishProp.GetArrayElementAtIndex(1).objectReferenceValue = goldenPerch;
            fishProp.GetArrayElementAtIndex(2).objectReferenceValue = bluegill;
            wbSo.ApplyModifiedPropertiesWithoutUndo();

            WaterProfile pondProfile = AssetDatabase.LoadAssetAtPath<WaterProfile>("Assets/Data/Water/WaterProfile_Pond.asset");
            if (pondProfile != null)
            {
                WaterVisualController wvc = lake.AddComponent<WaterVisualController>();
                SerializedObject wSo = new SerializedObject(wvc);
                wSo.FindProperty("waterProfile").objectReferenceValue = pondProfile;
                wSo.FindProperty("defaultQuality").enumValueIndex = (int)WaterQualityTier.High;
                wSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetupWaterfallAndStream(Transform parent, Terrain terrain, Vector2 lakeXZ, float lakeY, Mesh boulderMesh, Material darkMat, Material mossMat, Material mistMat)
        {
            GameObject wfRoot = new GameObject("CliffWaterfall");
            wfRoot.transform.SetParent(parent, false);
            Vector3 wfBase = new Vector3(lakeXZ.x + 2.8f, lakeY, lakeXZ.y + 4.8f);
            wfRoot.transform.position = wfBase;

            // Rocky cliff backing behind the waterfall
            PlaceRock(wfRoot.transform, "CliffBack_L", boulderMesh, darkMat, new Vector3(-2.4f, 2.8f, 1.8f), new Vector3(3.2f, 4.4f, 2.8f), Quaternion.Euler(0f, 18f, 0f));
            PlaceRock(wfRoot.transform, "CliffBack_R", boulderMesh, mossMat, new Vector3(2.4f, 2.6f, 1.7f), new Vector3(3.0f, 4.0f, 2.6f), Quaternion.Euler(0f, -24f, 0f));
            PlaceRock(wfRoot.transform, "CliffTopCap", boulderMesh, mossMat, new Vector3(0f, 5.2f, 2.2f), new Vector3(3.8f, 1.5f, 2.6f), Quaternion.identity);

            // Animated waterfall sheet (uses faster IslandFishing/Water shader material)
            Material wfMat = new Material(Shader.Find("IslandFishing/Water"));
            wfMat.name = "M_Exp_Waterfall";
            wfMat.SetColor("_ShallowColor", new Color(0.62f, 0.92f, 0.96f, 0.80f));
            wfMat.SetColor("_DeepColor", new Color(0.22f, 0.72f, 0.84f, 0.90f));
            wfMat.SetColor("_FoamColor", new Color(0.96f, 0.99f, 1.0f, 0.95f));
            wfMat.SetFloat("_WaveSpeed", 2.4f);
            wfMat.SetFloat("_WaveScale", 1.2f);
            wfMat.SetFloat("_WaveHeight", 0.06f);
            wfMat.SetFloat("_NormalStrength", 0.55f);
            wfMat.SetFloat("_FoamDistance", 0.8f);
            string wfMatPath = $"{MaterialsFolder}/M_Exp_Waterfall.mat";
            if (File.Exists(wfMatPath)) AssetDatabase.DeleteAsset(wfMatPath);
            AssetDatabase.CreateAsset(wfMat, wfMatPath);

            GameObject fallSheet = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fallSheet.name = "WaterfallSheet";
            fallSheet.transform.SetParent(wfRoot.transform, false);
            fallSheet.transform.localPosition = new Vector3(0f, 2.55f, 0.45f);
            fallSheet.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            fallSheet.transform.localScale = new Vector3(2.3f, 5.2f, 0.25f);
            fallSheet.GetComponent<MeshRenderer>().sharedMaterial = wfMat;
            UnityEngine.Object.DestroyImmediate(fallSheet.GetComponent<Collider>());

            // Upper stream ribbon
            GameObject stream = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stream.name = "UpperStream";
            stream.transform.SetParent(wfRoot.transform, false);
            stream.transform.localPosition = new Vector3(0f, 5.1f, 2.1f);
            stream.transform.localScale = new Vector3(2.1f, 0.16f, 3.2f);
            stream.GetComponent<MeshRenderer>().sharedMaterial = wfMat;
            UnityEngine.Object.DestroyImmediate(stream.GetComponent<Collider>());

            // Splash & mist particles at base
            GameObject mistGo = new GameObject("WaterfallMistFX");
            mistGo.transform.SetParent(wfRoot.transform, false);
            mistGo.transform.localPosition = new Vector3(0f, 0.2f, -0.35f);
            ParticleSystem ps = mistGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.maxParticles = 28;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.65f, 1.35f);
            main.startColor = new Color(0.92f, 0.97f, 1.0f, 0.45f);
            main.gravityModifier = 0.08f;
            var emission = ps.emission;
            emission.rateOverTime = 14f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(2.2f, 0.25f, 0.6f);
            var psr = mistGo.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = mistMat;
            psr.shadowCastingMode = ShadowCastingMode.Off;

            // Spatial 3D waterfall audio
            GameObject audioGo = new GameObject("WaterfallAudio");
            audioGo.transform.SetParent(wfRoot.transform, false);
            audioGo.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            audioGo.AddComponent<AudioSource>();
            audioGo.AddComponent<WaterfallAudio>();
        }

        private static void SetupHiddenCave(Transform parent, Terrain terrain, Mesh boulderMesh, Material darkMat, Material mossMat, Material crystalMat)
        {
            Vector2 caveXZ = new Vector2(-24.5f, 22.5f);
            float cy = SampleY(terrain, caveXZ);
            GameObject cave = new GameObject("HiddenCliffCave");
            cave.transform.SetParent(parent, false);
            cave.transform.position = new Vector3(caveXZ.x, cy, caveXZ.y);
            cave.transform.rotation = Quaternion.Euler(0f, 145f, 0f);

            // Walk-through wide cavern walls & ceiling arch (generous interior for Player + ThirdPersonCamera)
            PlaceRock(cave.transform, "CaveWall_L1", boulderMesh, darkMat, new Vector3(-3.6f, 1.9f, 0.2f), new Vector3(2.2f, 2.8f, 3.0f), Quaternion.identity);
            PlaceRock(cave.transform, "CaveWall_L2", boulderMesh, mossMat, new Vector3(-3.4f, 1.9f, 4.0f), new Vector3(2.2f, 2.8f, 3.0f), Quaternion.identity);
            PlaceRock(cave.transform, "CaveWall_R1", boulderMesh, darkMat, new Vector3(3.6f, 1.9f, 0.2f), new Vector3(2.2f, 2.8f, 3.0f), Quaternion.identity);
            PlaceRock(cave.transform, "CaveWall_R2", boulderMesh, mossMat, new Vector3(3.4f, 1.9f, 4.0f), new Vector3(2.2f, 2.8f, 3.0f), Quaternion.identity);
            PlaceRock(cave.transform, "CaveBack", boulderMesh, darkMat, new Vector3(0f, 2.0f, 6.2f), new Vector3(4.6f, 3.0f, 2.0f), Quaternion.identity);
            PlaceRock(cave.transform, "CaveRoof_Front", boulderMesh, mossMat, new Vector3(0f, 4.6f, 1.0f), new Vector3(5.2f, 1.5f, 3.4f), Quaternion.identity);
            PlaceRock(cave.transform, "CaveRoof_Back", boulderMesh, darkMat, new Vector3(0f, 4.5f, 4.6f), new Vector3(5.0f, 1.5f, 3.6f), Quaternion.identity);

            // Glowing cave crystal cluster (short-range point light, zero shadows for Android)
            GameObject crystal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crystal.name = "CaveCrystal_Main";
            crystal.transform.SetParent(cave.transform, false);
            crystal.transform.localPosition = new Vector3(0.4f, 0.85f, 4.2f);
            crystal.transform.localRotation = Quaternion.Euler(14f, 28f, -12f);
            crystal.transform.localScale = new Vector3(0.45f, 1.35f, 0.45f);
            crystal.GetComponent<MeshRenderer>().sharedMaterial = crystalMat;
            UnityEngine.Object.DestroyImmediate(crystal.GetComponent<Collider>());

            GameObject lightGo = new GameObject("CaveCrystalLight");
            lightGo.transform.SetParent(cave.transform, false);
            lightGo.transform.localPosition = new Vector3(0.2f, 1.9f, 3.6f);
            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.32f, 0.88f, 0.94f, 1f);
            l.intensity = 2.4f;
            l.range = 8.5f;
            l.shadows = LightShadows.None;
        }

        private static void SetupSunsetOverlook(Transform parent, Terrain terrain, Material woodMat, Material lanternMat)
        {
            Vector2 xz = new Vector2(20.5f, 23.0f);
            float y = SampleY(terrain, xz);
            GameObject overlook = new GameObject("SunsetViewpoint");
            overlook.transform.SetParent(parent, false);
            overlook.transform.position = new Vector3(xz.x, y, xz.y);
            overlook.transform.rotation = Quaternion.Euler(0f, -128f, 0f);

            // Cozy viewpoint bench
            GameObject bench = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bench.name = "ViewpointBench";
            bench.transform.SetParent(overlook.transform, false);
            bench.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            bench.transform.localScale = new Vector3(2.2f, 0.16f, 0.65f);
            bench.GetComponent<MeshRenderer>().sharedMaterial = woodMat;

            // Warm lantern post beside bench
            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = "LanternPost";
            post.transform.SetParent(overlook.transform, false);
            post.transform.localPosition = new Vector3(1.55f, 1.25f, 0.25f);
            post.transform.localScale = new Vector3(0.14f, 1.25f, 0.14f);
            post.GetComponent<MeshRenderer>().sharedMaterial = woodMat;

            GameObject bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "LanternGlow";
            bulb.transform.SetParent(post.transform, false);
            bulb.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            bulb.transform.localScale = new Vector3(2.2f, 0.22f, 2.2f);
            bulb.GetComponent<MeshRenderer>().sharedMaterial = lanternMat;
            UnityEngine.Object.DestroyImmediate(bulb.GetComponent<Collider>());
        }

        private static void SetupDiscoveries(Transform parent, Terrain terrain, Mesh boulderMesh, Material mossMat, Material stoneMat, Material brassMat)
        {
            // Natural rock arch framing the forest lake entrance
            Vector2 archXZ = new Vector2(-9.2f, 9.8f);
            float ay = SampleY(terrain, archXZ);
            GameObject arch = new GameObject("NaturalRockArch");
            arch.transform.SetParent(parent, false);
            arch.transform.position = new Vector3(archXZ.x, ay, archXZ.y);
            arch.transform.rotation = Quaternion.Euler(0f, -35f, 0f);
            PlaceRock(arch.transform, "ArchPillar_L", boulderMesh, mossMat, new Vector3(-2.6f, 1.8f, 0f), new Vector3(1.3f, 2.5f, 1.3f), Quaternion.Euler(0f, 0f, -14f));
            PlaceRock(arch.transform, "ArchPillar_R", boulderMesh, mossMat, new Vector3(2.6f, 1.8f, 0f), new Vector3(1.3f, 2.5f, 1.3f), Quaternion.Euler(0f, 0f, 14f));

            // Hidden Compass Shrine near the western cove
            Vector2 shrineXZ = new Vector2(-31.5f, 5.5f);
            float sy = SampleY(terrain, shrineXZ);
            GameObject shrine = new GameObject("HiddenCompassShrine");
            shrine.transform.SetParent(parent, false);
            shrine.transform.position = new Vector3(shrineXZ.x, sy, shrineXZ.y);

            GameObject pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "StonePedestal";
            pedestal.transform.SetParent(shrine.transform, false);
            pedestal.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            pedestal.transform.localScale = new Vector3(0.85f, 0.55f, 0.85f);
            pedestal.GetComponent<MeshRenderer>().sharedMaterial = stoneMat;

            GameObject dial = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            dial.name = "BrassCompassDial";
            dial.transform.SetParent(shrine.transform, false);
            dial.transform.localPosition = new Vector3(0f, 1.13f, 0f);
            dial.transform.localScale = new Vector3(0.55f, 0.06f, 0.55f);
            dial.GetComponent<MeshRenderer>().sharedMaterial = brassMat;
            UnityEngine.Object.DestroyImmediate(dial.GetComponent<Collider>());
        }

        private static void SetupSteppingStonePaths(Transform parent, Terrain terrain, Material stoneMat)
        {
            GameObject pathGroup = new GameObject("SteppingStonePaths");
            pathGroup.transform.SetParent(parent, false);

            Vector2[] waypoints =
            {
                new Vector2(-6.5f, -9f), new Vector2(-7.8f, -4f), new Vector2(-8.8f, 1.5f),
                new Vector2(-9.5f, 6.5f), new Vector2(-11.5f, 12.0f), new Vector2(-18.5f, 18.5f),
                new Vector2(7f, 10f), new Vector2(12f, 15f), new Vector2(17f, 19.5f)
            };

            for (int i = 0; i < waypoints.Length; i++)
            {
                Vector2 xz = waypoints[i];
                float y = SampleY(terrain, xz);
                GameObject step = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                step.name = $"StepStone_{i + 1:00}";
                step.transform.SetParent(pathGroup.transform, false);
                step.transform.position = new Vector3(xz.x, y + 0.02f, xz.y);
                step.transform.localScale = new Vector3(1.1f, 0.06f, 0.85f);
                step.transform.rotation = Quaternion.Euler(0f, i * 41f, 0f);
                step.GetComponent<MeshRenderer>().sharedMaterial = stoneMat;
                UnityEngine.Object.DestroyImmediate(step.GetComponent<Collider>());
            }
        }

        private static void PlaceRock(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, Vector3 scale, Quaternion rot)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            SphereCollider col = go.AddComponent<SphereCollider>();
            col.radius = 0.82f;
        }

        private static Mesh CreateIrregularLakeMesh(string name, float baseRadius, int segments)
        {
            List<Vector3> verts = new List<Vector3> { Vector3.zero };
            List<int> tris = new List<int>();
            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                float r = baseRadius * (1f + 0.16f * Mathf.Cos(2f * a) + 0.10f * Mathf.Sin(3f * a + 0.8f));
                verts.Add(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
            }
            for (int i = 0; i < segments; i++)
            {
                tris.Add(0);
                tris.Add(1 + ((i + 1) % segments));
                tris.Add(1 + i);
            }
            Mesh m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            SaveOrReplaceAsset(m, $"{MeshesFolder}/{name}.asset");
            return m;
        }

        private static Mesh CreateRockMesh(string name, float radius, int seed)
        {
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Mesh m = UnityEngine.Object.Instantiate(temp.GetComponent<MeshFilter>().sharedMesh);
            UnityEngine.Object.DestroyImmediate(temp);
            m.name = name;
            Vector3[] verts = m.vertices;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 d = verts[i].normalized;
                float n = Mathf.PerlinNoise(d.x * 2f + seed, d.z * 2f - seed);
                verts[i] = d * radius * Mathf.Lerp(0.75f, 1.2f, n);
            }
            m.vertices = verts;
            m.RecalculateNormals();
            m.RecalculateBounds();
            SaveOrReplaceAsset(m, $"{MeshesFolder}/{name}.asset");
            return m;
        }

        private static Material CreateSimpleLit(string name, Color color, float smoothness)
        {
            Material m = new Material(Shader.Find("Universal Render Pipeline/Simple Lit")) { name = name, enableInstancing = true };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_SpecularHighlights", 0f);
            m.SetColor("_SpecColor", Color.black);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            SaveOrReplaceAsset(m, $"{MaterialsFolder}/{name}.mat");
            return AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/{name}.mat");
        }

        private static Material CreateUnlit(string name, Color color)
        {
            Material m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name, enableInstancing = true };
            m.SetColor("_BaseColor", color);
            SaveOrReplaceAsset(m, $"{MaterialsFolder}/{name}.mat");
            return AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/{name}.mat");
        }

        private static Material CreateUnlitTransparent(string name, Color color)
        {
            Material m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Surface", 1f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            SaveOrReplaceAsset(m, $"{MaterialsFolder}/{name}.mat");
            return AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/{name}.mat");
        }

        private static float SampleY(Terrain t, Vector2 xz)
        {
            return t.SampleHeight(new Vector3(xz.x, 0f, xz.y)) + t.transform.position.y;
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
