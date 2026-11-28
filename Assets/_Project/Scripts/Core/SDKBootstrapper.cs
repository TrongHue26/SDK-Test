using UnityEngine;

namespace SDKDemo
{
    public class SDKBootstrapper : MonoBehaviour
    {
        [SerializeField] private FirebasePanel _firebasePanel;

        private readonly FirebaseInitializer _firebase = new();

        private void Start()
        {
            _firebase.Initialize(OnFirebaseInitialized);
        }

        private void OnFirebaseInitialized(bool success)
        {
            if (!success) return;

            var analytics = new AnalyticsService();
            var remoteConfig = new RemoteConfigService();
            var crashlytics = new CrashlyticsService();

            crashlytics.Initialize();
            _firebasePanel.Bind(analytics, remoteConfig, crashlytics);
            remoteConfig.Initialize();
        }
    }
}
