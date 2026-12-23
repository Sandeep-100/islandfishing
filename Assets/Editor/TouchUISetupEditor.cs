using System;
using System.IO;
using IslandFishing.Player;
using IslandFishing.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace IslandFishing.Editor
{
    /// <summary>
    /// Creates clean, responsive Android touchscreen controls (VirtualJoystick, TouchCameraArea, Jump & Sprint)
    /// inside IslandEnvironment without modifying existing keyboard/mouse behavior.
    /// </summary>
    public static class TouchUISetupEditor
    {
        private const string ScenePath = "Assets/Scenes/IslandEnvironment.unity";
        private const string UITexturesFolder = "Assets/Textures/UI";

        [MenuItem("IslandFishing/Setup Android Touch UI")]
        public static void SetupTouchUI()
        {
            if (!File.Exists(ScenePath))
            {
                throw new FileNotFoundException($"Scene not found at {ScenePath}");
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EnsureFolder("Assets/Textures");
            EnsureFolder(UITexturesFolder);

            PlayerInputHandler playerInput = UnityEngine.Object.FindFirstObjectByType<PlayerInputHandler>();
            if (playerInput == null)
            {
                throw new InvalidOperationException("PlayerInputHandler not found in IslandEnvironment. Run Setup Player first.");
            }

            EnsureEventSystem();

            // Remove previous MobileControlsCanvas if re-running
            GameObject existingCanvas = GameObject.Find("MobileControlsCanvas");
            if (existingCanvas != null)
            {
                UnityEngine.Object.DestroyImmediate(existingCanvas);
            }

            Sprite circleSprite = CreateCircleSprite("UI_Circle_Soft", 128, isRing: false);
            Sprite ringSprite = CreateCircleSprite("UI_Ring_Soft", 128, isRing: true);

            // Canvas
            GameObject canvasGo = new GameObject("MobileControlsCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            // 1. Dedicated right-side Camera Touch Area (placed first so buttons sit on top and block camera drags)
            GameObject camAreaGo = new GameObject("CameraTouchArea");
            camAreaGo.transform.SetParent(canvasGo.transform, false);
            RectTransform camRect = camAreaGo.AddComponent<RectTransform>();
            camRect.anchorMin = new Vector2(0.45f, 0f);
            camRect.anchorMax = new Vector2(1f, 1f);
            camRect.offsetMin = Vector2.zero;
            camRect.offsetMax = Vector2.zero;

            Image camImg = camAreaGo.AddComponent<Image>();
            camImg.color = new Color(0f, 0f, 0f, 0f);
            camImg.raycastTarget = true;

            TouchCameraArea camTouch = camAreaGo.AddComponent<TouchCameraArea>();
            WireField(camTouch, "playerInput", playerInput);

            // 2. Bottom-left Virtual Joystick
            GameObject joyGo = new GameObject("VirtualJoystick");
            joyGo.transform.SetParent(canvasGo.transform, false);
            RectTransform joyRect = joyGo.AddComponent<RectTransform>();
            joyRect.anchorMin = new Vector2(0f, 0f);
            joyRect.anchorMax = new Vector2(0f, 0f);
            joyRect.pivot = new Vector2(0.5f, 0.5f);
            joyRect.anchoredPosition = new Vector2(210f, 200f);
            joyRect.sizeDelta = new Vector2(240f, 240f);

            Image joyBg = joyGo.AddComponent<Image>();
            joyBg.sprite = ringSprite;
            joyBg.color = new Color(1f, 1f, 1f, 0.28f);
            joyBg.raycastTarget = true;

            GameObject handleGo = new GameObject("Handle");
            handleGo.transform.SetParent(joyGo.transform, false);
            RectTransform handleRect = handleGo.AddComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(0.5f, 0.5f);
            handleRect.anchorMax = new Vector2(0.5f, 0.5f);
            handleRect.pivot = new Vector2(0.5f, 0.5f);
            handleRect.anchoredPosition = Vector2.zero;
            handleRect.sizeDelta = new Vector2(100f, 100f);

            Image handleImg = handleGo.AddComponent<Image>();
            handleImg.sprite = circleSprite;
            handleImg.color = new Color(1f, 1f, 1f, 0.72f);
            handleImg.raycastTarget = false;

            VirtualJoystick joystick = joyGo.AddComponent<VirtualJoystick>();
            WireField(joystick, "playerInput", playerInput);
            WireField(joystick, "background", joyRect);
            WireField(joystick, "handle", handleRect);

            // 3. Bottom-right Jump Button
            CreateActionButton(
                canvasGo.transform,
                "JumpButton",
                "JUMP",
                new Vector2(-165f, 175f),
                new Vector2(150f, 150f),
                circleSprite,
                TouchActionButton.ButtonAction.Jump,
                playerInput
            );

            // 4. Bottom-right Sprint Button
            CreateActionButton(
                canvasGo.transform,
                "SprintButton",
                "SPRINT",
                new Vector2(-345f, 130f),
                new Vector2(124f, 124f),
                circleSprite,
                TouchActionButton.ButtonAction.Sprint,
                playerInput
            );

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[TouchUISetupEditor] Successfully added MobileControlsCanvas and EventSystem to IslandEnvironment.");
        }

        [MenuItem("IslandFishing/Verify Touch UI Setup")]
        public static void VerifyTouchUI()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new InvalidOperationException($"Failed to open scene '{ScenePath}'.");
            }

            EventSystem es = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            if (es == null || es.GetComponent<InputSystemUIInputModule>() == null)
            {
                throw new InvalidOperationException("EventSystem with InputSystemUIInputModule is missing.");
            }

            GameObject canvas = GameObject.Find("MobileControlsCanvas");
            if (canvas == null)
            {
                throw new InvalidOperationException("MobileControlsCanvas is missing.");
            }

            if (canvas.GetComponentInChildren<VirtualJoystick>() == null)
            {
                throw new InvalidOperationException("VirtualJoystick is missing.");
            }
            if (canvas.GetComponentInChildren<TouchCameraArea>() == null)
            {
                throw new InvalidOperationException("TouchCameraArea is missing.");
            }

            TouchActionButton[] buttons = canvas.GetComponentsInChildren<TouchActionButton>();
            if (buttons.Length < 2)
            {
                throw new InvalidOperationException($"Expected Jump & Sprint TouchActionButtons, found {buttons.Length}.");
            }

            Debug.Log($"[TouchUISetupEditor] Verification PASSED. EventSystem (InputSystemUIInputModule), VirtualJoystick, TouchCameraArea, and {buttons.Length} TouchActionButtons verified.");
        }

        private static void EnsureEventSystem()
        {
            EventSystem es = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                GameObject esGo = new GameObject("EventSystem");
                es = esGo.AddComponent<EventSystem>();
            }

            if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private static void CreateActionButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchoredPos,
            Vector2 size,
            Sprite sprite,
            TouchActionButton.ButtonAction action,
            PlayerInputHandler playerInput)
        {
            GameObject btnGo = new GameObject(name);
            btnGo.transform.SetParent(parent, false);

            RectTransform rect = btnGo.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            Image img = btnGo.AddComponent<Image>();
            img.sprite = sprite;
            img.color = new Color(1f, 1f, 1f, 0.34f);
            img.raycastTarget = true;

            TouchActionButton btn = btnGo.AddComponent<TouchActionButton>();
            SerializedObject so = new SerializedObject(btn);
            so.FindProperty("playerInput").objectReferenceValue = playerInput;
            so.FindProperty("targetImage").objectReferenceValue = img;
            so.FindProperty("action").enumValueIndex = (int)action;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject textGo = new GameObject("Label");
            textGo.transform.SetParent(btnGo.transform, false);
            RectTransform textRect = textGo.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            Text txt = textGo.AddComponent<Text>();
            txt.text = label;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.fontSize = 24;
            txt.fontStyle = FontStyle.Bold;
            txt.color = new Color(1f, 1f, 1f, 0.92f);
            txt.raycastTarget = false;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private static Sprite CreateCircleSprite(string name, int size, bool isRing)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false);
            float center = (size - 1) * 0.5f;
            float maxR = size * 0.48f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float alpha;

                    if (isRing)
                    {
                        float outer = Mathf.Clamp01((maxR - dist) * 0.7f);
                        float innerRing = Mathf.Clamp01((dist - maxR * 0.84f) * 0.7f);
                        float fill = dist < maxR ? 0.35f : 0f;
                        alpha = Mathf.Clamp01(Mathf.Max(fill, innerRing) * outer);
                    }
                    else
                    {
                        alpha = Mathf.Clamp01((maxR - dist) * 0.75f);
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();

            string path = $"{UITexturesFolder}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = 100f;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void WireField(UnityEngine.Object target, string fieldName, UnityEngine.Object value)
        {
            SerializedObject so = new SerializedObject(target);
            so.FindProperty(fieldName).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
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
