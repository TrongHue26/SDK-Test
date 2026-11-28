using System;
using Firebase;
using Firebase.Extensions;
using UnityEngine;

namespace SDKDemo
{
    public class FirebaseInitializer
    {
        public bool IsReady { get; private set; }

        // Checks Google Play services on the device, then creates the default FirebaseApp
        public void Initialize(Action<bool> onComplete)
        {
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    Debug.LogError($"[Firebase] Init failed: {task.Exception?.GetBaseException().Message}");
                    onComplete?.Invoke(false);
                    return;
                }

                IsReady = task.Result == DependencyStatus.Available;

                if (IsReady)
                    Debug.Log("[Firebase] Ready");
                else
                    Debug.LogError($"[Firebase] Dependencies not available: {task.Result}");

                onComplete?.Invoke(IsReady);
            });
        }
    }
}
