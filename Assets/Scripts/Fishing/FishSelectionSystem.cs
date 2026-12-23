using System.Collections.Generic;
using UnityEngine;

namespace IslandFishing.Fishing
{
    /// <summary>
    /// Selects a fish species from a WaterBody's configured pool using weighted probabilities.
    /// </summary>
    public class FishSelectionSystem : MonoBehaviour
    {
        [Header("Fallback Fish Pool")]
        [SerializeField] private FishData[] defaultFishPool;

        private float _uncommonWeightMultiplier = 1f;
        private float _rareWeightMultiplier = 1f;

        public void SetRarityModifiers(float uncommonMultiplier, float rareMultiplier)
        {
            _uncommonWeightMultiplier = Mathf.Max(0.1f, uncommonMultiplier);
            _rareWeightMultiplier = Mathf.Max(0.1f, rareMultiplier);
        }

        private float GetEffectiveSpawnWeight(FishData fish)
        {
            float baseWeight = Mathf.Max(0.01f, fish.SpawnWeight);
            switch (fish.Rarity)
            {
                case FishRarity.Uncommon:
                    return baseWeight * _uncommonWeightMultiplier;
                case FishRarity.Rare:
                    return baseWeight * _rareWeightMultiplier;
                default:
                    return baseWeight;
            }
        }

        public FishData SelectFishForWater(WaterBody waterBody)
        {
            IReadOnlyList<FishData> pool = waterBody != null && waterBody.AvailableFish != null && waterBody.AvailableFish.Count > 0
                ? waterBody.AvailableFish
                : defaultFishPool;

            if (pool == null || pool.Count == 0)
                return null;

            float totalWeight = 0f;
            for (int i = 0; i < pool.Count; i++)
            {
                if (pool[i] != null)
                {
                    totalWeight += GetEffectiveSpawnWeight(pool[i]);
                }
            }

            if (totalWeight <= 0f)
                return null;

            float roll = Random.Range(0f, totalWeight);
            float cumulative = 0f;

            for (int i = 0; i < pool.Count; i++)
            {
                FishData candidate = pool[i];
                if (candidate == null)
                    continue;

                cumulative += GetEffectiveSpawnWeight(candidate);
                if (roll <= cumulative)
                {
                    return candidate;
                }
            }

            return pool[pool.Count - 1];
        }

        public FishCatchResult CreateCatchResult(FishData fish)
        {
            if (fish == null)
                return default;

            float weight = Random.Range(fish.MinWeightKg, Mathf.Max(fish.MinWeightKg, fish.MaxWeightKg));
            return new FishCatchResult(fish, weight);
        }
    }
}
