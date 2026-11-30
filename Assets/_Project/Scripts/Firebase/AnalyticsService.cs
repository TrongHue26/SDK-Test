using Firebase.Analytics;
using UnityEngine;

namespace SDKDemo
{
    public class AnalyticsService
    {
        public bool IsReady { get; set; }

        public void LogEvent(string eventName, params Parameter[] parameters)
        {
            // dropped until Firebase is ready
            if (!IsReady) return;

            FirebaseAnalytics.LogEvent(eventName, parameters);
            Debug.Log($"[Analytics] Event sent: {eventName}");
        }
    }
}
