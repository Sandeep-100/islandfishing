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
    /// Configures WaterBody components on OceanWater & FreshwaterPond (Water layer),
    /// WaterDetectionSystem, FishingRod, FishingController, and FishingUI in IslandEnvironment.
    /// </summary>
    public static class FishingSetupEditor
    {
        private const string ScenePath = "Assets/Scenes/IslandEnvironment.unity";
        private const string FishingMaterialsFolder = "Assets/Materials/Fishing";
        private const string CircleSpritePath = "Assets/Textures/UI/UI_Circle_Soft.png";

        [MenuItem("IslandFishing/Setup Fishing System")]
        public static void SetupFishing()
        {
            if (!File.Exists(ScenePath))
            {
                throw new FileNotFoundException($"Scene not found at {ScenePath}");
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EnsureFolder("Assets/Materials");
            EnsureFolder(FishingMaterialsFolder);

            GameObject player = GameObject.Find("Player");
            if (player == null)
            {
                throw new InvalidOperationException("Player not found in IslandEnvironment.");
            }

            GameObject ocean = GameObject.Find("Environment/Water/OceanWater");
            if (ocean == null)
            {
                throw new InvalidOperationException("Environment/Water/OceanWater not found in IslandEnvironment.");
            }

            GameObject pond = GameObject.Find("Environment/Water/FreshwaterPond");
            if (pond == null)
            {
                throw new InvalidOperationException("Environment/Water/FreshwaterPond not found in IslandEnvironment.");
            }

            GameObject canvas = GameObject.Find("MobileControlsCanvas");
            if (canvas == null)
            {
                throw new InvalidOperationException("MobileControlsCanvas not found in IslandEnvironment.");
            }

            // 1. Configure reusable WaterBody components on Water layer (no hardcoded spots)
            ConfigureOceanWaterBody(ocean);
            ConfigurePondWaterBody(pond);

            // 2. Setup FishingRod under Player/Visuals/RightArm
            FishingRod fishingRod = SetupPlayerFishingRod(player);

            // 3. Setup FishingUI on MobileControlsCanvas
            FishingUI fishingUI = SetupFishingUI(canvas);

            // 4. Setup WaterDetectionSystem, FishBiteSystem, and FishingController on Player
            WaterDetectionSystem waterDetection = player.GetComponent<WaterDetectionSystem>();
            if (waterDetection == null)
            {
                waterDetection = player.AddComponent<WaterDetectionSystem>();
            }

            int waterLayer = LayerMask.NameToLayer("Water");
            SerializedObject detectSo = new SerializedObject(waterDetection);
            detectSo.FindProperty("waterLayerMask").intValue = 1 << waterLayer;
            detectSo.FindProperty("obstacleLayers").intValue = ~(1 << waterLayer);
            detectSo.ApplyModifiedPropertiesWithoutUndo();

            FishBiteSystem biteSystem = player.GetComponent<FishBiteSystem>();
            if (biteSystem == null)
            {
                biteSystem = player.AddComponent<FishBiteSystem>();
            }

            FishingController controller = player.GetComponent<FishingController>();
            if (controller == null)
            {
                controller = player.AddComponent<FishingController>();
            }

            SerializedObject ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("fishingRod").objectReferenceValue = fishingRod;
            ctrlSo.FindProperty("fishingUI").objectReferenceValue = fishingUI;
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[FishingSetupEditor] Successfully configured Ocean & Pond WaterBodies, WaterDetectionSystem, FishingRod, FishingController, and FishingUI.");
        }

        [MenuItem("IslandFishing/Verify Fishing Setup")]
        public static void VerifyFishingSetup()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new InvalidOperationException($"Failed to open scene '{ScenePath}'.");
            }

            int waterLayer = LayerMask.NameToLayer("Water");
            WaterBody[] waterBodies = UnityEngine.Object.FindObjectsByType<WaterBody>(FindObjectsSortMode.None);
            if (waterBodies.Length < 2)
            {
                throw new InvalidOperationException($"Expected OceanWater and FreshwaterPond WaterBody components, found {waterBodies.Length}.");
            }

            foreach (WaterBody wb in waterBodies)
            {
                if (wb.gameObject.layer != waterLayer)
                {
                    throw new InvalidOperationException($"WaterBody '{wb.gameObject.name}' must be on the 'Water' layer.");
                }

                if (wb.WaterCollider == null || !wb.WaterCollider.isTrigger)
                {
                    throw new InvalidOperationException($"WaterBody '{wb.gameObject.name}' must have a trigger collider.");
                }
            }

            FishingController controller = UnityEngine.Object.FindFirstObjectByType<FishingController>();
            if (controller == null)
                throw new InvalidOperationException("FishingController is missing on Player.");

            if (controller.GetComponent<WaterDetectionSystem>() == null)
                throw new InvalidOperationException("WaterDetectionSystem is missing on Player.");

            if (controller.GetComponent<FishBiteSystem>() == null)
                throw new InvalidOperationException("FishBiteSystem is missing on Player.");

            FishingRod rod = UnityEngine.Object.FindFirstObjectByType<FishingRod>(FindObjectsInactive.Include);
            if (rod == null)
                throw new InvalidOperationException("FishingRod is missing under Player.");

            FishingUI ui = UnityEngine.Object.FindFirstObjectByType<FishingUI>(FindObjectsInactive.Include);
            if (ui == null)
                throw new InvalidOperationException("FishingUI is missing on MobileControlsCanvas.");

            foreach (Renderer r in rod.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null || m.shader == null || !m.shader.name.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException($"FishingRod renderer '{r.gameObject.name}' has non-URP or null material.");
                    }
                }
            }

            Debug.Log($"[FishingSetupEditor] Verification PASSED. {waterBodies.Length} WaterBodies on Water layer, WaterDetectionSystem, FishingRod, FishBiteSystem, FishingController, and FishingUI verified.");
        }

        private static void ConfigureOceanWaterBody(GameObject ocean)
        {
            ocean.layer = LayerMask.NameToLayer("Water");

            BoxCollider box = ocean.GetComponent<BoxCollider>();
            if (box == null)
            {
                box = ocean.AddComponent<BoxCollider>();
            }
            box.isTrigger = true;
            box.center = Vector3.zero;
            box.size = new Vector3(10f, 0.25f, 10f); // Matches Plane mesh 10x10 local bounds

            WaterBody wb = ocean.GetComponent<WaterBody>();
            if (wb == null)
            {
                wb = ocean.AddComponent<WaterBody>();
            }

            SerializedObject so = new SerializedObject(wb);
            so.FindProperty("waterType").enumValueIndex = (int)WaterType.Ocean;
            so.FindProperty("displayName").stringValue = "Ocean";
            so.FindProperty("isFishable").boolValue = true;
            so.FindProperty("minCastDepth").floatValue = 0.25f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigurePondWaterBody(GameObject pond)
        {
            // Remove any old spot-based child if present
            Transform oldZone = pond.transform.Find("PondFishingZone");
            if (oldZone != null)
            {
                UnityEngine.Object.DestroyImmediate(oldZone.gameObject);
            }

            pond.layer = LayerMask.NameToLayer("Water");

            MeshCollider meshCol = pond.GetComponent<MeshCollider>();
            if (meshCol == null)
            {
                meshCol = pond.AddComponent<MeshCollider>();
            }
            MeshFilter mf = pond.GetComponent<MeshFilter>();
            if (mf != null)
            {
                meshCol.sharedMesh = mf.sharedMesh;
            }
            meshCol.convex = true;
            meshCol.isTrigger = true;

            WaterBody wb = pond.GetComponent<WaterBody>();
            if (wb == null)
            {
                wb = pond.AddComponent<WaterBody>();
            }

            SerializedObject so = new SerializedObject(wb);
            so.FindProperty("waterType").enumValueIndex = (int)WaterType.Pond;
            so.FindProperty("displayName").stringValue = "Freshwater Pond";
            so.FindProperty("isFishable").boolValue = true;
            so.FindProperty("minCastDepth").floatValue = 0.20f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static FishingRod SetupPlayerFishingRod(GameObject player)
        {
            Transform rightArm = player.transform.Find("Visuals/RightArm");
            if (rightArm == null)
            {
                throw new InvalidOperationException("Player/Visuals/RightArm not found.");
            }

            Transform oldAnchor = rightArm.Find("HandAnchor");
            if (oldAnchor != null)
            {
                UnityEngine.Object.DestroyImmediate(oldAnchor.gameObject);
            }

            GameObject handAnchor = new GameObject("HandAnchor");
            handAnchor.transform.SetParent(rightArm, false);
            handAnchor.transform.localPosition = new Vector3(0f, -0.75f, 0.35f);
            handAnchor.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);

            GameObject rodGo = new GameObject("FishingRod");
            rodGo.transform.SetParent(handAnchor.transform, false);

            GameObject rodVisualRoot = new GameObject("RodVisuals");
            rodVisualRoot.transform.SetParent(rodGo.transform, false);

            Material handleMat = CreateUrpMaterial("Universal Render Pipeline/Simple Lit", "M_RodHandle", new Color(0.45f, 0.28f, 0.16f, 1f), 0.12f);
            Material shaftMat = CreateUrpMaterial("Universal Render Pipeline/Simple Lit", "M_RodShaft", new Color(0.76f, 0.61f, 0.38f, 1f), 0.25f);
            Material bobberMat = CreateUrpMaterial("Universal Render Pipeline/Simple Lit", "M_Bobber", new Color(0.92f, 0.26f, 0.22f, 1f), 0.35f);
            Material lineMat = CreateUrpMaterial("Universal Render Pipeline/Unlit", "M_FishingLine", new Color(0.96f, 0.96f, 0.92f, 1f), 0f);

            GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            handle.name = "Handle";
            handle.transform.SetParent(rodVisualRoot.transform, false);
            handle.transform.localPosition = new Vector3(0f, 0f, 1.4f);
            handle.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            handle.transform.localScale = new Vector3(0.45f, 1.1f, 0.45f);
            handle.GetComponent<MeshRenderer>().sharedMaterial = handleMat;
            UnityEngine.Object.DestroyImmediate(handle.GetComponent<Collider>());

            GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shaft.name = "Shaft";
            shaft.transform.SetParent(rodVisualRoot.transform, false);
            shaft.transform.localPosition = new Vector3(0f, 0.35f, 4.8f);
            shaft.transform.localRotation = Quaternion.Euler(84f, 0f, 0f);
            shaft.transform.localScale = new Vector3(0.22f, 3.6f, 0.22f);
            shaft.GetComponent<MeshRenderer>().sharedMaterial = shaftMat;
            UnityEngine.Object.DestroyImmediate(shaft.GetComponent<Collider>());

            GameObject lineOrigin = new GameObject("LineOrigin");
            lineOrigin.transform.SetParent(rodVisualRoot.transform, false);
            lineOrigin.transform.localPosition = new Vector3(0f, 0.72f, 8.3f);

            LineRenderer lr = rodGo.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.startWidth = 0.025f;
            lr.endWidth = 0.018f;
            lr.sharedMaterial = lineMat;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.enabled = false;

            GameObject bobber = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bobber.name = "Bobber";
            bobber.transform.SetParent(rodGo.transform, false);
            bobber.transform.localScale = Vector3.one * 0.26f;
            bobber.GetComponent<MeshRenderer>().sharedMaterial = bobberMat;
            UnityEngine.Object.DestroyImmediate(bobber.GetComponent<Collider>());
            bobber.SetActive(false);

            FishingRod rod = rodGo.AddComponent<FishingRod>();
            SerializedObject rodSo = new SerializedObject(rod);
            rodSo.FindProperty("rodVisualRoot").objectReferenceValue = rodVisualRoot;
            rodSo.FindProperty("lineOrigin").objectReferenceValue = lineOrigin.transform;
            rodSo.FindProperty("fishingLine").objectReferenceValue = lr;
            rodSo.FindProperty("bobberTransform").objectReferenceValue = bobber.transform;
            rodSo.ApplyModifiedPropertiesWithoutUndo();

            return rod;
        }

        private static FishingUI SetupFishingUI(GameObject canvas)
        {
            string[] oldNames = { "InteractPrompt", "FishingControlsPanel", "FishingNotification" };
            foreach (string n in oldNames)
            {
                Transform t = canvas.transform.Find(n);
                if (t != null)
                {
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
                }
            }

            Sprite circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CircleSpritePath);
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject interactGo = CreateRoundedButton(
                canvas.transform,
                "InteractPrompt",
                "FISH",
                new Vector2(0.5f, 0f),
                new Vector2(0f, 150f),
                new Vector2(160f, 160f),
                circleSprite,
                font,
                new Color(0.22f, 0.72f, 0.68f, 0.78f),
                out Button interactBtn,
                out _
            );

            GameObject controlsPanel = new GameObject("FishingControlsPanel");
            controlsPanel.transform.SetParent(canvas.transform, false);
            RectTransform panelRect = controlsPanel.AddComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            CreateRoundedButton(
                controlsPanel.transform,
                "CastButton",
                "CAST",
                new Vector2(1f, 0f),
                new Vector2(-165f, 175f),
                new Vector2(150f, 150f),
                circleSprite,
                font,
                new Color(0.24f, 0.66f, 0.78f, 0.65f),
                out Button castBtn,
                out _
            );

            CreateRoundedButton(
                controlsPanel.transform,
                "ReelButton",
                "REEL!",
                new Vector2(1f, 0f),
                new Vector2(-165f, 175f),
                new Vector2(150f, 150f),
                circleSprite,
                font,
                new Color(1f, 1f, 1f, 0.34f),
                out Button reelBtn,
                out Image reelImg
            );

            CreateRoundedButton(
                controlsPanel.transform,
                "ExitFishingButton",
                "EXIT",
                new Vector2(1f, 0f),
                new Vector2(-345f, 130f),
                new Vector2(124f, 124f),
                circleSprite,
                font,
                new Color(0.85f, 0.36f, 0.34f, 0.62f),
                out Button exitBtn,
                out _
            );

            GameObject notifGo = new GameObject("FishingNotification");
            notifGo.transform.SetParent(canvas.transform, false);
            RectTransform notifRect = notifGo.AddComponent<RectTransform>();
            notifRect.anchorMin = new Vector2(0.5f, 1f);
            notifRect.anchorMax = new Vector2(0.5f, 1f);
            notifRect.pivot = new Vector2(0.5f, 1f);
            notifRect.anchoredPosition = new Vector2(0f, -45f);
            notifRect.sizeDelta = new Vector2(540f, 76f);

            Image notifBg = notifGo.AddComponent<Image>();
            notifBg.color = new Color(0.10f, 0.16f, 0.22f, 0.72f);
            notifBg.raycastTarget = false;

            GameObject notifTextGo = new GameObject("NotificationText");
            notifTextGo.transform.SetParent(notifGo.transform, false);
            RectTransform nTextRect = notifTextGo.AddComponent<RectTransform>();
            nTextRect.anchorMin = Vector2.zero;
            nTextRect.anchorMax = Vector2.one;
            nTextRect.offsetMin = new Vector2(16f, 8f);
            nTextRect.offsetMax = new Vector2(-16f, -8f);

            Text notifText = notifTextGo.AddComponent<Text>();
            notifText.text = string.Empty;
            notifText.alignment = TextAnchor.MiddleCenter;
            notifText.fontSize = 28;
            notifText.fontStyle = FontStyle.Bold;
            notifText.color = Color.white;
            notifText.font = font;
            notifText.raycastTarget = false;

            FishingUI ui = canvas.GetComponent<FishingUI>();
            if (ui == null)
            {
                ui = canvas.AddComponent<FishingUI>();
            }

            SerializedObject uiSo = new SerializedObject(ui);
            uiSo.FindProperty("interactPromptRoot").objectReferenceValue = interactGo;
            uiSo.FindProperty("fishingControlsRoot").objectReferenceValue = controlsPanel;
            uiSo.FindProperty("notificationRoot").objectReferenceValue = notifGo;
            uiSo.FindProperty("notificationText").objectReferenceValue = notifText;
            uiSo.FindProperty("interactButton").objectReferenceValue = interactBtn;
            uiSo.FindProperty("castButton").objectReferenceValue = castBtn;
            uiSo.FindProperty("reelButton").objectReferenceValue = reelBtn;
            uiSo.FindProperty("exitButton").objectReferenceValue = exitBtn;
            uiSo.FindProperty("reelButtonImage").objectReferenceValue = reelImg;

            Transform joy = canvas.transform.Find("VirtualJoystick");
            Transform jump = canvas.transform.Find("JumpButton");
            Transform sprint = canvas.transform.Find("SprintButton");

            SerializedProperty locoProp = uiSo.FindProperty("locomotionControlsToHide");
            locoProp.arraySize = 3;
            locoProp.GetArrayElementAtIndex(0).objectReferenceValue = joy != null ? joy.gameObject : null;
            locoProp.GetArrayElementAtIndex(1).objectReferenceValue = jump != null ? jump.gameObject : null;
            locoProp.GetArrayElementAtIndex(2).objectReferenceValue = sprint != null ? sprint.gameObject : null;

            uiSo.ApplyModifiedPropertiesWithoutUndo();

            return ui;
        }

        private static GameObject CreateRoundedButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchor,
            Vector2 anchoredPos,
            Vector2 size,
            Sprite sprite,
            Font font,
            Color bgColor,
            out Button button,
            out Image image)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);

            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = bgColor;
            image.raycastTarget = true;

            button = go.AddComponent<Button>();
            button.targetGraphic = image;

            GameObject textGo = new GameObject("Label");
            textGo.transform.SetParent(go.transform, false);
            RectTransform textRect = textGo.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            Text txt = textGo.AddComponent<Text>();
            txt.text = label;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.fontSize = 26;
            txt.fontStyle = FontStyle.Bold;
            txt.color = Color.white;
            txt.font = font;
            txt.raycastTarget = false;

            return go;
        }

        private static Material CreateUrpMaterial(string shaderName, string name, Color color, float smoothness)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                throw new InvalidOperationException($"Could not find shader '{shaderName}'.");
            }

            string path = $"{FishingMaterialsFolder}/{name}.mat";
            if (File.Exists(path))
            {
                AssetDatabase.DeleteAsset(path);
            }

            Material mat = new Material(shader);
            mat.name = name;
            mat.enableInstancing = true;
            mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", smoothness);
            }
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
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
