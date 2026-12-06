using System;
using GameLogic;
using Player;
using Player.Abilities;
using UnityEngine;

namespace Controller.Shop
{
    [Serializable]
    public sealed class ShopItemData : IShopItem
    {
        private const string LegacyPurchaseKeyPrefix = "Item_";
        private const string LegacyPurchaseKeySuffix = "_Purchased";
        private const string ShopPurchaseKeyPrefix = "ShopItem_";
        private const string ShopPurchaseKeySuffix = "_Purchased";
        private const string ArmorUsesKey = "ArmorPlates_Used";
        private const string LegacyArmorUsesKey = "ArmorPlatesUsed";
        private const int PurchasedValue = 1;
        private const int NotPurchasedValue = 0;

        [SerializeField]
        private string _itemId;
        [SerializeField]
        private string _itemName;
        [SerializeField]
        private string _description;
        [SerializeField]
        private int _price;
        [SerializeField]
        private CoinType _currencyType;
        [SerializeField]
        private bool _isSold;

        [NonSerialized]
        private IWalletManager _wallet;
        [NonSerialized]
        private IGameProgressSave _save;
        [NonSerialized]
        private IProgressPreferences _preferences;
        [NonSerialized]
        private Hero _hero;
        [NonSerialized]
        private ArmorManager _armorManager;

        public string ItemId => _itemId;

        public string DisplayName => _itemName;

        public string Description => _description;

        public int Price => _price;

        public CoinType CurrencyType => _currencyType;

        public bool IsSold
        {
            get
            {
                if (_itemId == ShopItemIds.RestoreArmor)
                {
                    return false;
                }

                AbilityManager abilityManager = _hero != null ? _hero.AbilityManager : null;
                if (_itemId == ShopItemIds.ActivateLastChance)
                {
                    return abilityManager != null && abilityManager.IsLastChanceActive;
                }

                if (abilityManager != null && TryGetAbilityPurchaseState(abilityManager, out bool isUnlocked))
                {
                    return isUnlocked || _isSold || IsPurchaseRecorded();
                }

                return _isSold || IsPurchaseRecorded();
            }
            set => _isSold = value;
        }

        public void Configure(IWalletManager wallet,
            IGameProgressSave save,
            IProgressPreferences preferences,
            Hero hero,
            ArmorManager armorManager)
        {
            _wallet = wallet;
            _save = save;
            _preferences = preferences;
            _hero = hero;
            _armorManager = armorManager;
        }

        public bool CanBePurchased()
        {
            if (_wallet == null || _wallet.GetCoins(_currencyType) < _price)
            {
                return false;
            }

            if (_itemId == ShopItemIds.RestoreArmor)
            {
                return _armorManager != null
                    && _armorManager.IsArmorUnlocked()
                    && _armorManager.CurrentArmor < _armorManager.MaxArmor;
            }

            if (_itemId == ShopItemIds.ActivateLastChance)
            {
                AbilityManager abilityManager = _hero != null ? _hero.AbilityManager : null;
                return abilityManager != null && abilityManager.IsLastChanceActive == false;
            }

            return IsSold == false;
        }

        public void Purchase()
        {
            if (_itemId != ShopItemIds.RestoreArmor && _itemId != ShopItemIds.ActivateLastChance)
            {
                _isSold = true;
            }
        }

        public bool HasLegacyPurchaseRecord()
        {
            if (string.IsNullOrEmpty(_itemId) || _preferences == null)
            {
                return false;
            }

            return _preferences.GetInt(GetLegacyPurchaseKey(), NotPurchasedValue) == PurchasedValue
                || _preferences.GetInt(GetShopPurchaseKey(), NotPurchasedValue) == PurchasedValue;
        }

        public void MigrateArmorUsageKey()
        {
            if (_preferences == null || _preferences.HasKey(ArmorUsesKey) || _preferences.HasKey(LegacyArmorUsesKey) == false)
            {
                return;
            }

            _preferences.SetInt(ArmorUsesKey, _preferences.GetInt(LegacyArmorUsesKey, 0));
            _preferences.Save();
        }

        private bool IsPurchaseRecorded()
        {
            if (_save?.CurrentSave?.Purchases != null && _save.CurrentSave.Purchases.Contains(_itemId))
            {
                return true;
            }

            return HasLegacyPurchaseRecord();
        }

        private bool TryGetAbilityPurchaseState(AbilityManager abilityManager, out bool isUnlocked)
        {
            switch (_itemId)
            {
                case ShopItemIds.UnlockMap:
                    isUnlocked = abilityManager.HasMap;
                    return true;
                case ShopItemIds.UnlockDash:
                    isUnlocked = abilityManager.HasDash;
                    return true;
                case ShopItemIds.UnlockAnatomy:
                    isUnlocked = abilityManager.HasAnatomy;
                    return true;
                case ShopItemIds.UnlockArmor:
                    isUnlocked = abilityManager.HasArmor;
                    return true;
                case ShopItemIds.UnlockSwampDamageBonus:
                    isUnlocked = abilityManager.HasSwampDamageBonus;
                    return true;
                case ShopItemIds.UnlockSkeletonDamageBonus:
                    isUnlocked = abilityManager.HasSkeletonDamageBonus;
                    return true;
                case ShopItemIds.UnlockDemonDamageBonus:
                    isUnlocked = abilityManager.HasDemonDamageBonus;
                    return true;
                case ShopItemIds.UnlockSpiderDamageBonus:
                    isUnlocked = abilityManager.HasSpiderDamageBonus;
                    return true;
                case ShopItemIds.UnlockZombieDamageBonus:
                    isUnlocked = abilityManager.HasZombieDamageBonus;
                    return true;
                case ShopItemIds.UnlockPassiveHealthRegeneration:
                    isUnlocked = abilityManager.HasPassiveHealthRegeneration;
                    return true;
                case ShopItemIds.UnlockRobocopRegeneration:
                    isUnlocked = abilityManager.HasRobocopRegeneration;
                    return true;
                case ShopItemIds.UnlockVampireAbility:
                    isUnlocked = abilityManager.HasVampireAbility;
                    return true;
                case ShopItemIds.UnlockOnePunchManAbility:
                    isUnlocked = abilityManager.HasOnePunchManAbility;
                    return true;
                case ShopItemIds.UnlockBossDamageBonus:
                    isUnlocked = abilityManager.HasBossDamageBonus;
                    return true;
                default:
                    isUnlocked = false;
                    return false;
            }
        }

        private string GetLegacyPurchaseKey()
        {
            return $"{LegacyPurchaseKeyPrefix}{_itemId}{LegacyPurchaseKeySuffix}";
        }

        private string GetShopPurchaseKey()
        {
            return $"{ShopPurchaseKeyPrefix}{_itemId}{ShopPurchaseKeySuffix}";
        }
    }
}
