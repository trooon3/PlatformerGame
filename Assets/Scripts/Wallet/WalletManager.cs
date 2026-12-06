using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameLogic
{
    public sealed class WalletManager : MonoBehaviour, IWalletManager
    {
        private const int DefaultCoinAmount = 0;
        private const int MinimumCoinAmount = 0;
        private const string LegacyWalletSaveKey = "PlayerCoins";
        private const string WalletMigrationKey = "PlayerCoins_MigratedToWallet";
        private const int MigrationCompletedValue = 1;
        private readonly Dictionary<CoinType, int> _coins = new Dictionary<CoinType, int>();
        private IWalletBalanceStore _storage;

        public event Action<CoinType, int> OnCoinsChanged;

        public static WalletManager Instance { get; private set; }

        public void AddCoins(CoinType type, int amount)
        {
            if (amount <= MinimumCoinAmount)
            {
                return;
            }

            EnsureCoinTypeExists(type);
            _coins[type] += amount;
            NotifyCoinChanged(type);
            SaveWallet();
        }

        public bool TrySpendCoins(CoinType type, int amount)
        {
            if (amount <= MinimumCoinAmount)
            {
                return false;
            }

            EnsureCoinTypeExists(type);
            if (_coins[type] < amount)
            {
                return false;
            }

            _coins[type] -= amount;
            NotifyCoinChanged(type);
            SaveWallet();
            return true;
        }

        public int GetCoins(CoinType type)
        {
            EnsureCoinTypeExists(type);
            return _coins[type];
        }

        public Dictionary<CoinType, int> GetAllCoins()
        {
            return new Dictionary<CoinType, int>(_coins);
        }

        public void SaveWallet()
        {
            _storage.Save(_coins);
        }

        public void LoadWallet()
        {
            foreach (CoinType type in Enum.GetValues(typeof(CoinType)))
            {
                _coins[type] = _storage.Load(type);
                NotifyCoinChanged(type);
            }
        }

        public void LoadFromSaveData(CoinData saveData)
        {
            if (saveData.IsInitialized == false)
            {
                return;
            }

            SetCoins(CoinType.Bronze, saveData.Bronze);
            SetCoins(CoinType.Silver, saveData.Silver);
            SetCoins(CoinType.Gold, saveData.Gold);
            SaveWallet();
        }

        public void SetStorage(IWalletBalanceStore storage)
        {
            _storage = storage ?? throw new System.ArgumentNullException(nameof(storage));
        }

        private void Awake()
        {
            GameServices.EnsureInitialized();
            _storage ??= new WalletBalanceStore(GameServices.Preferences);
            InitializeSingleton();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void InitializeSingleton()
        {
            if (Instance == null)
            {
                Instance = this;
                if (transform.parent != null)
                {
                    transform.SetParent(null, true);
                }

                DontDestroyOnLoad(gameObject);
                InitializeWallet();
                return;
            }

            Destroy(gameObject);
        }

        private void InitializeWallet()
        {
            foreach (CoinType type in Enum.GetValues(typeof(CoinType)))
            {
                _coins[type] = DefaultCoinAmount;
            }

            LoadWallet();
            MigrateLegacyWalletData();
        }

        private void MigrateLegacyWalletData()
        {
            IProgressPreferences preferences = GameServices.Preferences;
            if (preferences.GetInt(WalletMigrationKey, 0) == MigrationCompletedValue)
            {
                return;
            }

            if (preferences.HasKey(LegacyWalletSaveKey))
            {
                string json = preferences.GetString(LegacyWalletSaveKey, string.Empty);
                if (string.IsNullOrEmpty(json) == false)
                {
                    CoinData legacyCoins = JsonUtility.FromJson<CoinData>(json);
                    bool hasWalletBalance = _coins[CoinType.Bronze] > MinimumCoinAmount
                        || _coins[CoinType.Silver] > MinimumCoinAmount
                        || _coins[CoinType.Gold] > MinimumCoinAmount;

                    if (legacyCoins.IsInitialized && hasWalletBalance == false)
                    {
                        LoadFromSaveData(legacyCoins);
                    }
                }
            }

            preferences.SetInt(WalletMigrationKey, MigrationCompletedValue);
            preferences.Save();
        }

        private void SetCoins(CoinType type, int amount)
        {
            _coins[type] = Mathf.Max(MinimumCoinAmount, amount);
            NotifyCoinChanged(type);
        }

        private void EnsureCoinTypeExists(CoinType type)
        {
            if (_coins.ContainsKey(type))
            {
                return;
            }

            _coins[type] = MinimumCoinAmount;
        }

        private void NotifyCoinChanged(CoinType type)
        {
            OnCoinsChanged?.Invoke(type, _coins[type]);
        }
    }
}
