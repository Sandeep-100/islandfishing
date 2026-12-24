using UnityEngine;

namespace IslandFishing.Wildlife
{
    /// <summary>
    /// Scuttling beach crab behavior with idle pauses and subtle flee response when the player approaches.
    /// </summary>
    public class BeachCrabBehavior : WildlifeController
    {
        private Terrain _terrain;
        private float _bobPhase;

        public void SetTerrain(Terrain terrain) => _terrain = terrain;

        public override void Initialize(Vector3 homePosition, Transform playerRef)
        {
            base.Initialize(homePosition, playerRef);
            _bobPhase = Random.Range(0f, Mathf.PI * 2f);
            State = WildlifeState.Idle;
            StateTimer = Random.Range(1.0f, 3.5f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            StateTimer -= dt;

            if (DistanceToPlayerSq() < fleeDistance * fleeDistance && State != WildlifeState.Reacting)
            {
                Vector3 away = (transform.position - PlayerRef.position);
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f) away = Vector3.right;
                TargetPosition = HomePosition + (away.normalized * (maxWanderRadius * 0.8f));
                State = WildlifeState.Reacting;
                StateTimer = 1.6f;
            }

            if (State == WildlifeState.Idle)
            {
                if (StateTimer <= 0f)
                {
                    Vector2 off = Random.insideUnitCircle * maxWanderRadius;
                    TargetPosition = HomePosition + new Vector3(off.x, 0f, off.y);
                    State = WildlifeState.Wandering;
                    StateTimer = Random.Range(2.0f, 4.0f);
                }
                return;
            }

            Vector3 flatDelta = new Vector3(TargetPosition.x - transform.position.x, 0f, TargetPosition.z - transform.position.z);
            if (flatDelta.magnitude < 0.25f || StateTimer <= 0f)
            {
                State = WildlifeState.Idle;
                StateTimer = Random.Range(1.5f, 4.0f);
                return;
            }

            float spd = State == WildlifeState.Reacting ? moveSpeed * 1.8f : moveSpeed;
            Vector3 next = transform.position + flatDelta.normalized * spd * dt;
            if (_terrain != null)
            {
                next.y = _terrain.SampleHeight(next) + _terrain.transform.position.y + 0.06f;
            }

            _bobPhase += dt * (spd * 12f);
            next.y += Mathf.Abs(Mathf.Sin(_bobPhase)) * 0.025f;
            transform.position = next;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flatDelta.normalized), 8f * dt);
        }
    }
}
