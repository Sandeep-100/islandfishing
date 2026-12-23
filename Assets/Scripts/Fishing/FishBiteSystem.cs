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
        private float _biteSpeedMultiplier = 1f;
        private float _freshwaterAttractionMultiplier = 1f;
        private float _biteWindowBonusSeconds;

        public void SetTimingModifiers(float biteSpeedMultiplier, float freshwaterAttractionMultiplier, float biteWindowBonusSeconds)
        {
            _biteSpeedMultiplier = Mathf.Max(0.5f, biteSpeedMultiplier);
            _freshwaterAttractionMultiplier = Mathf.Max(0.5f, freshwaterAttractionMultiplier);
            _biteWindowBonusSeconds = Mathf.Max(0f, biteWindowBonusSeconds);
        }

        public void StartWaitingForBite(bool isFreshwater = false)
        {
            Cancel();
            _biteRoutine = StartCoroutine(BiteSequenceRoutine(isFreshwater));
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

        private IEnumerator BiteSequenceRoutine(bool isFreshwater)
        {
            IsWaiting = true;
            IsBiteActive = false;

            float speedFactor = _biteSpeedMultiplier * (isFreshwater ? _freshwaterAttractionMultiplier : 1f);
            float waitDuration = UnityEngine.Random.Range(minWaitSeconds, Mathf.Max(minWaitSeconds, maxWaitSeconds)) / Mathf.Max(0.5f, speedFactor);
            yield return new WaitForSeconds(Mathf.Max(0.5f, waitDuration));

            IsWaiting = false;
            IsBiteActive = true;
            OnFishBite?.Invoke();

            yield return new WaitForSeconds(biteWindowSeconds + _biteWindowBonusSeconds);

            if (IsBiteActive)
            {
                IsBiteActive = false;
                _biteRoutine = null;
                OnBiteMissed?.Invoke();
            }
        }
    }
}
