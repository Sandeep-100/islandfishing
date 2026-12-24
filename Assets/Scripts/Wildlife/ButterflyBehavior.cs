using UnityEngine;

namespace IslandFishing.Wildlife
{
    /// <summary>
    /// Handles fluttering butterflies around flowers and darting dragonflies near ponds.
    /// </summary>
    public class ButterflyBehavior : WildlifeController
    {
        [Header("Flutter Settings")]
        [SerializeField] private Transform leftWing;
        [SerializeField] private Transform rightWing;
        [SerializeField] private float flapSpeed = 16f;
        [SerializeField] private float bobAmplitude = 0.25f;
        [SerializeField] private float bobFrequency = 3.2f;
        [SerializeField] private float restProbability = 0.35f;

        private float _phase;
        private bool _isResting;

        public override void Initialize(Vector3 homePosition, Transform playerRef)
        {
            base.Initialize(homePosition, playerRef);
            _phase = Random.Range(0f, Mathf.PI * 2f);
            PickNextTarget();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _phase += dt;
            StateTimer -= dt;

            if (_isResting)
            {
                if (StateTimer <= 0f || DistanceToPlayerSq() < fleeDistance * fleeDistance)
                {
                    _isResting = false;
                    PickNextTarget();
                }
                AnimateWings(isResting: true);
                return;
            }

            Vector3 toTarget = TargetPosition - transform.position;
            if (toTarget.magnitude < 0.35f || StateTimer <= 0f)
            {
                if (Random.value < restProbability)
                {
                    _isResting = true;
                    StateTimer = Random.Range(1.4f, 3.8f);
                }
                else
                {
                    PickNextTarget();
                }
                return;
            }

            Vector3 dir = toTarget.normalized;
            float bob = Mathf.Sin(_phase * bobFrequency) * bobAmplitude;
            transform.position += (dir * moveSpeed + Vector3.up * bob) * dt;

            Vector3 flatDir = new Vector3(dir.x, 0f, dir.z);
            if (flatDir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flatDir), 6f * dt);
            }

            AnimateWings(isResting: false);
        }

        private void PickNextTarget()
        {
            Vector2 offset = Random.insideUnitCircle * maxWanderRadius;
            float yOffset = Random.Range(0.25f, 1.5f);
            TargetPosition = HomePosition + new Vector3(offset.x, yOffset, offset.y);
            StateTimer = Random.Range(2.5f, 5.5f);
        }

        private void AnimateWings(bool isResting)
        {
            if (leftWing == null || rightWing == null) return;
            float angle = isResting
                ? 18f + Mathf.Sin(_phase * 2.2f) * 8f
                : Mathf.Sin(_phase * flapSpeed) * 58f;

            leftWing.localRotation = Quaternion.Euler(0f, 0f, angle);
            rightWing.localRotation = Quaternion.Euler(0f, 0f, -angle);
        }
    }
}
