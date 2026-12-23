using System;
using UnityEngine;

namespace IslandFishing.Fishing
{
    /// <summary>
    /// Detects nearby fishable water bodies, validates player footing, and verifies unobstructed
    /// casting space in front of the player.
    /// </summary>
    public class WaterDetectionSystem : MonoBehaviour
    {
        [Header("Detection Settings")]
        [SerializeField] private float waterDetectionRadius = 7.5f;
        [SerializeField] private float checkInterval = 0.1f;
        [SerializeField] private LayerMask waterLayerMask = 1 << 4; // Unity built-in Water layer
        [SerializeField] private LayerMask obstacleLayers = ~(1 << 4);

        [Header("Surface & Slope Validation")]
        [SerializeField] private float maxStandingSlopeAngle = 40f;
        [SerializeField] private float groundCheckDistance = 1.35f;

        [Header("Casting Validation")]
        [SerializeField] private float minCastDistance = 2.5f;
        [SerializeField] private float maxCastDistance = 7.0f;
        [SerializeField] private int castDistanceSamples = 3;

        public bool CanFish { get; private set; }
        public WaterBody CurrentWaterBody { get; private set; }
        public Vector3 ValidCastPoint { get; private set; }

        public event Action<bool> OnFishingEligibilityChanged;

        private CharacterController _characterController;
        private readonly Collider[] _waterOverlapBuffer = new Collider[8];
        private readonly RaycastHit[] _rayBuffer = new RaycastHit[8];
        private float _nextCheckTime;
        private float _baseMaxCastDistance;

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            _baseMaxCastDistance = maxCastDistance;
        }

        public void SetCastDistanceBonus(float bonusMeters)
        {
            if (_baseMaxCastDistance <= 0f)
                _baseMaxCastDistance = maxCastDistance;

            maxCastDistance = Mathf.Max(minCastDistance + 0.5f, _baseMaxCastDistance + Mathf.Max(0f, bonusMeters));
        }

        private void Update()
        {
            if (Time.time < _nextCheckTime)
                return;

            _nextCheckTime = Time.time + checkInterval;
            EvaluateEligibility();
        }

        /// <summary>
        /// Immediately evaluates whether the player can fish from their current position and facing.
        /// </summary>
        public bool EvaluateEligibility()
        {
            bool previousCanFish = CanFish;
            WaterBody foundWater = null;
            Vector3 foundCastPoint = Vector3.zero;
            bool eligible = false;

            if (IsStandingOnAccessibleSurface())
            {
                int hitCount = Physics.OverlapSphereNonAlloc(
                    transform.position,
                    waterDetectionRadius,
                    _waterOverlapBuffer,
                    waterLayerMask,
                    QueryTriggerInteraction.Collide
                );

                for (int i = 0; i < hitCount; i++)
                {
                    Collider col = _waterOverlapBuffer[i];
                    if (col == null)
                        continue;

                    WaterBody wb = col.GetComponentInParent<WaterBody>();
                    if (wb == null || !wb.IsFishable)
                        continue;

                    if (TryFindValidCastPoint(wb, out Vector3 candidatePoint))
                    {
                        foundWater = wb;
                        foundCastPoint = candidatePoint;
                        eligible = true;
                        break;
                    }
                }
            }

            CanFish = eligible;
            CurrentWaterBody = foundWater;
            ValidCastPoint = foundCastPoint;

            if (CanFish != previousCanFish)
            {
                OnFishingEligibilityChanged?.Invoke(CanFish);
            }

            return CanFish;
        }

        public bool TryGetCastPoint(out Vector3 castPoint)
        {
            if (CurrentWaterBody != null && TryFindValidCastPoint(CurrentWaterBody, out Vector3 point))
            {
                ValidCastPoint = point;
                castPoint = point;
                return true;
            }

            castPoint = ValidCastPoint;
            return CanFish;
        }

        private bool IsStandingOnAccessibleSurface()
        {
            if (_characterController != null && !_characterController.isGrounded)
                return false;

            Vector3 origin = transform.position + Vector3.up * 0.5f;
            int hits = Physics.RaycastNonAlloc(origin, Vector3.down, _rayBuffer, groundCheckDistance, obstacleLayers, QueryTriggerInteraction.Ignore);

            float closestDist = float.MaxValue;
            RaycastHit validGround = default;
            bool foundGround = false;

            for (int i = 0; i < hits; i++)
            {
                RaycastHit hit = _rayBuffer[i];
                if (hit.collider == null || hit.collider.transform.IsChildOf(transform))
                    continue;

                if (hit.distance < closestDist)
                {
                    closestDist = hit.distance;
                    validGround = hit;
                    foundGround = true;
                }
            }

            if (!foundGround)
                return false;

            float slope = Vector3.Angle(validGround.normal, Vector3.up);
            return slope <= maxStandingSlopeAngle;
        }

        private bool TryFindValidCastPoint(WaterBody waterBody, out Vector3 castPoint)
        {
            castPoint = Vector3.zero;
            Vector3 forward = transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f)
            {
                forward = Vector3.forward;
            }
            forward.Normalize();

            Vector3 eyePos = transform.position + Vector3.up * 1.4f;
            float waterY = waterBody.SurfaceY;

            // Sample from preferred mid/far distance down to minCastDistance
            int steps = Mathf.Max(1, castDistanceSamples);
            for (int s = steps - 1; s >= 0; s--)
            {
                float t = steps == 1 ? 0.5f : (float)s / (steps - 1);
                float dist = Mathf.Lerp(minCastDistance, maxCastDistance, t);
                Vector3 candidate = new Vector3(
                    transform.position.x + forward.x * dist,
                    waterY,
                    transform.position.z + forward.z * dist
                );

                if (IsCastPointValid(eyePos, candidate, waterBody))
                {
                    castPoint = candidate;
                    return true;
                }
            }

            return false;
        }

        private bool IsCastPointValid(Vector3 eyePos, Vector3 candidate, WaterBody waterBody)
        {
            // 1. Confirm candidate point is inside/over the target WaterBody collider
            Vector3 probeOrigin = new Vector3(candidate.x, waterBody.SurfaceY + 1.5f, candidate.z);
            if (!Physics.Raycast(probeOrigin, Vector3.down, out RaycastHit waterHit, 3.0f, waterLayerMask, QueryTriggerInteraction.Collide))
                return false;

            if (waterHit.collider != waterBody.WaterCollider)
                return false;

            // 2. Ensure line-of-sight from player to cast point is not blocked by terrain or rocks
            Vector3 aimTarget = candidate + Vector3.up * 0.15f;
            Vector3 toTarget = aimTarget - eyePos;
            float rayDist = toTarget.magnitude;
            if (rayDist > 0.1f)
            {
                int blockHits = Physics.RaycastNonAlloc(eyePos, toTarget / rayDist, _rayBuffer, rayDist - 0.1f, obstacleLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < blockHits; i++)
                {
                    if (_rayBuffer[i].collider != null && !_rayBuffer[i].collider.transform.IsChildOf(transform))
                    {
                        return false;
                    }
                }
            }

            // 3. Ensure there is sufficient water depth (not dry sand/ground above water surface)
            Vector3 depthProbeOrigin = new Vector3(candidate.x, waterBody.SurfaceY + 0.05f, candidate.z);
            int groundHits = Physics.RaycastNonAlloc(depthProbeOrigin, Vector3.down, _rayBuffer, 10f, obstacleLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < groundHits; i++)
            {
                RaycastHit hit = _rayBuffer[i];
                if (hit.collider == null || hit.collider.transform.IsChildOf(transform))
                    continue;

                float depth = waterBody.SurfaceY - hit.point.y;
                if (depth < waterBody.MinCastDepth)
                {
                    return false;
                }
                break;
            }

            return true;
        }
    }
}
