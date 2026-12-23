using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace IslandFishing.Fishing
{
    /// <summary>
    /// Manages the fishing interaction prompt, Cast/Reel/Exit buttons, reel progress bar,
    /// bite notifications, and catch result presentation.
    /// </summary>
    public class FishingUI : MonoBehaviour
    {
        [Header("Prompts & Panels")]
        [SerializeField] private GameObject interactPromptRoot;
        [SerializeField] private GameObject fishingControlsRoot;
        [SerializeField] private GameObject notificationRoot;
        [SerializeField] private Text notificationText;

        [Header("Reel Progress")]
        [SerializeField] private GameObject reelProgressRoot;
        [SerializeField] private Image reelProgressFill;

        [Header("Catch Result Card")]
        [SerializeField] private GameObject catchResultRoot;
        [SerializeField] private Text catchNameText;
        [SerializeField] private Text catchRarityText;
        [SerializeField] private Text catchWeightText;
        [SerializeField] private Button keepFishButton;
        [SerializeField] private Button releaseFishButton;

        [Header("Buttons")]
        [SerializeField] private Button interactButton;
        [SerializeField] private Button castButton;
        [SerializeField] private Button reelButton;
        [SerializeField] private Button exitButton;
        [SerializeField] private Image reelButtonImage;

        [Header("Mobile Locomotion Controls to Hide While Fishing")]
        [SerializeField] private GameObject[] locomotionControlsToHide;

        [Header("Visual Feedback")]
        [SerializeField] private Color reelNormalColor = new Color(1f, 1f, 1f, 0.34f);
        [SerializeField] private Color reelBiteColor = new Color(0.98f, 0.62f, 0.25f, 0.85f);

        public event Action OnInteractClicked;
        public event Action OnCastClicked;
        public event Action OnReelClicked;
        public event Action OnExitClicked;
        public event Action OnKeepFishClicked;
        public event Action OnReleaseFishClicked;

        private Coroutine _notificationRoutine;
        private Coroutine _catchCardRoutine;

        private void Awake()
        {
            if (interactButton != null) interactButton.onClick.AddListener(() => OnInteractClicked?.Invoke());
            if (castButton != null) castButton.onClick.AddListener(() => OnCastClicked?.Invoke());
            if (reelButton != null) reelButton.onClick.AddListener(() => OnReelClicked?.Invoke());
            if (exitButton != null) exitButton.onClick.AddListener(() => OnExitClicked?.Invoke());
            if (keepFishButton != null) keepFishButton.onClick.AddListener(() => OnKeepFishClicked?.Invoke());
            if (releaseFishButton != null) releaseFishButton.onClick.AddListener(() => OnReleaseFishClicked?.Invoke());

            SetInteractPromptVisible(false);
            SetFishingModeUI(false, canCast: false, canReel: false, biteActive: false);
            SetReelProgressVisible(false, 0f);
            HideCatchResult();
            HideNotification();
        }

        public void SetInteractPromptVisible(bool visible)
        {
            if (interactPromptRoot != null)
            {
                interactPromptRoot.SetActive(visible);
            }
        }

        public void SetFishingModeUI(bool inFishingMode, bool canCast, bool canReel, bool biteActive)
        {
            if (fishingControlsRoot != null)
            {
                fishingControlsRoot.SetActive(inFishingMode);
            }

            if (castButton != null)
            {
                castButton.gameObject.SetActive(inFishingMode && canCast);
            }

            if (reelButton != null)
            {
                reelButton.gameObject.SetActive(inFishingMode && canReel);
            }

            if (reelButtonImage != null)
            {
                reelButtonImage.color = biteActive ? reelBiteColor : reelNormalColor;
            }

            if (locomotionControlsToHide != null)
            {
                foreach (GameObject go in locomotionControlsToHide)
                {
                    if (go != null)
                    {
                        go.SetActive(!inFishingMode);
                    }
                }
            }
        }

        public void SetReelProgressVisible(bool visible, float normalizedProgress)
        {
            if (reelProgressRoot != null)
            {
                reelProgressRoot.SetActive(visible);
            }

            if (reelProgressFill != null)
            {
                reelProgressFill.fillAmount = Mathf.Clamp01(normalizedProgress);
            }
        }

        public void ShowCatchResult(FishCatchResult result, float durationSeconds = 3.2f)
        {
            if (catchResultRoot == null || result.Fish == null)
                return;

            if (_catchCardRoutine != null)
            {
                StopCoroutine(_catchCardRoutine);
            }

            if (catchNameText != null)
            {
                catchNameText.text = result.Fish.FishName;
            }

            if (catchRarityText != null)
            {
                catchRarityText.text = result.Fish.Rarity.ToString().ToUpperInvariant();
                catchRarityText.color = GetRarityColor(result.Fish.Rarity);
            }

            if (catchWeightText != null)
            {
                catchWeightText.text = $"{result.WeightKg:0.00} kg";
            }

            catchResultRoot.SetActive(true);
            if (durationSeconds > 0f)
            {
                _catchCardRoutine = StartCoroutine(HideCatchCardAfterDelay(durationSeconds));
            }
        }

        public void HideCatchResult()
        {
            if (_catchCardRoutine != null)
            {
                StopCoroutine(_catchCardRoutine);
                _catchCardRoutine = null;
            }

            if (catchResultRoot != null)
            {
                catchResultRoot.SetActive(false);
            }
        }

        public void ShowNotification(string message, float durationSeconds = 2.5f)
        {
            if (notificationRoot == null || notificationText == null)
                return;

            if (_notificationRoutine != null)
            {
                StopCoroutine(_notificationRoutine);
            }

            notificationText.text = message;
            notificationRoot.SetActive(true);

            if (durationSeconds > 0f)
            {
                _notificationRoutine = StartCoroutine(HideNotificationAfterDelay(durationSeconds));
            }
        }

        public void HideNotification()
        {
            if (_notificationRoutine != null)
            {
                StopCoroutine(_notificationRoutine);
                _notificationRoutine = null;
            }

            if (notificationRoot != null)
            {
                notificationRoot.SetActive(false);
            }
        }

        private Color GetRarityColor(FishRarity rarity)
        {
            switch (rarity)
            {
                case FishRarity.Uncommon:
                    return new Color(0.98f, 0.80f, 0.32f, 1f);
                case FishRarity.Rare:
                    return new Color(0.42f, 0.86f, 1.0f, 1f);
                default:
                    return new Color(0.86f, 0.90f, 0.94f, 1f);
            }
        }

        private IEnumerator HideNotificationAfterDelay(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (notificationRoot != null)
            {
                notificationRoot.SetActive(false);
            }
            _notificationRoutine = null;
        }

        private IEnumerator HideCatchCardAfterDelay(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (catchResultRoot != null)
            {
                catchResultRoot.SetActive(false);
            }
            _catchCardRoutine = null;
        }
    }
}
