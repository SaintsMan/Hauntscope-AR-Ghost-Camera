using System.Threading;
using Cysharp.Threading.Tasks;
using Hauntscope.Core.Services;
using Hauntscope.Gameplay.Analytics;
using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.Hunt;

namespace Hauntscope.Gameplay.Ads
{
    // The result card of a ghost that got away: a rewarded ad brings it back once, with part of the battery. The button
    // only exists while an ad is loaded, never on a shift, and a ghost that got away twice stays gone.
    public sealed class SecondChance
    {
        private readonly IAdsService _ads;
        private readonly HuntSession _session;
        private readonly HuntLaunchOptions _options;
        private readonly SecondChanceConfig _config;
        private readonly RemoteTuning _tuning;
        private readonly IAnalyticsService _analytics;

        private bool _isShowing;
        private HuntResult _reported;

        public SecondChance(IAdsService ads, HuntSession session, HuntLaunchOptions options, SecondChanceConfig config, RemoteTuning tuning,
            IAnalyticsService analytics)
        {
            _ads = ads;
            _session = session;
            _options = options;
            _config = config;
            _tuning = tuning;
            _analytics = analytics;
        }

        public bool IsOffered
        {
            get
            {
                var result = _session.Result.Value;
                return result != null && result.Outcome == HuntOutcome.Escaped && !_session.IsRematch && _session.PendingRematch == null
                    && _options.Mode == HuntMode.Single && !_isShowing && _ads.IsRewardedReady
                    && _tuning.Bool(RemoteKeys.SecondChanceEnabled, _config.Enabled);
            }
        }

        public float Distance => _tuning.Float(RemoteKeys.SecondChanceDistance, _config.Distance, 0f, RemoteKeys.MaxGhostDistance);

        private float Battery => _tuning.Float(RemoteKeys.SecondChanceBattery, _config.Battery, 0.05f, 1f);

        // Once per result card, to weigh the watches against how often the button was there.
        public void ReportOffered()
        {
            var result = _session.Result.Value;
            if (!IsOffered || result == _reported)
                return;

            _reported = result;
            _analytics.Log(AnalyticsNames.RewardedOffer, AnalyticsParameter.Of(AnalyticsNames.Placement, AdPlacements.Escape));
        }

        public async UniTask<bool> RetryAsync(CancellationToken cancellationToken)
        {
            if (!IsOffered)
                return false;

            _isShowing = true;
            try
            {
                if (!await _ads.ShowRewardedAsync(cancellationToken, AdPlacements.Escape))
                    return false;

                _session.RequestRematch(Battery);
                return true;
            }
            finally
            {
                _isShowing = false;
            }
        }
    }
}
