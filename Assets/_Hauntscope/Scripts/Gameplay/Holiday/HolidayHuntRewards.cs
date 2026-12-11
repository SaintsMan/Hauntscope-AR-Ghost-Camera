using System;
using Hauntscope.Gameplay.Hunt;
using Hauntscope.Gameplay.Progress;
using UnityEngine;
using VContainer.Unity;

namespace Hauntscope.Gameplay.Holiday
{
    // What a winter catch pays on top of the ordinary reward (GDD 5.45): it counts toward the host, brings a small
    // festive bonus, and unwraps a gift lure the ghost was caught beside. The result card may double the festive part
    // for a rewarded ad («×2 gift»), once per catch.
    public sealed class HolidayHuntRewards : IStartable, IDisposable
    {
        private readonly HuntSession _session;
        private readonly HolidayCollection _collection;
        private readonly LureField _lures;
        private readonly PlayerProgress _progress;
        private readonly PlayerProgressRepository _repository;
        private HuntResult _paidFor;

        public HolidayHuntRewards(HuntSession session, HolidayCollection collection, LureField lures, PlayerProgress progress,
            PlayerProgressRepository repository)
        {
            _session = session;
            _collection = collection;
            _lures = lures;
            _progress = progress;
            _repository = repository;
        }

        // Raised once per winter catch, after the payout.
        public event Action Paid;

        public bool IsWinterCatch { get; private set; }

        public bool IsHostCatch { get; private set; }

        public int Bonus { get; private set; }

        // Null when no gift was opened by this catch.
        public GiftReward Gift { get; private set; }

        public bool IsDoubled { get; private set; }

        // The festive ectoplasm of this catch, which «×2 gift» pays once more.
        public int FestiveEctoplasm => Bonus + (Gift != null ? Gift.Ectoplasm : 0);

        public void Start()
        {
            _session.Result.Changed += OnResult;
        }

        public void Dispose()
        {
            _session.Result.Changed -= OnResult;
        }

        public bool DoubleGift()
        {
            if (!IsWinterCatch || IsDoubled || FestiveEctoplasm <= 0)
                return false;

            IsDoubled = true;
            _progress.AddEctoplasm(FestiveEctoplasm);
            _repository.Save(_progress);
            return true;
        }

        private void OnResult(HuntResult result)
        {
            if (result == null)
            {
                IsWinterCatch = false;
                IsHostCatch = false;
                Bonus = 0;
                Gift = null;
                IsDoubled = false;
                return;
            }

            // A doubled capture replaces the result object; it must not pay the festive part again.
            if (_paidFor != null && ReferenceEquals(_paidFor.Ghost, result.Ghost) && result.IsDoubled)
                return;
            if (result.Outcome != HuntOutcome.Captured || !_collection.IsWinterGhost(result.Ghost) || !_collection.IsRunning)
                return;

            _paidFor = result;
            IsWinterCatch = true;
            IsHostCatch = _collection.IsHost(result.Ghost);
            IsDoubled = false;
            _collection.RecordCapture(result.Ghost);

            Bonus = _collection.CaptureEctoplasmBonus;
            if (Bonus > 0)
            {
                _progress.AddEctoplasm(Bonus);
                _repository.Save(_progress);
            }

            Gift = null;
            var ghost = _session.Ghost.Value;
            var at = ghost != null ? ghost.Position : Vector3.zero;
            var gift = ghost != null ? _lures.GiftBeside(at) : -1;
            if (gift >= 0)
            {
                _lures.MarkOpened(gift);
                Gift = _collection.OpenGift();
            }

            Paid?.Invoke();
        }
    }
}
