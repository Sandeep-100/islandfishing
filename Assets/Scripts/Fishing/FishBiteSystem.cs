using System;
using System.Collections;
using UnityEngine;

namespace IslandFishing.Fishing
{
    /// <summary>
    /// Handles random bite wait timing and the active bite reaction window.
    /// </summary>
    public class FishBiteSystem : MonoBehaviour
    {
        [Header("Timing (Seconds)")]
        [SerializeField] private float minWaitSeconds = 2.0f;
        [SerializeField] private float maxWaitSeconds = 5.0f;
        [SerializeField] private float biteWindowSeconds = 3.0f;

        public event Action OnFishBite;
        public event Action OnBiteMissed;

        public bool IsWaiting { get; private set; }
        public bool IsBiteActive { get; private set; }

        private Coroutine _biteRoutine;

        public void StartWaitingForBite()
        {
            Cancel();
            _biteRoutine = StartCoroutine(BiteSequenceRoutine());
        }

        public void Cancel()
        {
            if (_biteRoutine != null)
            {
                StopCoroutine(_biteRoutine);
                _biteRoutine = null;
            }

            IsWaiting = false;
            IsBiteActive = false;
        }

        private IEnumerator BiteSequenceRoutine()
        {
            IsWaiting = true;
            IsBiteActive = false;

            float waitDuration = UnityEngine.Random.Range(minWaitSeconds, Mathf.Max(minWaitSeconds, maxWaitSeconds));
            yield return new WaitForSeconds(waitDuration);

            IsWaiting = false;
            IsBiteActive = true;
            OnFishBite?.Invoke();

            yield return new WaitForSeconds(biteWindowSeconds);

            if (IsBiteActive)
            {
                IsBiteActive = false;
                _biteRoutine = null;
                OnBiteMissed?.Invoke();
            }
        }
    }
}
