using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace IslandFishing.Economy
{
    [Serializable]
    public class FishSaleTransaction
    {
        public string catchId;
        public string speciesName;
        public float weightKg;
        public int coinsEarned;
        public string timestamp;
    }

    [Serializable]
    internal class WalletSaveData
    {
        public int balance;
        public int totalCoinsEarned;
        public int totalFishSold;
        public List<FishSaleTransaction> recentTransactions = new List<FishSaleTransaction>();
    }

    /// <summary>
    /// Tracks the player's coin balance, prevents negative balances, records fish sales,
    /// and persists state locally with JsonUtility.
    /// </summary>
    public class PlayerWallet : MonoBehaviour
    {
        [Header("Initial Configuration")]
        [Min(0)]
        [SerializeField] private int startingBalance = 25;
        [SerializeField] private int maxStoredTransactions = 50;

        private const string SaveFileName = "islandfishing_wallet.json";

        private int _balance;
        private int _totalCoinsEarned;
        private int _totalFishSold;
        private readonly List<FishSaleTransaction> _recentTransactions = new List<FishSaleTransaction>();

        public event Action<int> OnBalanceChanged;

        public int Balance => _balance;
        public int TotalCoinsEarned => _totalCoinsEarned;
        public int TotalFishSold => _totalFishSold;
        public IReadOnlyList<FishSaleTransaction> RecentTransactions => _recentTransactions;

        private string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        private void Awake()
        {
            _balance = Mathf.Max(0, startingBalance);
            LoadWallet();
        }

        public bool CanAfford(int amount)
        {
            return amount >= 0 && _balance >= amount;
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0)
                return;

            _balance += amount;
            _totalCoinsEarned += amount;
            SaveWallet();
            OnBalanceChanged?.Invoke(_balance);
        }

        public bool TrySpendCoins(int amount)
        {
            if (amount <= 0 || _balance < amount)
                return false;

            _balance -= amount;
            SaveWallet();
            OnBalanceChanged?.Invoke(_balance);
            return true;
        }

        public void RecordFishSale(string catchId, string speciesName, float weightKg, int coinsEarned)
        {
            if (coinsEarned <= 0)
                return;

            _balance += coinsEarned;
            _totalCoinsEarned += coinsEarned;
            _totalFishSold++;

            _recentTransactions.Add(new FishSaleTransaction
            {
                catchId = catchId,
                speciesName = speciesName,
                weightKg = weightKg,
                coinsEarned = coinsEarned,
                timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
            });

            if (_recentTransactions.Count > maxStoredTransactions)
            {
                _recentTransactions.RemoveAt(0);
            }

            SaveWallet();
            OnBalanceChanged?.Invoke(_balance);
        }

        public void SaveWallet()
        {
            try
            {
                WalletSaveData data = new WalletSaveData
                {
                    balance = _balance,
                    totalCoinsEarned = _totalCoinsEarned,
                    totalFishSold = _totalFishSold
                };
                data.recentTransactions.AddRange(_recentTransactions);

                string json = JsonUtility.ToJson(data, prettyPrint: false);
                File.WriteAllText(SaveFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PlayerWallet] Failed to save wallet: {ex.Message}");
            }
        }

        public void LoadWallet()
        {
            if (!File.Exists(SaveFilePath))
            {
                OnBalanceChanged?.Invoke(_balance);
                return;
            }

            try
            {
                string json = File.ReadAllText(SaveFilePath);
                WalletSaveData data = JsonUtility.FromJson<WalletSaveData>(json);
                if (data == null)
                    return;

                _balance = Mathf.Max(0, data.balance);
                _totalCoinsEarned = Mathf.Max(0, data.totalCoinsEarned);
                _totalFishSold = Mathf.Max(0, data.totalFishSold);
                _recentTransactions.Clear();
                if (data.recentTransactions != null)
                {
                    _recentTransactions.AddRange(data.recentTransactions);
                }

                OnBalanceChanged?.Invoke(_balance);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PlayerWallet] Failed to load wallet: {ex.Message}");
            }
        }
    }
}
