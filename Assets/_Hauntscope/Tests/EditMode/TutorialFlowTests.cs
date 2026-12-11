using System.Collections.Generic;
using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.Environment;
using Hauntscope.Gameplay.Hunt;
using Hauntscope.Gameplay.Progress;
using Hauntscope.Gameplay.Tools;
using Hauntscope.Tests.EditMode.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace Hauntscope.Tests.EditMode
{
    public sealed class TutorialFlowTests
    {
        private const float WalkDistance = 1f;
        private const int EmfLevel = 3;
        private const float RevealThreshold = 0.5f;
        private const float HoldBeamStagger = 3f;
        private const float WalkTimeout = 8f;
        private const float GhostCallTime = 25f;
        private const float GhostCallDistance = 1.5f;
        private const float BeamAssistTime = 6f;

        private GhostFixture _fixture;
        private HuntSession _session;
        private FakeCameraPose _camera;
        private EmfRadar _radar;
        private HuntPause _pause;
        private HuntLaunchOptions _options;
        private FakeSaveService _save;
        private PlayerProgressRepository _repository;
        private PlayerProgress _progress;
        private TutorialFlow _flow;
        private Toolbelt _toolbelt;
        private FakeRemoteValues _remote;

        [SetUp]
        public void SetUp()
        {
            _fixture = new GhostFixture();
            _fixture.Ghost.Start();
            _session = new HuntSession();
            _camera = new FakeCameraPose { Position = new Vector3(0f, 1.5f, 0f), Forward = Vector3.forward };
            _radar = new EmfRadar(_camera, new FakeRandom(), new EmfConfig(5, 0.6f, 0f, 0.2f, 1.2f, 0.1f, 1f, 1.3f, 4));
            _pause = new HuntPause(new FakeTrackingStatus(), new FakeApplicationLifecycle(), new TrackingConfig(0.5f), new FakeAdsService());
            _options = new HuntLaunchOptions();
            _save = new FakeSaveService();
            _repository = new PlayerProgressRepository(_save);
            _remote = new FakeRemoteValues();
            _toolbelt = TestConfigs.Toolbelt(_session, _camera);
            CreateFlow(new PlayerProgress());
        }

        [TearDown]
        public void TearDown()
        {
            _flow.Dispose();
        }

        [Test]
        public void GhostSpawned_Ar_StartsAtFollowEmf()
        {
            _session.Begin(_fixture.Ghost, null);

            Assert.AreEqual(TutorialStep.FollowEmf, _flow.Step.Value);
            Assert.AreEqual(1, _flow.StepNumber);
            Assert.AreEqual(4, _flow.StepCount);
        }

        [Test]
        public void GhostSpawned_Virtual_StartsAtFollowEmfWithTheWalkCue()
        {
            _options.Select(HuntEnvironment.Virtual);

            _session.Begin(_fixture.Ghost, null);

            Assert.AreEqual(TutorialStep.FollowEmf, _flow.Step.Value);
            Assert.IsTrue(_flow.WalkHint.Value);
            Assert.AreEqual(4, _flow.StepCount);
        }

        [Test]
        public void GhostSpawned_Ar_ShowsNoWalkCue()
        {
            _session.Begin(_fixture.Ghost, null);

            Assert.IsFalse(_flow.WalkHint.Value);
        }

        [Test]
        public void GhostSpawned_TutorialAlreadyCompleted_StaysHidden()
        {
            _flow.Dispose();
            CreateFlow(new PlayerProgress(0, new Dictionary<string, int>(), 1, false, true));

            _session.Begin(_fixture.Ghost, null);

            Assert.AreEqual(TutorialStep.None, _flow.Step.Value);
        }

        [Test]
        public void Tick_WalkedFarEnough_HidesTheWalkCue()
        {
            _options.Select(HuntEnvironment.Virtual);
            _session.Begin(_fixture.Ghost, null);
            _camera.Position += new Vector3(WalkDistance, 0f, 0f);

            _flow.Tick();

            Assert.IsFalse(_flow.WalkHint.Value);
        }

        [Test]
        public void Tick_OnlyLookedAround_KeepsTheWalkCue()
        {
            _options.Select(HuntEnvironment.Virtual);
            _session.Begin(_fixture.Ghost, null);
            _camera.Forward = Vector3.right;

            _flow.Tick();

            Assert.IsTrue(_flow.WalkHint.Value);
        }

        [Test]
        public void Tick_EmfHighBeforeWalking_MovesOnWithoutWaiting()
        {
            _options.Select(HuntEnvironment.Virtual);
            _session.Begin(_fixture.Ghost, null);
            _radar.Tick(0.1f, _camera.Position + Vector3.forward * 0.5f, 6f);

            _flow.Tick();

            Assert.AreEqual(TutorialStep.UseLens, _flow.Step.Value);
        }

        [Test]
        public void Tick_EmfHigh_MovesToUseLens()
        {
            _session.Begin(_fixture.Ghost, null);
            _radar.Tick(0.1f, _camera.Position + Vector3.forward * 0.5f, 6f);

            _flow.Tick();

            Assert.AreEqual(TutorialStep.UseLens, _flow.Step.Value);
        }

        [Test]
        public void Tick_EmfLow_StaysOnFollowEmf()
        {
            _session.Begin(_fixture.Ghost, null);
            _radar.Tick(0.1f, _camera.Position + Vector3.forward * 5.5f, 6f);

            _flow.Tick();

            Assert.AreEqual(TutorialStep.FollowEmf, _flow.Step.Value);
        }

        [Test]
        public void Tick_GhostRevealed_MovesToHoldBeam()
        {
            _session.Begin(_fixture.Ghost, null);
            _radar.Tick(0.1f, _camera.Position, 6f);
            _flow.Tick();
            _fixture.Ghost.SetReveal(RevealThreshold);

            _flow.Tick();

            Assert.AreEqual(TutorialStep.HoldBeam, _flow.Step.Value);
        }

        [Test]
        public void Tick_GhostRevealed_FreezesItForTheBeam()
        {
            Reveal();

            Assert.IsTrue(_fixture.Ghost.IsStaggered);
        }

        [Test]
        public void Tick_GhostSurges_MovesToSurge()
        {
            Reveal();
            _fixture.Ghost.Tick(HoldBeamStagger + 0.1f);
            _fixture.Ghost.SetBeamed(true);
            _fixture.Ghost.Tick(0.01f);
            _fixture.Ghost.SetCaptureProgress(1f);
            _fixture.Ghost.Tick(0.01f);

            _flow.Tick();

            Assert.AreEqual(TutorialStep.Surge, _flow.Step.Value);
        }

        [Test]
        public void HuntCaptured_AfterSurge_CompletesAndSaves()
        {
            Reveal();

            _session.Finish(HuntOutcome.Escaped);

            Assert.AreEqual(TutorialStep.Done, _flow.Step.Value);
            Assert.IsTrue(_progress.TutorialCompleted);
            Assert.IsTrue(_repository.Load().TutorialCompleted);
        }

        [Test]
        public void Tick_Paused_DoesNotAdvance()
        {
            _session.Begin(_fixture.Ghost, null);
            _radar.Tick(0.1f, _camera.Position, 6f);
            _pause.PauseManually();

            _flow.Tick();

            Assert.AreEqual(TutorialStep.FollowEmf, _flow.Step.Value);
        }

        [Test]
        public void HuntFinishedEarly_CompletesTutorial()
        {
            _session.Begin(_fixture.Ghost, null);

            _session.Finish(HuntOutcome.Escaped);

            Assert.AreEqual(TutorialStep.Done, _flow.Step.Value);
            Assert.IsTrue(_progress.TutorialCompleted);
        }

        [Test]
        public void Dispose_ThenGhostSpawned_IsIgnored()
        {
            _flow.Dispose();

            _session.Begin(_fixture.Ghost, null);

            Assert.AreEqual(TutorialStep.None, _flow.Step.Value);
        }

        private void Reveal()
        {
            _session.Begin(_fixture.Ghost, null);
            _radar.Tick(0.1f, _camera.Position, 6f);
            _flow.Tick();
            _fixture.Ghost.SetReveal(1f);
            _flow.Tick();
        }

        [Test]
        public void Tick_NoStepBeforeTheTimeout_HidesTheWalkCue()
        {
            _options.Select(HuntEnvironment.Virtual);
            _session.Begin(_fixture.Ghost, null);

            _flow.Tick(WalkTimeout);

            Assert.IsFalse(_flow.WalkHint.Value);
            Assert.AreEqual(TutorialStep.FollowEmf, _flow.Step.Value);
        }

        [Test]
        public void Tick_WalkTimeoutOffInConsole_KeepsTheCueUntilTheStep()
        {
            _remote.Values[RemoteKeys.TutorialWalkTimeout] = "0";
            _flow.Dispose();
            CreateFlow(new PlayerProgress());
            _options.Select(HuntEnvironment.Virtual);
            _session.Begin(_fixture.Ghost, null);

            _flow.Tick(WalkTimeout * 2f);

            Assert.IsTrue(_flow.WalkHint.Value);
        }

        [Test]
        public void Tick_FrozenGhostNotBeamedInTime_FiresTheBeamForTheAgent()
        {
            var rescues = new List<TutorialRescue>();
            Reveal();
            _flow.Rescued += rescues.Add;

            _flow.Tick(BeamAssistTime);

            Assert.IsTrue(_toolbelt.Beam.IsActive.Value);
            Assert.IsTrue(_fixture.Ghost.IsStaggered);
            CollectionAssert.AreEqual(new[] { TutorialRescue.BeamAssisted }, rescues);
        }

        [Test]
        public void Tick_FrozenGhostBeforeTheBeamAssist_WaitsForTheAgent()
        {
            Reveal();

            _flow.Tick(BeamAssistTime - 0.5f);

            Assert.IsFalse(_toolbelt.Beam.IsActive.Value);
            Assert.AreEqual(TutorialStep.HoldBeam, _flow.Step.Value);
        }

        [Test]
        public void Tick_BeamAssistOffInConsole_NeverFires()
        {
            _remote.Values[RemoteKeys.TutorialBeamAssist] = "0";
            _flow.Dispose();
            CreateFlow(new PlayerProgress());
            Reveal();

            _flow.Tick(BeamAssistTime * 10f);

            Assert.IsFalse(_toolbelt.Beam.IsActive.Value);
        }

        [Test]
        public void HuntLeftFromThePauseMenu_DoesNotCompleteAndStartsOverWithTheNextGhost()
        {
            Reveal();
            _session.MarkLeft(QuitReason.Pause);

            _session.Finish(HuntOutcome.Escaped);
            var afterLeaving = _flow.Step.Value;
            _session.Reset();
            _session.Begin(_fixture.Ghost, null);

            Assert.AreEqual(TutorialStep.None, afterLeaving);
            Assert.IsFalse(_progress.TutorialCompleted);
            Assert.AreEqual(TutorialStep.FollowEmf, _flow.Step.Value);
        }

        [Test]
        public void Tick_GhostUnseenTooLong_ComesToTheCameraWithTheLensOn()
        {
            var rescues = new List<TutorialRescue>();
            _flow.Rescued += rescues.Add;
            _fixture.Camera.Position = new Vector3(0f, 1.5f, 0f);
            _fixture.Camera.Forward = Vector3.forward;
            _fixture.Mover.Teleport(new Vector3(-4f, 1f, -4f));
            _session.Begin(_fixture.Ghost, null);

            _flow.Tick(GhostCallTime);

            Assert.AreEqual(TutorialStep.UseLens, _flow.Step.Value);
            Assert.IsTrue(_toolbelt.Lens.IsActive.Value);
            Assert.AreEqual(GhostCallDistance, _fixture.Ghost.Position.z, 1e-3f);
            Assert.AreEqual(0f, _fixture.Ghost.Position.x, 1e-3f);
            Assert.IsTrue(_fixture.Ghost.IsStaggered);
            CollectionAssert.AreEqual(new[] { TutorialRescue.GhostCalled }, rescues);
        }

        [Test]
        public void Tick_GhostSeen_IsNotCalled()
        {
            _remote.Values[RemoteKeys.TutorialBeamAssist] = "0";
            _flow.Dispose();
            CreateFlow(new PlayerProgress());
            _session.Begin(_fixture.Ghost, null);
            _radar.Tick(0.1f, new[] { _camera.Position }, 6f);
            _flow.Tick();
            _fixture.Ghost.SetReveal(1f);
            _flow.Tick();
            var position = _fixture.Ghost.Position;

            _flow.Tick(GhostCallTime);

            Assert.AreEqual(TutorialStep.HoldBeam, _flow.Step.Value);
            Assert.AreEqual(position, _fixture.Ghost.Position);
        }

        [Test]
        public void Tick_GhostCallOffInConsole_NeverCalls()
        {
            _remote.Values[RemoteKeys.TutorialGhostCall] = "0";
            _flow.Dispose();
            CreateFlow(new PlayerProgress());
            _session.Begin(_fixture.Ghost, null);

            _flow.Tick(GhostCallTime * 10f);

            Assert.AreEqual(TutorialStep.FollowEmf, _flow.Step.Value);
            Assert.IsFalse(_toolbelt.Lens.IsActive.Value);
        }

        [Test]
        public void Tick_HoldBeamWithoutALock_KeepsTheGhostFrozen()
        {
            _session.Begin(_fixture.Ghost, null);
            _radar.Tick(0.1f, new[] { _camera.Position }, 6f);
            _flow.Tick();
            _fixture.Ghost.SetReveal(1f);
            _flow.Tick();

            for (var i = 0; i < 10; i++)
            {
                _fixture.Ghost.Tick(HoldBeamStagger);
                _flow.Tick();
            }

            Assert.IsTrue(_fixture.Ghost.IsStaggered);
        }

        private void CreateFlow(PlayerProgress progress)
        {
            _progress = progress;
            _flow = new TutorialFlow(_session, _radar, _camera, _pause, _options, _progress, _repository,
                new TutorialConfig(WalkDistance, EmfLevel, RevealThreshold, HoldBeamStagger, WalkTimeout, GhostCallTime, GhostCallDistance,
                    BeamAssistTime),
                _toolbelt, new RemoteTuning(_remote));
            _flow.Start();
        }
    }
}
