using System;

namespace SDKDemo
{
    // Remote Config "ad_network" picks the network, the other one is the fallback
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
        private bool _quitting;

        private AdNetwork Preferred =>
            string.Equals(_remoteConfig.AdNetwork?.Trim(), "max", StringComparison.OrdinalIgnoreCase) ? _max : _admob;
        private AdNetwork Backup => Preferred == _max ? _admob : _max;
        // MAX without a key never initializes
        private AdNetwork BannerNetwork => Preferred.IsInitialized || !Backup.IsInitialized ? Preferred : Backup;

        public AdService(PlayerData player, AnalyticsService analytics, RemoteConfigService remoteConfig)
        {
            _player = player;
            _remoteConfig = remoteConfig;
            _admob = new AdMobAds(analytics);
            _max = new MaxAds(analytics);

            UnityEngine.Application.quitting += () => _quitting = true;
            _admob.Message += Notify;
            _max.Message += Notify;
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

        // no remove ads check, used by SDK Lab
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
            // screens get OnDisable on quit, after the SDK banner objects are already destroyed
            if (_quitting) return;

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
