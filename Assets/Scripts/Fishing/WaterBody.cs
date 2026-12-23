using System.Collections.Generic;
using UnityEngine;

namespace IslandFishing.Fishing
{
    public enum WaterType
    {
        Ocean,
        Pond,
        Lake,
        River
    }

    /// <summary>
    /// Identifies a water body and configures whether it is eligible for fishing.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class WaterBody : MonoBehaviour
    {
        [Header("Water Configuration")]
        [SerializeField] private WaterType waterType = WaterType.Ocean;
        [SerializeField] private string displayName = "Water";
        [SerializeField] private bool isFishable = true;
        [SerializeField] private float minCastDepth = 0.20f;
        [SerializeField] private FishData[] availableFish;

        private Collider _collider;

        public WaterType Type => waterType;
        public string DisplayName => displayName;
        public bool IsFishable => isFishable;
        public float MinCastDepth => minCastDepth;
        public IReadOnlyList<FishData> AvailableFish => availableFish;
        public float SurfaceY => transform.position.y;
        public Collider WaterCollider => _collider != null ? _collider : (_collider = GetComponent<Collider>());

        private void Reset()
        {
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }
    }
}
