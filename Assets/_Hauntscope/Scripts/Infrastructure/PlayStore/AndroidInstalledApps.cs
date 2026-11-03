#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using Hauntscope.Core.Services;
using UnityEngine;
using UnityEngine.Android;

namespace Hauntscope.Infrastructure.PlayStore
{
    // Asks the package manager for the app's launcher entry: the call answers null instead of throwing for a missing
    // app, and needs only the <queries> list in the manifest, no QUERY_ALL_PACKAGES.
    public sealed class AndroidInstalledApps : IInstalledApps
    {
        public bool IsInstalled(string packageName)
        {
            try
            {
                using var manager = AndroidApplication.currentActivity.Call<AndroidJavaObject>("getPackageManager");
                using var launcher = manager.Call<AndroidJavaObject>("getLaunchIntentForPackage", packageName);
                return launcher != null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Hauntscope: installed apps unreadable ({exception.Message}).");
                return true;
            }
        }
    }
}
#endif
