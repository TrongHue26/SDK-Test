using UnityEngine;

namespace SDKDemo
{
    public class SDKBootstrapper : MonoBehaviour
    {
        [SerializeField] private GameFlow _gameFlow;
        [SerializeField] private GameFeedback _feedback;
        [SerializeField] private FirebasePanel _firebasePanel;
        [SerializeField] private Toast _toast;
        [SerializeField] private SdkTestPanel _sdkTestPanel;

        [Header("Screens")]
        [SerializeField] private HomeScreen _homeScreen;
        [SerializeField] private ResultScreen _resultScreen;
        [SerializeField] private ShopScreen _shopScreen;
        [SerializeField] private SkinsScreen _skinsScreen;
        [SerializeField] private SettingsScreen _settingsScreen;

        private readonly FirebaseInitializer _firebase = new();
        private readonly AnalyticsService _analytics = new();
        private readonly RemoteConfigService _remoteConfig = new();
        private readonly CrashlyticsService _crashlytics = new();

        // Game runs right away on local data, Firebase services switch on once ready
        private void Start()
        {
            var player = PlayerData.Load();
            var ads = new AdService(player, _analytics, _remoteConfig);
            var iap = new IAPService(player, _analytics);

            _feedback.Bind(player);
            _gameFlow.Bind(player, ads, _analytics, _remoteConfig);
            _homeScreen.Bind(player, ads);
            _resultScreen.Bind(player);
            _shopScreen.Bind(player, iap, ads, _remoteConfig);
            _skinsScreen.Bind(player, _analytics);
            _settingsScreen.Bind(player);

            foreach (var wallet in FindObjectsByType<WalletView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                wallet.Bind(player);

            _sdkTestPanel.Bind(iap, ads);
            ads.Message += _toast.Show;
            ads.Initialize();
            iap.Initialize();
            _firebase.Initialize(OnFirebaseInitialized);
        }

        private void OnFirebaseInitialized(bool success)
        {
            if (!success) return;

            _analytics.IsReady = true;
            _crashlytics.Initialize();
            _firebasePanel.Bind(_analytics, _remoteConfig, _crashlytics);
            _remoteConfig.Initialize();
        }
    }
}
