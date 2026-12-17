using IslandFishing.Player;
using UnityEngine;
using UnityEngine.EventSystems;

namespace IslandFishing.UI
{
    /// <summary>
    /// Smooth virtual joystick for bottom-left mobile touch movement (supports 360° & diagonal input).
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("References")]
        [SerializeField] private PlayerInputHandler playerInput;
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;

        [Header("Settings")]
        [SerializeField] private float handleRange = 1f;
        [SerializeField] private float deadZone = 0.1f;
        [SerializeField] private float inputSmoothSpeed = 18f;

        private int _activePointerId = -1;
        private Vector2 _rawInput;
        private Vector2 _smoothedInput;

        private void Awake()
        {
            if (background == null)
            {
                background = GetComponent<RectTransform>();
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _smoothedInput = Vector2.Lerp(_smoothedInput, _rawInput, 1f - Mathf.Exp(-inputSmoothSpeed * dt));

            if (_smoothedInput.sqrMagnitude < 0.0001f && _rawInput == Vector2.zero)
            {
                _smoothedInput = Vector2.zero;
            }

            if (handle != null && background != null)
            {
                Vector2 maxOffset = background.sizeDelta * 0.5f * handleRange;
                handle.anchoredPosition = _smoothedInput * maxOffset;
            }

            if (playerInput != null)
            {
                playerInput.SetVirtualMoveInput(_smoothedInput);
            }
        }

        private void OnDisable()
        {
            ResetJoystick();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != -1)
                return;

            _activePointerId = eventData.pointerId;
            UpdateInput(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
                return;

            UpdateInput(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
                return;

            ResetJoystick();
        }

        private void UpdateInput(PointerEventData eventData)
        {
            if (background == null)
                return;

            Vector2 localPoint;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                background,
                eventData.position,
                eventData.pressEventCamera,
                out localPoint))
            {
                return;
            }

            Vector2 halfSize = background.sizeDelta * 0.5f;
            Vector2 normalized = new Vector2(
                halfSize.x > 0f ? localPoint.x / halfSize.x : 0f,
                halfSize.y > 0f ? localPoint.y / halfSize.y : 0f
            );

            float magnitude = normalized.magnitude;
            if (magnitude < deadZone)
            {
                _rawInput = Vector2.zero;
            }
            else if (magnitude > 1f)
            {
                _rawInput = normalized / magnitude;
            }
            else
            {
                // Remap [deadZone..1] -> [0..1] for smooth low-speed control
                float remapped = (magnitude - deadZone) / (1f - deadZone);
                _rawInput = (normalized / magnitude) * remapped;
            }
        }

        private void ResetJoystick()
        {
            _activePointerId = -1;
            _rawInput = Vector2.zero;
            _smoothedInput = Vector2.zero;

            if (handle != null)
            {
                handle.anchoredPosition = Vector2.zero;
            }

            if (playerInput != null)
            {
                playerInput.SetVirtualMoveInput(Vector2.zero);
            }
        }
    }
}
