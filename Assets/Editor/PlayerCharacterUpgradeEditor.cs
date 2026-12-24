using System;
using System.IO;
using IslandFishing.Equipment;
using IslandFishing.Fishing;
using IslandFishing.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IslandFishing.Editor
{
    /// <summary>
    /// Upgrades the Player character to an articulated stylized Island Explorer rig
    /// with sun hat, vest, backpack, boots, AnimatorController, and equipment attachment sync,
    /// preserving all existing movement, camera, fishing, and equipment references.
    /// </summary>
    public static class PlayerCharacterUpgradeEditor
    {
        private const string ScenePath = "Assets/Scenes/IslandEnvironment.unity";
        private const string MaterialsFolder = "Assets/Materials/Player";
        private const string AnimationsFolder = "Assets/Animations/Player";
        private const string AnimatorPath = "Assets/Animations/Player/PlayerAnimator.controller";

        [MenuItem("IslandFishing/Upgrade Player Character & Animations")]
        public static void UpgradePlayer()
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException($"Scene not found at {ScenePath}");

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EnsureFolder("Assets/Materials");
            EnsureFolder(MaterialsFolder);
            EnsureFolder("Assets/Animations");
            EnsureFolder(AnimationsFolder);

            GameObject player = GameObject.Find("Player");
            if (player == null)
                throw new InvalidOperationException("Player not found in IslandEnvironment.");

            // Preserve existing FishingRod safely before rebuilding Visuals
            FishingRod existingRod = player.GetComponentInChildren<FishingRod>(true);
            Transform rodTransform = existingRod != null ? existingRod.transform : null;
            if (rodTransform != null)
            {
                rodTransform.SetParent(player.transform, worldPositionStays: false);
            }

            // Remove old Visuals
            Transform oldVisuals = player.transform.Find("Visuals");
            if (oldVisuals != null)
                UnityEngine.Object.DestroyImmediate(oldVisuals.gameObject);

            // Materials (GPU-instanced matte URP Simple Lit)
            Material skinMat = CreateMat("M_Explorer_Skin", new Color(0.95f, 0.77f, 0.63f, 1f), 0.12f);
            Material hairMat = CreateMat("M_Explorer_Hair", new Color(0.28f, 0.18f, 0.12f, 1f), 0.08f);
            Material eyeMat = CreateMat("M_Explorer_Eyes", new Color(0.10f, 0.12f, 0.16f, 1f), 0.35f);
            Material hatStrawMat = CreateMat("M_Explorer_SunHat", new Color(0.90f, 0.79f, 0.54f, 1f), 0.06f);
            Material hatBandMat = CreateMat("M_Explorer_HatBand", new Color(0.20f, 0.62f, 0.66f, 1f), 0.10f);
            Material shirtMat = CreateMat("M_Explorer_Shirt", new Color(0.95f, 0.92f, 0.84f, 1f), 0.08f);
            Material vestMat = CreateMat("M_Explorer_Vest", new Color(0.24f, 0.58f, 0.64f, 1f), 0.10f);
            Material shortsMat = CreateMat("M_Explorer_Shorts", new Color(0.32f, 0.36f, 0.42f, 1f), 0.08f);
            Material bootMat = CreateMat("M_Explorer_Boots", new Color(0.42f, 0.27f, 0.16f, 1f), 0.12f);
            Material packMat = CreateMat("M_Explorer_Backpack", new Color(0.74f, 0.44f, 0.26f, 1f), 0.08f);
            Material blanketMat = CreateMat("M_Explorer_Blanket", new Color(0.86f, 0.72f, 0.38f, 1f), 0.06f);
            Material beltMat = CreateMat("M_Explorer_Belt", new Color(0.32f, 0.20f, 0.12f, 1f), 0.16f);

            // Build Articulated Rig
            GameObject visuals = new GameObject("Visuals");
            visuals.transform.SetParent(player.transform, false);

            GameObject hips = CreatePivot("Hips", visuals.transform, new Vector3(0f, 0.82f, 0f));
            GameObject torso = CreatePivot("Torso", hips.transform, new Vector3(0f, 0.08f, 0f));

            // Shirt + Vest + Belt
            CreatePart("TorsoCore", PrimitiveType.Capsule, torso.transform, new Vector3(0f, 0.26f, 0f), new Vector3(0.44f, 0.32f, 0.28f), vestMat);
            CreatePart("CollarShirt", PrimitiveType.Cylinder, torso.transform, new Vector3(0f, 0.50f, 0f), new Vector3(0.26f, 0.06f, 0.22f), shirtMat);
            CreatePart("Belt", PrimitiveType.Cylinder, torso.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.46f, 0.05f, 0.30f), beltMat);

            // Backpack Accessory
            GameObject backAnchor = CreatePivot("BackAnchor", torso.transform, new Vector3(0f, 0.28f, -0.20f));
            CreatePart("BackpackBody", PrimitiveType.Cube, backAnchor.transform, new Vector3(0f, 0f, 0f), new Vector3(0.36f, 0.42f, 0.18f), packMat);
            CreatePart("BackpackBedroll", PrimitiveType.Cylinder, backAnchor.transform, new Vector3(0f, 0.26f, -0.02f), new Vector3(0.14f, 0.20f, 0.14f), blanketMat)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // Head + Hair + Eyes + Woven Sun Hat
            GameObject head = CreatePivot("Head", torso.transform, new Vector3(0f, 0.56f, 0f));
            CreatePart("HeadSphere", PrimitiveType.Sphere, head.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.38f, 0.40f, 0.36f), skinMat);
            CreatePart("HairCap", PrimitiveType.Sphere, head.transform, new Vector3(0f, 0.24f, -0.04f), new Vector3(0.40f, 0.32f, 0.38f), hairMat);
            CreatePart("Eye_L", PrimitiveType.Sphere, head.transform, new Vector3(-0.08f, 0.19f, 0.16f), new Vector3(0.05f, 0.06f, 0.04f), eyeMat);
            CreatePart("Eye_R", PrimitiveType.Sphere, head.transform, new Vector3(0.08f, 0.19f, 0.16f), new Vector3(0.05f, 0.06f, 0.04f), eyeMat);

            GameObject hatAnchor = CreatePivot("HatAnchor", head.transform, new Vector3(0f, 0.34f, -0.01f));
            CreatePart("HatBrim", PrimitiveType.Cylinder, hatAnchor.transform, Vector3.zero, new Vector3(0.70f, 0.025f, 0.70f), hatStrawMat);
            CreatePart("HatCrown", PrimitiveType.Cylinder, hatAnchor.transform, new Vector3(0f, 0.10f, 0f), new Vector3(0.40f, 0.10f, 0.38f), hatStrawMat);
            CreatePart("HatBand", PrimitiveType.Cylinder, hatAnchor.transform, new Vector3(0f, 0.045f, 0f), new Vector3(0.42f, 0.03f, 0.40f), hatBandMat);

            // Arms (pivoted at shoulder!)
            GameObject leftArm = CreatePivot("LeftArm", torso.transform, new Vector3(-0.29f, 0.44f, 0f));
            CreatePart("L_Sleeve", PrimitiveType.Capsule, leftArm.transform, new Vector3(0f, -0.10f, 0f), new Vector3(0.16f, 0.12f, 0.16f), shirtMat);
            CreatePart("L_ArmMesh", PrimitiveType.Capsule, leftArm.transform, new Vector3(0f, -0.28f, 0f), new Vector3(0.12f, 0.18f, 0.12f), skinMat);
            GameObject leftHandAnchor = CreatePivot("LeftHandAnchor", leftArm.transform, new Vector3(0f, -0.48f, 0.06f));

            GameObject rightArm = CreatePivot("RightArm", torso.transform, new Vector3(0.29f, 0.44f, 0f));
            CreatePart("R_Sleeve", PrimitiveType.Capsule, rightArm.transform, new Vector3(0f, -0.10f, 0f), new Vector3(0.16f, 0.12f, 0.16f), shirtMat);
            CreatePart("R_ArmMesh", PrimitiveType.Capsule, rightArm.transform, new Vector3(0f, -0.28f, 0f), new Vector3(0.12f, 0.18f, 0.12f), skinMat);
            GameObject rightHandAnchor = CreatePivot("HandAnchor", rightArm.transform, new Vector3(0f, -0.48f, 0.12f));
            rightHandAnchor.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);

            // Re-attach existing FishingRod seamlessly!
            if (rodTransform != null)
            {
                rodTransform.SetParent(rightHandAnchor.transform, worldPositionStays: false);
                rodTransform.localPosition = Vector3.zero;
                rodTransform.localRotation = Quaternion.identity;
                rodTransform.localScale = Vector3.one * 0.24f;
            }

            // Legs & Explorer Boots (pivoted at hip!)
            GameObject leftLeg = CreatePivot("LeftLeg", hips.transform, new Vector3(-0.13f, -0.02f, 0f));
            CreatePart("L_Shorts", PrimitiveType.Capsule, leftLeg.transform, new Vector3(0f, -0.20f, 0f), new Vector3(0.19f, 0.22f, 0.19f), shortsMat);
            CreatePart("L_Calf", PrimitiveType.Capsule, leftLeg.transform, new Vector3(0f, -0.50f, 0f), new Vector3(0.14f, 0.20f, 0.14f), skinMat);
            CreatePart("L_Boot", PrimitiveType.Cube, leftLeg.transform, new Vector3(0f, -0.72f, 0.06f), new Vector3(0.17f, 0.14f, 0.28f), bootMat);

            GameObject rightLeg = CreatePivot("RightLeg", hips.transform, new Vector3(0.13f, -0.02f, 0f));
            CreatePart("R_Shorts", PrimitiveType.Capsule, rightLeg.transform, new Vector3(0f, -0.20f, 0f), new Vector3(0.19f, 0.22f, 0.19f), shortsMat);
            CreatePart("R_Calf", PrimitiveType.Capsule, rightLeg.transform, new Vector3(0f, -0.50f, 0f), new Vector3(0.14f, 0.20f, 0.14f), skinMat);
            CreatePart("R_Boot", PrimitiveType.Cube, rightLeg.transform, new Vector3(0f, -0.72f, 0.06f), new Vector3(0.17f, 0.14f, 0.28f), bootMat);

            // 2. Create clean AnimatorController
            AnimatorController animCtrl = CreatePlayerAnimatorController();
            Animator animator = player.GetComponent<Animator>();
            if (animator == null) animator = player.AddComponent<Animator>();
            animator.runtimeAnimatorController = animCtrl;
            animator.applyRootMotion = false;

            // 3. Wire PlayerCharacterReferences
            PlayerCharacterReferences refs = player.GetComponent<PlayerCharacterReferences>();
            if (refs == null) refs = player.AddComponent<PlayerCharacterReferences>();
            refs.visualRoot = visuals.transform;
            refs.hips = hips.transform;
            refs.torso = torso.transform;
            refs.head = head.transform;
            refs.leftArm = leftArm.transform;
            refs.rightArm = rightArm.transform;
            refs.leftLeg = leftLeg.transform;
            refs.rightLeg = rightLeg.transform;
            refs.rightHandAnchor = rightHandAnchor.transform;
            refs.leftHandAnchor = leftHandAnchor.transform;
            refs.backAnchor = backAnchor.transform;
            refs.hatAnchor = hatAnchor.transform;

            // 4. Wire PlayerAnimationController
            PlayerAnimationController animController = player.GetComponent<PlayerAnimationController>();
            if (animController == null) animController = player.AddComponent<PlayerAnimationController>();
            SerializedObject acSo = new SerializedObject(animController);
            acSo.FindProperty("animator").objectReferenceValue = animator;
            acSo.FindProperty("refs").objectReferenceValue = refs;
            acSo.FindProperty("fishingController").objectReferenceValue = player.GetComponent<FishingController>();
            acSo.ApplyModifiedPropertiesWithoutUndo();

            // 5. Wire CharacterEquipmentAttachment for visual rod upgrades
            CharacterEquipmentAttachment equipVis = player.GetComponent<CharacterEquipmentAttachment>();
            if (equipVis == null) equipVis = player.AddComponent<CharacterEquipmentAttachment>();
            SerializedObject eqSo = new SerializedObject(equipVis);
            eqSo.FindProperty("equipmentManager").objectReferenceValue = player.GetComponent<EquipmentManager>();
            if (rodTransform != null)
            {
                Transform shaft = rodTransform.Find("RodVisuals/Shaft");
                Transform handle = rodTransform.Find("RodVisuals/Handle");
                eqSo.FindProperty("rodShaftRenderer").objectReferenceValue = shaft != null ? shaft.GetComponent<Renderer>() : null;
                eqSo.FindProperty("rodHandleRenderer").objectReferenceValue = handle != null ? handle.GetComponent<Renderer>() : null;
            }
            eqSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[PlayerCharacterUpgradeEditor] Stylized Island Explorer character, AnimatorController, and equipment attachment upgrade complete!");
        }

        [MenuItem("IslandFishing/Verify Player Character Upgrade")]
        public static void VerifyPlayerUpgrade()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException($"Failed to open scene '{ScenePath}'.");

            GameObject player = GameObject.Find("Player");
            if (player == null) throw new InvalidOperationException("Player not found.");

            if (player.GetComponent<PlayerCharacterReferences>() == null)
                throw new InvalidOperationException("PlayerCharacterReferences missing.");
            if (player.GetComponent<PlayerAnimationController>() == null)
                throw new InvalidOperationException("PlayerAnimationController missing.");
            if (player.GetComponent<CharacterEquipmentAttachment>() == null)
                throw new InvalidOperationException("CharacterEquipmentAttachment missing.");

            Animator anim = player.GetComponent<Animator>();
            if (anim == null || anim.runtimeAnimatorController == null)
                throw new InvalidOperationException("Animator or RuntimeAnimatorController missing.");

            FishingRod rod = player.GetComponentInChildren<FishingRod>(true);
            if (rod == null)
                throw new InvalidOperationException("FishingRod is missing under Player.");

            foreach (Renderer r in player.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null || m.shader == null || !m.shader.name.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal))
                        throw new InvalidOperationException($"Player renderer '{r.name}' has null or non-URP material.");
                }
            }

            Debug.Log("[PlayerCharacterUpgradeEditor] Verification PASSED. Stylized Explorer rig, AnimatorController, FishingRod attachment, and URP materials verified.");
        }

        private static AnimatorController CreatePlayerAnimatorController()
        {
            if (File.Exists(AnimatorPath)) AssetDatabase.DeleteAsset(AnimatorPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(AnimatorPath);

            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("VerticalSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsFishing", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsBiting", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsReeling", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idle = sm.AddState("Idle");
            AnimatorState walk = sm.AddState("Walk");
            AnimatorState run = sm.AddState("Run");
            AnimatorState airborne = sm.AddState("Airborne");
            AnimatorState fishIdle = sm.AddState("FishingIdle");
            AnimatorState fishBite = sm.AddState("FishingBite");
            AnimatorState fishReel = sm.AddState("FishingReel");
            sm.defaultState = idle;

            AddCondTransition(idle, walk, 0.15f, AnimatorConditionMode.Greater, 0.25f, "Speed");
            AddCondTransition(walk, idle, 0.15f, AnimatorConditionMode.Less, 0.20f, "Speed");
            AddCondTransition(walk, run, 0.15f, AnimatorConditionMode.Greater, 5.2f, "Speed");
            AddCondTransition(run, walk, 0.15f, AnimatorConditionMode.Less, 4.8f, "Speed");

            AddBoolTransition(idle, airborne, 0.1f, "IsGrounded", false);
            AddBoolTransition(walk, airborne, 0.1f, "IsGrounded", false);
            AddBoolTransition(run, airborne, 0.1f, "IsGrounded", false);
            AddBoolTransition(airborne, idle, 0.12f, "IsGrounded", true);

            AddBoolTransition(idle, fishIdle, 0.15f, "IsFishing", true);
            AddBoolTransition(fishIdle, idle, 0.15f, "IsFishing", false);
            AddBoolTransition(fishIdle, fishBite, 0.1f, "IsBiting", true);
            AddBoolTransition(fishBite, fishReel, 0.1f, "IsReeling", true);
            AddBoolTransition(fishReel, fishIdle, 0.15f, "IsReeling", false);
            AddBoolTransition(fishBite, fishIdle, 0.15f, "IsBiting", false);

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void AddCondTransition(AnimatorState from, AnimatorState to, float duration, AnimatorConditionMode mode, float threshold, string param)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.hasExitTime = false;
            t.duration = duration;
            t.AddCondition(mode, threshold, param);
        }

        private static void AddBoolTransition(AnimatorState from, AnimatorState to, float duration, string param, bool value)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.hasExitTime = false;
            t.duration = duration;
            t.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, param);
        }

        private static GameObject CreatePivot(string name, Transform parent, Vector3 localPos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        private static GameObject CreatePart(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Collider col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
            return go;
        }

        private static Material CreateMat(string name, Color color, float smoothness)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Simple Lit");
            Material m = new Material(s) { name = name, enableInstancing = true };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_SpecularHighlights", 0f);
            m.SetColor("_SpecColor", Color.black);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            string path = $"{MaterialsFolder}/{name}.mat";
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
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
