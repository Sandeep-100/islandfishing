using System;
using System.IO;
using IslandFishing.Fishing;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace IslandFishing.Editor
{
    /// <summary>
    /// Creates the initial FishData ScriptableObjects (Bluegill, Golden Perch, Silver Trout),
    /// configures water body fish pools, Reel Progress & Catch Result UI, and 3D fish preview.
    /// </summary>
    public static class FishSpeciesSetupEditor
    {
        private const string ScenePath = "Assets/Scenes/IslandEnvironment.unity";
        private const string FishDataFolder = "Assets/Data/Fish";
        private const string FishingMaterialsFolder = "Assets/Materials/Fishing";

        [MenuItem("IslandFishing/Setup Fish Species & Catch System")]
        public static void SetupFishSpecies()
        {
            if (!File.Exists(ScenePath))
            {
                throw new FileNotFoundException($"Scene not found at {ScenePath}");
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EnsureFolder("Assets/Data");
            EnsureFolder(FishDataFolder);
            EnsureFolder("Assets/Materials");
            EnsureFolder(FishingMaterialsFolder);

            // 1. Create the 3 FishData ScriptableObjects
            FishData bluegill = CreateOrUpdateFishData(
                "Fish_Bluegill", "Bluegill", FishRarity.Common,
                new Color(0.28f, 0.56f, 0.82f, 1f),
                0.25f, 0.90f, 12, 0.20f, 0.18f, 65f
            );

            FishData goldenPerch = CreateOrUpdateFishData(
                "Fish_GoldenPerch", "Golden Perch", FishRarity.Uncommon,
                new Color(0.95f, 0.75f, 0.22f, 1f),
                0.60f, 2.20f, 35, 0.50f, 0.45f, 25f
            );

            FishData silverTrout = CreateOrUpdateFishData(
                "Fish_SilverTrout", "Silver Trout", FishRarity.Rare,
                new Color(0.72f, 0.88f, 0.96f, 1f),
                1.40f, 4.50f, 85, 0.85f, 0.78f, 10f
            );

            // 2. Configure WaterBody fish availability independently
            GameObject pond = GameObject.Find("Environment/Water/FreshwaterPond");
            GameObject ocean = GameObject.Find("Environment/Water/OceanWater");

            if (pond != null && pond.GetComponent<WaterBody>() != null)
            {
                SetFishPool(pond.GetComponent<WaterBody>(), "availableFish", new[] { bluegill, goldenPerch, silverTrout });
            }

            if (ocean != null && ocean.GetComponent<WaterBody>() != null)
            {
                // Ocean favors Golden Perch & Silver Trout slightly more while keeping all 3 configurable
                SetFishPool(ocean.GetComponent<WaterBody>(), "availableFish", new[] { goldenPerch, silverTrout, bluegill });
            }

            // 3. Configure FishSelectionSystem & 3D FishPreview on Player
            GameObject player = GameObject.Find("Player");
            if (player == null)
                throw new InvalidOperationException("Player not found in IslandEnvironment.");

            FishSelectionSystem selection = player.GetComponent<FishSelectionSystem>();
            if (selection == null)
                selection = player.AddComponent<FishSelectionSystem>();

            SetFishPool(selection, "defaultFishPool", new[] { bluegill, goldenPerch, silverTrout });

            SetupFishPreview(player, out GameObject previewRoot, out Renderer[] previewRenderers);

            FishingController controller = player.GetComponent<FishingController>();
            if (controller == null)
                throw new InvalidOperationException("FishingController not found on Player.");

            SerializedObject ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("fishPreviewRoot").objectReferenceValue = previewRoot;
            SerializedProperty rendProp = ctrlSo.FindProperty("fishPreviewRenderers");
            rendProp.arraySize = previewRenderers.Length;
            for (int i = 0; i < previewRenderers.Length; i++)
            {
                rendProp.GetArrayElementAtIndex(i).objectReferenceValue = previewRenderers[i];
            }
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            // 4. Add Reel Progress Bar & Catch Result Card to MobileControlsCanvas
            GameObject canvas = GameObject.Find("MobileControlsCanvas");
            if (canvas == null)
                throw new InvalidOperationException("MobileControlsCanvas not found.");

            FishingUI fishingUI = canvas.GetComponent<FishingUI>();
            if (fishingUI == null)
                throw new InvalidOperationException("FishingUI not found on MobileControlsCanvas.");

            SetupReelProgressAndCatchCard(canvas, fishingUI);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[FishSpeciesSetupEditor] Successfully configured Bluegill, Golden Perch, Silver Trout, Reel Progress UI, Catch Card, and 3D Fish Preview.");
        }

        [MenuItem("IslandFishing/Verify Fish Species Setup")]
        public static void VerifyFishSpeciesSetup()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException($"Failed to open scene '{ScenePath}'.");

            string[] fishAssets = { "Fish_Bluegill", "Fish_GoldenPerch", "Fish_SilverTrout" };
            foreach (string assetName in fishAssets)
            {
                FishData fd = AssetDatabase.LoadAssetAtPath<FishData>($"{FishDataFolder}/{assetName}.asset");
                if (fd == null)
                    throw new InvalidOperationException($"Missing FishData asset '{assetName}'.");
            }

            WaterBody[] bodies = UnityEngine.Object.FindObjectsByType<WaterBody>(FindObjectsSortMode.None);
            foreach (WaterBody wb in bodies)
            {
                if (wb.AvailableFish == null || wb.AvailableFish.Count == 0)
                    throw new InvalidOperationException($"WaterBody '{wb.gameObject.name}' has no available fish configured.");
            }

            FishSelectionSystem selection = UnityEngine.Object.FindFirstObjectByType<FishSelectionSystem>();
            if (selection == null)
                throw new InvalidOperationException("FishSelectionSystem is missing on Player.");

            FishingUI ui = UnityEngine.Object.FindFirstObjectByType<FishingUI>(FindObjectsInactive.Include);
            if (ui == null)
                throw new InvalidOperationException("FishingUI is missing.");

            Debug.Log($"[FishSpeciesSetupEditor] Verification PASSED. 3 FishData assets, {bodies.Length} WaterBody fish pools, FishSelectionSystem, and Catch UI verified.");
        }

        private static FishData CreateOrUpdateFishData(
            string assetName,
            string fishName,
            FishRarity rarity,
            Color tint,
            float minWeight,
            float maxWeight,
            int baseValue,
            float difficulty,
            float resistance,
            float spawnWeight)
        {
            string path = $"{FishDataFolder}/{assetName}.asset";
            FishData data = AssetDatabase.LoadAssetAtPath<FishData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<FishData>();
                AssetDatabase.CreateAsset(data, path);
            }

            SerializedObject so = new SerializedObject(data);
            so.FindProperty("fishName").stringValue = fishName;
            so.FindProperty("rarity").enumValueIndex = (int)rarity;
            so.FindProperty("previewTint").colorValue = tint;
            so.FindProperty("minWeightKg").floatValue = minWeight;
            so.FindProperty("maxWeightKg").floatValue = maxWeight;
            so.FindProperty("baseSellingValue").intValue = baseValue;
            so.FindProperty("catchDifficulty").floatValue = difficulty;
            so.FindProperty("resistance").floatValue = resistance;
            so.FindProperty("spawnWeight").floatValue = spawnWeight;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(data);
            return data;
        }

        private static void SetFishPool(UnityEngine.Object target, string propertyName, FishData[] fish)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(propertyName);
            prop.arraySize = fish.Length;
            for (int i = 0; i < fish.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = fish[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetupFishPreview(GameObject player, out GameObject previewRoot, out Renderer[] renderers)
        {
            Transform existing = player.transform.Find("FishPreview");
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }

            Material mat = CreateSimpleLitMaterial("M_FishPreview", Color.white, 0.35f);

            previewRoot = new GameObject("FishPreview");
            previewRoot.transform.SetParent(player.transform, false);
            previewRoot.transform.localPosition = new Vector3(0f, 2.25f, 0.95f);

            // Stylized Fish Body
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "FishBody";
            body.transform.SetParent(previewRoot.transform, false);
            body.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            body.transform.localScale = new Vector3(0.24f, 0.36f, 0.16f);
            body.GetComponent<MeshRenderer>().sharedMaterial = mat;
            UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());

            // Tail Fin
            GameObject tail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tail.name = "TailFin";
            tail.transform.SetParent(previewRoot.transform, false);
            tail.transform.localPosition = new Vector3(-0.36f, 0f, 0f);
            tail.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            tail.transform.localScale = new Vector3(0.18f, 0.18f, 0.04f);
            tail.GetComponent<MeshRenderer>().sharedMaterial = mat;
            UnityEngine.Object.DestroyImmediate(tail.GetComponent<Collider>());

            // Dorsal Fin
            GameObject dorsal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dorsal.name = "DorsalFin";
            dorsal.transform.SetParent(previewRoot.transform, false);
            dorsal.transform.localPosition = new Vector3(0.02f, 0.14f, 0f);
            dorsal.transform.localRotation = Quaternion.Euler(0f, 0f, -25f);
            dorsal.transform.localScale = new Vector3(0.16f, 0.12f, 0.03f);
            dorsal.GetComponent<MeshRenderer>().sharedMaterial = mat;
            UnityEngine.Object.DestroyImmediate(dorsal.GetComponent<Collider>());

            previewRoot.SetActive(false);
            renderers = new Renderer[]
            {
                body.GetComponent<MeshRenderer>(),
                tail.GetComponent<MeshRenderer>(),
                dorsal.GetComponent<MeshRenderer>()
            };
        }

        private static void SetupReelProgressAndCatchCard(GameObject canvas, FishingUI fishingUI)
        {
            string[] oldNames = { "ReelProgressBar", "CatchResultPanel" };
            foreach (string n in oldNames)
            {
                Transform t = canvas.transform.Find(n);
                if (t != null)
                {
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
                }
            }

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // 1. Reel Progress Bar (Bottom-Center)
            GameObject progGo = new GameObject("ReelProgressBar");
            progGo.transform.SetParent(canvas.transform, false);
            RectTransform progRect = progGo.AddComponent<RectTransform>();
            progRect.anchorMin = new Vector2(0.5f, 0f);
            progRect.anchorMax = new Vector2(0.5f, 0f);
            progRect.pivot = new Vector2(0.5f, 0f);
            progRect.anchoredPosition = new Vector2(0f, 90f);
            progRect.sizeDelta = new Vector2(360f, 28f);

            Image progBg = progGo.AddComponent<Image>();
            progBg.color = new Color(0.10f, 0.16f, 0.22f, 0.78f);
            progBg.raycastTarget = false;

            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(progGo.transform, false);
            RectTransform fillRect = fillGo.AddComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(4f, 4f);
            fillRect.offsetMax = new Vector2(-4f, -4f);

            // Create a 1x1 white sprite so Image.Type.Filled works reliably
            Sprite whiteSprite = CreateSolidWhiteSprite();
            Image fillImg = fillGo.AddComponent<Image>();
            fillImg.sprite = whiteSprite;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 0.35f;
            fillImg.color = new Color(0.32f, 0.86f, 0.62f, 1f);
            fillImg.raycastTarget = false;

            // 2. Catch Result Card (Center-Top)
            GameObject cardGo = new GameObject("CatchResultPanel");
            cardGo.transform.SetParent(canvas.transform, false);
            RectTransform cardRect = cardGo.AddComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 1f);
            cardRect.anchorMax = new Vector2(0.5f, 1f);
            cardRect.pivot = new Vector2(0.5f, 1f);
            cardRect.anchoredPosition = new Vector2(0f, -135f);
            cardRect.sizeDelta = new Vector2(420f, 165f);

            Image cardBg = cardGo.AddComponent<Image>();
            cardBg.color = new Color(0.09f, 0.15f, 0.21f, 0.86f);
            cardBg.raycastTarget = false;

            Text nameText = CreateCardText(cardGo.transform, "CatchFishName", new Vector2(0f, 38f), 34, FontStyle.Bold, Color.white, font);
            Text rarityText = CreateCardText(cardGo.transform, "CatchFishRarity", new Vector2(0f, -6f), 22, FontStyle.Bold, Color.cyan, font);
            Text weightText = CreateCardText(cardGo.transform, "CatchFishWeight", new Vector2(0f, -44f), 26, FontStyle.Normal, new Color(0.92f, 0.94f, 0.96f, 1f), font);

            SerializedObject uiSo = new SerializedObject(fishingUI);
            uiSo.FindProperty("reelProgressRoot").objectReferenceValue = progGo;
            uiSo.FindProperty("reelProgressFill").objectReferenceValue = fillImg;
            uiSo.FindProperty("catchResultRoot").objectReferenceValue = cardGo;
            uiSo.FindProperty("catchNameText").objectReferenceValue = nameText;
            uiSo.FindProperty("catchRarityText").objectReferenceValue = rarityText;
            uiSo.FindProperty("catchWeightText").objectReferenceValue = weightText;
            uiSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Text CreateCardText(Transform parent, string name, Vector2 anchoredPos, int fontSize, FontStyle style, Color color, Font font)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = new Vector2(380f, 44f);

            Text txt = go.AddComponent<Text>();
            txt.alignment = TextAnchor.MiddleCenter;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.font = font;
            txt.raycastTarget = false;
            return txt;
        }

        private static Sprite CreateSolidWhiteSprite()
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();

            string path = "Assets/Textures/UI/UI_White_Solid.png";
            EnsureFolder("Assets/Textures");
            EnsureFolder("Assets/Textures/UI");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Material CreateSimpleLitMaterial(string name, Color color, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null)
                throw new InvalidOperationException("Could not find 'Universal Render Pipeline/Simple Lit' shader.");

            string path = $"{FishingMaterialsFolder}/{name}.mat";
            if (File.Exists(path))
                AssetDatabase.DeleteAsset(path);

            Material mat = new Material(shader);
            mat.name = name;
            mat.enableInstancing = true;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(mat, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
            string folderName = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);

            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
