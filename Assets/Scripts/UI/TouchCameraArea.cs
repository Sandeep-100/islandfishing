using IslandFishing.Player;
using UnityEngine;
using UnityEngine.EventSystems;

namespace IslandFishing.UI
{
    /// <summary>
    /// Dedicated right-side touch panel for dragging to rotate the third-person camera.
    /// Placed behind action buttons in the Canvas so button touches do not trigger camera rotation.
    /// </summary>
    public class TouchCameraArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("References")]
        [SerializeField] private PlayerInputHandler playerInput;

        [Header("Settings")]
        [SerializeField] private float sensitivity = 0.65f;

        private int _activePointerId = -1;
        private Vector2 _frameDelta;

        private void LateUpdate()
        {
            if (playerInput != null)
            {
                playerInput.SetVirtualLookInput(_frameDelta * sensitivity);
            }
            _frameDelta = Vector2.zero;
        }

        private void OnDisable()
        {
            _activePointerId = -1;
            _frameDelta = Vector2.zero;
            if (playerInput != null)
            {
                playerInput.SetVirtualLookInput(Vector2.zero);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != -1)
                return;

            _activePointerId = eventData.pointerId;
            _frameDelta = Vector2.zero;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
                return;

            _frameDelta += eventData.delta;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
                return;

            _activePointerId = -1;
            _frameDelta = Vector2.zero;
            if (playerInput != null)
            {
                playerInput.SetVirtualLookInput(Vector2.zero);
            }
        }
    }
}
