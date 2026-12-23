using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using IslandFishing.Collection;
using UnityEngine;

namespace IslandFishing.Cooking
{
    [Serializable]
    internal class CookingSaveData
    {
        public List<CookedFoodItem> cookedItems = new List<CookedFoodItem>();
        public int totalMealsCooked;
        public int totalMealsEaten;
    }

    /// <summary>
    /// Coordinates cooking raw fish from FishCollectionManager into CookedFoodInventory,
    /// consuming cooked food (with a clean hook for future stamina), and local JSON persistence.
    /// </summary>
    public class CookingManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FishCollectionManager collectionManager;
        [SerializeField] private CookableFishData[] cookableConfigs;

        private const string SaveFileName = "islandfishing_cooking.json";

        private readonly CookedFoodInventory _cookedInventory = new CookedFoodInventory();
        private readonly HashSet<string> _cookedSourceCatchIds = new HashSet<string>(StringComparer.Ordinal);

        private Coroutine _cookingRoutine;
        private string _activeCatchId;
        private int _totalMealsCooked;
        private int _totalMealsEaten;

        public event Action<float> OnCookingProgress;
        public event Action<CookedFoodItem> OnCookingCompleted;
        public event Action<string> OnCookingCancelled;
        public event Action<CookedFoodItem, float> OnFoodConsumed;
        public event Action OnCookingDataChanged;

        public FishCollectionManager CollectionManager => collectionManager;
        public CookedFoodInventory CookedInventory => _cookedInventory;
        public bool IsCooking => _cookingRoutine != null;
        public int TotalMealsCooked => _totalMealsCooked;
        public int TotalMealsEaten => _totalMealsEaten;

        private string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        private void Awake()
        {
            LoadCookingData();
        }

        public CookableFishData FindCookableConfig(string speciesName)
        {
            if (cookableConfigs == null || string.IsNullOrEmpty(speciesName))
                return null;

            for (int i = 0; i < cookableConfigs.Length; i++)
            {
                CookableFishData cfg = cookableConfigs[i];
                if (cfg != null && cfg.SourceFish != null &&
                    string.Equals(cfg.SourceFish.FishName, speciesName, StringComparison.OrdinalIgnoreCase))
                {
                    return cfg;
                }
            }
            return null;
        }

        public bool TryStartCooking(string rawCatchId, out string message)
        {
            if (IsCooking)
            {
                message = "Already cooking a fish!";
                return false;
            }

            if (string.IsNullOrEmpty(rawCatchId) || _cookedSourceCatchIds.Contains(rawCatchId))
            {
                message = "That fish has already been cooked.";
                return false;
            }

            if (collectionManager == null)
            {
                message = "Inventory not available.";
                return false;
            }

            FishInventoryItem rawItem = collectionManager.Inventory.FindByCatchId(rawCatchId);
            if (rawItem == null)
            {
                message = "Fish not found in inventory.";
                return false;
            }

            CookableFishData cfg = FindCookableConfig(rawItem.speciesName);
            if (cfg == null)
            {
                message = $"{rawItem.speciesName} cannot be cooked.";
                return false;
            }

            _activeCatchId = rawCatchId;
            _cookingRoutine = StartCoroutine(CookRoutine(rawItem, cfg));
            message = $"Cooking {rawItem.speciesName}...";
            return true;
        }

        public void CancelCooking()
        {
            if (_cookingRoutine != null)
            {
                StopCoroutine(_cookingRoutine);
                _cookingRoutine = null;
                _activeCatchId = null;
                OnCookingProgress?.Invoke(0f);
                OnCookingCancelled?.Invoke("Cooking cancelled.");
            }
        }

        public bool TryEatFood(string foodId, out string message)
        {
            CookedFoodItem item = _cookedInventory.FindById(foodId);
            if (item == null)
            {
                message = "Food item not found.";
                return false;
            }

            if (!_cookedInventory.RemoveById(foodId))
            {
                message = "Food item already consumed.";
                return false;
            }

            _totalMealsEaten++;
            SaveCookingData();
            OnFoodConsumed?.Invoke(item, item.staminaRestoreAmount);
            OnCookingDataChanged?.Invoke();

            message = $"Ate {item.cookedName}! (+{item.staminaRestoreAmount:0} Stamina ready)";
            return true;
        }

        private IEnumerator CookRoutine(FishInventoryItem rawItem, CookableFishData cfg)
        {
            float duration = Mathf.Max(0.5f, cfg.CookDurationSeconds);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                OnCookingProgress?.Invoke(Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            string catchId = _activeCatchId;
            _cookingRoutine = null;
            _activeCatchId = null;

            // Remove raw fish atomically before granting cooked food
            if (collectionManager == null || _cookedSourceCatchIds.Contains(catchId) || !collectionManager.RemoveFromInventory(catchId))
            {
                OnCookingProgress?.Invoke(0f);
                OnCookingCancelled?.Invoke("Raw fish is no longer available.");
                yield break;
            }

            _cookedSourceCatchIds.Add(catchId);
            CookedFoodItem cooked = _cookedInventory.AddCookedFood(
                rawItem.speciesName,
                cfg.CookedDisplayName,
                rawItem.rarity,
                rawItem.weightKg,
                cfg.StaminaRestoreAmount
            );

            _totalMealsCooked++;
            SaveCookingData();
            OnCookingProgress?.Invoke(0f);
            OnCookingCompleted?.Invoke(cooked);
            OnCookingDataChanged?.Invoke();
        }

        public void SaveCookingData()
        {
            try
            {
                CookingSaveData data = new CookingSaveData
                {
                    cookedItems = _cookedInventory.ExportRecords(),
                    totalMealsCooked = _totalMealsCooked,
                    totalMealsEaten = _totalMealsEaten
                };

                string json = JsonUtility.ToJson(data, prettyPrint: false);
                File.WriteAllText(SaveFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CookingManager] Failed to save cooking data: {ex.Message}");
            }
        }

        public void LoadCookingData()
        {
            if (!File.Exists(SaveFilePath))
                return;

            try
            {
                string json = File.ReadAllText(SaveFilePath);
                CookingSaveData data = JsonUtility.FromJson<CookingSaveData>(json);
                if (data == null)
                    return;

                _cookedInventory.LoadRecords(data.cookedItems);
                _totalMealsCooked = Mathf.Max(0, data.totalMealsCooked);
                _totalMealsEaten = Mathf.Max(0, data.totalMealsEaten);
                OnCookingDataChanged?.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CookingManager] Failed to load cooking data: {ex.Message}");
            }
        }
    }
}
