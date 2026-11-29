using System;
using System.Collections.Generic;
using Firebase.Extensions;
using Firebase.RemoteConfig;
using UnityEngine;

namespace SDKDemo
{
    public class RemoteConfigService
    {
        private const string WelcomeMessageKey = "welcome_message";
        private const string RewardAmountKey = "reward_amount";
        private const string AdsEnabledKey = "ads_enabled";
        private const string IapEnabledKey = "iap_enabled";
        private const string BlockSpeedKey = "block_speed";
        private const string AdNetworkKey = "ad_network";
        private const long DefaultRewardAmount = 100;
        private const float DefaultBlockSpeed = 3.5f;
        private const string DefaultAdNetwork = "admob";

        public event Action OnUpdated;

        private bool _isReady;

        public string WelcomeMessage => Config.GetValue(WelcomeMessageKey).StringValue;
        public bool AdsEnabled => Config.GetValue(AdsEnabledKey).BooleanValue;
        public bool IapEnabled => Config.GetValue(IapEnabledKey).BooleanValue;

        // Read by the game before Firebase is ready, so they fall back to local defaults
        public long RewardAmount => _isReady ? Config.GetValue(RewardAmountKey).LongValue : DefaultRewardAmount;
        public float BlockSpeed => _isReady ? (float)Config.GetValue(BlockSpeedKey).DoubleValue : DefaultBlockSpeed;
        public string AdNetwork => _isReady ? Config.GetValue(AdNetworkKey).StringValue : DefaultAdNetwork;

        private static FirebaseRemoteConfig Config => FirebaseRemoteConfig.DefaultInstance;

        // Sets local defaults so the app works offline, then fetches the server values
        public void Initialize()
        {
            var defaults = new Dictionary<string, object>
            {
                { WelcomeMessageKey, "Welcome (default)" },
                { RewardAmountKey, DefaultRewardAmount },
                { AdsEnabledKey, true },
                { IapEnabledKey, true },
                { BlockSpeedKey, DefaultBlockSpeed },
                { AdNetworkKey, DefaultAdNetwork }
            };

            Config.SetDefaultsAsync(defaults).ContinueWithOnMainThread(_ =>
            {
                _isReady = true;
                OnUpdated?.Invoke();
                FetchAndActivate();
            });
        }

        public void FetchAndActivate()
        {
            // shortcut: zero cache so every tap hits the server for the demo, use the default 12h in production
            Config.FetchAsync(TimeSpan.Zero).ContinueWithOnMainThread(fetchTask =>
            {
                if (fetchTask.IsFaulted || fetchTask.IsCanceled)
                {
                    Debug.LogError($"[RemoteConfig] Fetch failed: {fetchTask.Exception?.GetBaseException().Message}");
                    return;
                }

                Config.ActivateAsync().ContinueWithOnMainThread(_ =>
                {
                    Debug.Log($"[RemoteConfig] Activated. reward_amount = {RewardAmount}, ad_network = {AdNetwork}");
                    OnUpdated?.Invoke();
                });
            });
        }
    }
}
