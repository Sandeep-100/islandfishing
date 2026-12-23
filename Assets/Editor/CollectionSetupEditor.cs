using System;
using System.IO;
using IslandFishing.Collection;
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
    /// Configures FishCollectionManager, Keep/Release catch buttons, FishInventoryUI,
    /// and FishEncyclopediaUI inside IslandEnvironment.
    /// </summary>
    public static class CollectionSetupEditor
    {
        private const string ScenePath = "Assets/Scenes/IslandEnvironment.unity";
        private const string FishDataFolder = "Assets/Data/Fish";
        private const string CircleSpritePath = "Assets/Textures/UI/UI_Circle_Soft.png";

        [MenuItem("IslandFishing/Setup Inventory & Encyclopedia")]
        public static void SetupCollectionSystem()
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException($"Scene not found at {ScenePath}");

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            GameObject player = GameObject.Find("Player");
            if (player == null)
                throw new InvalidOperationException("Player not found.");

            GameObject canvas = GameObject.Find("MobileControlsCanvas");
            if (canvas == null)
                throw new InvalidOperationException("MobileControlsCanvas not found.");

            FishData bluegill = AssetDatabase.LoadAssetAtPath<FishData>($"{FishDataFolder}/Fish_Bluegill.asset");
            FishData goldenPerch = AssetDatabase.LoadAssetAtPath<FishData>($"{FishDataFolder}/Fish_GoldenPerch.asset");
            FishData silverTrout = AssetDatabase.LoadAssetAtPath<FishData>($"{FishDataFolder}/Fish_SilverTrout.asset");
            if (bluegill == null || goldenPerch == null || silverTrout == null)
                throw new InvalidOperationException("FishData assets not found. Run Setup Fish Species first.");

            // 1. Setup FishCollectionManager on Player
            FishCollectionManager collectionManager = player.GetComponent<FishCollectionManager>();
            if (collectionManager == null)
                collectionManager = player.AddComponent<FishCollectionManager>();

            SerializedObject cmSo = new SerializedObject(collectionManager);
            SerializedProperty speciesProp = cmSo.FindProperty("allSpecies");
            speciesProp.arraySize = 3;
            speciesProp.GetArrayElementAtIndex(0).objectReferenceValue = bluegill;
            speciesProp.GetArrayElementAtIndex(1).objectReferenceValue = goldenPerch;
            speciesProp.GetArrayElementAtIndex(2).objectReferenceValue = silverTrout;
            cmSo.ApplyModifiedPropertiesWithoutUndo();

            FishingController controller = player.GetComponent<FishingController>();
            if (controller != null)
            {
                SerializedObject ctrlSo = new SerializedObject(controller);
                ctrlSo.FindProperty("collectionManager").objectReferenceValue = collectionManager;
                ctrlSo.ApplyModifiedPropertiesWithoutUndo();
            }

            PlayerMovement movement = player.GetComponent<PlayerMovement>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Sprite circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CircleSpritePath);

            // 2. Add Keep / Release buttons to CatchResultPanel
            SetupCatchDecisionButtons(canvas, font);

            // 3. Clean old Collection UI objects
            string[] oldNames = { "OpenInventoryButton", "OpenEncyclopediaButton", "InventoryPanel", "EncyclopediaPanel" };
            foreach (string n in oldNames)
            {
                Transform t = canvas.transform.Find(n);
                if (t != null)
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
            }

            // 4. Create Top-Left HUD buttons
            Button openInvBtn = CreateHudButton(canvas.transform, "OpenInventoryButton", "BAG", new Vector2(105f, -65f), new Color(0.20f, 0.56f, 0.72f, 0.78f), circleSprite, font);
            Button openEncBtn = CreateHudButton(canvas.transform, "OpenEncyclopediaButton", "BOOK", new Vector2(225f, -65f), new Color(0.32f, 0.64f, 0.44f, 0.78f), circleSprite, font);

            // 5. Create Inventory & Encyclopedia Panels
            GameObject invPanel = BuildInventoryPanel(canvas, collectionManager, movement, openInvBtn, font, out FishInventoryUI invUI);
            GameObject encPanel = BuildEncyclopediaPanel(canvas, collectionManager, movement, openEncBtn, font, out FishEncyclopediaUI encUI);

            // Link otherPanelToClose
            SerializedObject invSo = new SerializedObject(invUI);
            invSo.FindProperty("otherPanelToClose").objectReferenceValue = encPanel;
            invSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject encSo = new SerializedObject(encUI);
            encSo.FindProperty("otherPanelToClose").objectReferenceValue = invPanel;
            encSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[CollectionSetupEditor] Successfully configured FishCollectionManager, Keep/Release buttons, FishInventoryUI, and FishEncyclopediaUI.");
        }

        [MenuItem("IslandFishing/Verify Collection & UI Setup")]
        public static void VerifyCollectionSetup()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException($"Failed to open scene '{ScenePath}'.");

            FishCollectionManager cm = UnityEngine.Object.FindFirstObjectByType<FishCollectionManager>();
            if (cm == null || cm.AllSpecies == null || cm.AllSpecies.Count < 3)
                throw new InvalidOperationException("FishCollectionManager or its species list is missing.");

            FishInventoryUI invUI = UnityEngine.Object.FindFirstObjectByType<FishInventoryUI>(FindObjectsInactive.Include);
            if (invUI == null)
                throw new InvalidOperationException("FishInventoryUI is missing.");

            FishEncyclopediaUI encUI = UnityEngine.Object.FindFirstObjectByType<FishEncyclopediaUI>(FindObjectsInactive.Include);
            if (encUI == null)
                throw new InvalidOperationException("FishEncyclopediaUI is missing.");

            GameObject canvas = GameObject.Find("MobileControlsCanvas");
            if (canvas == null ||
                canvas.transform.Find("CatchResultPanel/KeepFishButton") == null ||
                canvas.transform.Find("CatchResultPanel/ReleaseFishButton") == null)
            {
                throw new InvalidOperationException("KeepFishButton or ReleaseFishButton is missing on CatchResultPanel.");
            }

            Debug.Log($"[CollectionSetupEditor] Verification PASSED. FishCollectionManager ({cm.AllSpecies.Count} species), Keep/Release buttons, FishInventoryUI, and FishEncyclopediaUI verified.");
        }

        private static void SetupCatchDecisionButtons(GameObject canvas, Font font)
        {
            Transform card = canvas.transform.Find("CatchResultPanel");
            if (card == null)
                throw new InvalidOperationException("CatchResultPanel not found on MobileControlsCanvas.");

            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.sizeDelta = new Vector2(440f, 235f);

            // Reposition texts slightly higher to make room for Keep/Release buttons
            SetAnchoredY(card.Find("CatchFishName"), 68f);
            SetAnchoredY(card.Find("CatchFishRarity"), 28f);
            SetAnchoredY(card.Find("CatchFishWeight"), -8f);

            foreach (string old in new[] { "KeepFishButton", "ReleaseFishButton" })
            {
                Transform t = card.Find(old);
                if (t != null) UnityEngine.Object.DestroyImmediate(t.gameObject);
            }

            Button keepBtn = CreateRectButton(card, "KeepFishButton", "KEEP FISH", new Vector2(-102f, -66f), new Vector2(185f, 54f), new Color(0.24f, 0.72f, 0.44f, 0.92f), font);
            Button releaseBtn = CreateRectButton(card, "ReleaseFishButton", "RELEASE", new Vector2(102f, -66f), new Vector2(185f, 54f), new Color(0.76f, 0.42f, 0.34f, 0.92f), font);

            FishingUI fishingUI = canvas.GetComponent<FishingUI>();
            SerializedObject uiSo = new SerializedObject(fishingUI);
            uiSo.FindProperty("keepFishButton").objectReferenceValue = keepBtn;
            uiSo.FindProperty("releaseFishButton").objectReferenceValue = releaseBtn;
            uiSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetAnchoredY(Transform t, float y)
        {
            if (t == null) return;
            RectTransform r = t.GetComponent<RectTransform>();
            if (r != null) r.anchoredPosition = new Vector2(r.anchoredPosition.x, y);
        }

        private static Button CreateHudButton(Transform parent, string name, string label, Vector2 anchoredPos, Color color, Sprite sprite, Font font)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = new Vector2(96f, 96f);

            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            Text txt = CreateText(go.transform, "Label", label, 22, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, font);
            StretchFull(txt.rectTransform);
            return btn;
        }

        private static GameObject BuildInventoryPanel(
            GameObject canvas,
            FishCollectionManager cm,
            PlayerMovement movement,
            Button openBtn,
            Font font,
            out FishInventoryUI invUI)
        {
            GameObject panel = CreateModalPanel(canvas.transform, "InventoryPanel");

            Text title = CreateText(panel.transform, "Title", "FISH INVENTORY", 34, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white, font);
            PositionTopLeft(title.rectTransform, new Vector2(36f, -24f), new Vector2(360f, 52f));

            Text summary = CreateText(panel.transform, "Summary", "Kept Fish: 0 / 0", 22, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(0.75f, 0.85f, 0.92f, 1f), font);
            PositionTopLeft(summary.rectTransform, new Vector2(410f, -26f), new Vector2(260f, 48f));

            Button closeBtn = CreateTopRightCloseButton(panel.transform, font);

            // Filter & Sort buttons
            Button rarityBtn = CreateTopLeftButton(panel.transform, "RarityFilterBtn", "Rarity: All", new Vector2(36f, -88f), new Vector2(210f, 46f), font, out Text rarityTxt);
            Button speciesBtn = CreateTopLeftButton(panel.transform, "SpeciesFilterBtn", "Species: All", new Vector2(260f, -88f), new Vector2(240f, 46f), font, out Text speciesTxt);
            Button sortBtn = CreateTopLeftButton(panel.transform, "SortBtn", "Sort: Newest", new Vector2(514f, -88f), new Vector2(220f, 46f), font, out Text sortTxt);

            // ScrollRect
            Transform listContent = CreateScrollList(panel.transform, "InventoryScroll", new Vector2(36f, 36f), new Vector2(-460f, -150f));

            // Detail Panel on right
            GameObject detailBox = CreateDetailBox(panel.transform, "DetailPanel");
            Text dName = CreateDetailLine(detailBox.transform, "DetailName", 30, FontStyle.Bold, new Vector2(0f, 150f), Color.white, font);
            Text dRarity = CreateDetailLine(detailBox.transform, "DetailRarity", 24, FontStyle.Bold, new Vector2(0f, 95f), new Color(0.45f, 0.85f, 1f, 1f), font);
            Text dWeight = CreateDetailLine(detailBox.transform, "DetailWeight", 24, FontStyle.Normal, new Vector2(0f, 40f), Color.white, font);
            Text dQty = CreateDetailLine(detailBox.transform, "DetailQty", 22, FontStyle.Normal, new Vector2(0f, -10f), new Color(0.85f, 0.90f, 0.95f, 1f), font);
            Text dMeta = CreateDetailLine(detailBox.transform, "DetailMeta", 20, FontStyle.Normal, new Vector2(0f, -85f), new Color(0.70f, 0.78f, 0.85f, 1f), font, 90f);

            invUI = canvas.GetComponent<FishInventoryUI>();
            if (invUI == null) invUI = canvas.AddComponent<FishInventoryUI>();

            SerializedObject so = new SerializedObject(invUI);
            so.FindProperty("collectionManager").objectReferenceValue = cm;
            so.FindProperty("playerMovement").objectReferenceValue = movement;
            so.FindProperty("panelRoot").objectReferenceValue = panel;
            so.FindProperty("openButton").objectReferenceValue = openBtn;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            so.FindProperty("summaryText").objectReferenceValue = summary;
            so.FindProperty("rarityFilterButton").objectReferenceValue = rarityBtn;
            so.FindProperty("rarityFilterText").objectReferenceValue = rarityTxt;
            so.FindProperty("speciesFilterButton").objectReferenceValue = speciesBtn;
            so.FindProperty("speciesFilterText").objectReferenceValue = speciesTxt;
            so.FindProperty("sortButton").objectReferenceValue = sortBtn;
            so.FindProperty("sortText").objectReferenceValue = sortTxt;
            so.FindProperty("listContent").objectReferenceValue = listContent;
            so.FindProperty("uiFont").objectReferenceValue = font;
            so.FindProperty("detailNameText").objectReferenceValue = dName;
            so.FindProperty("detailRarityText").objectReferenceValue = dRarity;
            so.FindProperty("detailWeightText").objectReferenceValue = dWeight;
            so.FindProperty("detailQtyText").objectReferenceValue = dQty;
            so.FindProperty("detailMetaText").objectReferenceValue = dMeta;
            so.ApplyModifiedPropertiesWithoutUndo();

            return panel;
        }

        private static GameObject BuildEncyclopediaPanel(
            GameObject canvas,
            FishCollectionManager cm,
            PlayerMovement movement,
            Button openBtn,
            Font font,
            out FishEncyclopediaUI encUI)
        {
            GameObject panel = CreateModalPanel(canvas.transform, "EncyclopediaPanel");

            Text title = CreateText(panel.transform, "Title", "FISH ENCYCLOPEDIA", 34, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white, font);
            PositionTopLeft(title.rectTransform, new Vector2(36f, -24f), new Vector2(400f, 52f));

            Text counter = CreateText(panel.transform, "DiscoveryCounter", "Discovered: 0 / 3", 24, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.55f, 0.90f, 0.68f, 1f), font);
            PositionTopLeft(counter.rectTransform, new Vector2(450f, -26f), new Vector2(280f, 48f));

            Button closeBtn = CreateTopRightCloseButton(panel.transform, font);

            Transform listContent = CreateScrollList(panel.transform, "EncyclopediaScroll", new Vector2(36f, 36f), new Vector2(-460f, -100f));

            GameObject detailBox = CreateDetailBox(panel.transform, "SpeciesDetailPanel");
            GameObject badgeGo = new GameObject("SpeciesBadge");
            badgeGo.transform.SetParent(detailBox.transform, false);
            RectTransform badgeRect = badgeGo.AddComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(0.5f, 0.5f);
            badgeRect.anchorMax = new Vector2(0.5f, 0.5f);
            badgeRect.anchoredPosition = new Vector2(0f, 165f);
            badgeRect.sizeDelta = new Vector2(84f, 84f);
            Image badgeImg = badgeGo.AddComponent<Image>();
            badgeImg.color = Color.gray;

            Text dName = CreateDetailLine(detailBox.transform, "DetailName", 30, FontStyle.Bold, new Vector2(0f, 85f), Color.white, font);
            Text dStatus = CreateDetailLine(detailBox.transform, "DetailStatus", 22, FontStyle.Bold, new Vector2(0f, 42f), Color.green, font);
            Text dRarity = CreateDetailLine(detailBox.transform, "DetailRarity", 22, FontStyle.Normal, new Vector2(0f, 2f), new Color(0.85f, 0.90f, 0.95f, 1f), font);
            Text dStats = CreateDetailLine(detailBox.transform, "DetailStats", 21, FontStyle.Normal, new Vector2(0f, -90f), new Color(0.80f, 0.86f, 0.92f, 1f), font, 120f);

            encUI = canvas.GetComponent<FishEncyclopediaUI>();
            if (encUI == null) encUI = canvas.AddComponent<FishEncyclopediaUI>();

            SerializedObject so = new SerializedObject(encUI);
            so.FindProperty("collectionManager").objectReferenceValue = cm;
            so.FindProperty("playerMovement").objectReferenceValue = movement;
            so.FindProperty("panelRoot").objectReferenceValue = panel;
            so.FindProperty("openButton").objectReferenceValue = openBtn;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            so.FindProperty("discoveryCounterText").objectReferenceValue = counter;
            so.FindProperty("listContent").objectReferenceValue = listContent;
            so.FindProperty("uiFont").objectReferenceValue = font;
            so.FindProperty("detailBadgeImage").objectReferenceValue = badgeImg;
            so.FindProperty("detailNameText").objectReferenceValue = dName;
            so.FindProperty("detailStatusText").objectReferenceValue = dStatus;
            so.FindProperty("detailRarityText").objectReferenceValue = dRarity;
            so.FindProperty("detailStatsText").objectReferenceValue = dStats;
            so.ApplyModifiedPropertiesWithoutUndo();

            return panel;
        }

        private static GameObject CreateModalPanel(Transform parent, string name)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(90f, 70f);
            rect.offsetMax = new Vector2(-90f, -70f);

            Image bg = panel.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.13f, 0.18f, 0.93f);
            return panel;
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

            Image scrollBg = scrollGo.AddComponent<Image>();
            scrollBg.color = new Color(0.05f, 0.09f, 0.13f, 0.65f);

            ScrollRect sr = scrollGo.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;

            GameObject viewport = new GameObject("Viewport");
            viewport.transform.SetParent(scrollGo.transform, false);
            RectTransform vpRect = viewport.AddComponent<RectTransform>();
            StretchFull(vpRect);
            viewport.AddComponent<RectMask2D>();
            Image vpImg = viewport.AddComponent<Image>();
            vpImg.color = Color.clear;

            GameObject content = new GameObject("Content");
            content.transform.SetParent(viewport.transform, false);
            RectTransform cRect = content.AddComponent<RectTransform>();
            cRect.anchorMin = new Vector2(0f, 1f);
            cRect.anchorMax = new Vector2(1f, 1f);
            cRect.pivot = new Vector2(0.5f, 1f);
            cRect.anchoredPosition = Vector2.zero;
            cRect.sizeDelta = new Vector2(0f, 0f);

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

        private static GameObject CreateDetailBox(Transform parent, string name)
        {
            GameObject box = new GameObject(name);
            box.transform.SetParent(parent, false);
            RectTransform rect = box.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.offsetMin = new Vector2(-430f, 36f);
            rect.offsetMax = new Vector2(-36f, -100f);

            Image bg = box.AddComponent<Image>();
            bg.color = new Color(0.11f, 0.18f, 0.24f, 0.85f);
            return box;
        }

        private static Text CreateDetailLine(Transform parent, string name, int size, FontStyle style, Vector2 anchoredPos, Color color, Font font, float height = 44f)
        {
            Text txt = CreateText(parent, name, string.Empty, size, style, TextAnchor.MiddleCenter, color, font);
            RectTransform r = txt.rectTransform;
            r.anchorMin = new Vector2(0.5f, 0.5f);
            r.anchorMax = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = anchoredPos;
            r.sizeDelta = new Vector2(360f, height);
            return txt;
        }

        private static Button CreateTopRightCloseButton(Transform parent, Font font)
        {
            GameObject go = new GameObject("CloseButton");
            go.transform.SetParent(parent, false);
            RectTransform r = go.AddComponent<RectTransform>();
            r.anchorMin = new Vector2(1f, 1f);
            r.anchorMax = new Vector2(1f, 1f);
            r.pivot = new Vector2(1f, 1f);
            r.anchoredPosition = new Vector2(-24f, -24f);
            r.sizeDelta = new Vector2(110f, 48f);

            Image img = go.AddComponent<Image>();
            img.color = new Color(0.82f, 0.32f, 0.32f, 0.9f);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            Text txt = CreateText(go.transform, "Label", "CLOSE", 22, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, font);
            StretchFull(txt.rectTransform);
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

        private static Button CreateRectButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor, Font font)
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
    }
}
