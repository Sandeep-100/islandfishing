using System;
using System.IO;
using IslandFishing.Collection;
using IslandFishing.Cooking;
using IslandFishing.Fishing;
using IslandFishing.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace IslandFishing.Editor
{
    /// <summary>
    /// Creates CookableFishData ScriptableObjects, places a stylized animated Campfire on the island,
    /// wires CookingManager on Player, and builds the mobile-friendly CookingUI.
    /// </summary>
    public static class CookingSetupEditor
    {
        private const string ScenePath = "Assets/Scenes/IslandEnvironment.unity";
        private const string CookingDataFolder = "Assets/Data/Cooking";
        private const string CookingMaterialsFolder = "Assets/Materials/Cooking";
        private const string CircleSpritePath = "Assets/Textures/UI/UI_Circle_Soft.png";
        private const string WhiteSpritePath = "Assets/Textures/UI/UI_White_Solid.png";

        [MenuItem("IslandFishing/Setup Cooking & Campfire System")]
        public static void SetupCooking()
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException($"Scene not found at {ScenePath}");

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EnsureFolder("Assets/Data");
            EnsureFolder(CookingDataFolder);
            EnsureFolder("Assets/Materials");
            EnsureFolder(CookingMaterialsFolder);

            GameObject player = GameObject.Find("Player");
            if (player == null) throw new InvalidOperationException("Player not found.");

            GameObject canvas = GameObject.Find("MobileControlsCanvas");
            if (canvas == null) throw new InvalidOperationException("MobileControlsCanvas not found.");

            Terrain terrain = UnityEngine.Object.FindFirstObjectByType<Terrain>();
            if (terrain == null) throw new InvalidOperationException("Terrain not found.");

            FishCollectionManager cm = player.GetComponent<FishCollectionManager>();
            if (cm == null) throw new InvalidOperationException("FishCollectionManager not found on Player.");

            // 1. Create CookableFishData assets referencing existing FishData
            FishData bluegill = AssetDatabase.LoadAssetAtPath<FishData>("Assets/Data/Fish/Fish_Bluegill.asset");
            FishData goldenPerch = AssetDatabase.LoadAssetAtPath<FishData>("Assets/Data/Fish/Fish_GoldenPerch.asset");
            FishData silverTrout = AssetDatabase.LoadAssetAtPath<FishData>("Assets/Data/Fish/Fish_SilverTrout.asset");

            CookableFishData[] cookables =
            {
                CreateCookable("Cookable_Bluegill", bluegill, "Grilled Bluegill", 2.5f, 20f),
                CreateCookable("Cookable_GoldenPerch", goldenPerch, "Seared Golden Perch", 3.5f, 35f),
                CreateCookable("Cookable_SilverTrout", silverTrout, "Smoked Silver Trout", 4.5f, 55f)
            };

            // 2. Setup CookingManager on Player
            CookingManager cookingManager = player.GetComponent<CookingManager>();
            if (cookingManager == null) cookingManager = player.AddComponent<CookingManager>();

            SerializedObject mgrSo = new SerializedObject(cookingManager);
            mgrSo.FindProperty("collectionManager").objectReferenceValue = cm;
            SerializedProperty cfgProp = mgrSo.FindProperty("cookableConfigs");
            cfgProp.arraySize = cookables.Length;
            for (int i = 0; i < cookables.Length; i++)
            {
                cfgProp.GetArrayElementAtIndex(i).objectReferenceValue = cookables[i];
            }
            mgrSo.ApplyModifiedPropertiesWithoutUndo();

            // 3. Build stylized Campfire on the meadow near spawn & opposite the shop stand
            CampfireInteraction campfire = SetupStylizedCampfire(terrain);

            // 4. Build CookingUI & prompt button
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Sprite circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CircleSpritePath);
            Sprite whiteSprite = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSpritePath);
            PlayerMovement movement = player.GetComponent<PlayerMovement>();

            CookingUI cookingUI = BuildCookingUI(canvas, cookingManager, movement, campfire, circleSprite, whiteSprite, font, out GameObject promptRoot, out Button promptBtn);

            SerializedObject campSo = new SerializedObject(campfire);
            campSo.FindProperty("cookingUI").objectReferenceValue = cookingUI;
            campSo.FindProperty("promptRoot").objectReferenceValue = promptRoot;
            campSo.FindProperty("promptButton").objectReferenceValue = promptBtn;
            campSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[CookingSetupEditor] Successfully configured CookableFishData, CookingManager, stylized Campfire, and CookingUI.");
        }

        [MenuItem("IslandFishing/Verify Cooking & Campfire Setup")]
        public static void VerifyCookingSetup()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException($"Failed to open scene '{ScenePath}'.");

            if (UnityEngine.Object.FindFirstObjectByType<CookingManager>() == null)
                throw new InvalidOperationException("CookingManager is missing.");

            CampfireInteraction camp = UnityEngine.Object.FindFirstObjectByType<CampfireInteraction>();
            if (camp == null || camp.GetComponent<Collider>() == null || !camp.GetComponent<Collider>().isTrigger)
                throw new InvalidOperationException("CampfireInteraction or its trigger collider is missing.");

            if (UnityEngine.Object.FindFirstObjectByType<CookingUI>(FindObjectsInactive.Include) == null)
                throw new InvalidOperationException("CookingUI is missing.");

            GameObject fireGo = GameObject.Find("Environment/Campfire");
            if (fireGo != null)
            {
                foreach (Renderer r in fireGo.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (Material m in r.sharedMaterials)
                    {
                        if (m == null || m.shader == null || !m.shader.name.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal))
                            throw new InvalidOperationException($"Campfire renderer '{r.gameObject.name}' has non-URP or null material.");
                    }
                }
            }

            Debug.Log("[CookingSetupEditor] Verification PASSED. CookingManager, CampfireInteraction (URP), and CookingUI verified.");
        }

        private static CookableFishData CreateCookable(string assetName, FishData source, string cookedName, float cookTime, float stamina)
        {
            string path = $"{CookingDataFolder}/{assetName}.asset";
            CookableFishData data = AssetDatabase.LoadAssetAtPath<CookableFishData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<CookableFishData>();
                AssetDatabase.CreateAsset(data, path);
            }

            SerializedObject so = new SerializedObject(data);
            so.FindProperty("sourceFish").objectReferenceValue = source;
            so.FindProperty("cookedDisplayName").stringValue = cookedName;
            so.FindProperty("cookDurationSeconds").floatValue = cookTime;
            so.FindProperty("staminaRestoreAmount").floatValue = stamina;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(data);
            return data;
        }

        private static CampfireInteraction SetupStylizedCampfire(Terrain terrain)
        {
            GameObject env = GameObject.Find("Environment");
            Transform parent = env != null ? env.transform : null;

            GameObject existing = GameObject.Find("Campfire");
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing);

            Vector2 fireXZ = new Vector2(-5.5f, -13.5f);
            float groundY = terrain.SampleHeight(new Vector3(fireXZ.x, 0f, fireXZ.y)) + terrain.transform.position.y;

            GameObject root = new GameObject("Campfire");
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(fireXZ.x, groundY, fireXZ.y);

            Material stoneMat = CreateUrpMaterial("Universal Render Pipeline/Simple Lit", "M_CampfireStone", new Color(0.50f, 0.48f, 0.45f, 1f), 0.1f);
            Material logMat = CreateUrpMaterial("Universal Render Pipeline/Simple Lit", "M_CampfireLog", new Color(0.42f, 0.27f, 0.17f, 1f), 0.08f);
            Material flameOuterMat = CreateUrpMaterial("Universal Render Pipeline/Unlit", "M_FlameOuter", new Color(0.98f, 0.48f, 0.14f, 1f), 0f);
            Material flameInnerMat = CreateUrpMaterial("Universal Render Pipeline/Unlit", "M_FlameInner", new Color(1.0f, 0.85f, 0.28f, 1f), 0f);

            // Stone ring (8 rounded stones)
            for (int i = 0; i < 8; i++)
            {
                float a = (i / 8f) * Mathf.PI * 2f;
                GameObject stone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                stone.name = $"Stone_{i + 1:00}";
                stone.transform.SetParent(root.transform, false);
                stone.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.85f, 0.14f, Mathf.Sin(a) * 0.85f);
                stone.transform.localScale = new Vector3(0.42f, 0.26f, 0.36f);
                stone.GetComponent<MeshRenderer>().sharedMaterial = stoneMat;
                UnityEngine.Object.DestroyImmediate(stone.GetComponent<Collider>());
            }

            // Crossed logs
            for (int i = 0; i < 3; i++)
            {
                GameObject log = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                log.name = $"Log_{i + 1:00}";
                log.transform.SetParent(root.transform, false);
                log.transform.localPosition = new Vector3(0f, 0.16f, 0f);
                log.transform.localRotation = Quaternion.Euler(82f, i * 60f, 0f);
                log.transform.localScale = new Vector3(0.18f, 0.65f, 0.18f);
                log.GetComponent<MeshRenderer>().sharedMaterial = logMat;
                UnityEngine.Object.DestroyImmediate(log.GetComponent<Collider>());
            }

            // Stylized flames (animated by CampfireInteraction)
            GameObject flame1 = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            flame1.name = "Flame_Outer";
            flame1.transform.SetParent(root.transform, false);
            flame1.transform.localPosition = new Vector3(0f, 0.52f, 0f);
            flame1.transform.localScale = new Vector3(0.46f, 0.44f, 0.46f);
            flame1.GetComponent<MeshRenderer>().sharedMaterial = flameOuterMat;
            UnityEngine.Object.DestroyImmediate(flame1.GetComponent<Collider>());

            GameObject flame2 = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            flame2.name = "Flame_Inner";
            flame2.transform.SetParent(root.transform, false);
            flame2.transform.localPosition = new Vector3(0f, 0.60f, 0f);
            flame2.transform.localScale = new Vector3(0.26f, 0.32f, 0.26f);
            flame2.GetComponent<MeshRenderer>().sharedMaterial = flameInnerMat;
            UnityEngine.Object.DestroyImmediate(flame2.GetComponent<Collider>());

            // Warm local campfire light (short range for Android performance)
            GameObject lightGo = new GameObject("FireLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            Light fireLight = lightGo.AddComponent<Light>();
            fireLight.type = LightType.Point;
            fireLight.color = new Color(1.0f, 0.68f, 0.32f, 1f);
            fireLight.intensity = 2.0f;
            fireLight.range = 7.5f;
            fireLight.shadows = LightShadows.None;

            // Trigger collider
            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.8f, 0f);
            trigger.radius = 3.6f;

            CampfireInteraction campfire = root.AddComponent<CampfireInteraction>();
            SerializedObject so = new SerializedObject(campfire);
            SerializedProperty flames = so.FindProperty("flameParts");
            flames.arraySize = 2;
            flames.GetArrayElementAtIndex(0).objectReferenceValue = flame1.transform;
            flames.GetArrayElementAtIndex(1).objectReferenceValue = flame2.transform;
            so.FindProperty("fireLight").objectReferenceValue = fireLight;
            so.ApplyModifiedPropertiesWithoutUndo();

            return campfire;
        }

        private static CookingUI BuildCookingUI(
            GameObject canvas,
            CookingManager cookingManager,
            PlayerMovement movement,
            CampfireInteraction campfire,
            Sprite circleSprite,
            Sprite whiteSprite,
            Font font,
            out GameObject promptRoot,
            out Button promptBtn)
        {
            foreach (string n in new[] { "CookPromptButton", "CookingPanel" })
            {
                Transform t = canvas.transform.Find(n);
                if (t != null) UnityEngine.Object.DestroyImmediate(t.gameObject);
            }

            // Prompt Button (Bottom-Center)
            promptRoot = new GameObject("CookPromptButton");
            promptRoot.transform.SetParent(canvas.transform, false);
            RectTransform pRect = promptRoot.AddComponent<RectTransform>();
            pRect.anchorMin = new Vector2(0.5f, 0f);
            pRect.anchorMax = new Vector2(0.5f, 0f);
            pRect.pivot = new Vector2(0.5f, 0.5f);
            pRect.anchoredPosition = new Vector2(0f, 150f);
            pRect.sizeDelta = new Vector2(165f, 165f);
            Image pImg = promptRoot.AddComponent<Image>();
            pImg.sprite = circleSprite;
            pImg.color = new Color(0.92f, 0.46f, 0.18f, 0.86f);
            promptBtn = promptRoot.AddComponent<Button>();
            promptBtn.targetGraphic = pImg;
            Text pTxt = CreateText(promptRoot.transform, "Label", "COOK\n(C)", 24, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, font);
            StretchFull(pTxt.rectTransform);

            // Modal Panel
            GameObject panel = new GameObject("CookingPanel");
            panel.transform.SetParent(canvas.transform, false);
            RectTransform rect = panel.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(90f, 70f);
            rect.offsetMax = new Vector2(-90f, -70f);
            panel.AddComponent<Image>().color = new Color(0.10f, 0.12f, 0.16f, 0.94f);

            Text title = CreateText(panel.transform, "Title", "CAMPFIRE COOKING", 34, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white, font);
            PositionTopLeft(title.rectTransform, new Vector2(36f, -24f), new Vector2(380f, 52f));

            Text summary = CreateText(panel.transform, "Summary", "Raw: 0  |  Cooked: 0", 22, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(0.95f, 0.82f, 0.60f, 1f), font);
            PositionTopLeft(summary.rectTransform, new Vector2(430f, -26f), new Vector2(300f, 48f));

            Button closeBtn = CreateAnchoredButton(panel.transform, "CloseButton", "CLOSE", new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(110f, 48f), new Color(0.82f, 0.32f, 0.32f, 0.92f), font);

            Button rawTab = CreateTopLeftButton(panel.transform, "RawTabBtn", "RAW FISH", new Vector2(36f, -86f), new Vector2(190f, 46f), new Color(0.20f, 0.38f, 0.50f, 0.92f), font);
            Button cookedTab = CreateTopLeftButton(panel.transform, "CookedTabBtn", "COOKED FOOD", new Vector2(240f, -86f), new Vector2(220f, 46f), new Color(0.54f, 0.34f, 0.18f, 0.92f), font);

            Text statusTxt = CreateText(panel.transform, "StatusText", string.Empty, 22, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(0.98f, 0.84f, 0.42f, 1f), font);
            PositionTopLeft(statusTxt.rectTransform, new Vector2(476f, -86f), new Vector2(540f, 46f));

            Transform listContent = CreateScrollList(panel.transform, "CookScroll", new Vector2(36f, 36f), new Vector2(-460f, -148f));

            // Detail Box
            GameObject detailBox = new GameObject("CookDetailPanel");
            detailBox.transform.SetParent(panel.transform, false);
            RectTransform dRect = detailBox.AddComponent<RectTransform>();
            dRect.anchorMin = new Vector2(1f, 0f);
            dRect.anchorMax = new Vector2(1f, 1f);
            dRect.pivot = new Vector2(1f, 0.5f);
            dRect.offsetMin = new Vector2(-430f, 36f);
            dRect.offsetMax = new Vector2(-36f, -100f);
            detailBox.AddComponent<Image>().color = new Color(0.14f, 0.17f, 0.22f, 0.85f);

            Text dName = CreateDetailLine(detailBox.transform, "DetailName", 29, FontStyle.Bold, new Vector2(0f, 155f), Color.white, font);
            Text dRarity = CreateDetailLine(detailBox.transform, "DetailRarity", 22, FontStyle.Bold, new Vector2(0f, 108f), new Color(0.98f, 0.78f, 0.35f, 1f), font);
            Text dWeight = CreateDetailLine(detailBox.transform, "DetailWeight", 22, FontStyle.Normal, new Vector2(0f, 68f), Color.white, font);
            Text dInfo = CreateDetailLine(detailBox.transform, "DetailInfo", 20, FontStyle.Normal, new Vector2(0f, -10f), new Color(0.86f, 0.90f, 0.94f, 1f), font, 100f);

            // Progress Bar
            GameObject progGo = new GameObject("CookingProgressBar");
            progGo.transform.SetParent(detailBox.transform, false);
            RectTransform progRect = progGo.AddComponent<RectTransform>();
            progRect.anchorMin = new Vector2(0.5f, 0.5f);
            progRect.anchorMax = new Vector2(0.5f, 0.5f);
            progRect.anchoredPosition = new Vector2(0f, -92f);
            progRect.sizeDelta = new Vector2(300f, 26f);
            progGo.AddComponent<Image>().color = new Color(0.06f, 0.08f, 0.10f, 0.9f);

            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(progGo.transform, false);
            RectTransform fillRect = fillGo.AddComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(4f, 4f);
            fillRect.offsetMax = new Vector2(-4f, -4f);
            Image fillImg = fillGo.AddComponent<Image>();
            fillImg.sprite = whiteSprite;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 0f;
            fillImg.color = new Color(0.98f, 0.55f, 0.18f, 1f);

            Button cookBtn = CreateCenterButton(detailBox.transform, "CookButton", "COOK FISH", new Vector2(0f, -155f), new Vector2(240f, 58f), new Color(0.90f, 0.45f, 0.18f, 0.95f), font);
            Button eatBtn = CreateCenterButton(detailBox.transform, "EatButton", "EAT MEAL", new Vector2(0f, -155f), new Vector2(240f, 58f), new Color(0.24f, 0.72f, 0.44f, 0.95f), font);

            CookingUI ui = canvas.GetComponent<CookingUI>();
            if (ui == null) ui = canvas.AddComponent<CookingUI>();

            SerializedObject so = new SerializedObject(ui);
            so.FindProperty("cookingManager").objectReferenceValue = cookingManager;
            so.FindProperty("playerMovement").objectReferenceValue = movement;
            so.FindProperty("campfireInteraction").objectReferenceValue = campfire;
            so.FindProperty("panelRoot").objectReferenceValue = panel;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            so.FindProperty("rawTabButton").objectReferenceValue = rawTab;
            so.FindProperty("cookedTabButton").objectReferenceValue = cookedTab;
            so.FindProperty("summaryText").objectReferenceValue = summary;
            so.FindProperty("statusText").objectReferenceValue = statusTxt;
            so.FindProperty("listContent").objectReferenceValue = listContent;
            so.FindProperty("uiFont").objectReferenceValue = font;
            so.FindProperty("detailNameText").objectReferenceValue = dName;
            so.FindProperty("detailRarityText").objectReferenceValue = dRarity;
            so.FindProperty("detailWeightText").objectReferenceValue = dWeight;
            so.FindProperty("detailInfoText").objectReferenceValue = dInfo;
            so.FindProperty("cookButton").objectReferenceValue = cookBtn;
            so.FindProperty("eatButton").objectReferenceValue = eatBtn;
            so.FindProperty("progressRoot").objectReferenceValue = progGo;
            so.FindProperty("progressFill").objectReferenceValue = fillImg;

            SerializedProperty others = so.FindProperty("otherPanelsToClose");
            string[] otherNames = { "InventoryPanel", "EncyclopediaPanel", "FishSellingPanel", "EquipmentShopPanel" };
            others.arraySize = otherNames.Length;
            for (int i = 0; i < otherNames.Length; i++)
            {
                Transform t = canvas.transform.Find(otherNames[i]);
                others.GetArrayElementAtIndex(i).objectReferenceValue = t != null ? t.gameObject : null;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            return ui;
        }

        private static Transform CreateScrollList(Transform parent, string name, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject scrollGo = new GameObject(name);
            scrollGo.transform.SetParent(parent, false);
            RectTransform sRect = scrollGo.AddComponent<RectTransform>();
            sRect.anchorMin = Vector2.zero;
            sRect.anchorMax = Vector2.one;
            sRect.offsetMin = offsetMin;
            sRect.offsetMax = offsetMax;
            scrollGo.AddComponent<Image>().color = new Color(0.05f, 0.07f, 0.10f, 0.65f);
            ScrollRect sr = scrollGo.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;

            GameObject viewport = new GameObject("Viewport");
            viewport.transform.SetParent(scrollGo.transform, false);
            RectTransform vpRect = viewport.AddComponent<RectTransform>();
            StretchFull(vpRect);
            viewport.AddComponent<RectMask2D>();
            viewport.AddComponent<Image>().color = Color.clear;

            GameObject content = new GameObject("Content");
            content.transform.SetParent(viewport.transform, false);
            RectTransform cRect = content.AddComponent<RectTransform>();
            cRect.anchorMin = new Vector2(0f, 1f);
            cRect.anchorMax = new Vector2(1f, 1f);
            cRect.pivot = new Vector2(0.5f, 1f);
            cRect.anchoredPosition = Vector2.zero;

            VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.padding = new RectOffset(12, 12, 12, 12);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = vpRect;
            sr.content = cRect;
            return content.transform;
        }

        private static Text CreateDetailLine(Transform parent, string name, int size, FontStyle style, Vector2 pos, Color color, Font font, float height = 40f)
        {
            Text txt = CreateText(parent, name, string.Empty, size, style, TextAnchor.MiddleCenter, color, font);
            RectTransform r = txt.rectTransform;
            r.anchorMin = new Vector2(0.5f, 0.5f);
            r.anchorMax = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos;
            r.sizeDelta = new Vector2(360f, height);
            return txt;
        }

        private static Button CreateCenterButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor, Font font)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform r = go.AddComponent<RectTransform>();
            r.anchorMin = new Vector2(0.5f, 0.5f);
            r.anchorMax = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            Text txt = CreateText(go.transform, "Label", label, 22, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, font);
            StretchFull(txt.rectTransform);
            return btn;
        }

        private static Button CreateTopLeftButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor, Font font)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform r = go.AddComponent<RectTransform>();
            PositionTopLeft(r, pos, size);
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            Text txt = CreateText(go.transform, "Label", label, 20, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, font);
            StretchFull(txt.rectTransform);
            return btn;
        }

        private static Button CreateAnchoredButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color bgColor, Font font)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform r = go.AddComponent<RectTransform>();
            r.anchorMin = anchor;
            r.anchorMax = anchor;
            r.pivot = anchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            Text txt = CreateText(go.transform, "Label", label, 22, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, font);
            StretchFull(txt.rectTransform);
            return btn;
        }

        private static Text CreateText(Transform parent, string name, string content, int size, FontStyle style, TextAnchor align, Color color, Font font)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            Text txt = go.AddComponent<Text>();
            txt.text = content;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.alignment = align;
            txt.color = color;
            txt.font = font;
            txt.raycastTarget = false;
            return txt;
        }

        private static void PositionTopLeft(RectTransform rect, Vector2 pos, Vector2 size)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Material CreateUrpMaterial(string shaderName, string name, Color color, float smoothness)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException($"Could not find shader '{shaderName}'.");
            string path = $"{CookingMaterialsFolder}/{name}.mat";
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            Material mat = new Material(shader);
            mat.name = name;
            mat.enableInstancing = true;
            mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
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
