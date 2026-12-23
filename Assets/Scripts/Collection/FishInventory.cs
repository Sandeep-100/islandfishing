using System;
using System.Collections.Generic;
using IslandFishing.Fishing;

namespace IslandFishing.Collection
{
    public enum FishSortMode
    {
        Newest,
        Heaviest,
        Rarity,
        Species
    }

    /// <summary>
    /// Stores individual fish catch records without merging weights.
    /// </summary>
    [Serializable]
    public class FishInventory
    {
        private readonly List<FishInventoryItem> _items = new List<FishInventoryItem>();

        public event Action OnInventoryChanged;

        public IReadOnlyList<FishInventoryItem> Items => _items;
        public int TotalCount => _items.Count;

        public FishInventoryItem AddCatch(FishData fish, float weightKg)
        {
            if (fish == null)
                return null;

            FishInventoryItem item = new FishInventoryItem(fish.FishName, fish.Rarity, weightKg);
            _items.Add(item);
            OnInventoryChanged?.Invoke();
            return item;
        }

        public FishInventoryItem FindByCatchId(string catchId)
        {
            if (string.IsNullOrEmpty(catchId))
                return null;

            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].catchId == catchId)
                {
                    return _items[i];
                }
            }
            return null;
        }

        public bool RemoveCatch(string catchId)
        {
            if (string.IsNullOrEmpty(catchId))
                return false;

            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].catchId == catchId)
                {
                    _items.RemoveAt(i);
                    OnInventoryChanged?.Invoke();
                    return true;
                }
            }
            return false;
        }

        public int GetCountBySpecies(string speciesName)
        {
            int count = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                if (string.Equals(_items[i].speciesName, speciesName, StringComparison.OrdinalIgnoreCase))
                {
                    count++;
                }
            }
            return count;
        }

        public void LoadRecords(List<FishInventoryItem> records)
        {
            _items.Clear();
            if (records != null)
            {
                _items.AddRange(records);
            }
            OnInventoryChanged?.Invoke();
        }

        public List<FishInventoryItem> GetFilteredAndSorted(
            FishRarity? rarityFilter,
            string speciesFilter,
            FishSortMode sortMode)
        {
            List<FishInventoryItem> result = new List<FishInventoryItem>(_items.Count);

            for (int i = 0; i < _items.Count; i++)
            {
                FishInventoryItem item = _items[i];
                if (rarityFilter.HasValue && item.rarity != rarityFilter.Value)
                    continue;

                if (!string.IsNullOrEmpty(speciesFilter) &&
                    !string.Equals(item.speciesName, speciesFilter, StringComparison.OrdinalIgnoreCase))
                    continue;

                result.Add(item);
            }

            switch (sortMode)
            {
                case FishSortMode.Newest:
                    result.Reverse();
                    break;
                case FishSortMode.Heaviest:
                    result.Sort((a, b) => b.weightKg.CompareTo(a.weightKg));
                    break;
                case FishSortMode.Rarity:
                    result.Sort((a, b) =>
                    {
                        int cmp = ((int)b.rarity).CompareTo((int)a.rarity);
                        return cmp != 0 ? cmp : b.weightKg.CompareTo(a.weightKg);
                    });
                    break;
                case FishSortMode.Species:
                    result.Sort((a, b) =>
                    {
                        int cmp = string.Compare(a.speciesName, b.speciesName, StringComparison.OrdinalIgnoreCase);
                        return cmp != 0 ? cmp : b.weightKg.CompareTo(a.weightKg);
                    });
                    break;
            }

            return result;
        }
    }
}
