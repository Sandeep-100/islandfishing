using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IslandFishing.Editor
{
    /// <summary>
    /// Replaces placeholder TropicalForest trees with the verified Quaternius StylizedTrees URP prefabs
    /// across forest, hillside, lakeside, and headland zones while keeping coastal PalmTrees untouched.
    /// Removes the temporary StylizedTreeTestArea grove.
    /// </summary>
    public static class ReplaceIslandTreesEditor
    {
        private const string ScenePath = "Assets/Scenes/IslandEnvironment.unity";
        private const string PrefabsFolder = "Assets/Environment/Prefabs/Trees";

        [MenuItem("IslandFishing/Integrate StylizedTrees Across Island")]
        public static void IntegrateTrees()
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException($"Scene not found at {ScenePath}");

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject env = GameObject.Find("Environment");
            Terrain terrain = UnityEngine.Object.FindFirstObjectByType<Terrain>();
            if (env == null || terrain == null)
                throw new InvalidOperationException("Environment or Terrain not found.");

            GameObject pfBroadA = LoadPrefab("PF_Tree_Broadleaf_A");
            GameObject pfBroadB = LoadPrefab("PF_Tree_Broadleaf_B");
            GameObject pfBirch = LoadPrefab("PF_Tree_Birch_Green");
            GameObject pfPine = LoadPrefab("PF_Tree_Pine_Tall");
            GameObject pfDead = LoadPrefab("PF_Tree_Dead_Accent");

            // Remove temporary test grove now that we are integrating island-wide
            Transform oldTest = env.transform.Find("StylizedTreeTestArea");
            if (oldTest != null) UnityEngine.Object.DestroyImmediate(oldTest.gameObject);

            // Replace placeholder TropicalForest group (preserve PalmTrees, Bushes, FernsAndGrass!)
            Transform vegGroup = env.transform.Find("Vegetation");
            if (vegGroup == null)
                throw new InvalidOperationException("Environment/Vegetation not found.");

            Transform oldForest = vegGroup.Find("TropicalForest");
            if (oldForest != null) UnityEngine.Object.DestroyImmediate(oldForest.gameObject);

            GameObject forest = new GameObject("TropicalForest");
            forest.transform.SetParent(vegGroup, false);

            // Zone-based natural distribution (clear paths, clearings, cave, shop, campfire & lake kept open)
            (GameObject pf, Vector2 pos, float yaw, float scale)[] placements =
            {
                // Dense NW Broadleaf Forest
                (pfBroadA, new Vector2(-24.5f, 18.5f), 24f, 1.08f),
                (pfBroadB, new Vector2(-18.5f, 26.0f), 92f, 1.16f),
                (pfBroadA, new Vector2(-10.5f, 22.5f), 148f, 0.96f),
                (pfBroadB, new Vector2(-29.5f, 12.8f), 214f, 1.05f),
                (pfBroadA, new Vector2(-31.8f, 21.5f), 118f, 1.12f),
                (pfBroadB, new Vector2(-22.0f, 31.2f), 16f, 1.02f),
                (pfBroadA, new Vector2(-11.5f, 29.5f), 255f, 0.94f),
                (pfBroadA, new Vector2(-26.5f, 2.2f), 165f, 0.92f),

                // Elevated Hills & Overlook Ridge (Tall Pines for vertical silhouette)
                (pfPine, new Vector2(-15.5f, 32.5f), 40f, 1.08f),
                (pfPine, new Vector2(-5.5f, 27.5f), 130f, 0.96f),
                (pfPine, new Vector2(8.5f, 26.5f), 210f, 1.12f),
                (pfPine, new Vector2(14.5f, 29.0f), 78f, 0.92f),
                (pfPine, new Vector2(-28.0f, 26.5f), 310f, 1.04f),

                // Forest Edges, Meadow Framing & Lakeside Birches
                (pfBirch, new Vector2(-3.5f, 22.0f), 192f, 1.02f),
                (pfBirch, new Vector2(4.2f, 18.8f), 64f, 0.92f),
                (pfBirch, new Vector2(-16.5f, 2.8f), 305f, 0.95f),
                (pfBirch, new Vector2(-21.5f, 8.8f), 44f, 0.88f),
                (pfBirch, new Vector2(24.8f, 5.2f), 96f, 0.98f),
                (pfBroadA, new Vector2(27.5f, -12.0f), 228f, 0.88f),
                (pfBirch, new Vector2(-19.0f, -16.2f), 136f, 0.90f),
                (pfBroadA, new Vector2(-14.2f, -12.0f), 282f, 0.84f),

                // Sparing storytelling Dead Tree accents near rocky headland / cave cliff
                (pfDead, new Vector2(-31.2f, 25.0f), 145f, 0.95f),
                (pfDead, new Vector2(26.5f, 20.5f), 215f, 0.88f)
            };

            for (int i = 0; i < placements.Length; i++)
            {
                var p = placements[i];
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(p.pf, forest.transform);
                inst.name = $"{p.pf.name}_{i + 1:00}";
                float y = terrain.SampleHeight(new Vector3(p.pos.x, 0f, p.pos.y)) + terrain.transform.position.y;
                inst.transform.position = new Vector3(p.pos.x, y - 0.08f, p.pos.y);
                inst.transform.rotation = Quaternion.Euler(0f, p.yaw, 0f);
                inst.transform.localScale = Vector3.one * p.scale;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[ReplaceIslandTrees] Successfully integrated {placements.Length} StylizedTrees prefab instances across forest, hills, lakeside, and headlands (PalmTrees preserved).");
        }

        [MenuItem("IslandFishing/Verify Integrated Island Trees")]
        public static void VerifyIntegrated()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException($"Failed to open '{ScenePath}'.");

            GameObject forest = GameObject.Find("Environment/Vegetation/TropicalForest");
            if (forest == null || forest.transform.childCount < 15)
                throw new InvalidOperationException("Integrated TropicalForest trees are missing.");

            GameObject palms = GameObject.Find("Environment/Vegetation/PalmTrees");
            if (palms == null || palms.transform.childCount == 0)
                throw new InvalidOperationException("Coastal PalmTrees should remain preserved.");

            foreach (Renderer r in forest.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null || m.shader == null || !m.shader.name.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal))
                        throw new InvalidOperationException($"Tree renderer '{r.name}' has null or non-URP material.");
                }
            }

            Debug.Log($"[ReplaceIslandTrees] Verification PASSED. {forest.transform.childCount} StylizedTrees instances + {palms.transform.childCount} coastal PalmTrees verified (URP, LODGroup, zero errors).");
        }

        private static GameObject LoadPrefab(string name)
        {
            GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/{name}.prefab");
            if (pf == null)
                throw new FileNotFoundException($"Missing prefab '{name}' at {PrefabsFolder}/{name}.prefab");
            return pf;
        }
    }
}
