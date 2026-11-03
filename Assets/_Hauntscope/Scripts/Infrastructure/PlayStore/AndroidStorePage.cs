#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using Hauntscope.Core.Services;
using UnityEngine;
using UnityEngine.Android;

namespace Hauntscope.Infrastructure.PlayStore
{
    // An explicit VIEW intent: Application.OpenURL hides the failure a device without Play gives, and that failure is
    // the only signal to fall back to the web page.
    public sealed class AndroidStorePage : IStorePage
    {
        private const string ActionView = "android.intent.action.VIEW";
        private const int FlagActivityNewTask = 0x10000000;

        public void Open(string marketUrl, string webUrl)
        {
            if (!TryView(marketUrl))
                TryView(webUrl);
        }

        private static bool TryView(string url)
        {
            try
            {
                using var uriClass = new AndroidJavaClass("android.net.Uri");
                using var uri = uriClass.CallStatic<AndroidJavaObject>("parse", url);
                using var intent = new AndroidJavaObject("android.content.Intent", ActionView, uri);
                using var flagged = intent.Call<AndroidJavaObject>("addFlags", FlagActivityNewTask);
                AndroidApplication.currentActivity.Call("startActivity", intent);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Hauntscope: store page unavailable ({exception.Message}).");
                return false;
            }
        }
    }
}
#endif
