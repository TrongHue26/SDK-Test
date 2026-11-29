using Firebase.Analytics;
using UnityEngine;

namespace SDKDemo
{
    public class AnalyticsService
    {
        public bool IsReady { get; set; }

        public void LogEvent(string eventName, params Parameter[] parameters)
        {
            // Game can run before Firebase is ready or without it, events are just dropped then
            if (!IsReady) return;

            FirebaseAnalytics.LogEvent(eventName, parameters);
            Debug.Log($"[Analytics] Event sent: {eventName}");
        }
    }
}
