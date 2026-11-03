using System;
using Hauntscope.Core.Services;
using Hauntscope.Gameplay.Analytics;
using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.Progress;
using UnityEngine;

namespace Hauntscope.Gameplay.CrossPromo
{
    // The studio's own cross-promotion: silent without the crosspromo value from the server, and any failure on the way
    // only means no card. It runs when a result screen asks, so it cannot touch the launch, ads, purchases or saves.
    public sealed class CrossPromoOffers
    {
        private readonly CrossPromoConfig _config;
        private readonly IRemoteValues _remote;
        private readonly PlayerProgress _progress;
        private readonly CrossPromoLedger _ledger;
        private readonly CrossPromoLedgerRepository _repository;
        private readonly IInstalledApps _installed;
        private readonly IDeviceRegion _region;
        private readonly IStorePage _store;
        private readonly IClock _clock;
        private readonly ILocalizationService _localization;
        private readonly IAnalyticsService _analytics;

        public CrossPromoOffers(
            CrossPromoConfig config,
            IRemoteValues remote,
            PlayerProgress progress,
            CrossPromoLedger ledger,
            CrossPromoLedgerRepository repository,
            IInstalledApps installed,
            IDeviceRegion region,
            IStorePage store,
            IClock clock,
            ILocalizationService localization,
            IAnalyticsService analytics)
        {
            _config = config;
            _remote = remote;
            _progress = progress;
            _ledger = ledger;
            _repository = repository;
            _installed = installed;
            _region = region;
            _store = store;
            _clock = clock;
            _localization = localization;
            _analytics = analytics;
        }

        // The card this placement may show right now; null for none.
        public CrossPromoOffer Find(string placement)
        {
            try
            {
                if (!_remote.TryGet(RemoteKeys.CrossPromo, out var raw)
                    || !CrossPromoRule.TryParse(raw, _config, out var rule) || !rule.Enabled)
                    return null;

                var target = _config.Find(rule.Target);
                if (target == null || !CrossPromoPolicy.Allows(rule, Facts(target)))
                    return null;

                return new CrossPromoOffer(
                    target.Key,
                    placement,
                    IconOf(rule, target),
                    rule.Texts?.For(_localization.CurrentLanguage),
                    target.LineKey,
                    CrossPromoLink.Market(target.Package, _config.Source, placement),
                    CrossPromoLink.Web(target.Package, _config.Source, placement));
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Hauntscope: cross-promo skipped ({exception.Message}).");
                return null;
            }
        }

        public void ReportShown(CrossPromoOffer offer)
        {
            _ledger.RecordShow(_clock.UtcNow);
            try
            {
                _repository.Save(_ledger);
            }
            catch (Exception exception)
            {
                // A full disk costs one more show at worst; it must not reach the result screen that asked.
                Debug.LogWarning($"Hauntscope: cross-promo count not saved ({exception.Message}).");
            }

            Log(AnalyticsNames.CrossPromoShown, offer);
        }

        public void Open(CrossPromoOffer offer)
        {
            Log(AnalyticsNames.CrossPromoClick, offer);
            _store.Open(offer.MarketUrl, offer.WebUrl);
        }

        public void ReportDismissed(CrossPromoOffer offer)
        {
            Log(AnalyticsNames.CrossPromoDismiss, offer);
        }

        private CrossPromoFacts Facts(CrossPromoTarget target)
        {
            return new CrossPromoFacts(
                _progress.TotalSessions,
                _progress.TotalCaptures,
                _ledger.Shows,
                _ledger.LastShownUtc,
                _clock.UtcNow,
                _region.CountryCode,
                _installed.IsInstalled(target.Package));
        }

        private Sprite IconOf(CrossPromoRule rule, CrossPromoTarget target)
        {
            var image = _config.Find(rule.Image);
            return image != null && image.Icon != null ? image.Icon : target.Icon;
        }

        private void Log(string eventName, CrossPromoOffer offer)
        {
            _analytics.Log(
                eventName,
                AnalyticsParameter.Of(AnalyticsNames.Target, offer.Target),
                AnalyticsParameter.Of(AnalyticsNames.Placement, offer.Placement));
        }
    }
}
