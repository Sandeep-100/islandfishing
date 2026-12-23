using IslandFishing.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace IslandFishing.Economy
{
    /// <summary>
    /// Reusable shop trigger zone that shows a prompt when the player is nearby and opens the selling UI.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ShopInteraction : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FishSellingUI sellingUI;
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private Button promptButton;

        private bool _playerInRange;

        private void Awake()
        {
            if (promptButton != null)
            {
                promptButton.onClick.AddListener(OpenShop);
            }

            SetPromptVisible(false);
        }

        private void Update()
        {
            if (!_playerInRange || sellingUI == null || sellingUI.IsOpen)
                return;

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.fKey.wasPressedThisFrame)
            {
                OpenShop();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerMovement>() == null)
                return;

            _playerInRange = true;
            if (sellingUI == null || !sellingUI.IsOpen)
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

            if (sellingUI != null && sellingUI.IsOpen)
            {
                sellingUI.ClosePanel();
            }
        }

        public void OpenShop()
        {
            if (!_playerInRange || sellingUI == null)
                return;

            SetPromptVisible(false);
            sellingUI.OpenPanel();
        }

        public void NotifyShopClosed()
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
