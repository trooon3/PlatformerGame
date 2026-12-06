using System;
using GameLogic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Controller
{
    public sealed class PersistentWallet : MonoBehaviour, IPersistentWallet
    {
        private const string LegacySaveKey = "PlayerCoins";
        private const string MigrationKey = "PlayerCoins_MigratedToWallet";
        private const string SerializedMigrationKey = "PersistentWallet_SerializedMigratedToWallet";
        private const int MigrationCompletedValue = 1;
        private const int MigrationNotCompletedValue = 0;
        private const int MinimumCoinAmount = 0;

        [SerializeField]
        [FormerlySerializedAs("_currentCoins")]
        private CoinData _legacySerializedCoins;
        private IProgressPreferences _preferences;
        private IWalletManager _wallet;

        public event Action<CoinData> OnCoinsUpdated;

        public CoinData CurrentCoins => CreateCoinData();

        public void Configure(IWalletManager wallet, IProgressPreferences preferences)
        {
            if (_wallet != null)
            {
                _wallet.OnCoinsChanged -= HandleCoinsChanged;
            }

            _wallet = wallet;
            _preferences = preferences;

            if (_wallet != null)
            {
                _wallet.OnCoinsChanged += HandleCoinsChanged;
                MigrateSerializedBalance();
            }
        }

        public void AddCoins(string coinType, int amount)
        {
            if (_wallet == null || amount <= MinimumCoinAmount || string.IsNullOrWhiteSpace(coinType))
            {
                return;
            }

            if (coinType == "1")
            {
                _wallet.AddCoins(CoinType.Bronze, amount);
            }
            else if (coinType == "2")
            {
                _wallet.AddCoins(CoinType.Silver, amount);
            }
            else if (coinType == "3")
            {
                _wallet.AddCoins(CoinType.Gold, amount);
            }
            else if (Enum.TryParse(coinType, true, out CoinType parsedType)
                && Enum.IsDefined(typeof(CoinType), parsedType))
            {
                _wallet.AddCoins(parsedType, amount);
            }
        }

        public void LoadCoinsFromSave(CoinData savedCoins)
        {
            _wallet?.LoadFromSaveData(savedCoins);
        }

        public void LoadFromSaveData(CoinData saveData)
        {
            LoadCoinsFromSave(saveData);
        }

        public void SaveCoins()
        {
            _wallet?.SaveWallet();
        }

        public void LoadCoins()
        {
            if (_wallet == null || _preferences == null
                || _preferences.GetInt(MigrationKey, MigrationNotCompletedValue) == MigrationCompletedValue)
            {
                return;
            }

            if (_preferences.HasKey(LegacySaveKey))
            {
                string json = _preferences.GetString(LegacySaveKey, string.Empty);
                if (string.IsNullOrEmpty(json) == false)
                {
                    CoinData legacyCoins = JsonUtility.FromJson<CoinData>(json);
                    if (legacyCoins.IsInitialized && HasWalletBalance() == false)
                    {
                        _wallet.LoadFromSaveData(legacyCoins);
                    }
                }
            }

            _preferences.SetInt(MigrationKey, MigrationCompletedValue);
            _preferences.Save();
        }

        private void OnDestroy()
        {
            if (_wallet != null)
            {
                _wallet.OnCoinsChanged -= HandleCoinsChanged;
            }
        }


        private void MigrateSerializedBalance()
        {
            if (_preferences == null
                || _preferences.GetInt(SerializedMigrationKey, MigrationNotCompletedValue) == MigrationCompletedValue)
            {
                return;
            }

            if (_legacySerializedCoins.IsInitialized && HasWalletBalance() == false)
            {
                _wallet.LoadFromSaveData(_legacySerializedCoins);
            }

            _preferences.SetInt(SerializedMigrationKey, MigrationCompletedValue);
            _preferences.Save();
        }

        private void HandleCoinsChanged(CoinType coinType, int amount)
        {
            OnCoinsUpdated?.Invoke(CreateCoinData());
        }

        private CoinData CreateCoinData()
        {
            if (_wallet == null)
            {
                return CoinData.Empty;
            }

            return new CoinData(
                _wallet.GetCoins(CoinType.Bronze),
                _wallet.GetCoins(CoinType.Silver),
                _wallet.GetCoins(CoinType.Gold));
        }

        private bool HasWalletBalance()
        {
            return _wallet.GetCoins(CoinType.Bronze) > MinimumCoinAmount
                || _wallet.GetCoins(CoinType.Silver) > MinimumCoinAmount
                || _wallet.GetCoins(CoinType.Gold) > MinimumCoinAmount;
        }
    }
}
