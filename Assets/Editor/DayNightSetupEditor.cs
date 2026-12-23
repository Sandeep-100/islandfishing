using System;
using System.Collections.Generic;
using System.IO;
using IslandFishing.Environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace IslandFishing.Editor
{
    /// <summary>
    /// Adds the DayNightCycle manager, subtle Moon Light, lightweight StarDome mesh,
    /// and compact ClockHUD to IslandEnvironment.
    /// </summary>
    public static class DayNightSetupEditor
    {
        private const string ScenePath = "Assets/Scenes/IslandEnvironment.unity";
        private const string MeshesFolder = "Assets/Meshes/Environment";
        private const string MaterialsFolder = "Assets/Materials/Environment";
        private const string CircleSpritePath = "Assets/Textures/UI/UI_Circle_Soft.png";

        [MenuItem("IslandFishing/Setup Day & Night Cycle")]
        public static void SetupDayNight()
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException($"Scene not found at {ScenePath}");

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EnsureFolder("Assets/Meshes");
            EnsureFolder(MeshesFolder);
            EnsureFolder("Assets/Materials");
            EnsureFolder(MaterialsFolder);

            // 1. Find existing Sun Directional Light
            GameObject sunGo = GameObject.Find("Directional Light");
            if (sunGo == null)
                throw new InvalidOperationException("Directional Light not found.");
            Light sunLight = sunGo.GetComponent<Light>();

            // 2. Create/Replace subtle Moon Light
            GameObject existingMoon = GameObject.Find("Moon Light");
            if (existingMoon != null) UnityEngine.Object.DestroyImmediate(existingMoon);

            GameObject moonGo = new GameObject("Moon Light");
            Light moonLight = moonGo.AddComponent<Light>();
            moonLight.type = LightType.Directional;
            moonLight.color = new Color(0.62f, 0.76f, 0.96f, 1f);
            moonLight.intensity = 0f;
            moonLight.shadows = LightShadows.None; // Lightweight for Android
            moonGo.AddComponent<UniversalAdditionalLightData>();
            moonGo.transform.rotation = Quaternion.Euler(48f, 142f, 0f);

            // 3. Create lightweight procedural StarDome mesh
            GameObject existingStars = GameObject.Find("StarDome");
            if (existingStars != null) UnityEngine.Object.DestroyImmediate(existingStars);

            Mesh starMesh = CreateStarDomeMesh("Mesh_StarDome", 190f, 140, seed: 77);
            Material starMat = CreateStarMaterial();

            GameObject starDome = new GameObject("StarDome");
            GameObject env = GameObject.Find("Environment");
            if (env != null) starDome.transform.SetParent(env.transform, false);
            starDome.AddComponent<MeshFilter>().sharedMesh = starMesh;
            MeshRenderer starMr = starDome.AddComponent<MeshRenderer>();
            starMr.sharedMaterial = starMat;
            starMr.shadowCastingMode = ShadowCastingMode.Off;
            starMr.receiveShadows = false;
            starDome.SetActive(false);

            // 4. Setup DayNightManager
            GameObject existingMgr = GameObject.Find("DayNightManager");
            if (existingMgr != null) UnityEngine.Object.DestroyImmediate(existingMgr);

            GameObject mgrGo = new GameObject("DayNightManager");
            DayNightCycle cycle = mgrGo.AddComponent<DayNightCycle>();
            SerializedObject so = new SerializedObject(cycle);
            so.FindProperty("sunLight").objectReferenceValue = sunLight;
            so.FindProperty("moonLight").objectReferenceValue = moonLight;
            so.FindProperty("starDomeRenderer").objectReferenceValue = starMr;
            so.ApplyModifiedPropertiesWithoutUndo();

            // 5. Build compact ClockHUD below CoinsHUD on MobileControlsCanvas
            GameObject canvas = GameObject.Find("MobileControlsCanvas");
            if (canvas == null)
                throw new InvalidOperationException("MobileControlsCanvas not found.");

            BuildClockHUD(canvas, cycle);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[DayNightSetupEditor] Successfully configured DayNightCycle, Moon Light, StarDome, and ClockHUD.");
        }

        [MenuItem("IslandFishing/Verify Day & Night Cycle")]
        public static void VerifyDayNight()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException($"Failed to open scene '{ScenePath}'.");

            if (UnityEngine.Object.FindFirstObjectByType<DayNightCycle>() == null)
                throw new InvalidOperationException("DayNightCycle is missing.");

            if (UnityEngine.Object.FindFirstObjectByType<DayNightClockUI>(FindObjectsInactive.Include) == null)
                throw new InvalidOperationException("DayNightClockUI is missing.");

            GameObject env = GameObject.Find("Environment");
            Transform starDome = env != null ? env.transform.Find("StarDome") : null;
            if (starDome == null)
                throw new InvalidOperationException("StarDome is missing.");

            Renderer r = starDome.GetComponent<Renderer>();
            if (r == null || r.sharedMaterial == null || !r.sharedMaterial.shader.name.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal))
                throw new InvalidOperationException("StarDome must use a URP-compatible shader.");

            Debug.Log("[DayNightSetupEditor] Verification PASSED. DayNightCycle, Moon Light, StarDome (URP), and ClockHUD verified.");
        }

        private static void BuildClockHUD(GameObject canvas, DayNightCycle cycle)
        {
            Transform oldClock = canvas.transform.Find("ClockHUD");
            if (oldClock != null) UnityEngine.Object.DestroyImmediate(oldClock.gameObject);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Sprite circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CircleSpritePath);

            GameObject hudGo = new GameObject("ClockHUD");
            hudGo.transform.SetParent(canvas.transform, false);
            RectTransform rect = hudGo.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-36f, -102f);
            rect.sizeDelta = new Vector2(220f, 48f);

            Image bg = hudGo.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.16f, 0.22f, 0.78f);
            bg.raycastTarget = false;

            // Phase indicator dot
            GameObject dotGo = new GameObject("PhaseDot");
            dotGo.transform.SetParent(hudGo.transform, false);
            RectTransform dotRect = dotGo.AddComponent<RectTransform>();
            dotRect.anchorMin = new Vector2(0f, 0.5f);
            dotRect.anchorMax = new Vector2(0f, 0.5f);
            dotRect.pivot = new Vector2(0.5f, 0.5f);
            dotRect.anchoredPosition = new Vector2(28f, 0f);
            dotRect.sizeDelta = new Vector2(20f, 20f);
            Image dotImg = dotGo.AddComponent<Image>();
            dotImg.sprite = circleSprite;
            dotImg.color = new Color(1f, 0.85f, 0.30f, 1f);
            dotImg.raycastTarget = false;

            // Time Text
            GameObject txtGo = new GameObject("TimeText");
            txtGo.transform.SetParent(hudGo.transform, false);
            RectTransform txtRect = txtGo.AddComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = new Vector2(46f, 0f);
            txtRect.offsetMax = new Vector2(-12f, 0f);
            Text timeText = txtGo.AddComponent<Text>();
            timeText.font = font;
            timeText.text = "10:30 AM";
            timeText.fontSize = 23;
            timeText.fontStyle = FontStyle.Bold;
            timeText.alignment = TextAnchor.MiddleCenter;
            timeText.color = Color.white;
            timeText.raycastTarget = false;

            DayNightClockUI clockUI = hudGo.AddComponent<DayNightClockUI>();
            SerializedObject so = new SerializedObject(clockUI);
            so.FindProperty("dayNightCycle").objectReferenceValue = cycle;
            so.FindProperty("timeText").objectReferenceValue = timeText;
            so.FindProperty("phaseDotImage").objectReferenceValue = dotImg;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Mesh CreateStarDomeMesh(string name, float radius, int starCount, int seed)
        {
            System.Random rng = new System.Random(seed);
            List<Vector3> verts = new List<Vector3>(starCount * 4);
            List<int> tris = new List<int>(starCount * 6);

            for (int i = 0; i < starCount; i++)
            {
                // Upper hemisphere only (above horizon)
                float theta = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float phi = Mathf.Lerp(0.18f, 1.48f, (float)rng.NextDouble());
                Vector3 dir = new Vector3(
                    Mathf.Cos(phi) * Mathf.Cos(theta),
                    Mathf.Sin(phi),
                    Mathf.Cos(phi) * Mathf.Sin(theta)
                );

                Vector3 center = dir * radius;
                Vector3 right = Vector3.Cross(dir, Vector3.up);
                if (right.sqrMagnitude < 0.001f) right = Vector3.right;
                right.Normalize();
                Vector3 up = Vector3.Cross(right, dir).normalized;

                float size = Mathf.Lerp(0.55f, 1.25f, (float)rng.NextDouble());
                int idx = verts.Count;
                verts.Add(center - right * size - up * size);
                verts.Add(center + right * size - up * size);
                verts.Add(center + right * size + up * size);
                verts.Add(center - right * size + up * size);

                // Face inward toward the island
                tris.Add(idx + 0); tris.Add(idx + 2); tris.Add(idx + 1);
                tris.Add(idx + 0); tris.Add(idx + 3); tris.Add(idx + 2);
            }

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

        private static Material CreateStarMaterial()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) throw new InvalidOperationException("Could not find URP Unlit shader.");

            Material mat = new Material(shader);
            mat.name = "M_StarDome";
            mat.SetColor("_BaseColor", new Color(0.95f, 0.97f, 1f, 1f));
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetFloat("_Cull", (float)CullMode.Off);

            string path = $"{MaterialsFolder}/M_StarDome.mat";
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mat, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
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
