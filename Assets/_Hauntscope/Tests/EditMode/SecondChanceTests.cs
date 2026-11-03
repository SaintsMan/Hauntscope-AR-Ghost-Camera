using System.Threading;
using Hauntscope.Gameplay.Ads;
using Hauntscope.Gameplay.Analytics;
using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.Hunt;
using Hauntscope.Tests.EditMode.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace Hauntscope.Tests.EditMode
{
    public sealed class SecondChanceTests
    {
        private GhostFixture _fixture;
        private GhostData _data;
        private HuntSession _session;
        private FakeAdsService _ads;
        private FakeRemoteValues _remote;
        private FakeAnalyticsService _analytics;
        private HuntLaunchOptions _options;
        private SecondChance _chance;

        [SetUp]
        public void SetUp()
        {
            _fixture = new GhostFixture();
            _data = ScriptableObject.CreateInstance<GhostData>();
            _session = new HuntSession();
            _session.Begin(_fixture.Ghost, _data);
            _ads = new FakeAdsService();
            _remote = new FakeRemoteValues();
            _analytics = new FakeAnalyticsService();
            _options = new HuntLaunchOptions();
            _options.SelectMode(HuntMode.Single);
            _chance = new SecondChance(_ads, _session, _options, new SecondChanceConfig(true, 0.5f, 3f), new RemoteTuning(_remote), _analytics);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_data);
        }

        [Test]
        public void IsOffered_GhostEscaped_ShowsTheButton()
        {
            _session.Finish(HuntOutcome.Escaped);

            Assert.IsTrue(_chance.IsOffered);
        }

        [Test]
        public void IsOffered_GhostCaught_HidesTheButton()
        {
            _session.Finish(HuntOutcome.Captured);

            Assert.IsFalse(_chance.IsOffered);
        }

        [Test]
        public void IsOffered_NoAdLoaded_HidesTheButton()
        {
            _ads.IsRewardedReady = false;

            _session.Finish(HuntOutcome.Escaped);

            Assert.IsFalse(_chance.IsOffered);
        }

        [Test]
        public void IsOffered_NightShift_HidesTheButton()
        {
            _options.SelectMode(HuntMode.Shift);

            _session.Finish(HuntOutcome.Escaped);

            Assert.IsFalse(_chance.IsOffered);
        }

        [Test]
        public void IsOffered_OffInConsole_HidesTheButton()
        {
            _remote.Values[RemoteKeys.SecondChanceEnabled] = "false";

            _session.Finish(HuntOutcome.Escaped);

            Assert.IsFalse(_chance.IsOffered);
        }

        [Test]
        public void IsOffered_GhostEscapedTwice_HidesTheButton()
        {
            _session.Begin(_fixture.Ghost, _data, isRematch: true);

            _session.Finish(HuntOutcome.Escaped);

            Assert.IsFalse(_chance.IsOffered);
        }

        [Test]
        public void Retry_AdWatched_BringsTheGhostBackWithPartOfTheBattery()
        {
            _session.Finish(HuntOutcome.Escaped);

            var retried = Retry();

            Assert.IsTrue(retried);
            Assert.IsTrue(_session.IsHuntAgainRequested);
            Assert.AreEqual(_data, _session.PendingRematch);
            Assert.AreEqual(0.5f, _session.RematchBattery, 1e-4f);
            Assert.IsFalse(_chance.IsOffered);
        }

        [Test]
        public void Retry_AdClosedEarly_LeavesTheCardAsItWas()
        {
            _ads.RewardEarned = false;
            _session.Finish(HuntOutcome.Escaped);

            var retried = Retry();

            Assert.IsFalse(retried);
            Assert.IsFalse(_session.IsHuntAgainRequested);
            Assert.IsNull(_session.PendingRematch);
            Assert.IsTrue(_chance.IsOffered);
        }

        [Test]
        public void TakeRematch_AfterTheCardCloses_GivesTheGhostOnce()
        {
            _session.Finish(HuntOutcome.Escaped);
            Retry();
            _session.Reset();

            var ghost = _session.TakeRematch();

            Assert.AreEqual(_data, ghost);
            Assert.IsNull(_session.TakeRematch());
        }

        [Test]
        public void ReportOffered_SameCardTwice_LogsOnce()
        {
            _session.Finish(HuntOutcome.Escaped);

            _chance.ReportOffered();
            _chance.ReportOffered();

            Assert.AreEqual(1, _analytics.Count(AnalyticsNames.RewardedOffer));
        }

        private bool Retry()
        {
            return _chance.RetryAsync(CancellationToken.None).GetAwaiter().GetResult();
        }
    }
}
