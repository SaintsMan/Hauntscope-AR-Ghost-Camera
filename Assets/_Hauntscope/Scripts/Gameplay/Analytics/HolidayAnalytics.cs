using System;
using Hauntscope.Core.Services;
using Hauntscope.Gameplay.Holiday;
using VContainer.Unity;

namespace Hauntscope.Gameplay.Analytics
{
    // The GA4 events of Holiday Nights (GDD 5.45, 5.39): joining, advent windows, lures set down, winter catches and
    // postcards shared. One event per player action, never per frame.
    public sealed class HolidayAnalytics : IStartable, IDisposable
    {
        private readonly IAnalyticsService _analytics;
        private readonly HolidayCollection _collection;

        public HolidayAnalytics(IAnalyticsService analytics, HolidayCollection collection)
        {
            _analytics = analytics;
            _collection = collection;
        }

        public void Start()
        {
            _collection.Joined += OnJoined;
            _collection.AdventClaimed += OnAdventClaimed;
            _collection.WinterCaptured += OnWinterCaptured;
            _collection.LurePlaced += OnLurePlaced;
        }

        public void Dispose()
        {
            _collection.Joined -= OnJoined;
            _collection.AdventClaimed -= OnAdventClaimed;
            _collection.WinterCaptured -= OnWinterCaptured;
            _collection.LurePlaced -= OnLurePlaced;
        }

        public void PostcardShared(string ghostId)
        {
            _analytics.Log(AnalyticsNames.PostcardShare, AnalyticsParameter.Of(AnalyticsNames.Ghost, ghostId ?? string.Empty));
        }

        private void OnJoined(string source)
        {
            _analytics.Log(AnalyticsNames.EventJoin, AnalyticsParameter.Of(AnalyticsNames.EventId, AnalyticsNames.HolidayEventId),
                AnalyticsParameter.Of(AnalyticsNames.Source, source ?? string.Empty));
        }

        private void OnAdventClaimed(AdventClaim claim)
        {
            _analytics.Log(AnalyticsNames.AdventClaim, AnalyticsParameter.Of(AnalyticsNames.Day, claim.Day),
                AnalyticsParameter.Of(AnalyticsNames.Streak, claim.Streak));
        }

        private void OnWinterCaptured(string ghostId, int count, bool isHost)
        {
            _analytics.Log(AnalyticsNames.XmasCapture, AnalyticsParameter.Of(AnalyticsNames.Ghost, ghostId),
                AnalyticsParameter.Of(AnalyticsNames.Count, count), AnalyticsParameter.Of(AnalyticsNames.IsHost, AnalyticsNames.Of(isHost)));
        }

        private void OnLurePlaced(string lureId)
        {
            _analytics.Log(AnalyticsNames.LurePlace, AnalyticsParameter.Of(AnalyticsNames.ItemId, lureId));
        }
    }
}
