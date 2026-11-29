using System;

namespace SDKDemo
{
    // Game-facing ads: Remote Config "ad_network" picks AdMob or MAX, the other one covers when the pick has no fill
    public class AdService
    {
        public event Action<string> Message;
        public event Action StatusChanged;

        public string ServingText => $"Game ads use {(Preferred == _max ? "AppLovin MAX" : "AdMob")} (Remote Config ad_network)";

        private readonly PlayerData _player;
        private readonly RemoteConfigService _remoteConfig;
        private readonly AdNetwork _admob;
        private readonly AdNetwork _max;
        private bool _bannerWanted;

        private AdNetwork Preferred =>
            string.Equals(_remoteConfig.AdNetwork?.Trim(), "max", StringComparison.OrdinalIgnoreCase) ? _max : _admob;
        private AdNetwork Backup => Preferred == _max ? _admob : _max;
        // Banner sticks to the preferred network unless that SDK never came up (e.g. MAX without a key)
        private AdNetwork BannerNetwork => Preferred.IsInitialized || !Backup.IsInitialized ? Preferred : Backup;

        public AdService(PlayerData player, AnalyticsService analytics, RemoteConfigService remoteConfig)
        {
            _player = player;
            _remoteConfig = remoteConfig;
            _admob = new AdMobAds(analytics);
            _max = new MaxAds(analytics);

            _admob.Message += Notify;
            _max.Message += Notify;
            // Re-pick the banner network whenever an SDK comes up or the config changes
            _admob.Initialized += () => SetBannerVisible(_bannerWanted);
            _max.Initialized += () => SetBannerVisible(_bannerWanted);
            _remoteConfig.OnUpdated += () => SetBannerVisible(_bannerWanted);

            _admob.StatusChanged += RaiseStatusChanged;
            _max.StatusChanged += RaiseStatusChanged;
            _remoteConfig.OnUpdated += RaiseStatusChanged;
        }

        public void Initialize()
        {
            _admob.Initialize();
            _max.Initialize();
        }

        public AdNetwork AdMob => _admob;
        public AdNetwork Max => _max;

        public void ShowRewarded(string placement, Action onRewarded)
        {
            var network = Preferred.IsRewardedReady || !Backup.IsRewardedReady ? Preferred : Backup;
            ShowRewarded(network, placement, onRewarded);
        }

        // Explicit network, used by the SDK Lab test buttons
        public void ShowRewarded(AdNetwork network, string placement, Action onRewarded)
        {
            network.LogAd("rewarded", "request", placement);
            if (!network.IsRewardedReady)
            {
                network.LogAd("rewarded", "not_ready", placement);
                Notify("Ad not ready yet, try again in a moment");
                return;
            }

            network.ShowRewarded(placement, onRewarded);
        }

        public void ShowInterstitial(string placement, Action onClosed)
        {
            if (_player.AdsRemoved)
            {
                Preferred.LogAd("interstitial", "skip_no_ads", placement);
                onClosed?.Invoke();
                return;
            }

            var network = Preferred.IsInterstitialReady || !Backup.IsInterstitialReady ? Preferred : Backup;
            ShowInterstitial(network, placement, onClosed);
        }

        // No "remove ads" check here, the SDK Lab must be able to show one on demand
        public void ShowInterstitial(AdNetwork network, string placement, Action onClosed)
        {
            network.LogAd("interstitial", "request", placement);
            if (!network.IsInterstitialReady)
            {
                network.LogAd("interstitial", "not_ready", placement);
                onClosed?.Invoke();
                return;
            }

            network.ShowInterstitial(placement, onClosed);
        }

        public void SetBannerVisible(bool visible)
        {
            _bannerWanted = visible;
            ShowBannerOn(BannerNetwork, visible && !_player.AdsRemoved);
        }

        public void ShowBannerOn(AdNetwork network, bool visible)
        {
            (network == _admob ? _max : _admob).SetBannerVisible(false);
            network.SetBannerVisible(visible);
        }

        private void RaiseStatusChanged()
        {
            StatusChanged?.Invoke();
        }

        private void Notify(string message)
        {
            Message?.Invoke(message);
        }
    }
}
