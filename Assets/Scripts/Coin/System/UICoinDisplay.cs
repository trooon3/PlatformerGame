using ControllerShop;
using GameLogic;
using UnityEngine;

namespace Controller
{
    public sealed class UICoinDisplay : MonoBehaviour
    {
        [SerializeField]
        private CoinDisplay[] _coinDisplays;
        private IWalletManager _wallet;

        public void ConfigureWallet(IWalletManager wallet)
        {
            _wallet = wallet;
        }

        private void Start()
        {
            if (_wallet == null)
            {
                return;
            }

            _wallet.OnCoinsChanged += OnCoinsChanged;
            InitializeDisplay();
        }

        private void OnDestroy()
        {
            if (_wallet != null)
            {
                _wallet.OnCoinsChanged -= OnCoinsChanged;
            }
        }

        private void InitializeDisplay()
        {
            if (_coinDisplays == null || _wallet == null)
            {
                return;
            }

            foreach (CoinDisplay display in _coinDisplays)
            {
                if (display == null)
                {
                    continue;
                }

                int currentCoins = _wallet.GetCoins(display.CoinType);
                UpdateCoinDisplay(display, currentCoins);
            }
        }

        private void OnCoinsChanged(CoinType coinType, int newAmount)
        {
            if (_coinDisplays == null)
            {
                return;
            }

            foreach (CoinDisplay display in _coinDisplays)
            {
                if (display == null || display.CoinType != coinType)
                {
                    continue;
                }

                UpdateCoinDisplay(display, newAmount);
                break;
            }
        }

        private void UpdateCoinDisplay(CoinDisplay display, int amount)
        {
            if (display.CoinText == null)
            {
                return;
            }

            display.CoinText.text = FormatCoinAmount(display.DisplayFormat, amount);
        }

        private string FormatCoinAmount(string displayFormat, int amount)
        {
            if (string.IsNullOrEmpty(displayFormat))
            {
                return amount.ToString();
            }

            try
            {
                return string.Format(displayFormat, amount);
            }
            catch (System.FormatException)
            {
                return amount.ToString();
            }
        }
    }
}
