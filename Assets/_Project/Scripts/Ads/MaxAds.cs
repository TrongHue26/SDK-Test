using System;
using AppLovinMax.Internal;
using Firebase.Analytics;
using UnityEngine;

namespace SDKDemo
{
    public class MaxAds : AdNetwork
    {
        // Ad units from dash.applovin.com (Android), the SDK key goes in AppLovin > Integration Manager
        private const string BannerUnit = "";
        private const string InterstitialUnit = "";
        private const string RewardedUnit = "";

        // MAX plays its own stub ads in the Editor without an SDK key, any non-empty id is enough there
        private static string BannerId => Resolve(BannerUnit, "editor-stub-banner");
        private static string InterstitialId => Resolve(InterstitialUnit, "editor-stub-interstitial");
        private static string RewardedId => Resolve(RewardedUnit, "editor-stub-rewarded");

        public override string Name => "max";
        public override bool IsInitialized => _isReady;
        public override bool IsRewardedReady => _isReady && MaxSdk.IsRewardedAdReady(RewardedId);
        public override bool IsInterstitialReady => _isReady && MaxSdk.IsInterstitialReady(InterstitialId);

        private static bool IsConfigured =>
            !string.IsNullOrEmpty(BannerId) && !string.IsNullOrEmpty(InterstitialId) && !string.IsNullOrEmpty(RewardedId);

        private bool _isReady;
        private bool _bannerWanted;
        private bool _earned;
        private string _rewardedPlacement;
        private string _interstitialPlacement;
        private Action _onRewarded;
        private Action _onInterstitialClosed;

        public MaxAds(AnalyticsService analytics) : base(analytics)
        {
        }

        public override void Initialize()
        {
            if (!IsConfigured)
            {
                Debug.LogWarning("[Ads] AppLovin MAX not configured, fill the ad unit ids in MaxAds and the SDK key in Integration Manager");
                SetStatus("Not configured · needs SDK key + ad unit ids");
                return;
            }

            SetStatus("Initializing...");

            // Same threading rule as AdMob: analytics right away, game state on the Unity thread
            MaxSdkBase.InvokeEventsOnUnityMainThread = false;
            MaxEventExecutor.InitializeIfNeeded();

            MaxSdkCallbacks.OnSdkInitializedEvent += config => OnMain(() =>
            {
                if (!config.IsSuccessfullyInitialized)
                {
                    Debug.LogWarning("[Ads] AppLovin MAX failed to initialize, check the SDK key");
                    SetStatus("Init failed · check the SDK key");
                    return;
                }

                _isReady = true;
                Debug.Log("[Ads] AppLovin MAX initialized");
                SetStatus(Application.isEditor ? "Ready · Editor stub ads" : "Ready");
                MaxSdk.LoadInterstitial(InterstitialId);
                MaxSdk.LoadRewardedAd(RewardedId);
                CreateBanner();
                RaiseInitialized();
            });

            SubscribeInterstitial();
            SubscribeRewarded();
            MaxSdk.InitializeSdk();
        }

        public override void ShowRewarded(string placement, Action onRewarded)
        {
            _rewardedPlacement = placement;
            _onRewarded = onRewarded;
            _earned = false;
            MaxSdk.ShowRewardedAd(RewardedId, placement);
        }

        public override void ShowInterstitial(string placement, Action onClosed)
        {
            _interstitialPlacement = placement;
            _onInterstitialClosed = onClosed;
            MaxSdk.ShowInterstitial(InterstitialId, placement);
        }

        public override void SetBannerVisible(bool visible)
        {
            _bannerWanted = visible;
            if (!_isReady) return;

            if (visible)
                MaxSdk.ShowBanner(BannerId);
            else
                MaxSdk.HideBanner(BannerId);
        }

        public override void OpenDebugger()
        {
            if (Application.isEditor)
            {
                Notify("Mediation Debugger only runs on a device");
                return;
            }

            MaxSdk.ShowMediationDebugger();
        }

        private void SubscribeRewarded()
        {
            MaxSdkCallbacks.Rewarded.OnAdLoadedEvent += (_, _) => Debug.Log("[Ads] MAX rewarded loaded");
            MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent += (_, error) =>
                Debug.LogWarning($"[Ads] MAX rewarded load failed: {error.Message}");
            MaxSdkCallbacks.Rewarded.OnAdDisplayedEvent += (_, _) => LogAd("rewarded", "open", _rewardedPlacement);
            MaxSdkCallbacks.Rewarded.OnAdClickedEvent += (_, _) => LogAd("rewarded", "click", _rewardedPlacement);
            MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent += (_, reward, _) =>
            {
                LogAd("rewarded", "reward", _rewardedPlacement, new Parameter("amount", reward.Amount));
                OnMain(() => _earned = true);
            };
            MaxSdkCallbacks.Rewarded.OnAdHiddenEvent += (_, _) =>
            {
                LogAd("rewarded", "close", _rewardedPlacement);
                OnMain(() =>
                {
                    MaxSdk.LoadRewardedAd(RewardedId);
                    // Reward is applied after the ad closes so the game never resumes behind the ad
                    if (_earned)
                        _onRewarded?.Invoke();
                    _onRewarded = null;
                });
            };
            MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent += (_, error, _) =>
            {
                LogAd("rewarded", "failed", _rewardedPlacement, new Parameter("error", error.Message));
                OnMain(() =>
                {
                    MaxSdk.LoadRewardedAd(RewardedId);
                    _onRewarded = null;
                    Notify("Ad failed to show");
                });
            };
        }

        private void SubscribeInterstitial()
        {
            MaxSdkCallbacks.Interstitial.OnAdLoadedEvent += (_, _) => Debug.Log("[Ads] MAX interstitial loaded");
            MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent += (_, error) =>
                Debug.LogWarning($"[Ads] MAX interstitial load failed: {error.Message}");
            MaxSdkCallbacks.Interstitial.OnAdDisplayedEvent += (_, _) => LogAd("interstitial", "open", _interstitialPlacement);
            MaxSdkCallbacks.Interstitial.OnAdClickedEvent += (_, _) => LogAd("interstitial", "click", _interstitialPlacement);
            MaxSdkCallbacks.Interstitial.OnAdHiddenEvent += (_, _) =>
            {
                LogAd("interstitial", "close", _interstitialPlacement);
                OnMain(FinishInterstitial);
            };
            MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent += (_, error, _) =>
            {
                LogAd("interstitial", "failed", _interstitialPlacement, new Parameter("error", error.Message));
                OnMain(FinishInterstitial);
            };
        }

        private void FinishInterstitial()
        {
            MaxSdk.LoadInterstitial(InterstitialId);
            var onClosed = _onInterstitialClosed;
            _onInterstitialClosed = null;
            onClosed?.Invoke();
        }

        private void CreateBanner()
        {
            MaxSdkCallbacks.Banner.OnAdLoadedEvent += (_, _) => LogAd("banner", "loaded");
            MaxSdkCallbacks.Banner.OnAdLoadFailedEvent += (_, error) =>
                LogAd("banner", "failed", null, new Parameter("error", error.Message));
            MaxSdkCallbacks.Banner.OnAdClickedEvent += (_, _) => LogAd("banner", "click");

            MaxSdk.CreateBanner(BannerId, new MaxSdkBase.AdViewConfiguration(MaxSdkBase.AdViewPosition.BottomCenter));
            MaxSdk.SetBannerBackgroundColor(BannerId, Color.white);
            SetBannerVisible(_bannerWanted);
        }

        private static string Resolve(string id, string editorStub) =>
            string.IsNullOrEmpty(id) && Application.isEditor ? editorStub : id;

        private static void OnMain(Action action) => MaxEventExecutor.ExecuteOnMainThread(action, "SDKDemo");
    }
}
