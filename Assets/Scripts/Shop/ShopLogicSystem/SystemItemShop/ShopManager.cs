using System.Collections.Generic;
using GameLogic;
using Player;
using Player.Input;
using UnityEngine;
using UnityEngine.UI;

namespace Controller.Shop
{
    public sealed class ShopManager : MonoBehaviour
    {
        private const string HorizontalAxisName = "Horizontal";
        private const string VerticalAxisName = "Vertical";

        private readonly List<ShopItemView> _boundViews = new List<ShopItemView>();

        [SerializeField]
        private ShopUIManager _uiManager;
        [SerializeField]
        private Button _closeButton;
        [SerializeField]
        private AggregatedInputProvider _inputProvider;
        [SerializeField]
        private List<ShopItemData> _shopItems = new List<ShopItemData>();
        [SerializeField]
        private MiniMapController _miniMapController;

        private IInputProvider _input;
        private ShopItemPurchaseHandler _purchaseHandler;
        private ShopNavigationController _navigationController;
        private ShopSelectionPresenter _presenter;
        private Hero _hero;
        private ArmorManager _armorManager;
        private IWalletManager _wallet;
        private IGameProgressSave _save;
        private IProgressPreferences _preferences;
        private bool _isShopOpen;

        public bool IsShopOpen => _isShopOpen;

        public List<ShopItemData> ShopItems => _shopItems;

        public void ConfigureDependencies(Hero hero,
            ArmorManager armorManager,
            IWalletManager wallet,
            IGameProgressSave save,
            IProgressPreferences preferences,
            MiniMapController miniMapController,
            AggregatedInputProvider inputProvider)
        {
            _hero = hero;
            _armorManager = armorManager;
            _wallet = wallet;
            _save = save;
            _preferences = preferences;
            _miniMapController ??= miniMapController;
            _inputProvider ??= inputProvider;
            _shopItems ??= new List<ShopItemData>();

            foreach (ShopItemData item in _shopItems)
            {
                item?.Configure(_wallet, _save, _preferences, _hero, _armorManager);
                item?.MigrateArmorUsageKey();
            }

            _purchaseHandler = new ShopItemPurchaseHandler(
                _hero,
                _armorManager,
                _shopItems,
                _wallet,
                _save,
                _preferences);
        }

        public void OpenShop()
        {
            _isShopOpen = true;
            gameObject.SetActive(true);
            EnsureInitialized();
            _miniMapController?.CloseMiniMap();
            _navigationController?.Reset();
            SetShopInputMode(true);
            _presenter?.UpdateUI();
            _presenter?.UpdateDetailsPanel();
        }

        public void CloseShop()
        {
            _isShopOpen = false;
            SetShopInputMode(false);
            gameObject.SetActive(false);
        }

        public void NavigateUp() => HandleShopInput(Vector2.up);

        public void NavigateDown() => HandleShopInput(Vector2.down);

        public void NavigateLeft() => HandleShopInput(Vector2.left);

        public void NavigateRight() => HandleShopInput(Vector2.right);

        public void ConfirmPurchase() => PurchaseSelectedItemIfPossible();

        private void Start()
        {
            if (_purchaseHandler == null)
            {
                Debug.LogError("ShopManager dependencies were not configured by GameBootstrapper.", this);
                enabled = false;
                return;
            }

            Initialize();
            LoadShopPurchases();
        }

        private void Update()
        {
            if (_isShopOpen == false)
            {
                return;
            }

            HandleShopInput();
        }

        private void OnDestroy()
        {
            UnbindItemViews();

            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(CloseShop);
            }

            if (_uiManager != null)
            {
                _uiManager.OnCurrencyTabClicked -= HandleCurrencyTabClick;
                if (_uiManager.BuyButton != null)
                {
                    _uiManager.BuyButton.onClick.RemoveListener(ConfirmPurchase);
                }
            }
        }

        private void Initialize()
        {
            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(CloseShop);
                _closeButton.onClick.AddListener(CloseShop);
            }

            _uiManager ??= GetComponentInChildren<ShopUIManager>(true);
            if (_uiManager == null)
            {
                Debug.LogError("ShopUIManager was not found in the shop hierarchy.", this);
                return;
            }

            _uiManager.ConfigureWallet(_wallet);
            _uiManager.OnCurrencyTabClicked -= HandleCurrencyTabClick;
            _uiManager.OnCurrencyTabClicked += HandleCurrencyTabClick;

            if (_uiManager.BuyButton != null)
            {
                _uiManager.BuyButton.onClick.RemoveListener(ConfirmPurchase);
                _uiManager.BuyButton.onClick.AddListener(ConfirmPurchase);
            }

            FindInputProvider();
            InitializeNavigation();
            InitializeItemViews();
        }

        private void EnsureInitialized()
        {
            if (_navigationController == null)
            {
                Initialize();
            }

            _presenter ??= new ShopSelectionPresenter(_uiManager, _navigationController);
        }

        private void FindInputProvider()
        {
            _input = _inputProvider;
        }

        private void LoadShopPurchases()
        {
            if (_save != null && _save.HasSave() && _save.CurrentSave?.Purchases != null)
            {
                foreach (ShopItemData item in _shopItems)
                {
                    if (item != null && item.HasLegacyPurchaseRecord()
                        && item.ItemId != ShopItemIds.ActivateLastChance
                        && item.ItemId != ShopItemIds.RestoreArmor)
                    {
                        _save.MarkItemPurchased(item.ItemId);
                    }
                }

                new ShopCatalog(_shopItems).RestorePurchases(_save.CurrentSave.Purchases);
            }

            _uiManager?.RefreshItemViews();
            _presenter?.UpdateUI();
            _presenter?.UpdateDetailsPanel();
        }

        private void InitializeNavigation()
        {
            _navigationController = new ShopCatalog(_shopItems).CreateNavigation();
            _presenter = new ShopSelectionPresenter(_uiManager, _navigationController);
        }

        private void InitializeItemViews()
        {
            UnbindItemViews();
            if (_uiManager == null)
            {
                return;
            }

            Dictionary<CoinType, List<ShopItemData>> itemsByCurrency = new ShopCatalog(_shopItems).GroupByCurrency();
            foreach (KeyValuePair<CoinType, List<ShopItemData>> group in itemsByCurrency)
            {
                for (int index = 0; index < group.Value.Count; index++)
                {
                    ShopItemView itemView = _uiManager.GetItemView(group.Key, index);
                    if (itemView == null)
                    {
                        continue;
                    }

                    itemView.Initialize(group.Value[index]);
                    itemView.OnPointerSelected -= HandlePointerSelection;
                    itemView.OnPointerSelected += HandlePointerSelection;
                    _boundViews.Add(itemView);
                }
            }
        }

        private void UnbindItemViews()
        {
            foreach (ShopItemView view in _boundViews)
            {
                if (view != null)
                {
                    view.OnPointerSelected -= HandlePointerSelection;
                }
            }

            _boundViews.Clear();
        }

        private void HandlePointerSelection(IShopItem selectedItem)
        {
            if (_navigationController != null
                && selectedItem != null
                && _navigationController.TrySetSelectedItem(selectedItem))
            {
                OnNavigationChanged();
            }
        }

        private void HandleCurrencyTabClick(CoinType currency)
        {
            if (_navigationController != null && _navigationController.TrySetCurrency(currency))
            {
                OnNavigationChanged();
            }
        }

        private void HandleShopInput()
        {
            Vector2 input = new Vector2(Input.GetAxisRaw(HorizontalAxisName), Input.GetAxisRaw(VerticalAxisName));
            HandleShopInput(input);

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                PurchaseSelectedItemIfPossible();
            }

            if ((_input != null && _input.IsMenuPressed) || Input.GetKeyDown(KeyCode.Escape))
            {
                CloseShop();
            }
        }

        private void HandleShopInput(Vector2 input)
        {
            if (_navigationController != null && _navigationController.TryMove(input))
            {
                OnNavigationChanged();
            }
        }

        private void OnNavigationChanged()
        {
            _presenter?.UpdateUI();
            _presenter?.UpdateDetailsPanel();
        }

        private void PurchaseSelectedItemIfPossible()
        {
            IShopItem item = _navigationController?.GetCurrentItem();
            if (item == null)
            {
                return;
            }

            if (item.CanBePurchased() == false)
            {
                _presenter?.ShowCannotPurchaseMessage(item);
                return;
            }

            bool success = _purchaseHandler != null && _purchaseHandler.TryPurchaseItem(item.ItemId);
            bool isEnglish = LocalizationManager.CurrentLanguage == GameLanguage.English;
            if (success == false)
            {
                _uiManager?.ShowPurchaseMessage(isEnglish
                    ? "<color=red>Failed to purchase</color>"
                    : "<color=red>Не удалось купить предмет</color>");
                return;
            }

            _uiManager?.ShowPurchaseMessage(isEnglish
                ? "Purchase successful"
                : "Покупка успешна");
            _uiManager?.RefreshLastChanceItems();
            _presenter?.UpdateUI();
            _presenter?.UpdateDetailsPanel();
        }

        private void SetShopInputMode(bool isShopOpen)
        {
            _inputProvider?.SetShopMode(isShopOpen);
        }
    }
}
