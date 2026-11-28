using System;
using Firebase.Analytics;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SDKDemo
{
    public class FirebasePanel : MonoBehaviour
    {
        [SerializeField] private Button _logEventButton;
        [SerializeField] private Button _fetchConfigButton;
        [SerializeField] private Button _logExceptionButton;
        [SerializeField] private Button _testCrashButton;
        [SerializeField] private TMP_Text _testCrashLabel;
        [SerializeField] private TMP_Text _configText;

        private AnalyticsService _analytics;
        private RemoteConfigService _remoteConfig;
        private CrashlyticsService _crashlytics;
        private bool _crashArmed;

        private void Awake()
        {
            SetInteractable(false);
            _configText.text = "Firebase initializing...";
        }

        private void OnDestroy()
        {
            if (_remoteConfig != null)
                _remoteConfig.OnUpdated -= RefreshConfig;
        }

        public void Bind(AnalyticsService analytics, RemoteConfigService remoteConfig, CrashlyticsService crashlytics)
        {
            _analytics = analytics;
            _remoteConfig = remoteConfig;
            _crashlytics = crashlytics;

            _remoteConfig.OnUpdated += RefreshConfig;

            _logEventButton.onClick.AddListener(OnLogEventClicked);
            _fetchConfigButton.onClick.AddListener(_remoteConfig.FetchAndActivate);
            _logExceptionButton.onClick.AddListener(OnLogExceptionClicked);
            _testCrashButton.onClick.AddListener(OnTestCrashClicked);

            SetInteractable(true);
        }

        private void OnLogEventClicked()
        {
            _analytics.LogEvent("demo_button_clicked", new Parameter("button_id", "log_event"));
        }

        private void OnLogExceptionClicked()
        {
            _crashlytics.LogNonFatal(new InvalidOperationException("Demo non-fatal exception"));
        }

        // First tap only warns, second tap really crashes the app
        private void OnTestCrashClicked()
        {
            if (!_crashArmed)
            {
                _crashArmed = true;
                _testCrashLabel.text = "Tap again to CRASH";
                Debug.LogWarning("[Crashlytics] App will crash on next tap. Reopen it to upload the report.");
                return;
            }

            _crashlytics.ForceCrash();
        }

        private void RefreshConfig()
        {
            _configText.text =
                $"{_remoteConfig.WelcomeMessage}\n" +
                $"reward_amount: {_remoteConfig.RewardAmount}\n" +
                $"ads_enabled: {_remoteConfig.AdsEnabled}\n" +
                $"iap_enabled: {_remoteConfig.IapEnabled}";
        }

        private void SetInteractable(bool value)
        {
            _logEventButton.interactable = value;
            _fetchConfigButton.interactable = value;
            _logExceptionButton.interactable = value;
            _testCrashButton.interactable = value;
        }
    }
}
