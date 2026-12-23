using System;
using System.IO;
using IslandFishing.Collection;
using IslandFishing.Economy;
using IslandFishing.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace IslandFishing.Editor
{
    /// <summary>
    /// Configures PlayerWallet, FishPricingSystem, FishSellingManager, the temporary FishMarketStand
    /// ShopInteraction point, Coin HUD, and FishSellingUI in IslandEnvironment.
    /// </summary>
    public static class EconomySetupEditor
    {
        private const string ScenePath = "Assets/Scenes/IslandEnvironment.unity";
        private const string EconomyMaterialsFolder = "Assets/Materials/Economy";
        private const string CircleSpritePath = "Assets/Textures/UI/UI_Circle_Soft.png";

        [MenuItem("IslandFishing/Setup Economy & Selling System")]
        public static void SetupEconomy()
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException($"Scene not found at {ScenePath}");

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EnsureFolder("Assets/Materials");
            EnsureFolder(EconomyMaterialsFolder);

            GameObject player = GameObject.Find("Player");
            if (player == null)
                throw new InvalidOperationException("Player not found.");

            GameObject canvas = GameObject.Find("MobileControlsCanvas");
            if (canvas == null)
                throw new InvalidOperationException("MobileControlsCanvas not found.");

            Terrain terrain = UnityEngine.Object.FindFirstObjectByType<Terrain>();
            if (terrain == null)
                throw new InvalidOperationException("Terrain not found.");

            FishCollectionManager cm = player.GetComponent<FishCollectionManager>();
            if (cm == null)
                throw new InvalidOperationException("FishCollectionManager not found on Player.");

            PlayerMovement movement = player.GetComponent<PlayerMovement>();

            // 1. Setup PlayerWallet, FishPricingSystem, FishSellingManager on Player
            PlayerWallet wallet = player.GetComponent<PlayerWallet>();
            if (wallet == null) wallet = player.AddComponent<PlayerWallet>();

            FishPricingSystem pricing = player.GetComponent<FishPricingSystem>();
            if (pricing == null) pricing = player.AddComponent<FishPricingSystem>();

            FishSellingManager sellingManager = player.GetComponent<FishSellingManager>();
            if (sellingManager == null) sellingManager = player.AddComponent<FishSellingManager>();

            SerializedObject smSo = new SerializedObject(sellingManager);
            smSo.FindProperty("collectionManager").objectReferenceValue = cm;
            smSo.FindProperty("playerWallet").objectReferenceValue = wallet;
            smSo.FindProperty("pricingSystem").objectReferenceValue = pricing;
            smSo.ApplyModifiedPropertiesWithoutUndo();

            // 2. Build temporary stylized Fish Market Stand on the meadow
            ShopInteraction shopInteraction = SetupFishMarketStand(terrain);

            // 3. Build Coin HUD, Shop Prompt, Selling Panel & Confirmation Dialog
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Sprite circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CircleSpritePath);

            FishSellingUI sellingUI = BuildSellingUI(canvas, sellingManager, movement, shopInteraction, circleSprite, font, out GameObject promptRoot, out Button promptBtn);

            SerializedObject shopSo = new SerializedObject(shopInteraction);
            shopSo.FindProperty("sellingUI").objectReferenceValue = sellingUI;
            shopSo.FindProperty("promptRoot").objectReferenceValue = promptRoot;
            shopSo.FindProperty("promptButton").objectReferenceValue = promptBtn;
            shopSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[EconomySetupEditor] Successfully configured PlayerWallet, FishPricingSystem, FishSellingManager, FishMarketStand, and FishSellingUI.");
        }

        [MenuItem("IslandFishing/Verify Economy & Selling Setup")]
        public static void VerifyEconomySetup()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException($"Failed to open scene '{ScenePath}'.");

            if (UnityEngine.Object.FindFirstObjectByType<PlayerWallet>() == null)
                throw new InvalidOperationException("PlayerWallet is missing.");
            if (UnityEngine.Object.FindFirstObjectByType<FishPricingSystem>() == null)
                throw new InvalidOperationException("FishPricingSystem is missing.");
            if (UnityEngine.Object.FindFirstObjectByType<FishSellingManager>() == null)
                throw new InvalidOperationException("FishSellingManager is missing.");

            ShopInteraction shop = UnityEngine.Object.FindFirstObjectByType<ShopInteraction>();
            if (shop == null || shop.GetComponent<Collider>() == null || !shop.GetComponent<Collider>().isTrigger)
                throw new InvalidOperationException("ShopInteraction or its trigger collider is missing.");

            FishSellingUI sellingUI = UnityEngine.Object.FindFirstObjectByType<FishSellingUI>(FindObjectsInactive.Include);
            if (sellingUI == null)
                throw new InvalidOperationException("FishSellingUI is missing.");

            GameObject stand = GameObject.Find("Environment/FishMarketStand");
            if (stand != null)
            {
                foreach (Renderer r in stand.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (Material m in r.sharedMaterials)
                    {
                        if (m == null || m.shader == null || !m.shader.name.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal))
                            throw new InvalidOperationException($"FishMarketStand renderer '{r.gameObject.name}' has non-URP or null material.");
                    }
                }
            }

            Debug.Log("[EconomySetupEditor] Verification PASSED. PlayerWallet, FishPricingSystem, FishSellingManager, ShopInteraction, and FishSellingUI verified.");
        }

        private static ShopInteraction SetupFishMarketStand(Terrain terrain)
        {
            GameObject envRoot = GameObject.Find("Environment");
            Transform parent = envRoot != null ? envRoot.transform : null;

            GameObject existing = GameObject.Find("FishMarketStand");
            if (existing != null)
                UnityEngine.Object.DestroyImmediate(existing);

            Vector2 standXZ = new Vector2(4.5f, -12.5f);
            float groundY = terrain.SampleHeight(new Vector3(standXZ.x, 0f, standXZ.y)) + terrain.transform.position.y;

            GameObject stand = new GameObject("FishMarketStand");
            if (parent != null) stand.transform.SetParent(parent, false);
            stand.transform.position = new Vector3(standXZ.x, groundY, standXZ.y);
            stand.transform.rotation = Quaternion.Euler(0f, -205f, 0f);

            Material woodMat = CreateSimpleLitMaterial("M_ShopWood", new Color(0.55f, 0.37f, 0.22f, 1f), 0.1f);
            Material counterMat = CreateSimpleLitMaterial("M_ShopCounter", new Color(0.76f, 0.58f, 0.38f, 1f), 0.12f);
            Material awningMat = CreateSimpleLitMaterial("M_ShopAwning", new Color(0.24f, 0.62f, 0.72f, 1f), 0.1f);

            // Counter Base
            CreateStandPart("Counter", PrimitiveType.Cube, stand.transform, new Vector3(0f, 0.55f, 0f), new Vector3(2.8f, 1.1f, 1.1f), counterMat, keepCollider: true);
            // Left & Right Posts
            CreateStandPart("Post_L", PrimitiveType.Cylinder, stand.transform, new Vector3(-1.25f, 1.4f, -0.4f), new Vector3(0.14f, 1.4f, 0.14f), woodMat, keepCollider: true);
            CreateStandPart("Post_R", PrimitiveType.Cylinder, stand.transform, new Vector3(1.25f, 1.4f, -0.4f), new Vector3(0.14f, 1.4f, 0.14f), woodMat, keepCollider: true);
            // Slanted Awning
            GameObject awning = CreateStandPart("Awning", PrimitiveType.Cube, stand.transform, new Vector3(0f, 2.7f, 0.05f), new Vector3(3.2f, 0.16f, 1.75f), awningMat, keepCollider: false);
            awning.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);

            // Trigger zone for ShopInteraction
            SphereCollider trigger = stand.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1f, 0.8f);
            trigger.radius = 3.8f;

            return stand.AddComponent<ShopInteraction>();
        }

        private static GameObject CreateStandPart(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!keepCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
            }
            return go;
        }

        private static FishSellingUI BuildSellingUI(
            GameObject canvas,
            FishSellingManager sellingManager,
            PlayerMovement movement,
            ShopInteraction shopInteraction,
            Sprite circleSprite,
            Font font,
            out GameObject promptRoot,
            out Button promptBtn)
        {
            string[] oldNames = { "CoinsHUD", "SellPromptButton", "FishSellingPanel" };
            foreach (string n in oldNames)
            {
                Transform t = canvas.transform.Find(n);
                if (t != null) UnityEngine.Object.DestroyImmediate(t.gameObject);
            }

            // 1. Coin Balance HUD (Top-Right)
            GameObject hudGo = new GameObject("CoinsHUD");
            hudGo.transform.SetParent(canvas.transform, false);
            RectTransform hudRect = hudGo.AddComponent<RectTransform>();
            hudRect.anchorMin = new Vector2(1f, 1f);
            hudRect.anchorMax = new Vector2(1f, 1f);
            hudRect.pivot = new Vector2(1f, 1f);
            hudRect.anchoredPosition = new Vector2(-36f, -36f);
            hudRect.sizeDelta = new Vector2(220f, 56f);

            Image hudBg = hudGo.AddComponent<Image>();
            hudBg.color = new Color(0.10f, 0.16f, 0.22f, 0.78f);
            hudBg.raycastTarget = false;

            Text hudCoinsText = CreateText(hudGo.transform, "CoinsText", "Coins: 25", 26, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(0.98f, 0.84f, 0.32f, 1f), font);
            StretchFull(hudCoinsText.rectTransform);

            // 2. Shop Prompt Button (Bottom-Center)
            promptRoot = new GameObject("SellPromptButton");
            promptRoot.transform.SetParent(canvas.transform, false);
            RectTransform pRect = promptRoot.AddComponent<RectTransform>();
            pRect.anchorMin = new Vector2(0.5f, 0f);
            pRect.anchorMax = new Vector2(0.5f, 0f);
            pRect.pivot = new Vector2(0.5f, 0.5f);
            pRect.anchoredPosition = new Vector2(0f, 150f);
            pRect.sizeDelta = new Vector2(165f, 165f);

            Image pImg = promptRoot.AddComponent<Image>();
            pImg.sprite = circleSprite;
            pImg.color = new Color(0.92f, 0.68f, 0.20f, 0.86f);
            promptBtn = promptRoot.AddComponent<Button>();
            promptBtn.targetGraphic = pImg;

            Text pTxt = CreateText(promptRoot.transform, "Label", "SELL\n(F)", 24, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, font);
            StretchFull(pTxt.rectTransform);

            // 3. Selling Modal Panel
            GameObject panel = new GameObject("FishSellingPanel");
            panel.transform.SetParent(canvas.transform, false);
            RectTransform panelRect = panel.AddComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = new Vector2(90f, 70f);
            panelRect.offsetMax = new Vector2(-90f, -70f);
            panel.AddComponent<Image>().color = new Color(0.08f, 0.13f, 0.18f, 0.94f);

            Text title = CreateText(panel.transform, "Title", "FISH MARKET", 34, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white, font);
            PositionTopLeft(title.rectTransform, new Vector2(36f, -24f), new Vector2(340f, 52f));

            Text shopCoins = CreateText(panel.transform, "ShopCoins", "Coins: 25", 26, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.98f, 0.84f, 0.32f, 1f), font);
            PositionTopLeft(shopCoins.rectTransform, new Vector2(390f, -26f), new Vector2(260f, 48f));

            Text statusText = CreateText(panel.transform, "StatusText", string.Empty, 22, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(0.55f, 0.90f, 0.68f, 1f), font);
            PositionTopLeft(statusText.rectTransform, new Vector2(36f, -84f), new Vector2(640f, 38f));

            Button closeBtn = CreateRectButtonAnchored(panel.transform, "CloseButton", "CLOSE", new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(110f, 48f), new Color(0.82f, 0.32f, 0.32f, 0.92f), font);

            // Scroll List
            Transform listContent = CreateScrollList(panel.transform, "SellListScroll", new Vector2(36f, 36f), new Vector2(-460f, -135f));

            // Detail Box on Right
            GameObject detailBox = new GameObject("SaleDetailPanel");
            detailBox.transform.SetParent(panel.transform, false);
            RectTransform dRect = detailBox.AddComponent<RectTransform>();
            dRect.anchorMin = new Vector2(1f, 0f);
            dRect.anchorMax = new Vector2(1f, 1f);
            dRect.pivot = new Vector2(1f, 0.5f);
            dRect.offsetMin = new Vector2(-430f, 36f);
            dRect.offsetMax = new Vector2(-36f, -100f);
            detailBox.AddComponent<Image>().color = new Color(0.11f, 0.18f, 0.24f, 0.85f);

            Text dName = CreateDetailLine(detailBox.transform, "DetailName", 30, FontStyle.Bold, new Vector2(0f, 145f), Color.white, font);
            Text dRarity = CreateDetailLine(detailBox.transform, "DetailRarity", 24, FontStyle.Bold, new Vector2(0f, 90f), new Color(0.45f, 0.85f, 1f, 1f), font);
            Text dWeight = CreateDetailLine(detailBox.transform, "DetailWeight", 24, FontStyle.Normal, new Vector2(0f, 35f), Color.white, font);
            Text dPrice = CreateDetailLine(detailBox.transform, "DetailPrice", 26, FontStyle.Bold, new Vector2(0f, -25f), new Color(0.98f, 0.84f, 0.32f, 1f), font);

            Button sellBtn = CreateCenterButton(detailBox.transform, "SellSelectedButton", "SELL FISH", new Vector2(0f, -125f), new Vector2(240f, 64f), new Color(0.24f, 0.72f, 0.44f, 0.94f), font);

            // Confirmation Dialog Overlay
            GameObject confirmRoot = new GameObject("ConfirmSellDialog");
            confirmRoot.transform.SetParent(panel.transform, false);
            RectTransform cRect = confirmRoot.AddComponent<RectTransform>();
            StretchFull(cRect);
            confirmRoot.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.62f);

            GameObject dialogBox = new GameObject("DialogBox");
            dialogBox.transform.SetParent(confirmRoot.transform, false);
            RectTransform dbRect = dialogBox.AddComponent<RectTransform>();
            dbRect.anchorMin = new Vector2(0.5f, 0.5f);
            dbRect.anchorMax = new Vector2(0.5f, 0.5f);
            dbRect.sizeDelta = new Vector2(540f, 250f);
            dialogBox.AddComponent<Image>().color = new Color(0.10f, 0.16f, 0.22f, 0.98f);

            Text confirmMsg = CreateDetailLine(dialogBox.transform, "ConfirmMessage", 26, FontStyle.Bold, new Vector2(0f, 46f), Color.white, font, 100f);
            Button confirmBtn = CreateCenterButton(dialogBox.transform, "ConfirmSellButton", "CONFIRM", new Vector2(-115f, -64f), new Vector2(195f, 58f), new Color(0.24f, 0.72f, 0.44f, 0.95f), font);
            Button cancelBtn = CreateCenterButton(dialogBox.transform, "CancelSellButton", "CANCEL", new Vector2(115f, -64f), new Vector2(195f, 58f), new Color(0.76f, 0.36f, 0.34f, 0.95f), font);

            // Wire FishSellingUI
            FishSellingUI ui = canvas.GetComponent<FishSellingUI>();
            if (ui == null) ui = canvas.AddComponent<FishSellingUI>();

            SerializedObject so = new SerializedObject(ui);
            so.FindProperty("sellingManager").objectReferenceValue = sellingManager;
            so.FindProperty("playerMovement").objectReferenceValue = movement;
            so.FindProperty("shopInteraction").objectReferenceValue = shopInteraction;
            so.FindProperty("panelRoot").objectReferenceValue = panel;
            so.FindProperty("hudCoinsText").objectReferenceValue = hudCoinsText;
            so.FindProperty("shopCoinsText").objectReferenceValue = shopCoins;
            so.FindProperty("statusText").objectReferenceValue = statusText;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            so.FindProperty("sellSelectedButton").objectReferenceValue = sellBtn;
            so.FindProperty("listContent").objectReferenceValue = listContent;
            so.FindProperty("uiFont").objectReferenceValue = font;
            so.FindProperty("detailNameText").objectReferenceValue = dName;
            so.FindProperty("detailRarityText").objectReferenceValue = dRarity;
            so.FindProperty("detailWeightText").objectReferenceValue = dWeight;
            so.FindProperty("detailPriceText").objectReferenceValue = dPrice;
            so.FindProperty("confirmDialogRoot").objectReferenceValue = confirmRoot;
            so.FindProperty("confirmMessageText").objectReferenceValue = confirmMsg;
            so.FindProperty("confirmSellButton").objectReferenceValue = confirmBtn;
            so.FindProperty("cancelSellButton").objectReferenceValue = cancelBtn;

            Transform invPanel = canvas.transform.Find("InventoryPanel");
            Transform encPanel = canvas.transform.Find("EncyclopediaPanel");
            SerializedProperty others = so.FindProperty("otherPanelsToClose");
            others.arraySize = 2;
            others.GetArrayElementAtIndex(0).objectReferenceValue = invPanel != null ? invPanel.gameObject : null;
            others.GetArrayElementAtIndex(1).objectReferenceValue = encPanel != null ? encPanel.gameObject : null;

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

            scrollGo.AddComponent<Image>().color = new Color(0.05f, 0.09f, 0.13f, 0.65f);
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

        private static Text CreateDetailLine(Transform parent, string name, int size, FontStyle style, Vector2 pos, Color color, Font font, float height = 44f)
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

        private static Button CreateRectButtonAnchored(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color bgColor, Font font)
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

        private static Material CreateSimpleLitMaterial(string name, Color color, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null)
                throw new InvalidOperationException("Could not find 'Universal Render Pipeline/Simple Lit' shader.");

            string path = $"{EconomyMaterialsFolder}/{name}.mat";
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
