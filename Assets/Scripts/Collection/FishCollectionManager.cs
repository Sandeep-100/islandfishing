using System;
using System.Collections.Generic;
using System.IO;
using IslandFishing.Fishing;
using UnityEngine;

namespace IslandFishing.Collection
{
    [Serializable]
    public class FishDiscoveryRecord
    {
        public string speciesName;
        public bool isDiscovered;
        public int totalCaught;
        public float highestWeightKg;
    }

    [Serializable]
    internal class CollectionSaveData
    {
        public List<FishInventoryItem> inventoryItems = new List<FishInventoryItem>();
        public List<FishDiscoveryRecord> discoveryRecords = new List<FishDiscoveryRecord>();
    }

    /// <summary>
    /// Manages fish inventory, encyclopedia discovery statistics, and lightweight JSON save/load persistence.
    /// </summary>
    public class FishCollectionManager : MonoBehaviour
    {
        [Header("Species Registry")]
        [SerializeField] private FishData[] allSpecies;

        private const string SaveFileName = "islandfishing_collection.json";

        private readonly FishInventory _inventory = new FishInventory();
        private readonly Dictionary<string, FishDiscoveryRecord> _discoveryMap = new Dictionary<string, FishDiscoveryRecord>(StringComparer.OrdinalIgnoreCase);

        public event Action OnCollectionUpdated;

        public FishInventory Inventory => _inventory;
        public IReadOnlyList<FishData> AllSpecies => allSpecies;

        private string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        private void Awake()
        {
            InitializeDiscoveryMap();
            LoadCollection();
        }

        public void RegisterCatch(FishCatchResult result, bool keepInInventory)
        {
            if (result.Fish == null)
                return;

            string key = result.Fish.FishName;
            if (!_discoveryMap.TryGetValue(key, out FishDiscoveryRecord record))
            {
                record = new FishDiscoveryRecord { speciesName = key };
                _discoveryMap[key] = record;
            }

            record.isDiscovered = true;
            record.totalCaught++;
            if (result.WeightKg > record.highestWeightKg)
            {
                record.highestWeightKg = result.WeightKg;
            }

            if (keepInInventory)
            {
                _inventory.AddCatch(result.Fish, result.WeightKg);
            }

            SaveCollection();
            OnCollectionUpdated?.Invoke();
        }

        public bool RemoveFromInventory(string catchId)
        {
            bool removed = _inventory.RemoveCatch(catchId);
            if (removed)
            {
                SaveCollection();
                OnCollectionUpdated?.Invoke();
            }
            return removed;
        }

        public FishDiscoveryRecord GetDiscoveryRecord(string speciesName)
        {
            if (string.IsNullOrEmpty(speciesName))
                return null;

            _discoveryMap.TryGetValue(speciesName, out FishDiscoveryRecord record);
            return record;
        }

        public int GetDiscoveredSpeciesCount()
        {
            int count = 0;
            if (allSpecies == null)
                return 0;

            for (int i = 0; i < allSpecies.Length; i++)
            {
                FishData fish = allSpecies[i];
                if (fish != null && _discoveryMap.TryGetValue(fish.FishName, out FishDiscoveryRecord rec) && rec.isDiscovered)
                {
                    count++;
                }
            }
            return count;
        }

        public FishData FindSpeciesData(string speciesName)
        {
            if (allSpecies == null || string.IsNullOrEmpty(speciesName))
                return null;

            for (int i = 0; i < allSpecies.Length; i++)
            {
                if (allSpecies[i] != null && string.Equals(allSpecies[i].FishName, speciesName, StringComparison.OrdinalIgnoreCase))
                {
                    return allSpecies[i];
                }
            }
            return null;
        }

        public void SaveCollection()
        {
            try
            {
                CollectionSaveData data = new CollectionSaveData();
                data.inventoryItems.AddRange(_inventory.Items);
                foreach (FishDiscoveryRecord rec in _discoveryMap.Values)
                {
                    data.discoveryRecords.Add(rec);
                }

                string json = JsonUtility.ToJson(data, prettyPrint: false);
                File.WriteAllText(SaveFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FishCollectionManager] Failed to save collection: {ex.Message}");
            }
        }

        public void LoadCollection()
        {
            if (!File.Exists(SaveFilePath))
                return;

            try
            {
                string json = File.ReadAllText(SaveFilePath);
                CollectionSaveData data = JsonUtility.FromJson<CollectionSaveData>(json);
                if (data == null)
                    return;

                _inventory.LoadRecords(data.inventoryItems);

                if (data.discoveryRecords != null)
                {
                    foreach (FishDiscoveryRecord rec in data.discoveryRecords)
                    {
                        if (!string.IsNullOrEmpty(rec.speciesName))
                        {
                            _discoveryMap[rec.speciesName] = rec;
                        }
                    }
                }

                OnCollectionUpdated?.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FishCollectionManager] Failed to load collection: {ex.Message}");
            }
        }

        private void InitializeDiscoveryMap()
        {
            _discoveryMap.Clear();
            if (allSpecies == null)
                return;

            for (int i = 0; i < allSpecies.Length; i++)
            {
                FishData fish = allSpecies[i];
                if (fish != null && !_discoveryMap.ContainsKey(fish.FishName))
                {
                    _discoveryMap[fish.FishName] = new FishDiscoveryRecord
                    {
                        speciesName = fish.FishName,
                        isDiscovered = false,
                        totalCaught = 0,
                        highestWeightKg = 0f
                    };
                }
            }
        }
    }
}
