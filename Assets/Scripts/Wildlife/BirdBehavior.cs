using UnityEngine;

namespace IslandFishing.Wildlife
{
    /// <summary>
    /// Handles soaring ocean gulls and perching tropical songbirds with lightweight wing-flap animation.
    /// </summary>
    public class BirdBehavior : WildlifeController
    {
        [Header("Bird Settings")]
        [SerializeField] private bool isOceanSoarer;
        [SerializeField] private Transform leftWing;
        [SerializeField] private Transform rightWing;
        [SerializeField] private float flapSpeed = 9.0f;
        [SerializeField] private float flapAngle = 32f;
        [SerializeField] private float flightAltitudeMin = 5.5f;
        [SerializeField] private float flightAltitudeMax = 11.0f;

        private bool _isFlying;
        private float _orbitAngle;
        private float _orbitRadius;
        private float _flapPhase;

        public override void Initialize(Vector3 homePosition, Transform playerRef)
        {
            base.Initialize(homePosition, playerRef);
            _flapPhase = Random.Range(0f, Mathf.PI * 2f);
            _orbitAngle = Random.Range(0f, Mathf.PI * 2f);
            _orbitRadius = Random.Range(maxWanderRadius * 0.45f, maxWanderRadius);
            _isFlying = isOceanSoarer || Random.value > 0.45f;
            if (!_isFlying)
            {
                State = WildlifeState.Idle;
                StateTimer = Random.Range(3f, 8f);
            }
            else
            {
                PickNextFlightTarget();
                State = WildlifeState.Wandering;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (isOceanSoarer)
            {
                UpdateSoaring(dt);
            }
            else
            {
                UpdateSongbird(dt);
            }

            AnimateWings(dt);
        }

        private void UpdateSoaring(float dt)
        {
            _isFlying = true;
            _orbitAngle += (moveSpeed / Mathf.Max(2f, _orbitRadius)) * dt;
            float y = HomePosition.y + Mathf.Sin(_orbitAngle * 1.3f + _flapPhase) * 1.2f;
            Vector3 nextPos = new Vector3(
                HomePosition.x + Mathf.Cos(_orbitAngle) * _orbitRadius,
                y,
                HomePosition.z + Mathf.Sin(_orbitAngle) * _orbitRadius
            );

            Vector3 dir = nextPos - transform.position;
            if (dir.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized), 4f * dt);
            }
            transform.position = nextPos;
        }

        private void UpdateSongbird(float dt)
        {
            StateTimer -= dt;

            if (!_isFlying)
            {
                // Perched idle; take off if player comes close or timer expires
                if (DistanceToPlayerSq() < fleeDistance * fleeDistance || StateTimer <= 0f)
                {
                    _isFlying = true;
                    State = WildlifeState.Wandering;
                    PickNextFlightTarget();
                }
                return;
            }

            Vector3 toTarget = TargetPosition - transform.position;
            float dist = toTarget.magnitude;
            if (dist < 0.45f)
            {
                if (Random.value < 0.45f)
                {
                    // Brief perch
                    _isFlying = false;
                    State = WildlifeState.Idle;
                    StateTimer = Random.Range(2.5f, 6.5f);
                }
                else
                {
                    PickNextFlightTarget();
                }
                return;
            }

            Vector3 dir = toTarget / dist;
            transform.position += dir * moveSpeed * dt;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 5f * dt);
        }

        private void PickNextFlightTarget()
        {
            float a = Random.Range(0f, Mathf.PI * 2f);
            float r = Random.Range(maxWanderRadius * 0.35f, maxWanderRadius);
            float y = Random.Range(flightAltitudeMin, flightAltitudeMax);
            TargetPosition = new Vector3(HomePosition.x + Mathf.Cos(a) * r, y, HomePosition.z + Mathf.Sin(a) * r);
        }

        private void AnimateWings(float dt)
        {
            if (leftWing == null || rightWing == null) return;
            _flapPhase += dt * (_isFlying ? flapSpeed : 1.2f);
            float angle = _isFlying
                ? Mathf.Sin(_flapPhase) * (isOceanSoarer ? flapAngle * 0.45f : flapAngle)
                : -12f;

            leftWing.localRotation = Quaternion.Euler(0f, 0f, angle);
            rightWing.localRotation = Quaternion.Euler(0f, 0f, -angle);
        }
    }
}
