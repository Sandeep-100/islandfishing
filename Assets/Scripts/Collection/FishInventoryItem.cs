using System;
using IslandFishing.Fishing;

namespace IslandFishing.Collection
{
    /// <summary>
    /// Represents a single caught fish stored in the player's inventory.
    /// </summary>
    [Serializable]
    public class FishInventoryItem
    {
        public string catchId;
        public string speciesName;
        public FishRarity rarity;
        public float weightKg;
        public string caughtTimestamp;

        public FishInventoryItem(string speciesName, FishRarity rarity, float weightKg)
        {
            catchId = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
            this.speciesName = speciesName;
            this.rarity = rarity;
            this.weightKg = weightKg;
            caughtTimestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        }
    }
}
