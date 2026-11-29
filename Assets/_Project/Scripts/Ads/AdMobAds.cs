using System;
using System.Collections.Generic;
using Firebase.Analytics;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace SDKDemo
{
    public class AdMobAds : AdNetwork
    {
        // Google's public test ad units, swap for real units from the AdMob console before release
#if UNITY_IOS
        private const string BannerId = "ca-app-pub-3940256099942544/2934735716";
        private const string InterstitialId = "ca-app-pub-3940256099942544/4411468910";
        private const string RewardedId = "ca-app-pub-3940256099942544/1712485313";
#else
        private const string BannerId = "ca-app-pub-3940256099942544/6300978111";
        private const string InterstitialId = "ca-app-pub-3940256099942544/1033173712";
        private const string RewardedId = "ca-app-pub-3940256099942544/5224354917";
#endif

        // Ad Inspector only opens on test devices: the Nox emulator used in development, add yours from the
        // "setTestDeviceIds" line AdMob prints in logcat
        private static readonly List<string> TestDeviceIds = new() { "5BC731006E5E34B416C14647A7631414" };

        public override string Name => "admob";
        public override bool IsInitialized => _isReady;
        public override bool IsRewardedReady => _rewarded != null && _rewarded.CanShowAd();
        public override bool IsInterstitialReady => _interstitial != null && _interstitial.CanShowAd();

        private InterstitialAd _interstitial;
        private RewardedAd _rewarded;
        private BannerView _banner;
        private bool _isReady;
        private bool _bannerWanted;
        private bool _loadingInterstitial;
        private bool _loadingRewarded;

        public AdMobAds(AnalyticsService analytics) : base(analytics)
        {
        }

        // Consent first (GDPR/UMP), then the SDK, so no ad is requested before the user has answered
        public override void Initialize()
        {
            // Callbacks arrive on the Android thread so analytics fire while Unity is paused behind a fullscreen ad,
            // anything touching game state is pushed back to the Unity thread through OnMain
            _ = MobileAds.Instance; // creates the plugin's main thread executor used by OnMain

            ConsentInformation.Update(new ConsentRequestParameters(), updateError => OnMain(() =>
            {
                if (updateError != null)
                {
                    Debug.LogWarning($"[Ads] Consent update failed: {updateError.Message}");
                    InitializeSdk();
                    return;
                }

                ConsentForm.LoadAndShowConsentFormIfRequired(formError => OnMain(() =>
                {
                    if (formError != null)
                        Debug.LogWarning($"[Ads] Consent form failed: {formError.Message}");

                    if (ConsentInformation.CanRequestAds())
                    {
                        InitializeSdk();
                        return;
                    }

                    Debug.LogWarning("[Ads] User consent does not allow ad requests");
                    SetStatus("Blocked · no ad consent");
                }));
            }));
        }

        public override void ShowRewarded(string placement, Action onRewarded)
        {
            var ad = _rewarded;
            _rewarded = null;
            var earned = false;

            ad.OnAdFullScreenContentOpened += () => LogAd("rewarded", "open", placement);
            ad.OnAdClicked += () => LogAd("rewarded", "click", placement);
            ad.OnAdFullScreenContentClosed += () =>
            {
                LogAd("rewarded", "close", placement);
                OnMain(() =>
                {
                    ad.Destroy();
                    LoadRewarded();
                    // Reward is applied after the ad closes so the game never resumes behind the ad
                    if (earned)
                        onRewarded?.Invoke();
                });
            };
            ad.OnAdFullScreenContentFailed += error =>
            {
                LogAd("rewarded", "failed", placement, new Parameter("error", error.GetMessage()));
                OnMain(() =>
                {
                    ad.Destroy();
                    LoadRewarded();
                    Notify("Ad failed to show");
                });
            };

            ad.Show(reward =>
            {
                LogAd("rewarded", "reward", placement, new Parameter("amount", reward.Amount));
                OnMain(() => earned = true);
            });
        }

        public override void ShowInterstitial(string placement, Action onClosed)
        {
            var ad = _interstitial;
            _interstitial = null;

            ad.OnAdFullScreenContentOpened += () => LogAd("interstitial", "open", placement);
            ad.OnAdClicked += () => LogAd("interstitial", "click", placement);
            ad.OnAdFullScreenContentClosed += () =>
            {
                LogAd("interstitial", "close", placement);
                OnMain(() =>
                {
                    ad.Destroy();
                    LoadInterstitial();
                    onClosed?.Invoke();
                });
            };
            ad.OnAdFullScreenContentFailed += error =>
            {
                LogAd("interstitial", "failed", placement, new Parameter("error", error.GetMessage()));
                OnMain(() =>
                {
                    ad.Destroy();
                    LoadInterstitial();
                    onClosed?.Invoke();
                });
            };

            ad.Show();
        }

        public override void SetBannerVisible(bool visible)
        {
            _bannerWanted = visible;
            if (_banner == null) return;

            if (visible)
                _banner.Show();
            else
                _banner.Hide();
        }

        public override void OpenDebugger()
        {
            MobileAds.OpenAdInspector(error => OnMain(() =>
            {
                if (error != null)
                    Notify($"Ad Inspector: {error.GetMessage()}");
            }));
        }

        private void InitializeSdk()
        {
            MobileAds.SetRequestConfiguration(new RequestConfiguration { TestDeviceIds = TestDeviceIds });
            MobileAds.Initialize(_ => OnMain(() =>
            {
                _isReady = true;
                Debug.Log("[Ads] AdMob initialized");
                SetStatus("Ready · Google test ads");
                LoadInterstitial();
                LoadRewarded();
                CreateBanner();
                RaiseInitialized();
            }));
        }

        private void LoadInterstitial()
        {
            if (!_isReady || _loadingInterstitial || _interstitial != null) return;

            _loadingInterstitial = true;
            InterstitialAd.Load(InterstitialId, new AdRequest(), (ad, error) => OnMain(() =>
            {
                _loadingInterstitial = false;
                if (error != null || ad == null)
                {
                    Debug.LogWarning($"[Ads] AdMob interstitial load failed: {error?.GetMessage()}");
                    return;
                }

                _interstitial = ad;
                Debug.Log("[Ads] AdMob interstitial loaded");
            }));
        }

        private void LoadRewarded()
        {
            if (!_isReady || _loadingRewarded || _rewarded != null) return;

            _loadingRewarded = true;
            RewardedAd.Load(RewardedId, new AdRequest(), (ad, error) => OnMain(() =>
            {
                _loadingRewarded = false;
                if (error != null || ad == null)
                {
                    Debug.LogWarning($"[Ads] AdMob rewarded load failed: {error?.GetMessage()}");
                    return;
                }

                _rewarded = ad;
                Debug.Log("[Ads] AdMob rewarded loaded");
            }));
        }

        private void CreateBanner()
        {
            var size = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);
            _banner = new BannerView(BannerId, size, AdPosition.Bottom);
            _banner.OnBannerAdLoaded += () =>
            {
                LogAd("banner", "loaded");
                // A finished load can make the view visible again, so re-apply what the current screen wants
                OnMain(() => SetBannerVisible(_bannerWanted));
            };
            _banner.OnBannerAdLoadFailed += error => LogAd("banner", "failed", null, new Parameter("error", error.GetMessage()));
            _banner.OnAdClicked += () => LogAd("banner", "click");
            _banner.LoadAd(new AdRequest());
            SetBannerVisible(_bannerWanted);
        }

        private static void OnMain(Action action) => MobileAdsEventExecutor.ExecuteInUpdate(action);
    }
}
