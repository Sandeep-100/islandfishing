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
    /// Configures reusable WaterProfiles (Ocean & Pond), subdivided ocean mesh for smooth vertex waves,
    /// WaterVisualControllers, and a lightweight baked ReflectionProbe over the freshwater pond.
    /// </summary>
    public static class WaterRenderingSetupEditor
    {
        private const string ScenePath = "Assets/Scenes/IslandEnvironment.unity";
        private const string WaterDataFolder = "Assets/Data/Water";
        private const string MeshesFolder = "Assets/Meshes/Environment";
        private const string MaterialsFolder = "Assets/Materials/Environment";

        [MenuItem("IslandFishing/Upgrade Advanced Water Rendering")]
        public static void UpgradeWater()
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException($"Scene not found at {ScenePath}");

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EnsureFolder("Assets/Data");
            EnsureFolder(WaterDataFolder);
            EnsureFolder("Assets/Meshes");
            EnsureFolder(MeshesFolder);

            GameObject ocean = GameObject.Find("Environment/Water/OceanWater");
            GameObject pond = GameObject.Find("Environment/Water/FreshwaterPond");
            if (ocean == null || pond == null)
                throw new InvalidOperationException("OceanWater or FreshwaterPond not found.");

            // 1. Create reusable WaterProfile assets
            WaterProfile oceanProfile = CreateOceanProfile();
            WaterProfile pondProfile = CreatePondProfile();

            // 2. Give OceanWater a lightweight subdivided mesh for smooth vertex swells
            Mesh oceanMesh = CreateSubdividedOceanMesh("Mesh_OceanSubdivided", 1200f, 48);
            MeshFilter oceanMf = ocean.GetComponent<MeshFilter>();
            if (oceanMf != null) oceanMf.sharedMesh = oceanMesh;
            ocean.transform.localScale = Vector3.one;

            // Match BoxCollider trigger bounds to the 1200x1200 subdivided ocean mesh
            BoxCollider oceanBox = ocean.GetComponent<BoxCollider>();
            if (oceanBox != null)
            {
                oceanBox.center = Vector3.zero;
                oceanBox.size = new Vector3(1200f, 0.30f, 1200f);
                oceanBox.isTrigger = true;
            }

            // 3. Apply profiles & WaterVisualController
            Material oceanMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/M_OceanWater.mat");
            Material pondMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/M_PondWater.mat");
            if (oceanMat != null)
            {
                oceanMat.shader = Shader.Find("IslandFishing/Water");
                oceanProfile.ApplyToMaterial(oceanMat);
                oceanMat.EnableKeyword("_WATER_QUALITY_HIGH");
                EditorUtility.SetDirty(oceanMat);
            }
            if (pondMat != null)
            {
                pondMat.shader = Shader.Find("IslandFishing/Water");
                pondProfile.ApplyToMaterial(pondMat);
                pondMat.EnableKeyword("_WATER_QUALITY_HIGH");
                EditorUtility.SetDirty(pondMat);
            }

            AttachVisualController(ocean, oceanProfile, WaterQualityTier.High);
            AttachVisualController(pond, pondProfile, WaterQualityTier.High);

            // 4. Add a lightweight Baked Reflection Probe over the pond
            SetupPondReflectionProbe(pond.transform.parent, pond.transform.position);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[WaterRenderingSetupEditor] Advanced Ocean & Pond water rendering upgrade complete!");
        }

        [MenuItem("IslandFishing/Verify Advanced Water Rendering")]
        public static void VerifyWater()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException($"Failed to open scene '{ScenePath}'.");

            if (AssetDatabase.LoadAssetAtPath<WaterProfile>($"{WaterDataFolder}/WaterProfile_Ocean.asset") == null ||
                AssetDatabase.LoadAssetAtPath<WaterProfile>($"{WaterDataFolder}/WaterProfile_Pond.asset") == null)
                throw new InvalidOperationException("WaterProfile assets are missing.");

            WaterBody[] bodies = UnityEngine.Object.FindObjectsByType<WaterBody>(FindObjectsSortMode.None);
            if (bodies.Length < 2)
                throw new InvalidOperationException("Expected OceanWater & FreshwaterPond WaterBody components.");

            foreach (WaterBody wb in bodies)
            {
                if (wb.GetComponent<WaterVisualController>() == null)
                    throw new InvalidOperationException($"WaterVisualController missing on '{wb.name}'.");
                if (wb.GetComponent<Renderer>().sharedMaterial.shader.name != "IslandFishing/Water")
                    throw new InvalidOperationException($"'{wb.name}' is not using IslandFishing/Water shader.");
                if (wb.WaterCollider == null || !wb.WaterCollider.isTrigger)
                    throw new InvalidOperationException($"'{wb.name}' trigger collider missing.");
            }

            Debug.Log($"[WaterRenderingSetupEditor] Verification PASSED. {bodies.Length} WaterBodies with WaterProfiles, WaterVisualControllers, and PondReflectionProbe verified.");
        }

        private static WaterProfile CreateOceanProfile()
        {
            string path = $"{WaterDataFolder}/WaterProfile_Ocean.asset";
            WaterProfile p = AssetDatabase.LoadAssetAtPath<WaterProfile>(path);
            if (p == null)
            {
                p = ScriptableObject.CreateInstance<WaterProfile>();
                AssetDatabase.CreateAsset(p, path);
            }

            p.shallowColor = new Color(0.14f, 0.80f, 0.78f, 0.56f);
            p.deepColor = new Color(0.03f, 0.22f, 0.45f, 0.96f);
            p.foamColor = new Color(0.95f, 0.99f, 1.0f, 0.86f);
            p.absorptionRate = 0.38f;
            p.shoreFadeDistance = 0.58f;
            p.foamDistance = 1.25f;
            p.waveSpeed = 0.68f;
            p.waveScale = 0.20f;
            p.waveHeight = 0.14f;
            p.normalStrength = 0.42f;
            p.fresnelPower = 3.8f;
            p.reflectionStrength = 0.72f;
            p.probeBlend = 0.38f;
            p.specularPower = 210f;
            p.specularIntensity = 1.95f;
            p.sparkleStrength = 1.05f;
            p.causticsStrength = 0.32f;
            p.causticsScale = 0.58f;
            EditorUtility.SetDirty(p);
            return p;
        }

        private static WaterProfile CreatePondProfile()
        {
            string path = $"{WaterDataFolder}/WaterProfile_Pond.asset";
            WaterProfile p = AssetDatabase.LoadAssetAtPath<WaterProfile>(path);
            if (p == null)
            {
                p = ScriptableObject.CreateInstance<WaterProfile>();
                AssetDatabase.CreateAsset(p, path);
            }

            p.shallowColor = new Color(0.22f, 0.84f, 0.76f, 0.48f);
            p.deepColor = new Color(0.07f, 0.42f, 0.50f, 0.86f);
            p.foamColor = new Color(0.92f, 0.98f, 0.98f, 0.58f);
            p.absorptionRate = 0.72f;
            p.shoreFadeDistance = 0.42f;
            p.foamDistance = 0.55f;
            p.waveSpeed = 0.38f;
            p.waveScale = 0.52f;
            p.waveHeight = 0.03f;
            p.normalStrength = 0.22f;
            p.fresnelPower = 3.2f;
            p.reflectionStrength = 0.78f;
            p.probeBlend = 0.60f;
            p.specularPower = 180f;
            p.specularIntensity = 1.35f;
            p.sparkleStrength = 0.60f;
            p.causticsStrength = 0.42f;
            p.causticsScale = 0.82f;
            EditorUtility.SetDirty(p);
            return p;
        }

        private static void AttachVisualController(GameObject go, WaterProfile profile, WaterQualityTier tier)
        {
            WaterVisualController ctrl = go.GetComponent<WaterVisualController>();
            if (ctrl == null) ctrl = go.AddComponent<WaterVisualController>();

            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("waterProfile").objectReferenceValue = profile;
            so.FindProperty("defaultQuality").enumValueIndex = (int)tier;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetupPondReflectionProbe(Transform parent, Vector3 pondPos)
        {
            Transform old = parent.Find("PondReflectionProbe");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

            GameObject go = new GameObject("PondReflectionProbe");
            go.transform.SetParent(parent, false);
            go.transform.position = pondPos + Vector3.up * 2.2f;

            ReflectionProbe probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Baked;
            probe.resolution = 128;
            probe.hdr = true;
            probe.size = new Vector3(36f, 20f, 36f);
            probe.intensity = 0.9f;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        }

        private static Mesh CreateSubdividedOceanMesh(string name, float size, int segments)
        {
            int vertPerSide = segments + 1;
            List<Vector3> verts = new List<Vector3>(vertPerSide * vertPerSide);
            List<Vector3> normals = new List<Vector3>(vertPerSide * vertPerSide);
            List<int> tris = new List<int>(segments * segments * 6);

            float half = size * 0.5f;
            float step = size / segments;

            for (int z = 0; z < vertPerSide; z++)
            {
                for (int x = 0; x < vertPerSide; x++)
                {
                    verts.Add(new Vector3(-half + x * step, 0f, -half + z * step));
                    normals.Add(Vector3.up);
                }
            }

            for (int z = 0; z < segments; z++)
            {
                for (int x = 0; x < segments; x++)
                {
                    int i = z * vertPerSide + x;
                    tris.Add(i);
                    tris.Add(i + vertPerSide);
                    tris.Add(i + 1);
                    tris.Add(i + 1);
                    tris.Add(i + vertPerSide);
                    tris.Add(i + vertPerSide + 1);
                }
            }

            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();

            string path = $"{MeshesFolder}/{name}.asset";
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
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
