using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace IslandFishing.Player
{
    /// <summary>
    /// Smooth third-person orbit and follow camera with collision avoidance.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private Transform playerRoot;
        [SerializeField] private PlayerInputHandler inputHandler;

        [Header("Framing")]
        [SerializeField] private float distance = 6.0f;
        [SerializeField] private float minDistance = 1.5f;
        [SerializeField] private float maxDistance = 10.0f;
        [SerializeField] private float heightOffset = 0.35f;
        [SerializeField] private float followSmoothTime = 0.06f;

        [Header("Rotation")]
        [SerializeField] private float sensitivityX = 0.18f;
        [SerializeField] private float sensitivityY = 0.14f;
        [SerializeField] private float minPitch = -15f;
        [SerializeField] private float maxPitch = 65f;
        [SerializeField] private bool lockCursorOnPlay = true;

        [Header("Collision")]
        [SerializeField] private LayerMask collisionLayers = ~0;
        [SerializeField] private float collisionRadius = 0.25f;
        [SerializeField] private float collisionOffset = 0.15f;

        private float _yaw;
        private float _pitch = 18f;
        private Vector3 _smoothedPivot;
        private Vector3 _pivotVelocity;
        private float _currentDistance;

        private readonly RaycastHit[] _hitBuffer = new RaycastHit[8];

        private void Start()
        {
            if (target != null)
            {
                _smoothedPivot = target.position + Vector3.up * heightOffset;
                _yaw = target.eulerAngles.y;
            }
            _currentDistance = Mathf.Clamp(distance, minDistance, maxDistance);

            if (lockCursorOnPlay && !Application.isMobilePlatform)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void LateUpdate()
        {
            if (target == null)
                return;

            HandleCursorToggle();
            HandleRotation();
            UpdateCameraTransform();
        }

        private void HandleCursorToggle()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (lockCursorOnPlay && !Application.isMobilePlatform && mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }
        }

        private void HandleRotation()
        {
            if (inputHandler == null)
                return;

            // Allow rotation via touch virtual look, locked cursor, or right-mouse drag in Editor
            Mouse mouse = Mouse.current;
            bool canLook = inputHandler.HasVirtualLookInput
                || Cursor.lockState == CursorLockMode.Locked
                || (mouse != null && mouse.rightButton.isPressed);

            if (!canLook)
                return;

            Vector2 look = inputHandler.LookInput;
            _yaw += look.x * sensitivityX;
            _pitch -= look.y * sensitivityY;
            _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);
        }

        private void UpdateCameraTransform()
        {
            Vector3 targetPivot = target.position + Vector3.up * heightOffset;
            _smoothedPivot = Vector3.SmoothDamp(_smoothedPivot, targetPivot, ref _pivotVelocity, followSmoothTime);

            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 desiredOffset = rotation * new Vector3(0f, 0f, -Mathf.Clamp(distance, minDistance, maxDistance));
            Vector3 direction = desiredOffset.normalized;
            float targetDist = desiredOffset.magnitude;

            float resolvedDist = ResolveCollision(_smoothedPivot, direction, targetDist);
            _currentDistance = Mathf.Lerp(_currentDistance, resolvedDist, 1f - Mathf.Exp(-18f * Time.deltaTime));

            transform.position = _smoothedPivot + direction * _currentDistance;
            transform.rotation = rotation;
        }

        private float ResolveCollision(Vector3 origin, Vector3 direction, float maxDist)
        {
            int hitCount = Physics.SphereCastNonAlloc(
                origin,
                collisionRadius,
                direction,
                _hitBuffer,
                maxDist,
                collisionLayers,
                QueryTriggerInteraction.Ignore
            );

            float closestDist = maxDist;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _hitBuffer[i];
                if (hit.collider == null)
                    continue;

                // Ignore the player's own CharacterController or child colliders
                if (playerRoot != null && hit.collider.transform.IsChildOf(playerRoot))
                    continue;

                float adjusted = Mathf.Max(minDistance * 0.5f, hit.distance - collisionOffset);
                if (adjusted < closestDist)
                {
                    closestDist = adjusted;
                }
            }

            return closestDist;
        }
    }
}
