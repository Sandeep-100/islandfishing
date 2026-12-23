using IslandFishing.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace IslandFishing.Cooking
{
    /// <summary>
    /// Handles player proximity to the campfire, shows the cook interaction prompt,
    /// and animates lightweight stylized flame & point-light flicker for Android.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class CampfireInteraction : MonoBehaviour
    {
        [Header("Interaction")]
        [SerializeField] private CookingUI cookingUI;
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private Button promptButton;

        [Header("Ambient Fire Animation")]
        [SerializeField] private Transform[] flameParts;
        [SerializeField] private Light fireLight;
        [SerializeField] private float flickerSpeed = 6.5f;
        [SerializeField] private float lightBaseIntensity = 2.0f;
        [SerializeField] private float lightFlickerAmount = 0.45f;

        private bool _playerInRange;
        private Vector3[] _baseFlameScales;

        private void Awake()
        {
            if (promptButton != null)
            {
                promptButton.onClick.AddListener(OpenCooking);
            }

            if (flameParts != null)
            {
                _baseFlameScales = new Vector3[flameParts.Length];
                for (int i = 0; i < flameParts.Length; i++)
                {
                    if (flameParts[i] != null)
                        _baseFlameScales[i] = flameParts[i].localScale;
                }
            }

            SetPromptVisible(false);
        }

        private void Update()
        {
            AnimateFire();

            if (!_playerInRange || cookingUI == null || cookingUI.IsOpen)
                return;

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.cKey.wasPressedThisFrame)
            {
                OpenCooking();
            }
        }

        private void AnimateFire()
        {
            float t = Time.time * flickerSpeed;
            if (flameParts != null && _baseFlameScales != null)
            {
                for (int i = 0; i < flameParts.Length; i++)
                {
                    Transform f = flameParts[i];
                    if (f == null) continue;
                    float wave = Mathf.Sin(t + i * 2.1f) * 0.14f + Mathf.Sin(t * 1.7f + i) * 0.06f;
                    Vector3 baseScale = _baseFlameScales[i];
                    f.localScale = new Vector3(
                        baseScale.x * (1f - wave * 0.35f),
                        baseScale.y * (1f + wave),
                        baseScale.z * (1f - wave * 0.35f)
                    );
                }
            }

            if (fireLight != null)
            {
                float n = Mathf.PerlinNoise(t * 0.4f, 0.5f) - 0.5f;
                fireLight.intensity = lightBaseIntensity + n * lightFlickerAmount * 2f;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerMovement>() == null)
                return;

            _playerInRange = true;
            if (cookingUI == null || !cookingUI.IsOpen)
            {
                SetPromptVisible(true);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<PlayerMovement>() == null)
                return;

            _playerInRange = false;
            SetPromptVisible(false);

            if (cookingUI != null && cookingUI.IsOpen)
            {
                cookingUI.ClosePanel();
            }
        }

        public void OpenCooking()
        {
            if (!_playerInRange || cookingUI == null)
                return;

            SetPromptVisible(false);
            cookingUI.OpenPanel();
        }

        public void NotifyCookingClosed()
        {
            if (_playerInRange)
            {
                SetPromptVisible(true);
            }
        }

        private void SetPromptVisible(bool visible)
        {
            if (promptRoot != null)
            {
                promptRoot.SetActive(visible);
            }
        }
    }
}
