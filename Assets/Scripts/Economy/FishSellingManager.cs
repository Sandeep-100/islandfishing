using System;
using System.Collections.Generic;
using IslandFishing.Collection;
using IslandFishing.Fishing;
using UnityEngine;

namespace IslandFishing.Economy
{
    /// <summary>
    /// Coordinates fish selling transactions safely, preventing duplicate payouts.
    /// </summary>
    public class FishSellingManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FishCollectionManager collectionManager;
        [SerializeField] private PlayerWallet playerWallet;
        [SerializeField] private FishPricingSystem pricingSystem;

        public event Action<string, int> OnFishSold;

        private readonly HashSet<string> _soldCatchIds = new HashSet<string>(StringComparer.Ordinal);
        private bool _isProcessing;

        public FishCollectionManager CollectionManager => collectionManager;
        public PlayerWallet Wallet => playerWallet;

        public int GetSellPrice(FishInventoryItem item)
        {
            if (item == null || collectionManager == null || pricingSystem == null)
                return 0;

            FishData data = collectionManager.FindSpeciesData(item.speciesName);
            return pricingSystem.CalculatePrice(item, data);
        }

        public bool TrySellFish(string catchId, out int earnedCoins, out string soldFishName)
        {
            earnedCoins = 0;
            soldFishName = string.Empty;

            if (_isProcessing || string.IsNullOrEmpty(catchId))
                return false;

            if (_soldCatchIds.Contains(catchId))
                return false;

            if (collectionManager == null || playerWallet == null || pricingSystem == null)
                return false;

            _isProcessing = true;
            try
            {
                FishInventoryItem item = collectionManager.Inventory.FindByCatchId(catchId);
                if (item == null)
                    return false;

                FishData data = collectionManager.FindSpeciesData(item.speciesName);
                int price = pricingSystem.CalculatePrice(item, data);
                if (price <= 0)
                    return false;

                // Remove atomically first so repeated calls can never double-pay
                if (!collectionManager.RemoveFromInventory(catchId))
                    return false;

                _soldCatchIds.Add(catchId);
                playerWallet.RecordFishSale(item.catchId, item.speciesName, item.weightKg, price);

                earnedCoins = price;
                soldFishName = item.speciesName;
                OnFishSold?.Invoke(soldFishName, earnedCoins);
                return true;
            }
            finally
            {
                _isProcessing = false;
            }
        }
    }
}
