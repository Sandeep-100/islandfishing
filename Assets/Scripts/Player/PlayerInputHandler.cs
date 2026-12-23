using UnityEngine;
using UnityEngine.InputSystem;

namespace IslandFishing.Player
{
    /// <summary>
    /// Reads player movement, look, sprint, and jump inputs via Unity's Input System,
    /// with hooks for future Android virtual joystick and touch controls.
    /// </summary>
    public class PlayerInputHandler : MonoBehaviour
    {
        [Header("Input System")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string actionMapName = "Player";

        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _jumpAction;
        private InputAction _sprintAction;
        private InputAction _interactAction;

        // Virtual input overrides for future Android on-screen controls
        private Vector2 _virtualMoveInput;
        private Vector2 _virtualLookInput;
        private bool _virtualSprintHeld;
        private bool _virtualJumpQueued;
        private bool _virtualInteractQueued;

        private bool _jumpQueued;

        public Vector2 MoveInput
        {
            get
            {
                if (_virtualMoveInput.sqrMagnitude > 0.001f)
                {
                    return Vector2.ClampMagnitude(_virtualMoveInput, 1f);
                }
                return _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
            }
        }

        public Vector2 LookInput
        {
            get
            {
                if (_virtualLookInput.sqrMagnitude > 0.001f)
                {
                    return _virtualLookInput;
                }
                return _lookAction != null ? _lookAction.ReadValue<Vector2>() : Vector2.zero;
            }
        }

        public bool HasVirtualLookInput => _virtualLookInput.sqrMagnitude > 0.0001f;

        public bool IsSprinting => _virtualSprintHeld || (_sprintAction != null && _sprintAction.IsPressed());

        private void Awake()
        {
            if (inputActions == null)
            {
                Debug.LogWarning("[PlayerInputHandler] InputActionAsset is not assigned.");
                return;
            }

            InputActionMap map = inputActions.FindActionMap(actionMapName, throwIfNotFound: false);
            if (map == null)
            {
                Debug.LogError($"[PlayerInputHandler] Action map '{actionMapName}' not found in InputActionAsset.");
                return;
            }

            _moveAction = map.FindAction("Move", throwIfNotFound: false);
            _lookAction = map.FindAction("Look", throwIfNotFound: false);
            _jumpAction = map.FindAction("Jump", throwIfNotFound: false);
            _sprintAction = map.FindAction("Sprint", throwIfNotFound: false);
            _interactAction = map.FindAction("Interact", throwIfNotFound: false);
        }

        private void OnEnable()
        {
            if (_moveAction != null) _moveAction.Enable();
            if (_lookAction != null) _lookAction.Enable();
            if (_sprintAction != null) _sprintAction.Enable();
            if (_interactAction != null) _interactAction.Enable();

            if (_jumpAction != null)
            {
                _jumpAction.performed += OnJumpPerformed;
                _jumpAction.Enable();
            }
        }

        private void OnDisable()
        {
            if (_jumpAction != null)
            {
                _jumpAction.performed -= OnJumpPerformed;
                _jumpAction.Disable();
            }

            if (_moveAction != null) _moveAction.Disable();
            if (_lookAction != null) _lookAction.Disable();
            if (_sprintAction != null) _sprintAction.Disable();
            if (_interactAction != null) _interactAction.Disable();
        }

        private void OnJumpPerformed(InputAction.CallbackContext context)
        {
            _jumpQueued = true;
        }

        /// <summary>
        /// Returns true once when a jump input was triggered, then resets the flag.
        /// </summary>
        public bool ConsumeJumpPressed()
        {
            if (_jumpQueued || _virtualJumpQueued)
            {
                _jumpQueued = false;
                _virtualJumpQueued = false;
                return true;
            }
            return false;
        }

        public bool ConsumeInteractPressed()
        {
            bool pressed = _virtualInteractQueued || (_interactAction != null && _interactAction.WasPressedThisFrame());
            _virtualInteractQueued = false;
            return pressed;
        }

        // --- Future Android Virtual Joystick / Touch API ---

        public void SetVirtualMoveInput(Vector2 move) => _virtualMoveInput = move;

        public void SetVirtualLookInput(Vector2 look) => _virtualLookInput = look;

        public void SetVirtualSprint(bool sprinting) => _virtualSprintHeld = sprinting;

        public void TriggerVirtualJump() => _virtualJumpQueued = true;

        public void TriggerVirtualInteract() => _virtualInteractQueued = true;
    }
}
