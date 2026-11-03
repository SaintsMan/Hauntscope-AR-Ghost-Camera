using System;
using System.Linq;
using Hauntscope.Gameplay.Analytics;
using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.CrossPromo;
using Hauntscope.Gameplay.Progress;
using Hauntscope.Tests.EditMode.Fakes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hauntscope.Tests.EditMode
{
    public sealed class CrossPromoOffersTests
    {
        private const string Potter = "com.pavko.wizzardpotter";
        private const string Hawkins = "com.Pavko.HawkinsSecretsQuiz";
        private const string On = "{\"enabled\":true,\"target\":\"potter\",\"min_sessions\":5,\"min_games\":3,\"cooldown_hours\":72,\"max_shows\":3}";

        private FakeRemoteValues _remote;
        private PlayerProgress _progress;
        private CrossPromoLedger _ledger;
        private FakeSaveService _save;
        private FakeInstalledApps _installed;
        private FakeDeviceRegion _region;
        private FakeStorePage _store;
        private FakeClock _clock;
        private FakeLocalization _localization;
        private FakeAnalyticsService _analytics;
        private CrossPromoOffers _offers;

        [SetUp]
        public void SetUp()
        {
            _remote = new FakeRemoteValues();
            _remote.Values[RemoteKeys.CrossPromo] = On;
            _progress = new PlayerProgress();
            PlayHunts(5);
            CatchGhosts(3);
            _ledger = new CrossPromoLedger();
            _save = new FakeSaveService();
            _installed = new FakeInstalledApps();
            _region = new FakeDeviceRegion();
            _store = new FakeStorePage();
            _clock = new FakeClock();
            _localization = new FakeLocalization();
            _analytics = new FakeAnalyticsService();
            _offers = new CrossPromoOffers(
                new CrossPromoConfig(),
                _remote,
                _progress,
                _ledger,
                new CrossPromoLedgerRepository(_save),
                _installed,
                _region,
                _store,
                _clock,
                _localization,
                _analytics);
        }

        [Test]
        public void Find_NoValueFromServer_ShowsNothing()
        {
            _remote.Values.Clear();

            Assert.That(Find(), Is.Null);
        }

        [Test]
        public void Find_EnabledValueAllLimitsMet_ReturnsTheTarget()
        {
            var offer = Find();

            Assert.That(offer.Target, Is.EqualTo("potter"));
            Assert.That(offer.Placement, Is.EqualTo(CrossPromoPlacements.Catch));
        }

        [TestCase("{\"enabled\":false,\"target\":\"potter\"}")]
        [TestCase("{\"target\":\"potter\"}")]
        [TestCase("{\"enabled\":true}")]
        [TestCase("{\"enabled\":true,\"target\":\"pizza\"}")]
        [TestCase("not json")]
        [TestCase("{\"enabled\":true,")]
        public void Find_DisabledOrBrokenValue_ShowsNothing(string value)
        {
            _remote.Values[RemoteKeys.CrossPromo] = value;

            Assert.That(Find(), Is.Null);
        }

        [Test]
        public void Find_TargetAlreadyInstalled_ShowsNothing()
        {
            _installed.Packages.Add(Potter);

            Assert.That(Find(), Is.Null);
        }

        [Test]
        public void Find_FallbackTargetInstalled_IgnoresItForPotter()
        {
            _installed.Packages.Add(Hawkins);

            Assert.That(Find(), Is.Not.Null);
        }

        [Test]
        public void Find_RemoteSwitchesToFallback_UsesHawkinsPackage()
        {
            _remote.Values[RemoteKeys.CrossPromo] = "{\"enabled\":true,\"target\":\"hawkins\"}";

            var offer = Find();

            Assert.That(offer.Target, Is.EqualTo("hawkins"));
            Assert.That(offer.MarketUrl, Does.Contain("id=" + Hawkins));
        }

        [Test]
        public void Find_InstalledCheckFails_ShowsNothing()
        {
            _installed.Throws = true;
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("cross-promo skipped"));

            Assert.That(Find(), Is.Null);
        }

        [Test]
        public void Find_TooFewHunts_ShowsNothing()
        {
            _progress = new PlayerProgress();
            PlayHunts(4);
            CatchGhosts(3);
            RebuildWithProgress();

            Assert.That(Find(), Is.Null);
        }

        [Test]
        public void Find_TooFewCatches_ShowsNothing()
        {
            _progress = new PlayerProgress();
            PlayHunts(5);
            CatchGhosts(2);
            RebuildWithProgress();

            Assert.That(Find(), Is.Null);
        }

        [Test]
        public void Find_ValueLeavesLimitsOut_KeepsTheBuildDefaults()
        {
            _remote.Values[RemoteKeys.CrossPromo] = "{\"enabled\":true,\"target\":\"potter\"}";
            _progress = new PlayerProgress();
            CatchGhosts(1);
            RebuildWithProgress();

            Assert.That(Find(), Is.Null);
        }

        [Test]
        public void Find_InsideCooldown_ShowsNothing()
        {
            _offers.ReportShown(Find());
            _clock.Advance(TimeSpan.FromHours(71));

            Assert.That(Find(), Is.Null);
        }

        [Test]
        public void Find_CooldownOver_ShowsAgain()
        {
            _offers.ReportShown(Find());
            _clock.Advance(TimeSpan.FromHours(72));

            Assert.That(Find(), Is.Not.Null);
        }

        [Test]
        public void Find_MaxShowsReached_ShowsNothingEver()
        {
            for (var i = 0; i < 3; i++)
            {
                _offers.ReportShown(Find());
                _clock.Advance(TimeSpan.FromHours(72));
            }

            Assert.That(Find(), Is.Null);
        }

        [Test]
        public void Find_CountryOutsideList_ShowsNothing()
        {
            _remote.Values[RemoteKeys.CrossPromo] = WithCountries();
            _region.CountryCode = "br";

            Assert.That(Find(), Is.Null);
        }

        [Test]
        public void Find_CountryInListInAnotherCase_Shows()
        {
            _remote.Values[RemoteKeys.CrossPromo] = WithCountries();
            _region.CountryCode = "us";

            Assert.That(Find(), Is.Not.Null);
        }

        [Test]
        public void Find_CountryListAndUnknownCountry_ShowsNothing()
        {
            _remote.Values[RemoteKeys.CrossPromo] = WithCountries();

            Assert.That(Find(), Is.Null);
        }

        [Test]
        public void Find_NoCountryList_ShowsWithUnknownCountry()
        {
            Assert.That(Find(), Is.Not.Null);
        }

        [Test]
        public void Find_LineForRegionalLanguage_ComesFromItsBaseKey()
        {
            _remote.Values[RemoteKeys.CrossPromo] = "{\"enabled\":true,\"target\":\"potter\",\"texts\":{\"en\":\"Try it\",\"es\":\"Pruébalo\"}}";
            _localization.SetLanguage("es-419");

            Assert.That(Find().Line, Is.EqualTo("Pruébalo"));
        }

        [Test]
        public void Find_NoLineForLanguage_LeavesTheBuiltInKey()
        {
            _remote.Values[RemoteKeys.CrossPromo] = "{\"enabled\":true,\"target\":\"potter\",\"texts\":{\"uk\":\"Спробуй\"}}";

            var offer = Find();

            Assert.That(offer.Line, Is.Null.Or.Empty);
            Assert.That(offer.LineKey, Is.EqualTo("crosspromo.line.potter"));
        }

        [Test]
        public void Find_Links_CarryAllTheTagsAndAReferrer()
        {
            var offer = Find();

            Assert.That(offer.MarketUrl, Does.StartWith("market://details?id=" + Potter + "&utm_source=hauntscope&utm_medium=crosspromo&utm_campaign=catch&referrer=utm_source%3Dhauntscope%26utm_medium%3Dcrosspromo%26utm_campaign%3Dcatch"));
            Assert.That(offer.WebUrl, Does.StartWith("https://play.google.com/store/apps/details?id=" + Potter + "&utm_source=hauntscope"));
        }

        [Test]
        public void ReportShown_SavesTheCountForTheNextLaunch()
        {
            _offers.ReportShown(Find());

            var ledger = new CrossPromoLedgerRepository(_save).Load();

            Assert.That(ledger.Shows, Is.EqualTo(1));
            Assert.That(ledger.LastShownUtc, Is.EqualTo(_clock.UtcNow));
        }

        [Test]
        public void ReportShown_LogsTargetAndPlacement()
        {
            _offers.ReportShown(Find());

            var logged = _analytics.Parameters[_analytics.Events.IndexOf(AnalyticsNames.CrossPromoShown)];
            Assert.That(logged.Single(p => p.Name == AnalyticsNames.Target).Text, Is.EqualTo("potter"));
            Assert.That(logged.Single(p => p.Name == AnalyticsNames.Placement).Text, Is.EqualTo("catch"));
        }

        [Test]
        public void Open_LogsTheClickAndOpensTheStorePage()
        {
            var offer = Find();

            _offers.Open(offer);

            Assert.That(_analytics.Events.Count(e => e == AnalyticsNames.CrossPromoClick), Is.EqualTo(1));
            Assert.That(_store.Opened, Is.EqualTo(new[] { offer.MarketUrl }));
        }

        [Test]
        public void ReportDismissed_LogsTheDismissAndOpensNothing()
        {
            _offers.ReportDismissed(Find());

            Assert.That(_analytics.Events.Count(e => e == AnalyticsNames.CrossPromoDismiss), Is.EqualTo(1));
            Assert.That(_store.Opened, Is.Empty);
        }

        private CrossPromoOffer Find()
        {
            return _offers.Find(CrossPromoPlacements.Catch);
        }

        private static string WithCountries()
        {
            return "{\"enabled\":true,\"target\":\"potter\",\"countries\":[\"US\",\"CA\"]}";
        }

        private void PlayHunts(int count)
        {
            for (var i = 0; i < count; i++)
                _progress.RegisterSession();
        }

        private void CatchGhosts(int count)
        {
            for (var i = 0; i < count; i++)
                _progress.AddCapture("ghost", 0);
        }

        private void RebuildWithProgress()
        {
            _offers = new CrossPromoOffers(
                new CrossPromoConfig(),
                _remote,
                _progress,
                _ledger,
                new CrossPromoLedgerRepository(_save),
                _installed,
                _region,
                _store,
                _clock,
                _localization,
                _analytics);
        }
    }
}
