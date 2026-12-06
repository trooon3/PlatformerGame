using Controller;
using Controller.Shop;
using Player;
using Player.Input;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameLogic
{
    [DefaultExecutionOrder(-10000)]
    public sealed class GameBootstrapper : MonoBehaviour
    {
        private static GameBootstrapper _instance;

        public static void InitializeBeforeSceneLoad()
        {
            if (_instance != null)
            {
                return;
            }

            GameObject bootstrapObject = new GameObject(nameof(GameBootstrapper));
            DontDestroyOnLoad(bootstrapObject);
            bootstrapObject.AddComponent<GameBootstrapper>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            GameServices.EnsureInitialized();
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void Start()
        {
            ConfigureSceneDependencies();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ConfigureSceneDependencies();
        }

        private void ConfigureSceneDependencies()
        {
            Hero hero = FindFirstObjectByType<Hero>();
            ArmorManager armorManager = hero != null
                ? hero.GetComponent<ArmorManager>()
                : FindFirstObjectByType<ArmorManager>();
            WalletManager wallet = FindFirstObjectByType<WalletManager>();
            SaveSystem save = SaveSystem.Instance;
            MiniMapController miniMap = FindFirstObjectByType<MiniMapController>();
            AggregatedInputProvider inputProvider = FindFirstObjectByType<AggregatedInputProvider>();

            ShopManager[] shopManagers = FindObjectsByType<ShopManager>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            foreach (ShopManager shopManager in shopManagers)
            {
                if (shopManager != null)
                {
                    shopManager.ConfigureDependencies(
                        hero,
                        armorManager,
                        wallet,
                        save,
                        GameServices.Preferences,
                        miniMap,
                        inputProvider);
                }
            }

            UICoinDisplay[] coinDisplays = FindObjectsByType<UICoinDisplay>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            foreach (UICoinDisplay coinDisplay in coinDisplays)
            {
                coinDisplay?.ConfigureWallet(wallet);
            }

            PersistentWallet[] legacyWalletAdapters = FindObjectsByType<PersistentWallet>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            foreach (PersistentWallet legacyWalletAdapter in legacyWalletAdapters)
            {
                if (legacyWalletAdapter == null)
                {
                    continue;
                }

                legacyWalletAdapter.Configure(wallet, GameServices.Preferences);
                legacyWalletAdapter.LoadCoins();
            }
        }
    }
}
