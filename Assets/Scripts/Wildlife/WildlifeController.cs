using IslandFishing.Environment;
using UnityEngine;

namespace IslandFishing.Wildlife
{
    public enum WildlifeState
    {
        Idle,
        Wandering,
        Reacting,
        Returning
    }

    /// <summary>
    /// Base lightweight behavior controller for ambient island wildlife (zero NavMesh, zero physics).
    /// </summary>
    public abstract class WildlifeController : MonoBehaviour
    {
        [Header("Base Behavior")]
        [SerializeField] protected float moveSpeed = 1.8f;
        [SerializeField] protected float maxWanderRadius = 8.0f;
        [SerializeField] protected float fleeDistance = 4.0f;
        [SerializeField] protected bool activeInDay = true;
        [SerializeField] protected bool activeAtNight = true;

        protected Transform PlayerRef;
        protected Vector3 HomePosition;
        protected WildlifeState State = WildlifeState.Idle;
        protected float StateTimer;
        protected Vector3 TargetPosition;

        private bool _allowedByTime = true;
        private bool _allowedByDistance = true;

        public virtual void Initialize(Vector3 homePosition, Transform playerRef)
        {
            HomePosition = homePosition;
            PlayerRef = playerRef;
            transform.position = homePosition;
            TargetPosition = homePosition;
            StateTimer = Random.Range(0.5f, 3.0f);
        }

        public void SetTimePhase(TimePhase phase)
        {
            bool isNight = phase == TimePhase.Night;
            _allowedByTime = isNight ? activeAtNight : activeInDay;
            ApplyVisibility();
        }

        public void SetDistanceActive(bool inRange)
        {
            if (_allowedByDistance == inRange) return;
            _allowedByDistance = inRange;
            ApplyVisibility();
        }

        protected virtual void ApplyVisibility()
        {
            gameObject.SetActive(_allowedByTime && _allowedByDistance);
        }

        protected float DistanceToPlayerSq()
        {
            if (PlayerRef == null) return float.MaxValue;
            return (PlayerRef.position - transform.position).sqrMagnitude;
        }
    }
}
