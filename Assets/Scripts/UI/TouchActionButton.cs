using IslandFishing.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IslandFishing.UI
{
    /// <summary>
    /// Mobile touch button for Jump (tap) or Sprint (hold).
    /// </summary>
    public class TouchActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public enum ButtonAction
        {
            Jump,
            Sprint
        }

        [Header("References")]
        [SerializeField] private PlayerInputHandler playerInput;
        [SerializeField] private Image targetImage;

        [Header("Settings")]
        [SerializeField] private ButtonAction action = ButtonAction.Jump;
        [SerializeField] private float pressedScale = 0.92f;
        [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0.34f);
        [SerializeField] private Color pressedColor = new Color(1f, 1f, 1f, 0.58f);

        private int _activePointerId = -1;
        private Vector3 _baseScale = Vector3.one;

        private void Awake()
        {
            _baseScale = transform.localScale;
            if (targetImage == null)
            {
                targetImage = GetComponent<Image>();
            }
            ApplyVisualState(false);
        }

        private void OnDisable()
        {
            if (action == ButtonAction.Sprint && playerInput != null)
            {
                playerInput.SetVirtualSprint(false);
            }
            _activePointerId = -1;
            ApplyVisualState(false);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != -1)
                return;

            _activePointerId = eventData.pointerId;
            ApplyVisualState(true);

            if (playerInput == null)
                return;

            if (action == ButtonAction.Jump)
            {
                playerInput.TriggerVirtualJump();
            }
            else if (action == ButtonAction.Sprint)
            {
                playerInput.SetVirtualSprint(true);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
                return;

            _activePointerId = -1;
            ApplyVisualState(false);

            if (action == ButtonAction.Sprint && playerInput != null)
            {
                playerInput.SetVirtualSprint(false);
            }
        }

        private void ApplyVisualState(bool isPressed)
        {
            transform.localScale = isPressed ? _baseScale * pressedScale : _baseScale;
            if (targetImage != null)
            {
                targetImage.color = isPressed ? pressedColor : normalColor;
            }
        }
    }
}
