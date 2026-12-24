using System.Collections;
using IslandFishing.Collection;
using IslandFishing.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace IslandFishing.Fishing
{
    /// <summary>
    /// Coordinates entering/exiting fishing mode, casting into any eligible WaterBody,
    /// fish selection, difficulty-based reeling, and catch presentation.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement))]
    [RequireComponent(typeof(PlayerInputHandler))]
    [RequireComponent(typeof(FishBiteSystem))]
    [RequireComponent(typeof(WaterDetectionSystem))]
    [RequireComponent(typeof(FishSelectionSystem))]
    public class FishingController : MonoBehaviour
    {
        private enum FishingState
        {
            Inactive,
            IdleInMode,
            WaitingForBite,
            BiteActive,
            Reeling,
            CatchDecision
        }

        [Header("References")]
        [SerializeField] private FishingRod fishingRod;
        [SerializeField] private FishingUI fishingUI;
        [SerializeField] private FishCollectionManager collectionManager;
        [SerializeField] private GameObject fishPreviewRoot;
        [SerializeField] private Renderer[] fishPreviewRenderers;

        [Header("Reeling Tuning")]
        [SerializeField] private float initialReelProgress = 0.35f;
        [SerializeField] private float baseTapProgressGain = 0.28f;
        [SerializeField] private float resistanceDecaySpeed = 0.24f;
        [SerializeField] private float previewDurationSeconds = 2.8f;

        private PlayerMovement _movement;
        private PlayerInputHandler _input;
        private FishBiteSystem _biteSystem;
        private WaterDetectionSystem _waterDetection;
        private FishSelectionSystem _fishSelection;

        private FishingState _state = FishingState.Inactive;
        private FishData _hookedFish;

        public bool IsInFishingMode => _state != FishingState.Inactive;
        public bool IsWaitingForBite => _state == FishingState.WaitingForBite;
        public bool IsBiteActive => _state == FishingState.BiteActive;
        public bool IsReeling => _state == FishingState.Reeling;
        public bool IsCatchDecision => _state == FishingState.CatchDecision;
        private FishCatchResult _pendingCatch;
        private float _reelProgress;
        private float _reelSpeedMultiplier = 1f;
        private float _resistanceControl;
        private float _initialProgressBonus;
        private float _maxLineStrengthKg = 2.5f;
        private float _lineDurabilityMultiplier = 1f;
        private Coroutine _previewRoutine;
        private MaterialPropertyBlock _previewBlock;

        public void SetEquipmentModifiers(
            float reelSpeedMultiplier,
            float resistanceControl,
            float initialProgressBonus,
            float maxLineStrengthKg,
            float lineDurabilityMultiplier)
        {
            _reelSpeedMultiplier = Mathf.Max(0.5f, reelSpeedMultiplier);
            _resistanceControl = Mathf.Clamp(resistanceControl, 0f, 0.7f);
            _initialProgressBonus = Mathf.Clamp(initialProgressBonus, 0f, 0.35f);
            _maxLineStrengthKg = Mathf.Max(0.5f, maxLineStrengthKg);
            _lineDurabilityMultiplier = Mathf.Max(0.5f, lineDurabilityMultiplier);
        }

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _input = GetComponent<PlayerInputHandler>();
            _biteSystem = GetComponent<FishBiteSystem>();
            _waterDetection = GetComponent<WaterDetectionSystem>();
            _fishSelection = GetComponent<FishSelectionSystem>();
            if (collectionManager == null)
            {
                collectionManager = GetComponent<FishCollectionManager>();
            }
            _previewBlock = new MaterialPropertyBlock();

            if (fishPreviewRoot != null)
            {
                fishPreviewRoot.SetActive(false);
            }
        }

        private void OnEnable()
        {
            _biteSystem.OnFishBite += HandleFishBite;
            _biteSystem.OnBiteMissed += HandleBiteMissed;
            _waterDetection.OnFishingEligibilityChanged += HandleEligibilityChanged;

            if (fishingUI != null)
            {
                fishingUI.OnInteractClicked += HandleInteractInput;
                fishingUI.OnCastClicked += HandleCastInput;
                fishingUI.OnReelClicked += HandleReelInput;
                fishingUI.OnExitClicked += ExitFishingMode;
                fishingUI.OnKeepFishClicked += HandleKeepFish;
                fishingUI.OnReleaseFishClicked += HandleReleaseFish;
            }
        }

        private void OnDisable()
        {
            _biteSystem.OnFishBite -= HandleFishBite;
            _biteSystem.OnBiteMissed -= HandleBiteMissed;
            _waterDetection.OnFishingEligibilityChanged -= HandleEligibilityChanged;

            if (fishingUI != null)
            {
                fishingUI.OnInteractClicked -= HandleInteractInput;
                fishingUI.OnCastClicked -= HandleCastInput;
                fishingUI.OnReelClicked -= HandleReelInput;
                fishingUI.OnExitClicked -= ExitFishingMode;
                fishingUI.OnKeepFishClicked -= HandleKeepFish;
                fishingUI.OnReleaseFishClicked -= HandleReleaseFish;
            }
        }

        private void Update()
        {
            if (_input.ConsumeInteractPressed())
            {
                HandleInteractInput();
            }

            Keyboard kb = Keyboard.current;
            if (_state != FishingState.Inactive && kb != null && kb.spaceKey.wasPressedThisFrame)
            {
                if (_state == FishingState.IdleInMode)
                {
                    HandleCastInput();
                }
                else
                {
                    HandleReelInput();
                }
            }

            if (_state == FishingState.Reeling && _hookedFish != null)
            {
                UpdateReeling(Time.deltaTime);
            }

            if (fishPreviewRoot != null && fishPreviewRoot.activeSelf)
            {
                fishPreviewRoot.transform.Rotate(0f, 65f * Time.deltaTime, 0f, Space.Self);
            }
        }

        private void HandleEligibilityChanged(bool canFish)
        {
            if (_state == FishingState.Inactive && fishingUI != null)
            {
                fishingUI.SetInteractPromptVisible(canFish);
            }
        }

        private void HandleInteractInput()
        {
            if (_state == FishingState.Inactive)
            {
                if (_waterDetection.EvaluateEligibility())
                {
                    EnterFishingMode();
                }
            }
            else
            {
                ExitFishingMode();
            }
        }

        private void EnterFishingMode()
        {
            _state = FishingState.IdleInMode;
            _hookedFish = null;
            _movement.SetMovementEnabled(false);

            Vector3 toCast = _waterDetection.ValidCastPoint - transform.position;
            toCast.y = 0f;
            if (toCast.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(toCast.normalized, Vector3.up);
            }

            if (fishingRod != null)
            {
                fishingRod.SetVisible(true);
                fishingRod.HideLine();
            }

            if (fishingUI != null)
            {
                fishingUI.SetInteractPromptVisible(false);
                fishingUI.SetReelProgressVisible(false, 0f);
                fishingUI.HideCatchResult();
                fishingUI.SetFishingModeUI(true, canCast: true, canReel: false, biteActive: false);
                string waterName = _waterDetection.CurrentWaterBody != null
                    ? _waterDetection.CurrentWaterBody.DisplayName
                    : "Water";
                fishingUI.ShowNotification($"Fishing at {waterName}. Press Cast!", 2.0f);
            }
        }

        private void ExitFishingMode()
        {
            if (_state == FishingState.CatchDecision && _pendingCatch.Fish != null && collectionManager != null)
            {
                collectionManager.RegisterCatch(_pendingCatch, keepInInventory: false);
                _pendingCatch = default;
            }

            _biteSystem.Cancel();
            _state = FishingState.Inactive;
            _hookedFish = null;
            _movement.SetMovementEnabled(true);
            HideFishPreview();

            if (fishingRod != null)
            {
                fishingRod.HideLine();
                fishingRod.SetVisible(false);
            }

            bool canStillFish = _waterDetection.EvaluateEligibility();
            if (fishingUI != null)
            {
                fishingUI.SetFishingModeUI(false, canCast: false, canReel: false, biteActive: false);
                fishingUI.SetReelProgressVisible(false, 0f);
                fishingUI.HideCatchResult();
                fishingUI.SetInteractPromptVisible(canStillFish);
                fishingUI.HideNotification();
            }
        }

        private void HandleCastInput()
        {
            if (_state != FishingState.IdleInMode)
                return;

            if (!_waterDetection.TryGetCastPoint(out Vector3 castPoint))
            {
                if (fishingUI != null)
                {
                    fishingUI.ShowNotification("No valid water in front to cast!", 2.0f);
                }
                return;
            }

            HideFishPreview();
            _hookedFish = null;
            _state = FishingState.WaitingForBite;

            if (fishingRod != null)
            {
                fishingRod.ShowLine(castPoint);
            }

            if (fishingUI != null)
            {
                fishingUI.HideCatchResult();
                fishingUI.SetReelProgressVisible(false, 0f);
                fishingUI.SetFishingModeUI(true, canCast: false, canReel: true, biteActive: false);
                fishingUI.ShowNotification("Waiting for a bite...", 2.0f);
            }

            bool isFreshwater = _waterDetection.CurrentWaterBody != null && _waterDetection.CurrentWaterBody.Type != WaterType.Ocean;
            _biteSystem.StartWaitingForBite(isFreshwater);
        }

        private void HandleFishBite()
        {
            if (_state != FishingState.WaitingForBite)
                return;

            _hookedFish = _fishSelection.SelectFishForWater(_waterDetection.CurrentWaterBody);
            _state = FishingState.BiteActive;

            if (fishingRod != null)
            {
                fishingRod.SetBobberBiteActive(true);
            }

            if (fishingUI != null)
            {
                fishingUI.SetFishingModeUI(true, canCast: false, canReel: true, biteActive: true);
                fishingUI.ShowNotification("A fish is biting! Tap Reel!", 0f);
            }
        }

        private void HandleBiteMissed()
        {
            if (_state != FishingState.BiteActive)
                return;

            _hookedFish = null;
            _state = FishingState.IdleInMode;

            if (fishingRod != null)
            {
                fishingRod.HideLine();
            }

            if (fishingUI != null)
            {
                fishingUI.SetReelProgressVisible(false, 0f);
                fishingUI.SetFishingModeUI(true, canCast: true, canReel: false, biteActive: false);
                fishingUI.ShowNotification("The fish got away!", 2.2f);
            }
        }

        private void HandleReelInput()
        {
            if (_state == FishingState.BiteActive)
            {
                _biteSystem.Cancel();
                _state = FishingState.Reeling;
                _reelProgress = Mathf.Clamp01(initialReelProgress + _initialProgressBonus);

                if (fishingUI != null)
                {
                    fishingUI.SetFishingModeUI(true, canCast: false, canReel: true, biteActive: true);
                    fishingUI.SetReelProgressVisible(true, _reelProgress);
                    fishingUI.ShowNotification("Keep reeling!", 0f);
                }
            }
            else if (_state == FishingState.Reeling && _hookedFish != null)
            {
                float tapGain = baseTapProgressGain * _reelSpeedMultiplier * (1f - _hookedFish.CatchDifficulty * 0.48f);
                _reelProgress = Mathf.Clamp01(_reelProgress + tapGain);

                if (fishingUI != null)
                {
                    fishingUI.SetReelProgressVisible(true, _reelProgress);
                }

                if (_reelProgress >= 1f)
                {
                    CompleteCatch();
                }
            }
            else if (_state == FishingState.WaitingForBite)
            {
                _biteSystem.Cancel();
                _hookedFish = null;
                _state = FishingState.IdleInMode;

                if (fishingRod != null)
                {
                    fishingRod.HideLine();
                }

                if (fishingUI != null)
                {
                    fishingUI.SetReelProgressVisible(false, 0f);
                    fishingUI.SetFishingModeUI(true, canCast: true, canReel: false, biteActive: false);
                    fishingUI.ShowNotification("Reeled too early!", 2.0f);
                }
            }
        }

        private void UpdateReeling(float dt)
        {
            float controlFactor = 1f - _resistanceControl;
            float lineStrain = _hookedFish.MaxWeightKg > _maxLineStrengthKg ? 1.25f : 1.0f;
            float decay = _hookedFish.Resistance * resistanceDecaySpeed * controlFactor * lineStrain / _lineDurabilityMultiplier;
            _reelProgress -= decay * dt;
            if (fishingUI != null)
            {
                fishingUI.SetReelProgressVisible(true, _reelProgress);
            }

            if (_reelProgress <= 0f)
            {
                _hookedFish = null;
                _state = FishingState.IdleInMode;

                if (fishingRod != null)
                {
                    fishingRod.HideLine();
                }

                if (fishingUI != null)
                {
                    fishingUI.SetReelProgressVisible(false, 0f);
                    fishingUI.SetFishingModeUI(true, canCast: true, canReel: false, biteActive: false);
                    fishingUI.ShowNotification("The fish broke free!", 2.2f);
                }
            }
        }

        private void CompleteCatch()
        {
            _pendingCatch = _fishSelection.CreateCatchResult(_hookedFish);
            _hookedFish = null;
            _state = FishingState.CatchDecision;

            if (fishingRod != null)
            {
                fishingRod.HideLine();
            }

            if (fishingUI != null)
            {
                fishingUI.SetReelProgressVisible(false, 0f);
                fishingUI.SetFishingModeUI(true, canCast: false, canReel: false, biteActive: false);
                fishingUI.HideNotification();
                fishingUI.ShowCatchResult(_pendingCatch, durationSeconds: 0f);
            }

            ShowFishPreview(_pendingCatch.Fish);
        }

        private void HandleKeepFish()
        {
            ResolveCatchDecision(keepInInventory: true);
        }

        private void HandleReleaseFish()
        {
            ResolveCatchDecision(keepInInventory: false);
        }

        private void ResolveCatchDecision(bool keepInInventory)
        {
            if (_state != FishingState.CatchDecision)
                return;

            string fishName = _pendingCatch.Fish != null ? _pendingCatch.Fish.FishName : "Fish";
            if (collectionManager != null && _pendingCatch.Fish != null)
            {
                collectionManager.RegisterCatch(_pendingCatch, keepInInventory);
            }

            _pendingCatch = default;
            _state = FishingState.IdleInMode;
            HideFishPreview();

            if (fishingUI != null)
            {
                fishingUI.HideCatchResult();
                fishingUI.SetFishingModeUI(true, canCast: true, canReel: false, biteActive: false);
                string msg = keepInInventory
                    ? $"Kept {fishName} in inventory!"
                    : $"Released {fishName} (logged in Encyclopedia)!";
                fishingUI.ShowNotification(msg, 2.2f);
            }
        }

        private void ShowFishPreview(FishData fish)
        {
            if (fishPreviewRoot == null || fish == null)
                return;

            if (_previewRoutine != null)
            {
                StopCoroutine(_previewRoutine);
            }

            if (fishPreviewRenderers != null)
            {
                _previewBlock.SetColor("_BaseColor", fish.PreviewTint);
                foreach (Renderer r in fishPreviewRenderers)
                {
                    if (r != null)
                    {
                        r.SetPropertyBlock(_previewBlock);
                    }
                }
            }

            fishPreviewRoot.SetActive(true);
            _previewRoutine = StartCoroutine(HidePreviewAfterDelay(previewDurationSeconds));
        }

        private void HideFishPreview()
        {
            if (_previewRoutine != null)
            {
                StopCoroutine(_previewRoutine);
                _previewRoutine = null;
            }

            if (fishPreviewRoot != null)
            {
                fishPreviewRoot.SetActive(false);
            }
        }

        private IEnumerator HidePreviewAfterDelay(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (fishPreviewRoot != null)
            {
                fishPreviewRoot.SetActive(false);
            }
            _previewRoutine = null;
        }
    }
}
