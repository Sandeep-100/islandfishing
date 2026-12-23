using System;
using System.IO;
using IslandFishing.Economy;
using IslandFishing.Equipment;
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
    /// Creates all 12 FishingEquipmentData ScriptableObjects across Rods, Reels, Lines, and Baits,
    /// wires EquipmentManager on Player, and builds the mobile-friendly EquipmentShopUI.
    /// </summary>
    public static class EquipmentSetupEditor
    {
        private const string ScenePath = "Assets/Scenes/IslandEnvironment.unity";
        private const string EquipmentDataFolder = "Assets/Data/Equipment";
        private const string CircleSpritePath = "Assets/Textures/UI/UI_Circle_Soft.png";

        [MenuItem("IslandFishing/Setup Equipment & Gear System")]
        public static void SetupEquipment()
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException($"Scene not found at {ScenePath}");

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EnsureFolder("Assets/Data");
            EnsureFolder(EquipmentDataFolder);

            // 1. Create the 12 Equipment ScriptableObjects
            FishingEquipmentData[] catalog =
            {
                // Rods
                CreateEquip("Equip_Rod_Basic", "rod_basic", "Basic Rod", EquipmentCategory.Rod, 0, true,
                    "A simple wooden rod for gentle shoreline fishing.", castDist: 0f, castCtrl: 0f),
                CreateEquip("Equip_Rod_Improved", "rod_improved", "Improved Rod", EquipmentCategory.Rod, 60, false,
                    "Balanced fiberglass rod that casts farther with better control.", castDist: 2.0f, castCtrl: 0.15f),
                CreateEquip("Equip_Rod_Pro", "rod_pro", "Professional Rod", EquipmentCategory.Rod, 150, false,
                    "Lightweight carbon rod built for long, controlled casts.", castDist: 4.5f, castCtrl: 0.30f),

                // Reels
                CreateEquip("Equip_Reel_Basic", "reel_basic", "Basic Reel", EquipmentCategory.Reel, 0, true,
                    "Dependable starter reel for everyday catches.", reelSpeed: 1.0f, resCtrl: 0f),
                CreateEquip("Equip_Reel_Improved", "reel_improved", "Improved Reel", EquipmentCategory.Reel, 55, false,
                    "Smoother gears for faster reeling and steadier tension.", reelSpeed: 1.25f, resCtrl: 0.18f),
                CreateEquip("Equip_Reel_Pro", "reel_pro", "Professional Reel", EquipmentCategory.Reel, 140, false,
                    "High-torque precision reel that tames heavy fish effortlessly.", reelSpeed: 1.50f, resCtrl: 0.35f),

                // Lines
                CreateEquip("Equip_Line_Basic", "line_basic", "Basic Line", EquipmentCategory.Line, 0, true,
                    "Standard monofilament line suited for small fish.", maxStr: 2.5f, durMult: 1.0f),
                CreateEquip("Equip_Line_Strong", "line_strong", "Strong Line", EquipmentCategory.Line, 45, false,
                    "Reinforced braided line that resists heavier pulls.", maxStr: 5.0f, durMult: 1.25f),
                CreateEquip("Equip_Line_Pro", "line_pro", "Professional Line", EquipmentCategory.Line, 120, false,
                    "Ultra-strong fluorocarbon line with superior durability.", maxStr: 10.0f, durMult: 1.55f),

                // Baits
                CreateEquip("Equip_Bait_Basic", "bait_basic", "Basic Bait", EquipmentCategory.Bait, 0, true,
                    "Simple worms that attract common island fish.", biteSpeed: 1.0f, uncMult: 1.0f, rareMult: 1.0f, freshBonus: 1.0f),
                CreateEquip("Equip_Bait_Freshwater", "bait_freshwater", "Freshwater Bait", EquipmentCategory.Bait, 40, false,
                    "Sweet dough lure favored by pond and freshwater species.", biteSpeed: 1.25f, uncMult: 1.35f, rareMult: 1.15f, freshBonus: 1.35f),
                CreateEquip("Equip_Bait_Rare", "bait_rare", "Rare Fish Bait", EquipmentCategory.Bait, 110, false,
                    "Shimmering specialty lure prized by uncommon and rare fish.", biteSpeed: 1.45f, uncMult: 1.60f, rareMult: 2.40f, freshBonus: 1.15f)
            };

            // 2. Wire EquipmentManager on Player
            GameObject player = GameObject.Find("Player");
            if (player == null)
                throw new InvalidOperationException("Player not found.");

            EquipmentManager manager = player.GetComponent<EquipmentManager>();
            if (manager == null) manager = player.AddComponent<EquipmentManager>();

            SerializedObject mgrSo = new SerializedObject(manager);
            SerializedProperty catProp = mgrSo.FindProperty("allEquipment");
            catProp.arraySize = catalog.Length;
            for (int i = 0; i < catalog.Length; i++)
            {
                catProp.GetArrayElementAtIndex(i).objectReferenceValue = catalog[i];
            }
            mgrSo.FindProperty("playerWallet").objectReferenceValue = player.GetComponent<PlayerWallet>();
            mgrSo.FindProperty("waterDetection").objectReferenceValue = player.GetComponent<WaterDetectionSystem>();
            mgrSo.FindProperty("biteSystem").objectReferenceValue = player.GetComponent<FishBiteSystem>();
            mgrSo.FindProperty("fishSelection").objectReferenceValue = player.GetComponent<FishSelectionSystem>();
            mgrSo.FindProperty("fishingController").objectReferenceValue = player.GetComponent<FishingController>();
            mgrSo.ApplyModifiedPropertiesWithoutUndo();

            // 3. Build Equipment Shop UI on MobileControlsCanvas
            GameObject canvas = GameObject.Find("MobileControlsCanvas");
            if (canvas == null)
                throw new InvalidOperationException("MobileControlsCanvas not found.");

            PlayerMovement movement = player.GetComponent<PlayerMovement>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Sprite circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CircleSpritePath);

            BuildEquipmentShopUI(canvas, manager, movement, circleSprite, font);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[EquipmentSetupEditor] Successfully configured 12 Equipment ScriptableObjects, EquipmentManager, and EquipmentShopUI.");
        }

        [MenuItem("IslandFishing/Verify Equipment System Setup")]
        public static void VerifyEquipmentSetup()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException($"Failed to open scene '{ScenePath}'.");

            EquipmentManager mgr = UnityEngine.Object.FindFirstObjectByType<EquipmentManager>();
            if (mgr == null || mgr.AllEquipment == null || mgr.AllEquipment.Count < 12)
                throw new InvalidOperationException("EquipmentManager or its 12 equipment assets are missing.");

            EquipmentShopUI shopUI = UnityEngine.Object.FindFirstObjectByType<EquipmentShopUI>(FindObjectsInactive.Include);
            if (shopUI == null)
                throw new InvalidOperationException("EquipmentShopUI is missing.");

            Debug.Log($"[EquipmentSetupEditor] Verification PASSED. EquipmentManager ({mgr.AllEquipment.Count} items) and EquipmentShopUI verified.");
        }

        private static FishingEquipmentData CreateEquip(
            string assetName,
            string id,
            string displayName,
            EquipmentCategory category,
            int price,
            bool unlockedByDefault,
            string description,
            float castDist = 0f,
            float castCtrl = 0f,
            float reelSpeed = 1f,
            float resCtrl = 0f,
            float maxStr = 2.5f,
            float durMult = 1f,
            float biteSpeed = 1f,
            float uncMult = 1f,
            float rareMult = 1f,
            float freshBonus = 1f)
        {
            string path = $"{EquipmentDataFolder}/{assetName}.asset";
            FishingEquipmentData data = AssetDatabase.LoadAssetAtPath<FishingEquipmentData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<FishingEquipmentData>();
                AssetDatabase.CreateAsset(data, path);
            }

            SerializedObject so = new SerializedObject(data);
            so.FindProperty("equipmentId").stringValue = id;
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("category").enumValueIndex = (int)category;
            so.FindProperty("price").intValue = price;
            so.FindProperty("unlockedByDefault").boolValue = unlockedByDefault;
            so.FindProperty("description").stringValue = description;
            so.FindProperty("castDistanceBonus").floatValue = castDist;
            so.FindProperty("castControlBonus").floatValue = castCtrl;
            so.FindProperty("reelSpeedMultiplier").floatValue = reelSpeed;
            so.FindProperty("resistanceControl").floatValue = resCtrl;
            so.FindProperty("maxStrengthKg").floatValue = maxStr;
            so.FindProperty("durabilityMultiplier").floatValue = durMult;
            so.FindProperty("biteSpeedMultiplier").floatValue = biteSpeed;
            so.FindProperty("uncommonWeightMultiplier").floatValue = uncMult;
            so.FindProperty("rareWeightMultiplier").floatValue = rareMult;
            so.FindProperty("freshwaterAttractionMultiplier").floatValue = freshBonus;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(data);
            return data;
        }

        private static void BuildEquipmentShopUI(
            GameObject canvas,
            EquipmentManager manager,
            PlayerMovement movement,
            Sprite circleSprite,
            Font font)
        {
            foreach (string n in new[] { "OpenGearButton", "EquipmentShopPanel" })
            {
                Transform t = canvas.transform.Find(n);
                if (t != null) UnityEngine.Object.DestroyImmediate(t.gameObject);
            }

            // Top-left GEAR HUD Button (next to BAG and BOOK)
            GameObject openGo = new GameObject("OpenGearButton");
            openGo.transform.SetParent(canvas.transform, false);
            RectTransform oRect = openGo.AddComponent<RectTransform>();
            oRect.anchorMin = new Vector2(0f, 1f);
            oRect.anchorMax = new Vector2(0f, 1f);
            oRect.pivot = new Vector2(0.5f, 0.5f);
            oRect.anchoredPosition = new Vector2(345f, -65f);
            oRect.sizeDelta = new Vector2(96f, 96f);
            Image oImg = openGo.AddComponent<Image>();
            oImg.sprite = circleSprite;
            oImg.color = new Color(0.84f, 0.58f, 0.22f, 0.82f);
            Button openBtn = openGo.AddComponent<Button>();
            openBtn.targetGraphic = oImg;
            Text oTxt = CreateText(openGo.transform, "Label", "GEAR", 22, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, font);
            StretchFull(oTxt.rectTransform);

            // Modal Panel
            GameObject panel = new GameObject("EquipmentShopPanel");
            panel.transform.SetParent(canvas.transform, false);
            RectTransform pRect = panel.AddComponent<RectTransform>();
            pRect.anchorMin = Vector2.zero;
            pRect.anchorMax = Vector2.one;
            pRect.offsetMin = new Vector2(90f, 70f);
            pRect.offsetMax = new Vector2(-90f, -70f);
            panel.AddComponent<Image>().color = new Color(0.08f, 0.13f, 0.18f, 0.94f);

            Text title = CreateText(panel.transform, "Title", "GEAR SHOP", 34, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white, font);
            PositionTopLeft(title.rectTransform, new Vector2(36f, -24f), new Vector2(300f, 52f));

            Text coinsTxt = CreateText(panel.transform, "CoinsText", "Coins: 25", 26, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.98f, 0.84f, 0.32f, 1f), font);
            PositionTopLeft(coinsTxt.rectTransform, new Vector2(350f, -26f), new Vector2(240f, 48f));

            Button filterBtn = CreateTopLeftButton(panel.transform, "CategoryFilterBtn", "Filter: All", new Vector2(36f, -86f), new Vector2(230f, 46f), font, out Text filterTxt);
            Text statusTxt = CreateText(panel.transform, "StatusText", string.Empty, 22, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(0.55f, 0.90f, 0.68f, 1f), font);
            PositionTopLeft(statusTxt.rectTransform, new Vector2(284f, -86f), new Vector2(540f, 46f));

            Button closeBtn = CreateAnchoredButton(panel.transform, "CloseButton", "CLOSE", new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(110f, 48f), new Color(0.82f, 0.32f, 0.32f, 0.92f), font, out _);

            Transform listContent = CreateScrollList(panel.transform, "GearScroll", new Vector2(36f, 36f), new Vector2(-460f, -148f));

            // Detail Box
            GameObject detailBox = new GameObject("GearDetailPanel");
            detailBox.transform.SetParent(panel.transform, false);
            RectTransform dRect = detailBox.AddComponent<RectTransform>();
            dRect.anchorMin = new Vector2(1f, 0f);
            dRect.anchorMax = new Vector2(1f, 1f);
            dRect.pivot = new Vector2(1f, 0.5f);
            dRect.offsetMin = new Vector2(-430f, 36f);
            dRect.offsetMax = new Vector2(-36f, -100f);
            detailBox.AddComponent<Image>().color = new Color(0.11f, 0.18f, 0.24f, 0.85f);

            Text dName = CreateDetailLine(detailBox.transform, "DetailName", 29, FontStyle.Bold, new Vector2(0f, 170f), Color.white, font);
            Text dCat = CreateDetailLine(detailBox.transform, "DetailCategory", 21, FontStyle.Bold, new Vector2(0f, 128f), new Color(0.45f, 0.85f, 1f, 1f), font);
            Text dPrice = CreateDetailLine(detailBox.transform, "DetailPrice", 24, FontStyle.Bold, new Vector2(0f, 88f), new Color(0.98f, 0.84f, 0.32f, 1f), font);
            Text dDesc = CreateDetailLine(detailBox.transform, "DetailDesc", 19, FontStyle.Normal, new Vector2(0f, 22f), new Color(0.86f, 0.90f, 0.94f, 1f), font, 72f);
            Text dStats = CreateDetailLine(detailBox.transform, "DetailStats", 20, FontStyle.Normal, new Vector2(0f, -68f), new Color(0.55f, 0.92f, 0.68f, 1f), font, 108f);

            Button buyBtn = CreateCenterButton(detailBox.transform, "PurchaseButton", "BUY", new Vector2(0f, -158f), new Vector2(240f, 58f), new Color(0.90f, 0.62f, 0.20f, 0.94f), font, out Text buyTxt);
            Button equipBtn = CreateCenterButton(detailBox.transform, "EquipButton", "EQUIP", new Vector2(0f, -158f), new Vector2(240f, 58f), new Color(0.24f, 0.72f, 0.44f, 0.94f), font, out Text equipTxt);

            EquipmentShopUI ui = canvas.GetComponent<EquipmentShopUI>();
            if (ui == null) ui = canvas.AddComponent<EquipmentShopUI>();

            SerializedObject so = new SerializedObject(ui);
            so.FindProperty("equipmentManager").objectReferenceValue = manager;
            so.FindProperty("playerMovement").objectReferenceValue = movement;
            so.FindProperty("panelRoot").objectReferenceValue = panel;
            so.FindProperty("openButton").objectReferenceValue = openBtn;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            so.FindProperty("coinsText").objectReferenceValue = coinsTxt;
            so.FindProperty("statusText").objectReferenceValue = statusTxt;
            so.FindProperty("categoryFilterButton").objectReferenceValue = filterBtn;
            so.FindProperty("categoryFilterText").objectReferenceValue = filterTxt;
            so.FindProperty("listContent").objectReferenceValue = listContent;
            so.FindProperty("uiFont").objectReferenceValue = font;
            so.FindProperty("detailNameText").objectReferenceValue = dName;
            so.FindProperty("detailCategoryText").objectReferenceValue = dCat;
            so.FindProperty("detailPriceText").objectReferenceValue = dPrice;
            so.FindProperty("detailDescText").objectReferenceValue = dDesc;
            so.FindProperty("detailStatsText").objectReferenceValue = dStats;
            so.FindProperty("purchaseButton").objectReferenceValue = buyBtn;
            so.FindProperty("purchaseButtonText").objectReferenceValue = buyTxt;
            so.FindProperty("equipButton").objectReferenceValue = equipBtn;
            so.FindProperty("equipButtonText").objectReferenceValue = equipTxt;

            Transform invPanel = canvas.transform.Find("InventoryPanel");
            Transform encPanel = canvas.transform.Find("EncyclopediaPanel");
            Transform sellPanel = canvas.transform.Find("FishSellingPanel");
            SerializedProperty others = so.FindProperty("otherPanelsToClose");
            others.arraySize = 3;
            others.GetArrayElementAtIndex(0).objectReferenceValue = invPanel != null ? invPanel.gameObject : null;
            others.GetArrayElementAtIndex(1).objectReferenceValue = encPanel != null ? encPanel.gameObject : null;
            others.GetArrayElementAtIndex(2).objectReferenceValue = sellPanel != null ? sellPanel.gameObject : null;

            so.ApplyModifiedPropertiesWithoutUndo();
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

        private static Button CreateCenterButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor, Font font, out Text labelText)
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
            labelText = CreateText(go.transform, "Label", label, 22, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, font);
            StretchFull(labelText.rectTransform);
            return btn;
        }

        private static Button CreateTopLeftButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Font font, out Text labelText)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform r = go.AddComponent<RectTransform>();
            PositionTopLeft(r, pos, size);
            Image img = go.AddComponent<Image>();
            img.color = new Color(0.20f, 0.34f, 0.46f, 0.9f);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            labelText = CreateText(go.transform, "Label", label, 20, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, font);
            StretchFull(labelText.rectTransform);
            return btn;
        }

        private static Button CreateAnchoredButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color bgColor, Font font, out Text labelText)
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
            labelText = CreateText(go.transform, "Label", label, 22, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, font);
            StretchFull(labelText.rectTransform);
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
