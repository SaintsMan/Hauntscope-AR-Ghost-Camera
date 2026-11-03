#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using Hauntscope.Core.Services;
using UnityEngine;
using UnityEngine.Android;

namespace Hauntscope.Infrastructure.PlayStore
{
    // The SIM says where the player lives and needs no permission; a phone without one falls back to the network, then
    // to the system language's region, which a Wi-Fi tablet always has.
    public sealed class AndroidDeviceRegion : IDeviceRegion
    {
        private const string TelephonyService = "phone";

        public string CountryCode
        {
            get
            {
                var country = FromTelephony();
                return string.IsNullOrEmpty(country) ? FromLocale() : country;
            }
        }

        private static string FromTelephony()
        {
            try
            {
                using var telephony = AndroidApplication.currentActivity.Call<AndroidJavaObject>("getSystemService", TelephonyService);
                if (telephony == null)
                    return string.Empty;

                var sim = telephony.Call<string>("getSimCountryIso");
                return string.IsNullOrEmpty(sim) ? telephony.Call<string>("getNetworkCountryIso") : sim;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Hauntscope: SIM country unreadable ({exception.Message}).");
                return string.Empty;
            }
        }

        private static string FromLocale()
        {
            try
            {
                using var locale = new AndroidJavaClass("java.util.Locale");
                using var current = locale.CallStatic<AndroidJavaObject>("getDefault");
                return current.Call<string>("getCountry") ?? string.Empty;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Hauntscope: system region unreadable ({exception.Message}).");
                return string.Empty;
            }
        }
    }
}
#endif
