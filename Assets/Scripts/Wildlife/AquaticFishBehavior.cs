using UnityEngine;

namespace IslandFishing.Wildlife
{
    /// <summary>
    /// Decorative ambient underwater fish (completely separate from the fishing catch system).
    /// Supports ponds, shallow coastal water, and deeper offshore water with subtle swimming motion.
    /// </summary>
    public class AquaticFishBehavior : WildlifeController
    {
        [Header("Swim Settings")]
        [SerializeField] private float minDepthY = 3.4f;
        [SerializeField] private float maxDepthY = 3.9f;
        [SerializeField] private float wiggleSpeed = 7.5f;
        [SerializeField] private float wiggleAngle = 11f;
        [SerializeField] private float turnSpeed = 3.8f;

        private float _wigglePhase;
        private float _currentSpeed;

        public override void Initialize(Vector3 homePosition, Transform playerRef)
        {
            base.Initialize(homePosition, playerRef);
            _wigglePhase = Random.Range(0f, Mathf.PI * 2f);
            _currentSpeed = moveSpeed * Random.Range(0.75f, 1.25f);
            PickNextSwimTarget();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _wigglePhase += dt * (_currentSpeed / Mathf.Max(0.4f, moveSpeed)) * wiggleSpeed;

            // Subtle dart away if player gets close to the shoreline edge
            if (DistanceToPlayerSq() < fleeDistance * fleeDistance && State != WildlifeState.Reacting)
            {
                Vector3 away = transform.position - PlayerRef.position;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
                Vector3 candidate = transform.position + away.normalized * (maxWanderRadius * 0.6f);
                Vector3 clamped = Vector3.ClampMagnitude(new Vector3(candidate.x - HomePosition.x, 0f, candidate.z - HomePosition.z), maxWanderRadius);
                TargetPosition = new Vector3(HomePosition.x + clamped.x, Random.Range(minDepthY, maxDepthY), HomePosition.z + clamped.z);
                State = WildlifeState.Reacting;
                _currentSpeed = moveSpeed * 1.9f;
            }

            Vector3 toTarget = TargetPosition - transform.position;
            if (toTarget.magnitude < 0.65f)
            {
                State = WildlifeState.Wandering;
                _currentSpeed = moveSpeed * Random.Range(0.75f, 1.2f);
                PickNextSwimTarget();
                return;
            }

            Vector3 dir = toTarget.normalized;
            transform.position += dir * _currentSpeed * dt;

            Quaternion look = Quaternion.LookRotation(dir, Vector3.up);
            float wiggle = Mathf.Sin(_wigglePhase) * wiggleAngle;
            transform.rotation = Quaternion.Slerp(transform.rotation, look * Quaternion.Euler(0f, wiggle, 0f), turnSpeed * dt);
        }

        private void PickNextSwimTarget()
        {
            Vector2 off = Random.insideUnitCircle * maxWanderRadius;
            TargetPosition = new Vector3(HomePosition.x + off.x, Random.Range(minDepthY, maxDepthY), HomePosition.z + off.y);
        }
    }
}
