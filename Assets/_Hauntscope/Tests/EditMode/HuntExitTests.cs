using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.Hunt;
using Hauntscope.Gameplay.Tools;
using Hauntscope.Tests.EditMode.Fakes;
using NUnit.Framework;

namespace Hauntscope.Tests.EditMode
{
    public sealed class HuntExitTests
    {
        private GhostFixture _fixture;
        private HuntSession _session;
        private HuntPause _pause;
        private HuntLaunchOptions _options;
        private Toolbelt _toolbelt;
        private HuntExit _exit;

        [SetUp]
        public void SetUp()
        {
            _fixture = new GhostFixture();
            _fixture.Ghost.Start();
            _session = new HuntSession();
            _pause = new HuntPause(new FakeTrackingStatus(), new FakeApplicationLifecycle(), new TrackingConfig(0.5f), new FakeAdsService());
            _options = new HuntLaunchOptions();
            _toolbelt = TestConfigs.Toolbelt(_session, _fixture.Camera);
            _exit = new HuntExit(_session, _pause, _options, _toolbelt);
        }

        [Test]
        public void TryLeaveThroughResult_SingleHuntWithAGhost_SendsTheGhostAwayAndResumes()
        {
            _session.Begin(_fixture.Ghost, null);
            _pause.PauseManually();
            _toolbelt.StartBeam();

            var leaving = _exit.TryLeaveThroughResult(QuitReason.Pause);
            _fixture.Ghost.Tick(0.01f);

            Assert.IsTrue(leaving);
            Assert.IsTrue(_fixture.Ghost.IsEscaped);
            Assert.IsFalse(_pause.IsPaused);
            Assert.IsFalse(_toolbelt.Beam.IsActive.Value);
            Assert.AreEqual(QuitReason.Pause, _session.LeftBy);
        }

        [Test]
        public void Finish_AfterLeaving_ResultIsAnAbandonedEscape()
        {
            _session.Begin(_fixture.Ghost, null);
            _exit.TryLeaveThroughResult(QuitReason.Back);

            _session.Finish(HuntOutcome.Escaped);

            Assert.AreEqual(HuntOutcome.Escaped, _session.Result.Value.Outcome);
            Assert.IsTrue(_session.Result.Value.IsAbandoned);
            Assert.AreEqual(QuitReason.Back, _session.Result.Value.QuitReason);
        }

        [Test]
        public void TryLeaveThroughResult_DuringTheScan_LeavesTheSceneInstead()
        {
            Assert.IsFalse(_exit.TryLeaveThroughResult(QuitReason.Pause));
        }

        [Test]
        public void TryLeaveThroughResult_NightShift_LeavesTheSceneInstead()
        {
            _options.SelectMode(HuntMode.Shift);
            _session.Begin(_fixture.Ghost, null);

            Assert.IsFalse(_exit.TryLeaveThroughResult(QuitReason.Pause));
            Assert.IsFalse(_fixture.Ghost.IsEscaped);
        }

        [Test]
        public void TryLeaveThroughResult_BatteryCardOpen_LeavesTheSceneInstead()
        {
            _session.Begin(_fixture.Ghost, null);
            _pause.SetEmergency(true);

            Assert.IsFalse(_exit.TryLeaveThroughResult(QuitReason.Pause));
        }

        [Test]
        public void TryLeaveThroughResult_ResultAlreadyShown_DoesNothing()
        {
            _session.Begin(_fixture.Ghost, null);
            _session.Finish(HuntOutcome.Captured);

            Assert.IsFalse(_exit.TryLeaveThroughResult(QuitReason.Pause));
        }

        [Test]
        public void Begin_NextGhost_ForgetsTheLastExit()
        {
            _session.Begin(_fixture.Ghost, null);
            _exit.TryLeaveThroughResult(QuitReason.Pause);

            _session.Begin(_fixture.Ghost, null);

            Assert.AreEqual(QuitReason.None, _session.LeftBy);
        }
    }
}
