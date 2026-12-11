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
    // The lesson never leaves a new agent stuck (1.0.10, 28 days: 300 agents reached the beam hint, 156 caught the
    // ghost): an unseen ghost comes to the agent with the lens already on, a frozen ghost nobody beams gets the beam
    // fired for the agent, and the Virtual Room controls cue runs beside the first hint instead of holding it back
    // (314 of 431 never walked within the time). A hunt left from the pause menu is no lesson: it starts over.
    public sealed class TutorialFlow : IStartable, ITickable, IDisposable
    {
        private const TutorialStep FirstStep = TutorialStep.FollowEmf;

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
        private readonly ObservableValue<bool> _walkHint = new ObservableValue<bool>();

        private Vector3 _walkStart;
        private float _walkTimeout;
        private float _ghostCallTime;
        private float _beamAssistTime;
        private float _walkTime;
        private float _unseenTime;
        private float _unbeamedTime;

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

        // The Virtual Room controls (left drag walks, right swipe looks) shown beside the first hint.
        public IReadOnlyObservableValue<bool> WalkHint => _walkHint;

        public int StepCount => (int)TutorialStep.Surge - (int)FirstStep + 1;

        public int StepNumber => (int)_step.Value - (int)FirstStep + 1;

        public bool IsRunning => _step.Value != TutorialStep.None && _step.Value != TutorialStep.Done;

        public void Start()
        {
            if (_progress.TutorialCompleted)
                return;

            _walkTimeout = _tuning.Float(RemoteKeys.TutorialWalkTimeout, _config.WalkTimeout, 0f, RemoteKeys.MaxSeconds);
            _ghostCallTime = _tuning.Float(RemoteKeys.TutorialGhostCall, _config.GhostCallTime, 0f, RemoteKeys.MaxSeconds);
            _beamAssistTime = _tuning.Float(RemoteKeys.TutorialBeamAssist, _config.BeamAssistTime, 0f, RemoteKeys.MaxSeconds);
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

            TickWalkHint(deltaTime);
            var locked = _toolbelt.Beam.IsLocked.Value;
            switch (_step.Value)
            {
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
                case TutorialStep.HoldBeam when !locked:
                    ghost.Stagger(_config.HoldBeamStagger);
                    break;
            }

            if (_step.Value <= TutorialStep.UseLens && IsOver(ref _unseenTime, _ghostCallTime, deltaTime))
                CallGhost(ghost);

            if (_step.Value != TutorialStep.HoldBeam || locked)
                _unbeamedTime = 0f;
            else if (IsOver(ref _unbeamedTime, _beamAssistTime, deltaTime))
                AssistBeam(ghost);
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

        private void TickWalkHint(float deltaTime)
        {
            if (_walkHint.Value && (Walked() >= _config.WalkDistance || IsOver(ref _walkTime, _walkTimeout, deltaTime)))
                _walkHint.Value = false;
        }

        private void CallGhost(Ghost ghost)
        {
            ghost.AppearBeforeCamera(_config.GhostCallDistance);
            ghost.Stagger(_config.HoldBeamStagger);
            _toolbelt.OpenLens();
            _step.Value = TutorialStep.UseLens;
            Rescued?.Invoke(TutorialRescue.GhostCalled);
        }

        // The beam goes on as if held, on a ghost brought back into the ring: the agent sees the catch happen and
        // takes over by touching BEAM, which lets it go again on release.
        private void AssistBeam(Ghost ghost)
        {
            ghost.AppearBeforeCamera(_config.GhostCallDistance);
            ghost.Stagger(_config.HoldBeamStagger);
            _toolbelt.StartBeam();
            Rescued?.Invoke(TutorialRescue.BeamAssisted);
        }

        private void OnGhostChanged(Ghost ghost)
        {
            if (ghost == null || _step.Value != TutorialStep.None || _progress.TutorialCompleted)
                return;

            _walkStart = _camera.Position;
            _walkTime = 0f;
            _unseenTime = 0f;
            _unbeamedTime = 0f;
            _walkHint.Value = _options.Environment == HuntEnvironment.Virtual;
            _step.Value = FirstStep;
        }

        // A hunt that ends before the last hint (a lucky capture or a flat battery) still counts as the lesson; one
        // the player walked out of does not, and the next ghost starts it again.
        private void OnResultChanged(HuntResult result)
        {
            if (result == null || !IsRunning)
                return;

            _walkHint.Value = false;
            if (result.IsAbandoned)
                _step.Value = TutorialStep.None;
            else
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
