using GameLogic;

namespace Controller
{
    public interface IShopItem
    {
        string ItemId { get; }

        string DisplayName { get; }

        string Description { get; }

        int Price { get; }

        CoinType CurrencyType { get; }

        bool IsSold { get; set; }

        bool CanBePurchased();

        void Purchase();
    }
}
