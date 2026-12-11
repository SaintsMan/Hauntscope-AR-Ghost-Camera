using System;
using System.Collections.Generic;
using Hauntscope.Gameplay.Analytics;
using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.Engagement;
using Hauntscope.Gameplay.Iap;
using Hauntscope.Tests.EditMode.Fakes;
using NUnit.Framework;

namespace Hauntscope.Tests.EditMode
{
    public sealed class StoreReliabilityTests
    {
        private IapFixture _fixture;
        private FakeAnalyticsService _analytics;
        private StoreAnalytics _storeAnalytics;
        private PaidStore _paid;

        [SetUp]
        public void SetUp()
        {
            _fixture = new IapFixture();
            _analytics = new FakeAnalyticsService();
        }

        [TearDown]
        public void TearDown()
        {
            _storeAnalytics?.Dispose();
            _paid?.Dispose();
        }

        [Test]
        public void Start_StoreAlreadyReady_LogsStoreReadyWithFirstAttempt()
        {
            StartAnalytics();

            Assert.AreEqual(1, _analytics.Count(AnalyticsNames.StoreReady));
            Assert.AreEqual("0", _analytics.ParameterOf(AnalyticsNames.StoreReady, AnalyticsNames.Milliseconds));
            Assert.AreEqual("1", _analytics.ParameterOf(AnalyticsNames.StoreReady, AnalyticsNames.Attempt));
        }

        [Test]
        public void Changed_StoreBecomesReadyLater_LogsElapsedMilliseconds()
        {
            _fixture.Iap.IsReady = false;
            StartAnalytics();

            _fixture.Clock.Advance(TimeSpan.FromMilliseconds(2500));
            _fixture.Iap.BecomeReady();

            Assert.AreEqual(1, _analytics.Count(AnalyticsNames.StoreReady));
            Assert.AreEqual("2500", _analytics.ParameterOf(AnalyticsNames.StoreReady, AnalyticsNames.Milliseconds));
        }

        [Test]
        public void Changed_StoreReadyTwice_LogsStoreReadyOnce()
        {
            _fixture.Iap.IsReady = false;
            StartAnalytics();

            _fixture.Iap.BecomeReady();
            _fixture.Iap.BecomeReady();

            Assert.AreEqual(1, _analytics.Count(AnalyticsNames.StoreReady));
        }

        [Test]
        public void Changed_StoreNotReady_LogsNothing()
        {
            _fixture.Iap.IsReady = false;
            StartAnalytics();

            _fixture.Iap.RaiseChanged();

            Assert.AreEqual(0, _analytics.Count(AnalyticsNames.StoreReady));
        }

        [Test]
        public void ConnectFailed_FirstFailure_LogsReasonAndFirstAttempt()
        {
            _fixture.Iap.IsReady = false;
            StartAnalytics();

            _fixture.Iap.FailConnect("ServiceUnavailable");

            Assert.AreEqual(1, _analytics.Count(AnalyticsNames.IapInitFailed));
            Assert.AreEqual("ServiceUnavailable", _analytics.ParameterOf(AnalyticsNames.IapInitFailed, AnalyticsNames.Reason));
            Assert.AreEqual("1", _analytics.ParameterOf(AnalyticsNames.IapInitFailed, AnalyticsNames.Attempt));
        }

        [Test]
        public void ConnectFailed_RepeatedFailures_LogsOnlyTheFirst()
        {
            _fixture.Iap.IsReady = false;
            StartAnalytics();

            _fixture.Iap.FailConnect("ServiceUnavailable");
            _fixture.Iap.FailConnect("ServiceUnavailable");
            _fixture.Iap.FailConnect("BillingUnavailable");

            Assert.AreEqual(1, _analytics.Count(AnalyticsNames.IapInitFailed));
        }

        [Test]
        public void ConnectFailed_ReasonLongerThanLimit_TrimsItToOneHundredCharacters()
        {
            _fixture.Iap.IsReady = false;
            StartAnalytics();

            _fixture.Iap.FailConnect(new string('x', 250));

            Assert.AreEqual(100, _analytics.ParameterOf(AnalyticsNames.IapInitFailed, AnalyticsNames.Reason).Length);
        }

        [Test]
        public void Changed_ReadyAfterTwoFailures_ReportsThirdAttempt()
        {
            _fixture.Iap.IsReady = false;
            StartAnalytics();

            _fixture.Iap.FailConnect("ServiceUnavailable");
            _fixture.Iap.FailConnect("ServiceUnavailable");
            _fixture.Iap.BecomeReady();

            Assert.AreEqual("3", _analytics.ParameterOf(AnalyticsNames.StoreReady, AnalyticsNames.Attempt));
        }

        [Test]
        public void Remember_NewPrices_ReturnsThemFromANewCacheOverTheSameSave()
        {
            var cache = new IapPriceCache(_fixture.Store.Save);

            cache.Remember(Products(), product => "price-" + product.ProductId);
            var reloaded = new IapPriceCache(_fixture.Store.Save);

            Assert.AreEqual("price-ecto_vial", reloaded.PriceOf("ecto_vial"));
            Assert.AreEqual("price-field_kit", reloaded.PriceOf("field_kit"));
        }

        [Test]
        public void Remember_SamePricesAgain_DoesNotSaveAgain()
        {
            var cache = new IapPriceCache(_fixture.Store.Save);
            cache.Remember(Products(), product => "price-" + product.ProductId);
            var saves = _fixture.Store.Save.SaveCount;

            cache.Remember(Products(), product => "price-" + product.ProductId);

            Assert.AreEqual(saves, _fixture.Store.Save.SaveCount);
        }

        [Test]
        public void Remember_OnePriceChanged_SavesAndReplacesIt()
        {
            var cache = new IapPriceCache(_fixture.Store.Save);
            cache.Remember(Products(), product => "old");
            var saves = _fixture.Store.Save.SaveCount;

            cache.Remember(Products(), product => product.ProductId == "ecto_vial" ? "new" : "old");

            Assert.AreEqual(saves + 1, _fixture.Store.Save.SaveCount);
            Assert.AreEqual("new", cache.PriceOf("ecto_vial"));
            Assert.AreEqual("old", cache.PriceOf("field_kit"));
        }

        [Test]
        public void Remember_EmptyLivePrice_KeepsTheCachedOne()
        {
            var cache = new IapPriceCache(_fixture.Store.Save);
            cache.Remember(Products(), product => "old");
            var saves = _fixture.Store.Save.SaveCount;

            cache.Remember(Products(), product => string.Empty);

            Assert.AreEqual("old", cache.PriceOf("ecto_vial"));
            Assert.AreEqual(saves, _fixture.Store.Save.SaveCount);
        }

        [Test]
        public void PriceOf_UnknownProduct_ReturnsEmptyText()
        {
            var cache = new IapPriceCache(_fixture.Store.Save);

            Assert.AreEqual(string.Empty, cache.PriceOf("missing"));
        }

        [Test]
        public void StoreRetryDelayFor_DefaultSchedule_GrowsThenHoldsTheLastStep()
        {
            var config = new IapConfig();

            Assert.AreEqual(5f, config.StoreRetryDelayFor(1));
            Assert.AreEqual(30f, config.StoreRetryDelayFor(2));
            Assert.AreEqual(120f, config.StoreRetryDelayFor(3));
            Assert.AreEqual(300f, config.StoreRetryDelayFor(4));
            Assert.AreEqual(300f, config.StoreRetryDelayFor(9));
        }

        [Test]
        public void StoreRetryDelayFor_AttemptBelowOne_TreatedAsFirstAttempt()
        {
            var config = new IapConfig();

            Assert.AreEqual(5f, config.StoreRetryDelayFor(0));
            Assert.AreEqual(5f, config.StoreRetryDelayFor(-3));
        }

        [Test]
        public void PriceOf_StoreNotReady_ReturnsTheCachedPrice()
        {
            var cache = new IapPriceCache(_fixture.Store.Save);
            cache.Remember(Products(), product => "cached");
            _fixture.Iap.IsReady = false;
            StartPaid(cache);

            Assert.AreEqual("cached", _paid.PriceOf(_fixture.Vial));
        }

        [Test]
        public void PriceOf_StoreNotReadyAndNothingCached_ReturnsEmptyText()
        {
            _fixture.Iap.IsReady = false;
            StartPaid(new IapPriceCache(_fixture.Store.Save));

            Assert.AreEqual(string.Empty, _paid.PriceOf(_fixture.Vial));
        }

        [Test]
        public void PriceOf_StoreReady_ReturnsTheLivePriceInsteadOfTheCachedOne()
        {
            var cache = new IapPriceCache(_fixture.Store.Save);
            cache.Remember(Products(), product => "cached");
            _fixture.Iap.IsReady = false;
            StartPaid(cache);

            _fixture.Iap.BecomeReady();

            Assert.AreEqual("$9", _paid.PriceOf(_fixture.Vial));
        }

        [Test]
        public void Changed_StoreBecomesReady_RemembersLivePricesForNextSession()
        {
            var cache = new IapPriceCache(_fixture.Store.Save);
            _fixture.Iap.IsReady = false;
            StartPaid(cache);

            _fixture.Iap.BecomeReady();
            var nextSession = new IapPriceCache(_fixture.Store.Save);

            Assert.AreEqual("$9", nextSession.PriceOf("ecto_vial"));
        }

        [Test]
        public void ConnectFailed_BillingUnavailable_SetsIsBillingUnavailable()
        {
            _fixture.Iap.IsReady = false;
            StartPaid(null);

            _fixture.Iap.FailConnect("BillingUnavailable");

            Assert.IsTrue(_paid.IsBillingUnavailable);
        }

        [Test]
        public void ConnectFailed_OtherReason_LeavesIsBillingUnavailableOff()
        {
            _fixture.Iap.IsReady = false;
            StartPaid(null);

            _fixture.Iap.FailConnect("ServiceUnavailable");

            Assert.IsFalse(_paid.IsBillingUnavailable);
        }

        [Test]
        public void ConnectFailed_NullReason_LeavesIsBillingUnavailableOff()
        {
            _fixture.Iap.IsReady = false;
            StartPaid(null);

            _fixture.Iap.FailConnect(null);

            Assert.IsFalse(_paid.IsBillingUnavailable);
        }

        [Test]
        public void Changed_StoreReadyAfterBillingUnavailable_ClearsIsBillingUnavailable()
        {
            _fixture.Iap.IsReady = false;
            StartPaid(null);
            _fixture.Iap.FailConnect("BillingUnavailable");

            _fixture.Iap.BecomeReady();

            Assert.IsFalse(_paid.IsBillingUnavailable);
        }

        private void StartAnalytics()
        {
            _storeAnalytics = new StoreAnalytics(_fixture.Iap, _analytics, _fixture.Clock);
            _storeAnalytics.Start();
        }

        private void StartPaid(IapPriceCache cache)
        {
            var store = _fixture.Store;
            var granter = new RewardGranter(store.Progress, store.ProgressRepository, store.Inventory, store.InventoryRepository, store.Config);
            var grant = new IapGrant(granter, store.Inventory, store.InventoryRepository, _fixture.History);
            _paid = new PaidStore(_fixture.Iap, _fixture.Config, _fixture.History, _fixture.HistoryRepository, grant, cache);
            _paid.Start();
        }

        private List<IapProductData> Products()
        {
            return new List<IapProductData> { _fixture.Vial, _fixture.FieldKit };
        }
    }
}
