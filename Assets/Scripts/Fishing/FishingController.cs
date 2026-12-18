using IslandFishing.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace IslandFishing.Fishing
{
    /// <summary>
    /// Coordinates entering/exiting fishing mode, casting into any eligible WaterBody,
    /// bite events, and reeling.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement))]
    [RequireComponent(typeof(PlayerInputHandler))]
    [RequireComponent(typeof(FishBiteSystem))]
    [RequireComponent(typeof(WaterDetectionSystem))]
    public class FishingController : MonoBehaviour
    {
        private enum FishingState
        {
            Inactive,
            IdleInMode,
            WaitingForBite,
            BiteActive
        }

        [Header("References")]
        [SerializeField] private FishingRod fishingRod;
        [SerializeField] private FishingUI fishingUI;

        private PlayerMovement _movement;
        private PlayerInputHandler _input;
        private FishBiteSystem _biteSystem;
        private WaterDetectionSystem _waterDetection;

        private FishingState _state = FishingState.Inactive;

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _input = GetComponent<PlayerInputHandler>();
            _biteSystem = GetComponent<FishBiteSystem>();
            _waterDetection = GetComponent<WaterDetectionSystem>();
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
            }
        }

        private void Update()
        {
            if (_input.ConsumeInteractPressed())
            {
                HandleInteractInput();
            }

            // Editor convenience: Space casts or reels while in fishing mode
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
            _movement.SetMovementEnabled(false);

            // Face toward the detected valid cast point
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
                fishingUI.SetFishingModeUI(true, canCast: true, canReel: false, biteActive: false);
                string waterName = _waterDetection.CurrentWaterBody != null
                    ? _waterDetection.CurrentWaterBody.DisplayName
                    : "Water";
                fishingUI.ShowNotification($"Fishing at {waterName}. Press Cast!", 2.0f);
            }
        }

        private void ExitFishingMode()
        {
            _biteSystem.Cancel();
            _state = FishingState.Inactive;
            _movement.SetMovementEnabled(true);

            if (fishingRod != null)
            {
                fishingRod.HideLine();
                fishingRod.SetVisible(false);
            }

            bool canStillFish = _waterDetection.EvaluateEligibility();
            if (fishingUI != null)
            {
                fishingUI.SetFishingModeUI(false, canCast: false, canReel: false, biteActive: false);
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

            _state = FishingState.WaitingForBite;

            if (fishingRod != null)
            {
                fishingRod.ShowLine(castPoint);
            }

            if (fishingUI != null)
            {
                fishingUI.SetFishingModeUI(true, canCast: false, canReel: true, biteActive: false);
                fishingUI.ShowNotification("Waiting for a bite...", 2.0f);
            }

            _biteSystem.StartWaitingForBite();
        }

        private void HandleFishBite()
        {
            if (_state != FishingState.WaitingForBite)
                return;

            _state = FishingState.BiteActive;

            if (fishingRod != null)
            {
                fishingRod.SetBobberBiteActive(true);
            }

            if (fishingUI != null)
            {
                fishingUI.SetFishingModeUI(true, canCast: false, canReel: true, biteActive: true);
                fishingUI.ShowNotification("A fish is biting! Reel now!", 0f);
            }
        }

        private void HandleBiteMissed()
        {
            if (_state != FishingState.BiteActive)
                return;

            _state = FishingState.IdleInMode;

            if (fishingRod != null)
            {
                fishingRod.HideLine();
            }

            if (fishingUI != null)
            {
                fishingUI.SetFishingModeUI(true, canCast: true, canReel: false, biteActive: false);
                fishingUI.ShowNotification("The fish got away!", 2.2f);
            }
        }

        private void HandleReelInput()
        {
            if (_state == FishingState.BiteActive)
            {
                _biteSystem.Cancel();
                _state = FishingState.IdleInMode;

                if (fishingRod != null)
                {
                    fishingRod.HideLine();
                }

                if (fishingUI != null)
                {
                    fishingUI.SetFishingModeUI(true, canCast: true, canReel: false, biteActive: false);
                    fishingUI.ShowNotification("Nice catch! You caught a fish!", 2.6f);
                }
            }
            else if (_state == FishingState.WaitingForBite)
            {
                _biteSystem.Cancel();
                _state = FishingState.IdleInMode;

                if (fishingRod != null)
                {
                    fishingRod.HideLine();
                }

                if (fishingUI != null)
                {
                    fishingUI.SetFishingModeUI(true, canCast: true, canReel: false, biteActive: false);
                    fishingUI.ShowNotification("Reeled too early!", 2.0f);
                }
            }
        }
    }
}
