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

        public event Action OnUpdated;

        public string WelcomeMessage => Config.GetValue(WelcomeMessageKey).StringValue;
        public long RewardAmount => Config.GetValue(RewardAmountKey).LongValue;
        public bool AdsEnabled => Config.GetValue(AdsEnabledKey).BooleanValue;
        public bool IapEnabled => Config.GetValue(IapEnabledKey).BooleanValue;

        private static FirebaseRemoteConfig Config => FirebaseRemoteConfig.DefaultInstance;

        // Sets local defaults so the app works offline, then fetches the server values
        public void Initialize()
        {
            var defaults = new Dictionary<string, object>
            {
                { WelcomeMessageKey, "Welcome (default)" },
                { RewardAmountKey, 100 },
                { AdsEnabledKey, true },
                { IapEnabledKey, true }
            };

            Config.SetDefaultsAsync(defaults).ContinueWithOnMainThread(_ =>
            {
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
                    Debug.Log($"[RemoteConfig] Activated. reward_amount = {RewardAmount}");
                    OnUpdated?.Invoke();
                });
            });
        }
    }
}
