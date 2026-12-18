using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace IslandFishing.Fishing
{
    /// <summary>
    /// Manages the fishing interaction prompt, Cast/Reel/Exit buttons, and bite/catch notifications,
    /// while coordinating visibility with mobile movement controls.
    /// </summary>
    public class FishingUI : MonoBehaviour
    {
        [Header("Prompts & Panels")]
        [SerializeField] private GameObject interactPromptRoot;
        [SerializeField] private GameObject fishingControlsRoot;
        [SerializeField] private GameObject notificationRoot;
        [SerializeField] private Text notificationText;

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

        private Coroutine _notificationRoutine;

        private void Awake()
        {
            if (interactButton != null) interactButton.onClick.AddListener(() => OnInteractClicked?.Invoke());
            if (castButton != null) castButton.onClick.AddListener(() => OnCastClicked?.Invoke());
            if (reelButton != null) reelButton.onClick.AddListener(() => OnReelClicked?.Invoke());
            if (exitButton != null) exitButton.onClick.AddListener(() => OnExitClicked?.Invoke());

            SetInteractPromptVisible(false);
            SetFishingModeUI(false, canCast: false, canReel: false, biteActive: false);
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

        private IEnumerator HideNotificationAfterDelay(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (notificationRoot != null)
            {
                notificationRoot.SetActive(false);
            }
            _notificationRoutine = null;
        }
    }
}
