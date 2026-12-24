using UnityEngine;

namespace IslandFishing.Player
{
    /// <summary>
    /// Handles third-person character locomotion (walk, sprint, jump, gravity, and smooth rotation)
    /// using Unity's CharacterController.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInputHandler))]
    public class PlayerMovement : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cameraTransform;

        [Header("Movement Speeds")]
        [SerializeField] private float walkSpeed = 4.5f;
        [SerializeField] private float sprintSpeed = 7.5f;
        [SerializeField] private float acceleration = 14f;
        [SerializeField] private float deceleration = 16f;
        [SerializeField] private float rotationSpeed = 12f;

        [Header("Jump & Gravity")]
        [SerializeField] private float jumpHeight = 1.4f;
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float groundedStickForce = -2.5f;

        private CharacterController _controller;
        private PlayerInputHandler _input;

        private Vector3 _horizontalVelocity;
        private float _verticalVelocity;
        private bool _movementEnabled = true;

        public float HorizontalSpeed => _horizontalVelocity.magnitude;
        public float VerticalSpeed => _verticalVelocity;
        public bool IsGrounded => _controller != null && _controller.isGrounded;
        public bool IsMovementEnabled => _movementEnabled;

        public void SetMovementEnabled(bool enabled)
        {
            _movementEnabled = enabled;
            if (!enabled)
            {
                _horizontalVelocity = Vector3.zero;
                _input.ConsumeJumpPressed();
            }
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _input = GetComponent<PlayerInputHandler>();

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            HandleHorizontalMovement(dt);
            HandleVerticalMovement(dt);

            Vector3 finalVelocity = _horizontalVelocity + Vector3.up * _verticalVelocity;
            _controller.Move(finalVelocity * dt);
        }

        private void HandleHorizontalMovement(float dt)
        {
            if (!_movementEnabled)
            {
                _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, Vector3.zero, deceleration * dt);
                return;
            }

            Vector2 moveInput = _input.MoveInput;
            Vector3 moveDirection = GetCameraRelativeDirection(moveInput);

            float targetSpeed = _input.IsSprinting ? sprintSpeed : walkSpeed;
            Vector3 targetVelocity = moveDirection * targetSpeed;

            float rate = moveDirection.sqrMagnitude > 0.001f ? acceleration : deceleration;
            _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, targetVelocity, rate * dt);

            if (moveDirection.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 1f - Mathf.Exp(-rotationSpeed * dt));
            }
        }

        private void HandleVerticalMovement(float dt)
        {
            bool isGrounded = _controller.isGrounded;
            if (isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = groundedStickForce;
            }

            if (_movementEnabled && isGrounded && _input.ConsumeJumpPressed())
            {
                _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            else if (!isGrounded || !_movementEnabled)
            {
                // Discard queued jump presses while airborne or movement is locked
                _input.ConsumeJumpPressed();
            }

            _verticalVelocity += gravity * dt;
        }

        private Vector3 GetCameraRelativeDirection(Vector2 input)
        {
            if (input.sqrMagnitude < 0.001f)
                return Vector3.zero;

            Vector3 forward;
            Vector3 right;

            if (cameraTransform != null)
            {
                forward = cameraTransform.forward;
                right = cameraTransform.right;
            }
            else
            {
                forward = Vector3.forward;
                right = Vector3.right;
            }

            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();

            Vector3 direction = forward * input.y + right * input.x;
            return direction.sqrMagnitude > 1f ? direction.normalized : direction;
        }
    }
}
