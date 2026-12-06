using System.Collections.Generic;
using GameLogic;
using Player;
using Player.Abilities;

namespace Controller.Shop
{
    public sealed class ShopItemPurchaseHandler
    {
        private const string ArmorUsesKey = "ArmorPlates_Used";
        private const string LegacyArmorUsesKey = "ArmorPlatesUsed";
        private const int MinimumPurchaseAmount = 1;
        private readonly AbilityManager _abilityManager;
        private readonly ShopItemEffects _effects;
        private readonly List<ShopItemData> _items;
        private readonly IWalletManager _wallet;
        private readonly IGameProgressSave _save;
        private readonly IProgressPreferences _preferences;

        public ShopItemPurchaseHandler(Hero hero,
            ArmorManager armorManager,
            List<ShopItemData> items,
            IWalletManager wallet,
            IGameProgressSave save,
            IProgressPreferences preferences)
        {
            _abilityManager = hero != null ? hero.AbilityManager : null;
            _effects = new ShopItemEffects(hero, _abilityManager, armorManager);
            _items = items ?? new List<ShopItemData>();
            _wallet = wallet;
            _save = save;
            _preferences = preferences;
        }

        public bool TryPurchaseItem(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                return false;
            }

            ShopItemData item = FindShopItem(itemId);
            if (item == null || item.CanBePurchased() == false)
            {
                return false;
            }

            if (itemId != ShopItemIds.RestoreArmor && _abilityManager == null)
            {
                return false;
            }

            if (ProcessPayment(item) == false)
            {
                return false;
            }

            _effects.Apply(itemId);
            item.Purchase();
            SavePurchase(item);
            return true;
        }

        public string GetItemDescription(string itemId) => ShopItemDescriptions.GetItemDescription(itemId);

        public string GetItemName(string itemId) => ShopItemNames.GetItemName(itemId);

        private ShopItemData FindShopItem(string itemId)
        {
            return _items.Find(item => item != null && item.ItemId == itemId);
        }

        private bool ProcessPayment(ShopItemData item)
        {
            return _wallet != null && _wallet.TrySpendCoins(item.CurrencyType, item.Price);
        }

        private void SavePurchase(ShopItemData item)
        {
            if (item.ItemId == ShopItemIds.RestoreArmor)
            {
                IncrementArmorUsage();
                return;
            }

            if (item.ItemId == ShopItemIds.ActivateLastChance)
            {
                return;
            }

            _save?.MarkItemPurchased(item.ItemId);
        }

        private void IncrementArmorUsage()
        {
            if (_preferences == null)
            {
                return;
            }

            if (_preferences.HasKey(ArmorUsesKey) == false && _preferences.HasKey(LegacyArmorUsesKey))
            {
                _preferences.SetInt(ArmorUsesKey, _preferences.GetInt(LegacyArmorUsesKey, 0));
            }

            int uses = _preferences.GetInt(ArmorUsesKey, 0);
            _preferences.SetInt(ArmorUsesKey, uses + MinimumPurchaseAmount);
            _preferences.Save();
        }
    }
}
