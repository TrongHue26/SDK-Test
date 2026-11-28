using Firebase.Analytics;
using UnityEngine;

namespace SDKDemo
{
    public class AnalyticsService
    {
        public void LogEvent(string eventName, params Parameter[] parameters)
        {
            FirebaseAnalytics.LogEvent(eventName, parameters);
            Debug.Log($"[Analytics] Event sent: {eventName}");
        }
    }
}
