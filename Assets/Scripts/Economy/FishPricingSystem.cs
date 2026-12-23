using IslandFishing.Collection;
using IslandFishing.Fishing;
using UnityEngine;

namespace IslandFishing.Economy
{
    /// <summary>
    /// Computes individual fish selling prices from FishData base value, weight, and rarity multipliers.
    /// </summary>
    public class FishPricingSystem : MonoBehaviour
    {
        [Header("Rarity Multipliers")]
        [SerializeField] private float commonMultiplier = 1.0f;
        [SerializeField] private float uncommonMultiplier = 1.35f;
        [SerializeField] private float rareMultiplier = 1.85f;

        [Header("Weight Scaling")]
        [Range(0f, 1.5f)]
        [SerializeField] private float weightScaleFactor = 0.5f;
        [Min(1)]
        [SerializeField] private int minimumPrice = 1;

        public int CalculatePrice(FishInventoryItem item, FishData fishData)
        {
            if (item == null || fishData == null)
                return 0;

            float avgWeight = (fishData.MinWeightKg + fishData.MaxWeightKg) * 0.5f;
            float normalizedDiff = avgWeight > 0.01f ? (item.weightKg - avgWeight) / avgWeight : 0f;
            float weightFactor = Mathf.Max(0.5f, 1f + normalizedDiff * weightScaleFactor);

            float rarityMultiplier = GetRarityMultiplier(item.rarity);
            int price = Mathf.RoundToInt(fishData.BaseSellingValue * weightFactor * rarityMultiplier);
            return Mathf.Max(minimumPrice, price);
        }

        public float GetRarityMultiplier(FishRarity rarity)
        {
            switch (rarity)
            {
                case FishRarity.Uncommon:
                    return uncommonMultiplier;
                case FishRarity.Rare:
                    return rareMultiplier;
                default:
                    return commonMultiplier;
            }
        }
    }
}
