using System;
using Hauntscope.Core.Observables;
using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.Ghosts;
using Hauntscope.Gameplay.Photo;

namespace Hauntscope.Gameplay.Hunt
{
    public sealed class HuntSession
    {
        private readonly ObservableValue<Ghost> _ghost = new ObservableValue<Ghost>();
        private readonly ObservableValue<HuntResult> _result = new ObservableValue<HuntResult>();

        public IReadOnlyObservableValue<Ghost> Ghost => _ghost;

        public IReadOnlyObservableValue<HuntResult> Result => _result;

        public GhostData GhostData { get; private set; }

        public float Elapsed { get; private set; }

        public bool IsHuntAgainRequested { get; private set; }

        // This ghost is back for a second try: a hunt that was already counted, and its one chance.
        public bool IsRematch { get; private set; }

        // The ghost waiting to come back after the result card closes, with the battery it comes back to.
        public GhostData PendingRematch { get; private set; }

        public float RematchBattery { get; private set; }

        public bool IsPlayersFirstHunt { get; private set; }

        // Fixed when the hunt begins, so a hunt that runs past 04:00 keeps its night rules to the end.
        public bool IsWitchingHour { get; private set; }

        public bool HasScared { get; private set; }

        // Set when the player left from the pause menu and the ghost is on its way out; the result carries it.
        public QuitReason LeftBy { get; private set; }

        public event Action Scared;

        // The lens revealed the ghost for the first time this hunt.
        public event Action Sighted;

        public void Begin(Ghost ghost, GhostData data, bool isPlayersFirstHunt = false, bool isWitchingHour = false, bool isRematch = false)
        {
            IsRematch = isRematch;
            LeftBy = QuitReason.None;
            IsWitchingHour = isWitchingHour;
            GhostData = data;
            Elapsed = 0f;
            IsPlayersFirstHunt = isPlayersFirstHunt;
            HasScared = false;
            IsSighted = false;
            _ghost.Value = ghost;
        }

        public void MarkScared()
        {
            HasScared = true;
            Scared?.Invoke();
        }

        public void AddTime(float deltaTime)
        {
            Elapsed += deltaTime;
        }

        public void Finish(HuntOutcome outcome, bool isFirstCapture = false, int found = 0, float rewardMultiplier = 1f,
            bool isDeclassified = false, PhotoShot bestPhoto = null, int photoReward = 0, int photoEvidence = 0, float nightMultiplier = 1f,
            float shiftMultiplier = 1f, bool evpEvidence = false)
        {
            var captured = outcome == HuntOutcome.Captured;
            _result.Value = new HuntResult(outcome, GhostData, Elapsed, isFirstCapture && captured, found, rewardMultiplier, false,
                isDeclassified, bestPhoto, photoReward, photoEvidence, nightMultiplier, shiftMultiplier, evpEvidence,
                captured ? QuitReason.None : LeftBy);
        }

        public void MarkLeft(QuitReason reason)
        {
            if (_result.Value == null)
                LeftBy = reason;
        }

        // The ghost was revealed in the lens during this hunt: its Bestiary file opens its behaviour section.
        public bool IsSighted { get; private set; }

        public void MarkSighted()
        {
            if (IsSighted)
                return;

            IsSighted = true;
            Sighted?.Invoke();
        }

        public void DoubleCaptureReward()
        {
            var result = _result.Value;
            if (result != null && result.Outcome == HuntOutcome.Captured && !result.IsDoubled)
                _result.Value = result.WithDoubledCapture();
        }

        public void RequestHuntAgain()
        {
            if (_result.Value != null)
                IsHuntAgainRequested = true;
        }

        // The ghost that got away comes back; the card closes the same way HUNT AGAIN closes it.
        public void RequestRematch(float battery)
        {
            var result = _result.Value;
            if (result == null || result.Outcome != HuntOutcome.Escaped)
                return;

            PendingRematch = result.Ghost;
            RematchBattery = battery;
            IsHuntAgainRequested = true;
        }

        public GhostData TakeRematch()
        {
            var ghost = PendingRematch;
            PendingRematch = null;
            return ghost;
        }

        public void Reset()
        {
            _ghost.Value?.Despawn();
            _ghost.Value = null;
            GhostData = null;
            Elapsed = 0f;
            IsHuntAgainRequested = false;
            HasScared = false;
            LeftBy = QuitReason.None;
            _result.Value = null;
        }
    }
}
