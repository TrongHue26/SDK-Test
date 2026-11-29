using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SDKDemo
{
    // SDK Lab buttons that hit each SDK directly, independent of the game flow and Remote Config
    public class SdkTestPanel : MonoBehaviour
    {
        private const string Placement = "sdk_lab";

        [SerializeField] private Toast _toast;

        [SerializeField] private TMP_Text _servingText;

        [Header("Unity IAP")]
        [SerializeField] private TMP_Text _iapStatus;
        [SerializeField] private Button _buyCoinsButton;
        [SerializeField] private Button _buyNoAdsButton;
        [SerializeField] private Button _restoreButton;

        [Header("AdMob")]
        [SerializeField] private TMP_Text _admobStatus;
        [SerializeField] private Button _admobInterstitialButton;
        [SerializeField] private Button _admobRewardedButton;
        [SerializeField] private Button _admobBannerButton;
        [SerializeField] private Button _admobDebugButton;

        [Header("AppLovin MAX")]
        [SerializeField] private TMP_Text _maxStatus;
        [SerializeField] private Button _maxInterstitialButton;
        [SerializeField] private Button _maxRewardedButton;
        [SerializeField] private Button _maxBannerButton;
        [SerializeField] private Button _maxDebugButton;

        private IAPService _iap;
        private AdService _ads;
        private AdNetwork _bannerNetwork;

        private void OnEnable()
        {
            RefreshIap();
            RefreshAds();
        }

        private void OnDisable()
        {
            // Test banners belong to this screen only, the game re-shows its own banner on Home
            if (_ads != null && _bannerNetwork != null)
                _ads.ShowBannerOn(_bannerNetwork, false);
            _bannerNetwork = null;
        }

        private void OnDestroy()
        {
            if (_iap != null)
                _iap.StateChanged -= RefreshIap;
            if (_ads != null)
                _ads.StatusChanged -= RefreshAds;
        }

        public void Bind(IAPService iap, AdService ads)
        {
            _iap = iap;
            _ads = ads;

            _buyCoinsButton.onClick.AddListener(() => _iap.Purchase(IAPService.Coins500));
            _buyNoAdsButton.onClick.AddListener(() => _iap.Purchase(IAPService.RemoveAds));
            _restoreButton.onClick.AddListener(_iap.Restore);
            _iap.StateChanged += RefreshIap;

            BindAds(_ads.AdMob, _admobInterstitialButton, _admobRewardedButton, _admobBannerButton, _admobDebugButton);
            BindAds(_ads.Max, _maxInterstitialButton, _maxRewardedButton, _maxBannerButton, _maxDebugButton);
            _ads.StatusChanged += RefreshAds;
            RefreshIap();
            RefreshAds();
        }

        private void BindAds(AdNetwork network, Button interstitial, Button rewarded, Button banner, Button debug)
        {
            debug.onClick.AddListener(() =>
            {
                if (CheckReady(network))
                    network.OpenDebugger();
            });
            interstitial.onClick.AddListener(() =>
            {
                if (!CheckReady(network)) return;
                _ads.ShowInterstitial(network, Placement, () => _toast.Show($"{network.Name} interstitial closed"));
            });
            rewarded.onClick.AddListener(() =>
            {
                if (!CheckReady(network)) return;
                _ads.ShowRewarded(network, Placement, () => _toast.Show($"{network.Name} reward received"));
            });
            banner.onClick.AddListener(() =>
            {
                if (!CheckReady(network)) return;

                var show = _bannerNetwork != network;
                _ads.ShowBannerOn(network, show);
                _bannerNetwork = show ? network : null;
                _toast.Show($"{network.Name} banner {(show ? "shown" : "hidden")}");
            });
        }

        private bool CheckReady(AdNetwork network)
        {
            if (network.IsInitialized) return true;

            _toast.Show($"{network.Name}: {network.Status}");
            return false;
        }

        private void RefreshAds()
        {
            if (_ads == null) return;

            _admobStatus.text = _ads.AdMob.Status;
            _maxStatus.text = _ads.Max.Status;
            _servingText.text = _ads.ServingText;
        }

        private void RefreshIap()
        {
            if (_iap == null) return;

            _iapStatus.text = _iap.Status;
            _buyCoinsButton.interactable = _iap.CanBuy(IAPService.Coins500);
            _buyNoAdsButton.interactable = _iap.CanBuy(IAPService.RemoveAds);
            _restoreButton.interactable = _iap.IsReady;
        }
    }
}
