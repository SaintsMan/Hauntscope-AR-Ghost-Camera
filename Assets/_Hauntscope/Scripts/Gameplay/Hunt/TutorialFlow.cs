using System;
using Hauntscope.Core.Observables;
using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.Environment;
using Hauntscope.Gameplay.Ghosts;
using Hauntscope.Gameplay.Progress;
using Hauntscope.Gameplay.Tools;
using UnityEngine;
using VContainer.Unity;

namespace Hauntscope.Gameplay.Hunt
{
    // Teaches the first hunt by watching it rather than scripting it: each hint stays up until the player has
    // actually done that thing, so nobody is rushed and nobody has to tap "next". The last two hints are the
    // vulnerable moment and the last-second surge; the lesson ends with the hunt.
    // Four new agents in ten left the first hunt without ever seeing the ghost (1.0.7: 225 had it on the radar, 129 saw
    // it), so the lesson does not wait for ever: a hint nobody can act on moves on, an unseen ghost comes to the agent
    // with the lens already on, and it stays frozen until the beam has it.
    public sealed class TutorialFlow : IStartable, ITickable, IDisposable
    {
        private readonly HuntSession _session;
        private readonly EmfRadar _radar;
        private readonly ICameraPose _camera;
        private readonly HuntPause _pause;
        private readonly HuntLaunchOptions _options;
        private readonly PlayerProgress _progress;
        private readonly PlayerProgressRepository _repository;
        private readonly TutorialConfig _config;
        private readonly Toolbelt _toolbelt;
        private readonly RemoteTuning _tuning;
        private readonly ObservableValue<TutorialStep> _step = new ObservableValue<TutorialStep>(TutorialStep.None);

        private Vector3 _walkStart;
        private float _walkTimeout;
        private float _ghostCallTime;
        private float _walkTime;
        private float _unseenTime;

        public TutorialFlow(
            HuntSession session,
            EmfRadar radar,
            ICameraPose camera,
            HuntPause pause,
            HuntLaunchOptions options,
            PlayerProgress progress,
            PlayerProgressRepository repository,
            TutorialConfig config,
            Toolbelt toolbelt,
            RemoteTuning tuning)
        {
            _toolbelt = toolbelt;
            _tuning = tuning;
            _session = session;
            _radar = radar;
            _camera = camera;
            _pause = pause;
            _options = options;
            _progress = progress;
            _repository = repository;
            _config = config;
        }

        public event Action<TutorialRescue> Rescued;

        public IReadOnlyObservableValue<TutorialStep> Step => _step;

        public int StepCount => (int)TutorialStep.Surge - (int)FirstStep + 1;

        public int StepNumber => (int)_step.Value - (int)FirstStep + 1;

        // Walking is only a lesson in the Virtual Room; in AR the player simply walks.
        private TutorialStep FirstStep => _options.Environment == HuntEnvironment.Virtual ? TutorialStep.Walk : TutorialStep.FollowEmf;

        public bool IsRunning => _step.Value != TutorialStep.None && _step.Value != TutorialStep.Done;

        public void Start()
        {
            if (_progress.TutorialCompleted)
                return;

            _walkTimeout = _tuning.Float(RemoteKeys.TutorialWalkTimeout, _config.WalkTimeout, 0f, RemoteKeys.MaxSeconds);
            _ghostCallTime = _tuning.Float(RemoteKeys.TutorialGhostCall, _config.GhostCallTime, 0f, RemoteKeys.MaxSeconds);
            _session.Ghost.Changed += OnGhostChanged;
            _session.Result.Changed += OnResultChanged;
            OnGhostChanged(_session.Ghost.Value);
        }

        public void Dispose()
        {
            _session.Ghost.Changed -= OnGhostChanged;
            _session.Result.Changed -= OnResultChanged;
        }

        void ITickable.Tick()
        {
            Tick(Time.deltaTime);
        }

        public void Tick(float deltaTime = 0f)
        {
            if (!IsRunning || _pause.IsPaused)
                return;

            var ghost = _session.Ghost.Value;
            if (ghost == null)
                return;

            switch (_step.Value)
            {
                case TutorialStep.Walk when Walked() >= _config.WalkDistance:
                    _step.Value = TutorialStep.FollowEmf;
                    break;
                case TutorialStep.Walk when IsOver(ref _walkTime, _walkTimeout, deltaTime):
                    _step.Value = TutorialStep.FollowEmf;
                    Rescued?.Invoke(TutorialRescue.WalkSkipped);
                    break;
                case TutorialStep.FollowEmf when _radar.Level.Value >= _config.EmfLevel:
                    _step.Value = TutorialStep.UseLens;
                    break;
                case TutorialStep.UseLens when ghost.VisibleReveal >= _config.RevealThreshold:
                    ghost.Stagger(_config.HoldBeamStagger);
                    _step.Value = TutorialStep.HoldBeam;
                    break;
                case TutorialStep.HoldBeam when ghost.IsSurging:
                    _step.Value = TutorialStep.Surge;
                    break;
                case TutorialStep.HoldBeam when !_toolbelt.Beam.IsLocked.Value:
                    ghost.Stagger(_config.HoldBeamStagger);
                    break;
            }

            if (_step.Value <= TutorialStep.UseLens && IsOver(ref _unseenTime, _ghostCallTime, deltaTime))
                CallGhost(ghost);
        }

        // Zero turns a rescue off; otherwise the time counts up to the limit and starts over, so a player who looks
        // away from a called ghost is helped again.
        private static bool IsOver(ref float elapsed, float limit, float deltaTime)
        {
            if (limit <= 0f)
                return false;

            elapsed += deltaTime;
            if (elapsed < limit)
                return false;

            elapsed = 0f;
            return true;
        }

        private void CallGhost(Ghost ghost)
        {
            ghost.AppearBeforeCamera(_config.GhostCallDistance);
            ghost.Stagger(_config.HoldBeamStagger);
            _toolbelt.OpenLens();
            _step.Value = TutorialStep.UseLens;
            Rescued?.Invoke(TutorialRescue.GhostCalled);
        }

        private void OnGhostChanged(Ghost ghost)
        {
            if (ghost == null || _step.Value != TutorialStep.None || _progress.TutorialCompleted)
                return;

            _walkStart = _camera.Position;
            _walkTime = 0f;
            _unseenTime = 0f;
            _step.Value = FirstStep;
        }

        // A hunt that ends before the last hint (a lucky capture or a flat battery) still counts as the lesson.
        private void OnResultChanged(HuntResult result)
        {
            if (result != null && IsRunning)
                Complete();
        }

        private float Walked()
        {
            var offset = _camera.Position - _walkStart;
            offset.y = 0f;
            return offset.magnitude;
        }

        private void Complete()
        {
            _step.Value = TutorialStep.Done;
            _progress.MarkTutorialCompleted();
            _repository.Save(_progress);
        }
    }
}
