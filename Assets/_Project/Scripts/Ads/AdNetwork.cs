using System;
using System.Threading.Tasks;
using Firebase.Analytics;
using UnityEngine;

namespace SDKDemo
{
    public abstract class AdNetwork
    {
        public event Action<string> Message;
        public event Action Initialized;
        public event Action StatusChanged;

        public string Status { get; private set; } = "Starting...";

        public abstract string Name { get; }
        public abstract bool IsInitialized { get; }
        public abstract bool IsRewardedReady { get; }
        public abstract bool IsInterstitialReady { get; }

        private readonly AnalyticsService _analytics;

        protected AdNetwork(AnalyticsService analytics)
        {
            _analytics = analytics;
        }

        public abstract void Initialize();
        public abstract void ShowRewarded(string placement, Action onRewarded);
        public abstract void ShowInterstitial(string placement, Action onClosed);
        public abstract void SetBannerVisible(bool visible);
        public abstract void OpenDebugger();

        // e.g. admob_rewarded_open_revive
        public void LogAd(string format, string step, string placement = null, params Parameter[] extra)
        {
            var name = placement == null ? $"{Name}_{format}_{step}" : $"{Name}_{format}_{step}_{placement}";
            Debug.Log($"[Ads] {name}");

            var parameters = new Parameter[extra.Length + 3];
            parameters[0] = new Parameter("ad_network", Name);
            parameters[1] = new Parameter("ad_format", format);
            parameters[2] = new Parameter("placement", placement ?? format);
            extra.CopyTo(parameters, 3);
            _analytics.LogEvent(name, parameters);
        }

        protected static async void RetryLater(Action load)
        {
            await Task.Delay(TimeSpan.FromSeconds(15));
            if (Application.isPlaying)
                load();
        }

        protected void Notify(string message)
        {
            Message?.Invoke(message);
        }

        protected void SetStatus(string status)
        {
            Status = status;
            StatusChanged?.Invoke();
        }

        protected void RaiseInitialized()
        {
            Initialized?.Invoke();
        }
    }
}
