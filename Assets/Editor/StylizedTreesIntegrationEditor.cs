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
    /// Inspects the imported StylizedTrees pack, creates URP alpha-clipped materials (using copied
    /// Android-optimized textures so ThirdParty originals stay untouched), builds 5 reusable prefabs
    /// in Assets/Environment/Prefabs/Trees/, and places a small test grove in IslandEnvironment.
    /// </summary>
    public static class StylizedTreesIntegrationEditor
    {
        private const string ScenePath = "Assets/Scenes/IslandEnvironment.unity";
        private const string PackRoot = "Assets/ThirdParty/StylizedTrees/Textured Stylized Trees - May 2020/Textured Stylized Trees - May 2020";
        private const string FbxFolder = PackRoot + "/FBX";
        private const string TexSourceFolder = PackRoot + "/Textures";

        private const string OutPrefabsFolder = "Assets/Environment/Prefabs/Trees";
        private const string OutMaterialsFolder = "Assets/Environment/Materials/Trees";
        private const string OutTexturesFolder = "Assets/Environment/Textures/Trees";

        [MenuItem("IslandFishing/Inspect & Integrate StylizedTrees (Test Area)")]
        public static void InspectAndIntegrate()
        {
            // PHASE 1: Inspect all FBX models and report counts/bounds/pivots
            string[] fbxGuids = AssetDatabase.FindAssets("t:Model", new[] { FbxFolder });
            Debug.Log($"[StylizedTrees] PHASE 1 INSPECTION — Found {fbxGuids.Length} FBX models in pack (skipping OBJ/MTL/Blend duplicates).");

            int maxTris = 0;
            int minTris = int.MaxValue;
            string tallestInfo = "";
            float maxHeight = 0f;

            foreach (string guid in fbxGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model == null) continue;

                int tris = 0;
                int verts = 0;
                Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
                bool hasBounds = false;

                foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    tris += mf.sharedMesh.triangles.Length / 3;
                    verts += mf.sharedMesh.vertexCount;
                    Bounds b = mf.sharedMesh.bounds;
                    if (!hasBounds) { bounds = b; hasBounds = true; }
                    else bounds.Encapsulate(b);
                }

                if (tris > maxTris) maxTris = tris;
                if (tris < minTris) minTris = tris;
                if (bounds.size.y > maxHeight)
                {
                    maxHeight = bounds.size.y;
                    tallestInfo = $"{Path.GetFileName(path)} ({bounds.size.y:0.00}m)";
                }

                // Log details for the 5 selected candidates
                string fn = Path.GetFileName(path);
                if (fn == "Tree_1.fbx" || fn == "Tree_5.fbx" || fn == "Birch_2.fbx" || fn == "Pine_1.fbx" || fn == "DeadTree_2.fbx")
                {
                    Debug.Log($"[StylizedTrees] Candidate {fn}: tris={tris}, verts={verts}, size=({bounds.size.x:0.00}, {bounds.size.y:0.00}, {bounds.size.z:0.00}), minY={bounds.min.y:0.00}");
                }
            }

            Debug.Log($"[StylizedTrees] Triangle range across all FBX models: {minTris}–{maxTris} tris. Tallest: {tallestInfo}");

            // PHASE 2: Copy & optimize textures for Android (do NOT touch ThirdParty originals)
            EnsureFolder("Assets/Environment");
            EnsureFolder("Assets/Environment/Textures");
            EnsureFolder(OutTexturesFolder);
            EnsureFolder("Assets/Environment/Materials");
            EnsureFolder(OutMaterialsFolder);
            EnsureFolder("Assets/Environment/Prefabs");
            EnsureFolder(OutPrefabsFolder);

            Texture2D treeBarkTex = CopyAndOptimizeTexture("Tree_Bark.jpg", false);
            Texture2D birchBarkTex = CopyAndOptimizeTexture("Birch_Bark.png", false);
            Texture2D treeLeavesTex = CopyAndOptimizeTexture("Tree_Leaves.png", true);
            Texture2D birchLeavesTex = CopyAndOptimizeTexture("Birch_Leaves_Green.png", true);
            Texture2D pineLeavesTex = CopyAndOptimizeTexture("Pine_Leaves.png", true);
            Texture2D deadBarkTex = CopyAndOptimizeTexture("Color Variations/Bark_Dead.png", false, "Bark_Dead.png");

            // URP GPU-instanced materials
            Material matTreeBark = CreateBarkMaterial("M_ST_TreeBark", treeBarkTex);
            Material matBirchBark = CreateBarkMaterial("M_ST_BirchBark", birchBarkTex);
            Material matDeadBark = CreateBarkMaterial("M_ST_DeadBark", deadBarkTex);
            Material matTreeLeaves = CreateLeafCutoutMaterial("M_ST_TreeLeaves", treeLeavesTex, 0.42f);
            Material matBirchLeaves = CreateLeafCutoutMaterial("M_ST_BirchLeaves_Green", birchLeavesTex, 0.40f);
            Material matPineLeaves = CreateLeafCutoutMaterial("M_ST_PineLeaves", pineLeavesTex, 0.40f);

            // PHASE 3: Create 5 reusable prefabs in Assets/Environment/Prefabs/Trees/
            // Normalize heights cleanly using upright Renderer bounds (FBX exports are ~0.04-0.09m raw!)
            GameObject pfBroadA = CreateTreePrefab("PF_Tree_Broadleaf_A", "Tree_1.fbx", matTreeBark, matTreeLeaves, 0.36f, 3.2f, 6.2f);
            GameObject pfBroadB = CreateTreePrefab("PF_Tree_Broadleaf_B", "Tree_5.fbx", matTreeBark, matTreeLeaves, 0.34f, 3.0f, 5.8f);
            GameObject pfBirch = CreateTreePrefab("PF_Tree_Birch_Green", "Birch_2.fbx", matBirchBark, matBirchLeaves, 0.24f, 3.2f, 6.8f);
            GameObject pfPine = CreateTreePrefab("PF_Tree_Pine_Tall", "Pine_1.fbx", matTreeBark, matPineLeaves, 0.32f, 3.8f, 8.2f);
            GameObject pfDead = CreateTreePrefab("PF_Tree_Dead_Accent", "DeadTree_2.fbx", matDeadBark, null, 0.28f, 2.8f, 5.0f);

            // PHASE 4: Place small test area in IslandEnvironment (do NOT replace existing vegetation!)
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException($"Scene not found at {ScenePath}");

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject env = GameObject.Find("Environment");
            Terrain terrain = UnityEngine.Object.FindFirstObjectByType<Terrain>();
            if (env == null || terrain == null)
                throw new InvalidOperationException("Environment or Terrain not found.");

            Transform oldTest = env.transform.Find("StylizedTreeTestArea");
            if (oldTest != null) UnityEngine.Object.DestroyImmediate(oldTest.gameObject);

            GameObject testArea = new GameObject("StylizedTreeTestArea");
            testArea.transform.SetParent(env.transform, false);

            // Clear sunlit open meadow/edge spot so user can inspect all 5 varieties side by side
            PlacePrefab(pfBroadA, testArea.transform, terrain, new Vector2(-12.5f, -5.0f), 15f, 1.0f);
            PlacePrefab(pfBroadB, testArea.transform, terrain, new Vector2(-6.5f, -4.5f), 110f, 1.0f);
            PlacePrefab(pfBirch, testArea.transform, terrain, new Vector2(-10.5f, -1.0f), 210f, 1.0f);
            PlacePrefab(pfPine, testArea.transform, terrain, new Vector2(-15.5f, -1.5f), 45f, 1.0f);
            PlacePrefab(pfDead, testArea.transform, terrain, new Vector2(-4.2f, -1.2f), 140f, 1.0f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[StylizedTrees] PHASE 2–5 COMPLETE. Created 6 URP materials, 5 Android-optimized prefabs in Assets/Environment/Prefabs/Trees/, and placed test grove under Environment/StylizedTreeTestArea.");
        }

        [MenuItem("IslandFishing/Verify StylizedTrees Test Integration")]
        public static void VerifyIntegration()
        {
            string[] prefabs =
            {
                "PF_Tree_Broadleaf_A",
                "PF_Tree_Broadleaf_B",
                "PF_Tree_Birch_Green",
                "PF_Tree_Pine_Tall",
                "PF_Tree_Dead_Accent"
            };

            foreach (string name in prefabs)
            {
                GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{OutPrefabsFolder}/{name}.prefab");
                if (pf == null)
                    throw new InvalidOperationException($"Missing prefab '{name}' in {OutPrefabsFolder}.");

                foreach (Renderer r in pf.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (Material m in r.sharedMaterials)
                    {
                        if (m == null || m.shader == null || !m.shader.name.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal))
                            throw new InvalidOperationException($"Prefab '{name}' renderer '{r.name}' has invalid or non-URP material.");
                    }
                }
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException($"Failed to open '{ScenePath}'.");

            GameObject testArea = GameObject.Find("Environment/StylizedTreeTestArea");
            if (testArea == null || testArea.transform.childCount < 5)
                throw new InvalidOperationException("Environment/StylizedTreeTestArea must contain all 5 test tree instances.");

            Debug.Log("[StylizedTrees] Verification PASSED. All 5 URP prefabs and test area instances verified.");
        }

        private static GameObject CreateTreePrefab(string prefabName, string fbxFileName, Material barkMat, Material leafMat, float colliderRadius, float colliderHeight, float targetHeightMeters)
        {
            string fbxPath = $"{FbxFolder}/{fbxFileName}";
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null)
                throw new FileNotFoundException($"FBX not found at {fbxPath}");

            GameObject root = new GameObject(prefabName);
            GameObject visual = UnityEngine.Object.Instantiate(fbx, root.transform, false);
            visual.name = "Model";

            // First pass: assign URP materials and measure raw upright bounds
            Bounds rawBounds = new Bounds(Vector3.zero, Vector3.zero);
            bool hasBounds = false;
            List<Renderer> lodRenderers = new List<Renderer>();

            foreach (Renderer r in visual.GetComponentsInChildren<Renderer>(true))
            {
                lodRenderers.Add(r);
                Material[] srcMats = r.sharedMaterials;
                Material[] newMats = new Material[srcMats.Length];
                for (int i = 0; i < srcMats.Length; i++)
                {
                    string mn = srcMats[i] != null ? srcMats[i].name.ToLowerInvariant() : "";
                    bool isLeaf = leafMat != null && (mn.Contains("leaf") || mn.Contains("leaves") || mn.Contains("foliage") || mn.Contains("pine") || i > 0);
                    newMats[i] = isLeaf ? leafMat : barkMat;
                }
                r.sharedMaterials = newMats;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;

                if (!hasBounds) { rawBounds = r.bounds; hasBounds = true; }
                else rawBounds.Encapsulate(r.bounds);
            }

            if (hasBounds && rawBounds.size.y > 0.0001f)
            {
                float normScale = targetHeightMeters / rawBounds.size.y;
                visual.transform.localScale = visual.transform.localScale * normScale;

                // Recompute grounded offset after scaling
                Bounds scaledBounds = new Bounds(Vector3.zero, Vector3.zero);
                bool sbInit = false;
                foreach (Renderer r in lodRenderers)
                {
                    if (!sbInit) { scaledBounds = r.bounds; sbInit = true; }
                    else scaledBounds.Encapsulate(r.bounds);
                }
                visual.transform.localPosition = new Vector3(0f, -scaledBounds.min.y, 0f);
                Debug.Log($"[StylizedTrees] Built {prefabName}: rawH={rawBounds.size.y:0.000}m -> scale={normScale:0.00} -> finalH={scaledBounds.size.y:0.00}m");
            }

            // Trunk-only lightweight CapsuleCollider
            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.radius = colliderRadius;
            col.height = colliderHeight;
            col.center = new Vector3(0f, colliderHeight * 0.5f, 0f);

            // Android-friendly LODGroup (smoothly culls very distant trees)
            LODGroup lod = root.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.08f, lodRenderers.ToArray()) });
            lod.RecalculateBounds();

            string prefabPath = $"{OutPrefabsFolder}/{prefabName}.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static void PlacePrefab(GameObject prefab, Transform parent, Terrain terrain, Vector2 xz, float yaw, float scale)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            float y = terrain.SampleHeight(new Vector3(xz.x, 0f, xz.y)) + terrain.transform.position.y;
            inst.transform.position = new Vector3(xz.x, y - 0.06f, xz.y);
            inst.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            inst.transform.localScale = Vector3.one * scale;
        }

        private static Texture2D CopyAndOptimizeTexture(string relPath, bool hasAlpha, string destFileName = null)
        {
            string srcPath = $"{TexSourceFolder}/{relPath}";
            string fileName = destFileName ?? Path.GetFileName(relPath);
            string dstPath = $"{OutTexturesFolder}/{fileName}";

            if (!File.Exists(srcPath))
            {
                Debug.LogWarning($"[StylizedTrees] Missing texture at {srcPath}");
                return null;
            }

            File.Copy(srcPath, dstPath, overwrite: true);
            AssetDatabase.ImportAsset(dstPath, ImportAssetOptions.ForceUpdate);

            TextureImporter imp = AssetImporter.GetAtPath(dstPath) as TextureImporter;
            if (imp != null)
            {
                imp.maxTextureSize = 512;
                imp.mipmapEnabled = true;
                imp.alphaIsTransparency = hasAlpha;
                imp.textureCompression = TextureImporterCompression.Compressed;
                TextureImporterPlatformSettings android = imp.GetPlatformTextureSettings("Android");
                android.overridden = true;
                android.maxTextureSize = 512;
                android.format = hasAlpha ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_6x6;
                imp.SetPlatformTextureSettings(android);
                imp.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(dstPath);
        }

        private static Material CreateBarkMaterial(string name, Texture2D tex)
        {
            Material m = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"))
            {
                name = name,
                enableInstancing = true
            };
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.08f);
            m.SetFloat("_SpecularHighlights", 0f);
            m.SetColor("_SpecColor", Color.black);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            SaveOrReplaceAsset(m, $"{OutMaterialsFolder}/{name}.mat");
            return AssetDatabase.LoadAssetAtPath<Material>($"{OutMaterialsFolder}/{name}.mat");
        }

        private static Material CreateLeafCutoutMaterial(string name, Texture2D tex, float cutoff)
        {
            Material m = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"))
            {
                name = name,
                enableInstancing = true
            };
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.08f);
            m.SetFloat("_SpecularHighlights", 0f);
            m.SetColor("_SpecColor", Color.black);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", cutoff);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", (float)CullMode.Off);
            m.renderQueue = (int)RenderQueue.AlphaTest;
            SaveOrReplaceAsset(m, $"{OutMaterialsFolder}/{name}.mat");
            return AssetDatabase.LoadAssetAtPath<Material>($"{OutMaterialsFolder}/{name}.mat");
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
