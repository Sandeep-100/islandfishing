using System;
using System.IO;
using IslandFishing.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace IslandFishing.Editor
{
    /// <summary>
    /// Adds the placeholder humanoid Player, ThirdPersonCamera wiring, and environment colliders
    /// into the existing IslandEnvironment scene.
    /// </summary>
    public static class PlayerSetupEditor
    {
        private const string ScenePath = "Assets/Scenes/IslandEnvironment.unity";
        private const string PlayerMaterialsFolder = "Assets/Materials/Player";
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";

        [MenuItem("IslandFishing/Setup Player in IslandEnvironment")]
        public static void SetupPlayer()
        {
            if (!File.Exists(ScenePath))
            {
                throw new FileNotFoundException($"Scene not found at {ScenePath}");
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EnsureFolder("Assets/Materials");
            EnsureFolder(PlayerMaterialsFolder);

            // Remove existing Player if re-running setup
            GameObject existingPlayer = GameObject.Find("Player");
            if (existingPlayer != null)
            {
                UnityEngine.Object.DestroyImmediate(existingPlayer);
            }

            Terrain terrain = UnityEngine.Object.FindFirstObjectByType<Terrain>();
            if (terrain == null)
            {
                throw new InvalidOperationException("IslandTerrain not found in IslandEnvironment.");
            }

            EnsureEnvironmentColliders(terrain);

            // Place player on the cozy south-central grassy/beach transition facing inland
            Vector2 spawnXZ = new Vector2(0f, -20f);
            float groundY = terrain.SampleHeight(new Vector3(spawnXZ.x, 0f, spawnXZ.y)) + terrain.transform.position.y;

            GameObject playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(spawnXZ.x, groundY + 0.05f, spawnXZ.y);
            playerGo.transform.rotation = Quaternion.LookRotation(new Vector3(0.25f, 0f, 1f).normalized, Vector3.up);

            CharacterController cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 45f;

            PlayerInputHandler inputHandler = playerGo.AddComponent<PlayerInputHandler>();
            PlayerMovement movement = playerGo.AddComponent<PlayerMovement>();

            // Wire InputActionAsset
            InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (inputAsset == null)
            {
                throw new FileNotFoundException($"InputActionAsset not found at {InputActionsPath}");
            }

            SerializedObject inputSo = new SerializedObject(inputHandler);
            inputSo.FindProperty("inputActions").objectReferenceValue = inputAsset;
            inputSo.FindProperty("actionMapName").stringValue = "Player";
            inputSo.ApplyModifiedPropertiesWithoutUndo();

            // CameraTarget child
            GameObject cameraTarget = new GameObject("CameraTarget");
            cameraTarget.transform.SetParent(playerGo.transform, false);
            cameraTarget.transform.localPosition = new Vector3(0f, 1.45f, 0f);

            // Humanoid Placeholder Visuals
            CreatePlaceholderVisuals(playerGo.transform);

            // Configure Main Camera
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                mainCam = UnityEngine.Object.FindFirstObjectByType<Camera>();
            }
            if (mainCam == null)
            {
                throw new InvalidOperationException("Main Camera not found in IslandEnvironment.");
            }

            ThirdPersonCamera thirdPersonCam = mainCam.GetComponent<ThirdPersonCamera>();
            if (thirdPersonCam == null)
            {
                thirdPersonCam = mainCam.gameObject.AddComponent<ThirdPersonCamera>();
            }

            SerializedObject camSo = new SerializedObject(thirdPersonCam);
            camSo.FindProperty("target").objectReferenceValue = cameraTarget.transform;
            camSo.FindProperty("playerRoot").objectReferenceValue = playerGo.transform;
            camSo.FindProperty("inputHandler").objectReferenceValue = inputHandler;
            camSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject moveSo = new SerializedObject(movement);
            moveSo.FindProperty("cameraTransform").objectReferenceValue = mainCam.transform;
            moveSo.ApplyModifiedPropertiesWithoutUndo();

            // Initial editor framing behind and slightly above the player
            mainCam.transform.position = playerGo.transform.position - playerGo.transform.forward * 6f + Vector3.up * 3.2f;
            mainCam.transform.LookAt(cameraTarget.transform.position);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[PlayerSetupEditor] Successfully added Player & ThirdPersonCamera to IslandEnvironment.");
        }

        [MenuItem("IslandFishing/Verify Player Setup")]
        public static void VerifyPlayerSetup()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new InvalidOperationException($"Failed to open scene '{ScenePath}'.");
            }

            GameObject player = GameObject.Find("Player");
            if (player == null)
            {
                throw new InvalidOperationException("Player GameObject not found in IslandEnvironment.");
            }

            if (player.GetComponent<CharacterController>() == null ||
                player.GetComponent<PlayerInputHandler>() == null ||
                player.GetComponent<PlayerMovement>() == null)
            {
                throw new InvalidOperationException("Player is missing required controller/input/movement components.");
            }

            string[] requiredParts = { "CameraTarget", "Visuals/Head", "Visuals/Torso", "Visuals/LeftArm", "Visuals/RightArm", "Visuals/LeftLeg", "Visuals/RightLeg" };
            foreach (string part in requiredParts)
            {
                if (player.transform.Find(part) == null)
                {
                    throw new InvalidOperationException($"Player is missing '{part}'.");
                }
            }

            Camera mainCam = Camera.main;
            if (mainCam == null || mainCam.GetComponent<ThirdPersonCamera>() == null)
            {
                throw new InvalidOperationException("Main Camera is missing ThirdPersonCamera component.");
            }

            Terrain terrain = UnityEngine.Object.FindFirstObjectByType<Terrain>();
            TerrainCollider tc = terrain != null ? terrain.GetComponent<TerrainCollider>() : null;
            if (tc == null || tc.terrainData == null)
            {
                throw new InvalidOperationException("IslandTerrain is missing a valid TerrainCollider.");
            }

            MeshRenderer[] renderers = player.GetComponentsInChildren<MeshRenderer>();
            foreach (MeshRenderer mr in renderers)
            {
                foreach (Material mat in mr.sharedMaterials)
                {
                    if (mat == null || mat.shader == null || !mat.shader.name.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException($"Player renderer '{mr.gameObject.name}' has invalid or non-URP material.");
                    }
                }
            }

            Debug.Log($"[PlayerSetupEditor] Verification PASSED. Player, ThirdPersonCamera, TerrainCollider, and {renderers.Length} player URP renderers verified.");
        }

        private static void CreatePlaceholderVisuals(Transform playerRoot)
        {
            Material skinMat = CreateSimpleLitMaterial("M_PlayerSkin", new Color(0.95f, 0.78f, 0.65f, 1f), 0.12f);
            Material shirtMat = CreateSimpleLitMaterial("M_PlayerShirt", new Color(0.25f, 0.62f, 0.68f, 1f), 0.15f);
            Material pantsMat = CreateSimpleLitMaterial("M_PlayerPants", new Color(0.27f, 0.34f, 0.46f, 1f), 0.12f);

            GameObject visuals = new GameObject("Visuals");
            visuals.transform.SetParent(playerRoot, false);

            CreatePart("Head", PrimitiveType.Sphere, visuals.transform, new Vector3(0f, 1.56f, 0f), new Vector3(0.36f, 0.38f, 0.36f), skinMat);
            CreatePart("Torso", PrimitiveType.Cube, visuals.transform, new Vector3(0f, 1.03f, 0f), new Vector3(0.44f, 0.58f, 0.24f), shirtMat);
            CreatePart("LeftArm", PrimitiveType.Capsule, visuals.transform, new Vector3(-0.32f, 1.03f, 0f), new Vector3(0.14f, 0.28f, 0.14f), shirtMat);
            CreatePart("RightArm", PrimitiveType.Capsule, visuals.transform, new Vector3(0.32f, 1.03f, 0f), new Vector3(0.14f, 0.28f, 0.14f), shirtMat);
            CreatePart("LeftLeg", PrimitiveType.Capsule, visuals.transform, new Vector3(-0.12f, 0.38f, 0f), new Vector3(0.16f, 0.37f, 0.16f), pantsMat);
            CreatePart("RightLeg", PrimitiveType.Capsule, visuals.transform, new Vector3(0.12f, 0.38f, 0f), new Vector3(0.16f, 0.37f, 0.16f), pantsMat);
        }

        private static void CreatePart(string name, PrimitiveType primitive, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject part = GameObject.CreatePrimitive(primitive);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = localScale;
            part.GetComponent<MeshRenderer>().sharedMaterial = mat;

            // Remove primitive collider so only the root CharacterController handles physics
            Collider col = part.GetComponent<Collider>();
            if (col != null)
            {
                UnityEngine.Object.DestroyImmediate(col);
            }
        }

        private static void EnsureEnvironmentColliders(Terrain terrain)
        {
            TerrainCollider tc = terrain.GetComponent<TerrainCollider>();
            if (tc == null)
            {
                tc = terrain.gameObject.AddComponent<TerrainCollider>();
            }
            tc.terrainData = terrain.terrainData;

            // Add lightweight colliders to tree trunks
            GameObject forestTrees = GameObject.Find("Environment/Vegetation/ForestTrees");
            if (forestTrees != null)
            {
                foreach (Transform tree in forestTrees.transform)
                {
                    Transform trunk = tree.Find("Trunk");
                    if (trunk != null && trunk.GetComponent<Collider>() == null)
                    {
                        CapsuleCollider col = trunk.gameObject.AddComponent<CapsuleCollider>();
                        col.center = new Vector3(0f, 1.5f, 0f);
                        col.radius = 0.32f;
                        col.height = 3.0f;
                    }
                }
            }

            // Add lightweight colliders to rocks
            GameObject rocks = GameObject.Find("Environment/Rocks");
            if (rocks != null)
            {
                foreach (Transform rock in rocks.transform)
                {
                    if (rock.GetComponent<Collider>() == null)
                    {
                        SphereCollider col = rock.gameObject.AddComponent<SphereCollider>();
                        col.radius = 0.9f;
                    }
                }
            }
        }

        private static Material CreateSimpleLitMaterial(string name, Color color, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null)
            {
                throw new InvalidOperationException("Could not find 'Universal Render Pipeline/Simple Lit' shader.");
            }

            string path = $"{PlayerMaterialsFolder}/{name}.mat";
            if (File.Exists(path))
            {
                AssetDatabase.DeleteAsset(path);
            }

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
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
