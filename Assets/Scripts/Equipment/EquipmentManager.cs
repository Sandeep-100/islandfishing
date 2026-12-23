using System;
using System.Collections.Generic;
using System.IO;
using IslandFishing.Economy;
using IslandFishing.Fishing;
using UnityEngine;

namespace IslandFishing.Equipment
{
    [Serializable]
    internal class EquipmentSaveData
    {
        public List<string> ownedIds = new List<string>();
        public List<EquippedSlotRecord> equipped = new List<EquippedSlotRecord>();
    }

    /// <summary>
    /// Manages equipment ownership, equipping, purchasing via PlayerWallet, persistence,
    /// and immediate stat integration with existing fishing systems.
    /// </summary>
    public class EquipmentManager : MonoBehaviour
    {
        [Header("Catalog")]
        [SerializeField] private FishingEquipmentData[] allEquipment;

        [Header("System References")]
        [SerializeField] private PlayerWallet playerWallet;
        [SerializeField] private WaterDetectionSystem waterDetection;
        [SerializeField] private FishBiteSystem biteSystem;
        [SerializeField] private FishSelectionSystem fishSelection;
        [SerializeField] private FishingController fishingController;

        private const string SaveFileName = "islandfishing_equipment.json";

        private readonly EquipmentInventory _inventory = new EquipmentInventory();

        public event Action OnEquipmentChanged;

        public IReadOnlyList<FishingEquipmentData> AllEquipment => allEquipment;
        public EquipmentInventory Inventory => _inventory;
        public PlayerWallet Wallet => playerWallet;

        private string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        private void Awake()
        {
            LoadEquipment();
            EnsureDefaultEquipmentOwnedAndEquipped();
            ApplyEquippedStats();
        }

        public FishingEquipmentData FindEquipment(string equipmentId)
        {
            if (allEquipment == null || string.IsNullOrEmpty(equipmentId))
                return null;

            for (int i = 0; i < allEquipment.Length; i++)
            {
                if (allEquipment[i] != null && string.Equals(allEquipment[i].EquipmentId, equipmentId, StringComparison.Ordinal))
                {
                    return allEquipment[i];
                }
            }
            return null;
        }

        public FishingEquipmentData GetEquipped(EquipmentCategory category)
        {
            string id = _inventory.GetEquippedId(category);
            return FindEquipment(id);
        }

        public bool TryPurchase(string equipmentId, out string statusMessage)
        {
            FishingEquipmentData item = FindEquipment(equipmentId);
            if (item == null)
            {
                statusMessage = "Equipment item not found.";
                return false;
            }

            if (_inventory.IsOwned(equipmentId))
            {
                statusMessage = $"{item.DisplayName} is already owned.";
                return false;
            }

            if (playerWallet == null || !playerWallet.TrySpendCoins(item.Price))
            {
                statusMessage = $"Not enough coins for {item.DisplayName}!";
                return false;
            }

            _inventory.AddOwned(equipmentId);
            SaveEquipment();
            OnEquipmentChanged?.Invoke();

            statusMessage = $"Purchased {item.DisplayName}!";
            return true;
        }

        public bool TryEquip(string equipmentId, out string statusMessage)
        {
            FishingEquipmentData item = FindEquipment(equipmentId);
            if (item == null)
            {
                statusMessage = "Equipment item not found.";
                return false;
            }

            if (!_inventory.IsOwned(equipmentId))
            {
                statusMessage = $"Purchase {item.DisplayName} first.";
                return false;
            }

            if (_inventory.IsEquipped(item.Category, equipmentId))
            {
                statusMessage = $"{item.DisplayName} is already equipped.";
                return false;
            }

            _inventory.Equip(item.Category, equipmentId);
            ApplyEquippedStats();
            SaveEquipment();
            OnEquipmentChanged?.Invoke();

            statusMessage = $"Equipped {item.DisplayName}!";
            return true;
        }

        public void ApplyEquippedStats()
        {
            FishingEquipmentData rod = GetEquipped(EquipmentCategory.Rod);
            FishingEquipmentData reel = GetEquipped(EquipmentCategory.Reel);
            FishingEquipmentData line = GetEquipped(EquipmentCategory.Line);
            FishingEquipmentData bait = GetEquipped(EquipmentCategory.Bait);

            float castDistBonus = rod != null ? rod.CastDistanceBonus : 0f;
            float castControlBonus = rod != null ? rod.CastControlBonus : 0f;

            float reelSpeedMult = reel != null ? reel.ReelSpeedMultiplier : 1f;
            float resistanceControl = reel != null ? reel.ResistanceControl : 0f;

            float lineMaxStrength = line != null ? line.MaxStrengthKg : 2.5f;
            float lineDurability = line != null ? line.DurabilityMultiplier : 1f;

            float biteSpeedMult = bait != null ? bait.BiteSpeedMultiplier : 1f;
            float freshwaterBonus = bait != null ? bait.FreshwaterAttractionMultiplier : 1f;
            float uncommonMult = bait != null ? bait.UncommonWeightMultiplier : 1f;
            float rareMult = bait != null ? bait.RareWeightMultiplier : 1f;

            if (waterDetection != null)
            {
                waterDetection.SetCastDistanceBonus(castDistBonus);
            }

            if (biteSystem != null)
            {
                float biteWindowBonus = castControlBonus * 2.0f + (lineDurability - 1f) * 1.5f;
                biteSystem.SetTimingModifiers(biteSpeedMult, freshwaterBonus, biteWindowBonus);
            }

            if (fishSelection != null)
            {
                fishSelection.SetRarityModifiers(uncommonMult, rareMult);
            }

            if (fishingController != null)
            {
                fishingController.SetEquipmentModifiers(
                    reelSpeedMult,
                    resistanceControl,
                    castControlBonus * 0.5f,
                    lineMaxStrength,
                    lineDurability
                );
            }
        }

        public void SaveEquipment()
        {
            try
            {
                EquipmentSaveData data = new EquipmentSaveData();
                _inventory.ExportState(data.ownedIds, data.equipped);
                string json = JsonUtility.ToJson(data, prettyPrint: false);
                File.WriteAllText(SaveFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[EquipmentManager] Failed to save equipment: {ex.Message}");
            }
        }

        public void LoadEquipment()
        {
            if (!File.Exists(SaveFilePath))
                return;

            try
            {
                string json = File.ReadAllText(SaveFilePath);
                EquipmentSaveData data = JsonUtility.FromJson<EquipmentSaveData>(json);
                if (data == null)
                    return;

                _inventory.LoadState(data.ownedIds, data.equipped);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[EquipmentManager] Failed to load equipment: {ex.Message}");
            }
        }

        private void EnsureDefaultEquipmentOwnedAndEquipped()
        {
            if (allEquipment == null)
                return;

            for (int i = 0; i < allEquipment.Length; i++)
            {
                FishingEquipmentData item = allEquipment[i];
                if (item == null)
                    continue;

                if (item.UnlockedByDefault)
                {
                    _inventory.AddOwned(item.EquipmentId);
                    if (string.IsNullOrEmpty(_inventory.GetEquippedId(item.Category)))
                    {
                        _inventory.Equip(item.Category, item.EquipmentId);
                    }
                }
            }
        }
    }
}
