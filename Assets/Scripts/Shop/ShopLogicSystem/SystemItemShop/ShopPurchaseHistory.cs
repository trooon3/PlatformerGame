using GameLogic;
using Player.Abilities;
using UnityEngine;

namespace Controller.Shop
{
    [DisallowMultipleComponent]
    public sealed class ShopPurchaseHistory : MonoBehaviour
    {
        private const string ShopItemKeyPrefix = "ShopItem_";
        private const string ShopItemKeySuffix = "_Purchased";
        private const string ShopItemKeysList = "ShopItemKeys";
        private const int PurchasedValue = 1;
        private const int NotPurchasedValue = 0;

        private IProgressPreferences _preferences;
        private IGameProgressSave _save;

        public void Configure(IProgressPreferences preferences, IGameProgressSave save)
        {
            _preferences = preferences;
            _save = save;
        }

        public void OnItemPurchased(string itemId, AbilityManager abilityManager)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                return;
            }

            if (_preferences != null)
            {
                _preferences.SetInt(GetPurchaseKey(itemId), PurchasedValue);
                AppendItemKey(itemId);
                _preferences.Save();
            }

            _save?.MarkItemPurchased(itemId);
            _save?.UpdateAbilityData(abilityManager);
        }

        public bool IsItemPurchased(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                return false;
            }

            if (_preferences != null && _preferences.HasKey(GetPurchaseKey(itemId)))
            {
                return _preferences.GetInt(GetPurchaseKey(itemId), NotPurchasedValue) == PurchasedValue;
            }

            return _save?.CurrentSave?.Purchases != null
                && _save.CurrentSave.Purchases.Contains(itemId);
        }

        public void LoadAllPurchases()
        {
            if (_preferences == null || _save?.CurrentSave?.Purchases == null)
            {
                return;
            }

            foreach (string itemId in _save.CurrentSave.Purchases)
            {
                _preferences.SetInt(GetPurchaseKey(itemId), PurchasedValue);
                AppendItemKey(itemId);
            }

            _preferences.Save();
        }

        public void ResetAllPurchases()
        {
            if (_preferences == null)
            {
                return;
            }

            string keysRaw = _preferences.GetString(ShopItemKeysList, string.Empty);
            string[] keys = keysRaw.Split(',');
            foreach (string key in keys)
            {
                if (string.IsNullOrEmpty(key))
                {
                    continue;
                }

                _preferences.DeleteKey(GetPurchaseKey(key));
            }

            _preferences.DeleteKey(ShopItemKeysList);
            _preferences.Save();
        }

        private string GetPurchaseKey(string itemId)
        {
            return $"{ShopItemKeyPrefix}{itemId}{ShopItemKeySuffix}";
        }

        private void AppendItemKey(string itemId)
        {
            string currentKeys = _preferences.GetString(ShopItemKeysList, string.Empty);
            if (System.Array.IndexOf(currentKeys.Split(','), itemId) >= 0)
            {
                return;
            }

            string separator = string.IsNullOrEmpty(currentKeys) ? string.Empty : ",";
            _preferences.SetString(ShopItemKeysList, $"{currentKeys}{separator}{itemId}");
        }
    }
}
