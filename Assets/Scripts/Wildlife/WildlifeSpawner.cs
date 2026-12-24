using System.Collections.Generic;
using IslandFishing.Environment;
using UnityEngine;

namespace IslandFishing.Wildlife
{
    /// <summary>
    /// Manages active wildlife pooling, day/night activity transitions, and distance culling for Android.
    /// </summary>
    public class WildlifeSpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DayNightCycle dayNightCycle;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private WildlifeController[] registeredWildlife;

        [Header("Android Distance Culling")]
        [SerializeField] private float maxActiveDistance = 75f;
        [SerializeField] private float cullCheckInterval = 0.5f;

        private float _nextCheckTime;
        private TimePhase _lastPhase = TimePhase.Day;

        private void OnEnable()
        {
            if (dayNightCycle != null)
            {
                dayNightCycle.OnTimeUpdated += HandleTimeUpdated;
                _lastPhase = dayNightCycle.CurrentPhase;
                ApplyTimePhase(_lastPhase);
            }
        }

        private void OnDisable()
        {
            if (dayNightCycle != null)
            {
                dayNightCycle.OnTimeUpdated -= HandleTimeUpdated;
            }
        }

        private void Update()
        {
            if (playerTransform == null || registeredWildlife == null) return;
            if (Time.time < _nextCheckTime) return;
            _nextCheckTime = Time.time + cullCheckInterval;

            float maxDistSq = maxActiveDistance * maxActiveDistance;
            Vector3 pPos = playerTransform.position;

            for (int i = 0; i < registeredWildlife.Length; i++)
            {
                WildlifeController w = registeredWildlife[i];
                if (w == null) continue;
                float distSq = (w.transform.position - pPos).sqrMagnitude;
                w.SetDistanceActive(distSq <= maxDistSq);
            }
        }

        private void HandleTimeUpdated(float hour, TimePhase phase)
        {
            if (phase == _lastPhase) return;
            _lastPhase = phase;
            ApplyTimePhase(phase);
        }

        private void ApplyTimePhase(TimePhase phase)
        {
            if (registeredWildlife == null) return;
            for (int i = 0; i < registeredWildlife.Length; i++)
            {
                if (registeredWildlife[i] != null)
                    registeredWildlife[i].SetTimePhase(phase);
            }
        }
    }
}
