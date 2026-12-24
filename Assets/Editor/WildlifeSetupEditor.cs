using System;
using System.Collections.Generic;
using System.IO;
using IslandFishing.Environment;
using IslandFishing.Wildlife;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace IslandFishing.Editor
{
    /// <summary>
    /// Creates stylized procedural wildlife meshes, spawns organic birds, butterflies, dragonflies,
    /// beach crabs, nighttime fireflies, and decorative underwater fish, and configures AmbientAudioManager.
    /// Completely separate from fishing catch systems.
    /// </summary>
    public static class WildlifeSetupEditor
    {
        private const string ScenePath = "Assets/Scenes/IslandEnvironment.unity";
        private const string MeshesFolder = "Assets/Meshes/Wildlife";
        private const string MaterialsFolder = "Assets/Materials/Wildlife";

        private const float OceanWaterY = 3.0f;
        private const float PondWaterY = 4.25f;
        private static readonly Vector2 PondCenterXZ = new Vector2(15.5f, -5.5f);

        [MenuItem("IslandFishing/Setup Wildlife & Ambient Life")]
        public static void SetupWildlife()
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
            GameObject player = GameObject.Find("Player");
            DayNightCycle cycle = UnityEngine.Object.FindFirstObjectByType<DayNightCycle>();
            if (env == null || terrain == null || player == null)
                throw new InvalidOperationException("Environment, Terrain, or Player not found.");

            // Replace only Wildlife root for idempotency
            Transform oldRoot = env.transform.Find("Wildlife");
            if (oldRoot != null) UnityEngine.Object.DestroyImmediate(oldRoot.gameObject);

            GameObject root = new GameObject("Wildlife");
            root.transform.SetParent(env.transform, false);

            Transform birdsGroup = CreateGroup("Birds", root.transform);
            Transform butterfliesGroup = CreateGroup("Butterflies", root.transform);
            Transform insectsGroup = CreateGroup("InsectsAndCrabs", root.transform);
            Transform firefliesGroup = CreateGroup("Fireflies", root.transform);
            Transform fishGroup = CreateGroup("AmbientFish", root.transform);

            // Stylized procedural meshes
            Mesh birdBodyMesh = CreateBirdBodyMesh("Mesh_Wildlife_BirdBody");
            Mesh wingMesh = CreateWingMesh("Mesh_Wildlife_BirdWing", 0.65f, 0.24f);
            Mesh bfWingMesh = CreateWingMesh("Mesh_Wildlife_ButterflyWing", 0.24f, 0.20f);
            Mesh crabMesh = CreateCrabMesh("Mesh_Wildlife_Crab");
            Mesh fishMesh = CreateFishMesh("Mesh_Wildlife_Fish");
            Mesh fireflyMesh = CreateDiamondMesh("Mesh_Wildlife_Firefly", 0.08f);

            // URP GPU-instanced materials
            Material gullMat = CreateMat("M_Gull", new Color(0.95f, 0.95f, 0.92f, 1f), 0.1f, false);
            Material songbirdA = CreateMat("M_Songbird_Teal", new Color(0.24f, 0.68f, 0.72f, 1f), 0.12f, false);
            Material songbirdB = CreateMat("M_Songbird_Coral", new Color(0.92f, 0.44f, 0.36f, 1f), 0.12f, false);
            Material bfOrange = CreateMat("M_Butterfly_Orange", new Color(0.96f, 0.56f, 0.18f, 1f), 0.05f, true);
            Material bfBlue = CreateMat("M_Butterfly_Blue", new Color(0.32f, 0.72f, 0.96f, 1f), 0.05f, true);
            Material bfYellow = CreateMat("M_Butterfly_Yellow", new Color(0.96f, 0.86f, 0.28f, 1f), 0.05f, true);
            Material dragonflyMat = CreateMat("M_Dragonfly", new Color(0.24f, 0.84f, 0.78f, 1f), 0.2f, true);
            Material crabMat = CreateMat("M_BeachCrab", new Color(0.84f, 0.34f, 0.24f, 1f), 0.15f, false);
            Material fireflyMat = CreateUnlitTransparent("M_Firefly", new Color(0.96f, 0.92f, 0.36f, 0.9f));
            Material fishPondMat = CreateMat("M_AmbientFish_Pond", new Color(0.92f, 0.68f, 0.24f, 1f), 0.2f, false);
            Material fishCoastMat = CreateMat("M_AmbientFish_Coast", new Color(0.28f, 0.76f, 0.88f, 1f), 0.2f, false);

            List<WildlifeController> all = new List<WildlifeController>();

            // 1. Ocean Gulls soaring over the sea & beach
            for (int i = 0; i < 4; i++)
            {
                Vector3 home = new Vector3(Mathf.Cos(i * 1.57f) * 28f, 13.5f + i * 1.2f, Mathf.Sin(i * 1.57f) * 28f);
                all.Add(SpawnBird($"OceanGull_{i + 1:00}", birdsGroup, birdBodyMesh, wingMesh, gullMat, home, player.transform, true, 16f, 3.6f));
            }

            // 2. Tropical Songbirds around forest canopy
            for (int i = 0; i < 5; i++)
            {
                Vector3 home = new Vector3(-20f + i * 3.5f, 8.2f + (i % 2) * 1.8f, 14f + (i % 3) * 3.5f);
                all.Add(SpawnBird($"Songbird_{i + 1:00}", birdsGroup, birdBodyMesh, wingMesh, i % 2 == 0 ? songbirdA : songbirdB, home, player.transform, false, 11f, 3.2f));
            }

            // 3. Butterflies fluttering around meadow flowers & bushes
            Material[] bfMats = { bfOrange, bfBlue, bfYellow };
            Vector2[] bfSpots = { new Vector2(-3f, -7f), new Vector2(6f, -15f), new Vector2(-11f, -13f), new Vector2(4f, 9f), new Vector2(-8f, 4f), new Vector2(18f, -12f) };
            for (int i = 0; i < bfSpots.Length; i++)
            {
                float y = SampleY(terrain, bfSpots[i]) + 1.1f;
                all.Add(SpawnFlutterer($"Butterfly_{i + 1:00}", butterfliesGroup, bfWingMesh, bfMats[i % bfMats.Length],
                    new Vector3(bfSpots[i].x, y, bfSpots[i].y), player.transform, 1.35f, 4.2f, 15f));
            }

            // 4. Dragonflies darting near pond surface
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.1f;
                Vector3 home = new Vector3(PondCenterXZ.x + Mathf.Cos(a) * 5.2f, PondWaterY + 0.9f, PondCenterXZ.y + Mathf.Sin(a) * 5.2f);
                all.Add(SpawnFlutterer($"Dragonfly_{i + 1:00}", insectsGroup, bfWingMesh, dragonflyMat, home, player.transform, 2.4f, 4.5f, 24f));
            }

            // 5. Beach Crabs scuttling near sandy cove
            Vector2[] crabSpots = { new Vector2(-14f, -33f), new Vector2(12f, -32f), new Vector2(24f, -24f), new Vector2(-31f, -12f) };
            for (int i = 0; i < crabSpots.Length; i++)
            {
                float y = SampleY(terrain, crabSpots[i]) + 0.06f;
                GameObject go = new GameObject($"BeachCrab_{i + 1:00}");
                go.transform.SetParent(insectsGroup, false);
                go.AddComponent<MeshFilter>().sharedMesh = crabMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = crabMat;
                BeachCrabBehavior cb = go.AddComponent<BeachCrabBehavior>();
                cb.SetTerrain(terrain);
                cb.Initialize(new Vector3(crabSpots[i].x, y, crabSpots[i].y), player.transform);
                SetFlag(cb, "activeAtNight", false);
                all.Add(cb);
            }

            // 6. Nighttime Fireflies around forest clearing & pond
            Vector2[] ffSpots =
            {
                new Vector2(-18f, 14f), new Vector2(-14f, 16f), new Vector2(-21f, 11f),
                new Vector2(-10f, 9f), new Vector2(12f, -3f), new Vector2(18f, -8f),
                new Vector2(15f, -1f), new Vector2(-6f, -12f)
            };
            for (int i = 0; i < ffSpots.Length; i++)
            {
                float y = SampleY(terrain, ffSpots[i]) + 1.4f;
                GameObject go = new GameObject($"Firefly_{i + 1:00}");
                go.transform.SetParent(firefliesGroup, false);
                go.AddComponent<MeshFilter>().sharedMesh = fireflyMesh;
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = fireflyMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                FireflyBehavior ff = go.AddComponent<FireflyBehavior>();
                SerializedObject ffSo = new SerializedObject(ff);
                ffSo.FindProperty("glowRenderer").objectReferenceValue = mr;
                ffSo.FindProperty("activeInDay").boolValue = false;
                ffSo.FindProperty("activeAtNight").boolValue = true;
                ffSo.FindProperty("moveSpeed").floatValue = 0.75f;
                ffSo.FindProperty("maxWanderRadius").floatValue = 4.5f;
                ffSo.ApplyModifiedPropertiesWithoutUndo();
                ff.Initialize(new Vector3(ffSpots[i].x, y, ffSpots[i].y), player.transform);
                all.Add(ff);
            }

            // 7. Decorative Underwater Fish (Pond + Coastal Shallows — ZERO colliders, separate from fishing!)
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.05f;
                Vector3 home = new Vector3(PondCenterXZ.x + Mathf.Cos(a) * 3.8f, PondWaterY - 0.55f, PondCenterXZ.y + Mathf.Sin(a) * 3.8f);
                all.Add(SpawnAmbientFish($"PondFish_{i + 1:00}", fishGroup, fishMesh, fishPondMat, home, player.transform, 3.45f, 3.95f, 4.2f, 1.35f));
            }
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.Lerp(-2.6f, -0.4f, i / 7f);
                float r = 46f + (i % 2) * 8f;
                Vector3 home = new Vector3(Mathf.Cos(a) * r, OceanWaterY - 0.85f, Mathf.Sin(a) * r);
                all.Add(SpawnAmbientFish($"CoastFish_{i + 1:00}", fishGroup, fishMesh, fishCoastMat, home, player.transform, 1.6f, 2.5f, 7.5f, 1.85f));
            }

            // 8. Configure WildlifeSpawner & AmbientAudioManager
            GameObject spawnerGo = GameObject.Find("WildlifeManager");
            if (spawnerGo == null) spawnerGo = new GameObject("WildlifeManager");

            WildlifeSpawner spawner = spawnerGo.GetComponent<WildlifeSpawner>();
            if (spawner == null) spawner = spawnerGo.AddComponent<WildlifeSpawner>();
            SerializedObject spSo = new SerializedObject(spawner);
            spSo.FindProperty("dayNightCycle").objectReferenceValue = cycle;
            spSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
            SerializedProperty arr = spSo.FindProperty("registeredWildlife");
            arr.arraySize = all.Count;
            for (int i = 0; i < all.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
            spSo.ApplyModifiedPropertiesWithoutUndo();

            AmbientAudioManager audio = spawnerGo.GetComponent<AmbientAudioManager>();
            if (audio == null) audio = spawnerGo.AddComponent<AmbientAudioManager>();
            SerializedObject auSo = new SerializedObject(audio);
            auSo.FindProperty("dayNightCycle").objectReferenceValue = cycle;
            auSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
            auSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[WildlifeSetupEditor] Successfully spawned {all.Count} ambient wildlife actors and configured AmbientAudioManager.");
        }

        [MenuItem("IslandFishing/Verify Wildlife & Ambient Life")]
        public static void VerifyWildlife()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException($"Failed to open scene '{ScenePath}'.");

            if (UnityEngine.Object.FindFirstObjectByType<WildlifeSpawner>() == null)
                throw new InvalidOperationException("WildlifeSpawner is missing.");
            if (UnityEngine.Object.FindFirstObjectByType<AmbientAudioManager>() == null)
                throw new InvalidOperationException("AmbientAudioManager is missing.");

            AquaticFishBehavior[] fish = UnityEngine.Object.FindObjectsByType<AquaticFishBehavior>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (AquaticFishBehavior f in fish)
            {
                if (f.GetComponentInChildren<Collider>(true) != null)
                    throw new InvalidOperationException($"Ambient fish '{f.name}' must not have a Collider.");
            }

            Debug.Log($"[WildlifeSetupEditor] Verification PASSED. WildlifeSpawner, AmbientAudioManager, and {fish.Length} collider-free ambient fish verified.");
        }

        private static BirdBehavior SpawnBird(string name, Transform parent, Mesh bodyMesh, Mesh wingMesh, Material mat, Vector3 home, Transform player, bool isSoarer, float wander, float speed)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = bodyMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;

            Transform lw = CreateWing("LeftWing", go.transform, wingMesh, mat, false);
            Transform rw = CreateWing("RightWing", go.transform, wingMesh, mat, true);

            BirdBehavior b = go.AddComponent<BirdBehavior>();
            SerializedObject so = new SerializedObject(b);
            so.FindProperty("isOceanSoarer").boolValue = isSoarer;
            so.FindProperty("leftWing").objectReferenceValue = lw;
            so.FindProperty("rightWing").objectReferenceValue = rw;
            so.FindProperty("maxWanderRadius").floatValue = wander;
            so.FindProperty("moveSpeed").floatValue = speed;
            so.FindProperty("activeAtNight").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            b.Initialize(home, player);
            return b;
        }

        private static ButterflyBehavior SpawnFlutterer(string name, Transform parent, Mesh wingMesh, Material mat, Vector3 home, Transform player, float speed, float wander, float flap)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Transform lw = CreateWing("LeftWing", go.transform, wingMesh, mat, false);
            Transform rw = CreateWing("RightWing", go.transform, wingMesh, mat, true);

            ButterflyBehavior bf = go.AddComponent<ButterflyBehavior>();
            SerializedObject so = new SerializedObject(bf);
            so.FindProperty("leftWing").objectReferenceValue = lw;
            so.FindProperty("rightWing").objectReferenceValue = rw;
            so.FindProperty("moveSpeed").floatValue = speed;
            so.FindProperty("maxWanderRadius").floatValue = wander;
            so.FindProperty("flapSpeed").floatValue = flap;
            so.FindProperty("activeAtNight").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            bf.Initialize(home, player);
            return bf;
        }

        private static AquaticFishBehavior SpawnAmbientFish(string name, Transform parent, Mesh mesh, Material mat, Vector3 home, Transform player, float minY, float maxY, float wander, float speed)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;

            AquaticFishBehavior f = go.AddComponent<AquaticFishBehavior>();
            SerializedObject so = new SerializedObject(f);
            so.FindProperty("minDepthY").floatValue = minY;
            so.FindProperty("maxDepthY").floatValue = maxY;
            so.FindProperty("maxWanderRadius").floatValue = wander;
            so.FindProperty("moveSpeed").floatValue = speed;
            so.ApplyModifiedPropertiesWithoutUndo();
            f.Initialize(home, player);
            return f;
        }

        private static Transform CreateWing(string name, Transform parent, Mesh mesh, Material mat, bool right)
        {
            GameObject w = new GameObject(name);
            w.transform.SetParent(parent, false);
            w.transform.localScale = right ? new Vector3(1f, 1f, 1f) : new Vector3(-1f, 1f, 1f);
            w.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = w.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return w.transform;
        }

        private static void SetFlag(UnityEngine.Object target, string prop, bool value)
        {
            SerializedObject so = new SerializedObject(target);
            so.FindProperty(prop).boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        #region Procedural Wildlife Meshes

        private static Mesh CreateBirdBodyMesh(string name)
        {
            List<Vector3> verts = new List<Vector3>
            {
                new Vector3(0f, 0f, 0.34f),   // beak
                new Vector3(0f, 0.12f, 0f),   // top
                new Vector3(0.11f, 0f, 0f),   // right
                new Vector3(-0.11f, 0f, 0f),  // left
                new Vector3(0f, -0.10f, 0f),  // bottom
                new Vector3(0f, 0.04f, -0.36f)// tail
            };
            List<int> tris = new List<int>
            {
                0,1,2, 0,3,1, 0,2,4, 0,4,3,
                5,2,1, 5,1,3, 5,4,2, 5,3,4
            };
            return SaveMesh(name, verts, tris);
        }

        private static Mesh CreateWingMesh(string name, float span, float chord)
        {
            List<Vector3> verts = new List<Vector3>
            {
                new Vector3(0f, 0f, chord * 0.5f),
                new Vector3(span, 0.06f, -chord * 0.15f),
                new Vector3(span * 0.45f, 0.02f, -chord * 0.55f),
                new Vector3(0f, 0f, -chord * 0.5f)
            };
            List<int> tris = new List<int> { 0, 1, 2, 0, 2, 3 };
            return SaveMesh(name, verts, tris);
        }

        private static Mesh CreateCrabMesh(string name)
        {
            List<Vector3> verts = new List<Vector3>
            {
                new Vector3(0f, 0.10f, 0f),
                new Vector3(0.22f, 0.02f, 0.14f),
                new Vector3(0.22f, 0.02f, -0.14f),
                new Vector3(-0.22f, 0.02f, -0.14f),
                new Vector3(-0.22f, 0.02f, 0.14f)
            };
            List<int> tris = new List<int> { 0,1,2, 0,2,3, 0,3,4, 0,4,1 };
            return SaveMesh(name, verts, tris);
        }

        private static Mesh CreateFishMesh(string name)
        {
            List<Vector3> verts = new List<Vector3>
            {
                new Vector3(0f, 0f, 0.36f),    // nose
                new Vector3(0f, 0.14f, 0.04f), // top
                new Vector3(0.10f, 0f, 0.04f), // right
                new Vector3(-0.10f, 0f, 0.04f),// left
                new Vector3(0f, -0.12f, 0.04f),// bottom
                new Vector3(0f, 0f, -0.26f),   // tail base
                new Vector3(0f, 0.14f, -0.44f),// tail top
                new Vector3(0f, -0.14f, -0.44f)// tail bottom
            };
            List<int> tris = new List<int>
            {
                0,1,2, 0,3,1, 0,2,4, 0,4,3,
                5,2,1, 5,1,3, 5,4,2, 5,3,4,
                5,6,7
            };
            return SaveMesh(name, verts, tris);
        }

        private static Mesh CreateDiamondMesh(string name, float r)
        {
            List<Vector3> verts = new List<Vector3>
            {
                new Vector3(0f, r, 0f), new Vector3(r, 0f, 0f), new Vector3(0f, 0f, r),
                new Vector3(-r, 0f, 0f), new Vector3(0f, 0f, -r), new Vector3(0f, -r, 0f)
            };
            List<int> tris = new List<int>
            {
                0,2,1, 0,3,2, 0,4,3, 0,1,4,
                5,1,2, 5,2,3, 5,3,4, 5,4,1
            };
            return SaveMesh(name, verts, tris);
        }

        private static Mesh SaveMesh(string name, List<Vector3> verts, List<int> tris)
        {
            Mesh m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            string path = $"{MeshesFolder}/{name}.asset";
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        #endregion

        private static Material CreateMat(string name, Color color, float smoothness, bool doubleSided)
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

        private static Material CreateUnlitTransparent(string name, Color color)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Unlit");
            Material m = new Material(s) { name = name, enableInstancing = true };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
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

        private static float SampleY(Terrain t, Vector2 xz)
        {
            return t.SampleHeight(new Vector3(xz.x, 0f, xz.y)) + t.transform.position.y;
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
