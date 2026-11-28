using System;
using Firebase.Crashlytics;
using UnityEngine;
using UnityEngine.Diagnostics;

namespace SDKDemo
{
    public class CrashlyticsService
    {
        public void Initialize()
        {
            Crashlytics.ReportUncaughtExceptionsAsFatal = true;
        }

        public void LogNonFatal(Exception exception)
        {
            Crashlytics.LogException(exception);
            Debug.Log($"[Crashlytics] Non-fatal sent: {exception.Message}");
        }

        // Native crash so the NDK handler reports it as a real fatal on next launch
        public void ForceCrash()
        {
            // Editor and game share one process, a forced crash would kill the Editor
            if (Application.isEditor)
            {
                Debug.LogWarning("[Crashlytics] Test crash is skipped in Editor, run it on device");
                return;
            }

            Crashlytics.Log("Test crash triggered from demo UI");
            Utils.ForceCrash(ForcedCrashCategory.AccessViolation);
        }
    }
}
