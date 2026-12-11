using System;
using Hauntscope.Core.Services;
using VContainer.Unity;

namespace Hauntscope.Gameplay.Analytics
{
    // How fast Google Play Billing becomes ready (Pavko 2026-11-22): store_ready(ms) once per session when the products
    // arrive, and iap_init_failed(reason, attempt) once per session at the first failure, never a spam of retries.
    public sealed class StoreAnalytics : IStartable, IDisposable
    {
        private readonly IIapStore _store;
        private readonly IAnalyticsService _analytics;
        private readonly IClock _clock;
        private DateTime _startedUtc;
        private bool _readyReported;
        private bool _failureReported;
        private int _failures;

        public StoreAnalytics(IIapStore store, IAnalyticsService analytics, IClock clock)
        {
            _store = store;
            _analytics = analytics;
            _clock = clock;
        }

        public void Start()
        {
            _startedUtc = _clock.UtcNow;
            _store.Changed += OnChanged;
            _store.ConnectFailed += OnConnectFailed;
            OnChanged();
        }

        public void Dispose()
        {
            _store.Changed -= OnChanged;
            _store.ConnectFailed -= OnConnectFailed;
        }

        private void OnChanged()
        {
            if (_readyReported || !_store.IsReady)
                return;

            _readyReported = true;
            var ms = (long)Math.Max(0d, (_clock.UtcNow - _startedUtc).TotalMilliseconds);
            _analytics.Log(AnalyticsNames.StoreReady, AnalyticsParameter.Of(AnalyticsNames.Milliseconds, ms),
                AnalyticsParameter.Of(AnalyticsNames.Attempt, _failures + 1));
        }

        private void OnConnectFailed(string reason)
        {
            _failures++;
            if (_failureReported)
                return;

            _failureReported = true;
            _analytics.Log(AnalyticsNames.IapInitFailed, AnalyticsParameter.Of(AnalyticsNames.Reason, Trim(reason)),
                AnalyticsParameter.Of(AnalyticsNames.Attempt, _failures));
        }

        // GA4 keeps up to 100 characters of a parameter value.
        private static string Trim(string reason)
        {
            const int MaxLength = 100;
            if (string.IsNullOrEmpty(reason))
                return string.Empty;

            return reason.Length <= MaxLength ? reason : reason.Substring(0, MaxLength);
        }
    }
}
