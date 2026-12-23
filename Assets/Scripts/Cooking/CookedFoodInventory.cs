using System;
using System.Collections.Generic;
using IslandFishing.Fishing;

namespace IslandFishing.Cooking
{
    [Serializable]
    public class CookedFoodItem
    {
        public string foodId;
        public string sourceSpeciesName;
        public string cookedName;
        public FishRarity rarity;
        public float weightKg;
        public float staminaRestoreAmount;
        public string cookedTimestamp;

        public CookedFoodItem(string sourceSpeciesName, string cookedName, FishRarity rarity, float weightKg, float staminaRestoreAmount)
        {
            foodId = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
            this.sourceSpeciesName = sourceSpeciesName;
            this.cookedName = cookedName;
            this.rarity = rarity;
            this.weightKg = weightKg;
            this.staminaRestoreAmount = staminaRestoreAmount;
            cookedTimestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        }
    }

    /// <summary>
    /// Stores individual cooked fish food items with persistence export/load support.
    /// </summary>
    public class CookedFoodInventory
    {
        private readonly List<CookedFoodItem> _items = new List<CookedFoodItem>();

        public event Action OnChanged;

        public IReadOnlyList<CookedFoodItem> Items => _items;
        public int TotalCount => _items.Count;

        public CookedFoodItem AddCookedFood(string sourceSpeciesName, string cookedName, FishRarity rarity, float weightKg, float staminaRestore)
        {
            CookedFoodItem item = new CookedFoodItem(sourceSpeciesName, cookedName, rarity, weightKg, staminaRestore);
            _items.Add(item);
            OnChanged?.Invoke();
            return item;
        }

        public CookedFoodItem FindById(string foodId)
        {
            if (string.IsNullOrEmpty(foodId))
                return null;

            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].foodId == foodId)
                    return _items[i];
            }
            return null;
        }

        public bool RemoveById(string foodId)
        {
            if (string.IsNullOrEmpty(foodId))
                return false;

            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].foodId == foodId)
                {
                    _items.RemoveAt(i);
                    OnChanged?.Invoke();
                    return true;
                }
            }
            return false;
        }

        public int GetCountByName(string cookedName)
        {
            int count = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                if (string.Equals(_items[i].cookedName, cookedName, StringComparison.OrdinalIgnoreCase))
                    count++;
            }
            return count;
        }

        public void LoadRecords(List<CookedFoodItem> records)
        {
            _items.Clear();
            if (records != null)
            {
                _items.AddRange(records);
            }
            OnChanged?.Invoke();
        }

        public List<CookedFoodItem> ExportRecords()
        {
            return new List<CookedFoodItem>(_items);
        }
    }
}
