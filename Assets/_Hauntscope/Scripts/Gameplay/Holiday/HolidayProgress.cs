using System.Collections.Generic;

namespace Hauntscope.Gameplay.Holiday
{
    // What the agent keeps from «Holiday Nights» (GDD 5.45): winter catches toward the goal, the host trophy, advent
    // windows opened, lures in the kit, skins owned and worn. Skins and the trophy stay for good after the event.
    public sealed class HolidayProgress
    {
        private readonly HashSet<string> _caughtKinds = new HashSet<string>();
        private readonly HashSet<int> _claimedDays = new HashSet<int>();
        private readonly Dictionary<string, int> _lures = new Dictionary<string, int>();
        private readonly HashSet<string> _ownedSkins = new HashSet<string>();
        private readonly Dictionary<HolidaySkinSlot, string> _worn = new Dictionary<HolidaySkinSlot, string>();

        public bool IsJoined { get; private set; }

        public int WinterCatches { get; private set; }

        public bool HasTrophy { get; private set; }

        public bool IsStarEarned { get; private set; }

        // A winter ghost invited to the next hunt (advent visitor or the streak star); empty when none waits.
        public string PendingGhost { get; private set; } = string.Empty;

        public int GiftsOpened { get; private set; }

        // The event day a lure was last taken for a rewarded ad (one a day).
        public int AdLureDay { get; private set; }

        public bool OwnsBundle { get; private set; }

        public IReadOnlyCollection<string> CaughtKinds => _caughtKinds;

        public IReadOnlyCollection<int> ClaimedDays => _claimedDays;

        public IReadOnlyDictionary<string, int> Lures => _lures;

        public IReadOnlyCollection<string> OwnedSkins => _ownedSkins;

        public void Restore(bool joined, int winterCatches, bool trophy, bool starEarned, string pendingGhost, int giftsOpened, int adLureDay,
            bool ownsBundle, IEnumerable<string> caughtKinds, IEnumerable<int> claimedDays, IEnumerable<KeyValuePair<string, int>> lures,
            IEnumerable<string> ownedSkins, string wornFilter, string wornHud)
        {
            IsJoined = joined;
            WinterCatches = winterCatches < 0 ? 0 : winterCatches;
            HasTrophy = trophy;
            IsStarEarned = starEarned;
            PendingGhost = pendingGhost ?? string.Empty;
            GiftsOpened = giftsOpened;
            AdLureDay = adLureDay;
            OwnsBundle = ownsBundle;
            if (caughtKinds != null)
                _caughtKinds.UnionWith(caughtKinds);
            if (claimedDays != null)
                _claimedDays.UnionWith(claimedDays);
            if (lures != null)
            {
                foreach (var pair in lures)
                {
                    if (!string.IsNullOrEmpty(pair.Key) && pair.Value > 0)
                        _lures[pair.Key] = pair.Value;
                }
            }

            if (ownedSkins != null)
                _ownedSkins.UnionWith(ownedSkins);
            Wear(HolidaySkinSlot.Filter, wornFilter);
            Wear(HolidaySkinSlot.Hud, wornHud);
        }

        // True the first time only.
        public bool Join()
        {
            if (IsJoined)
                return false;

            IsJoined = true;
            return true;
        }

        public void RecordWinterCatch(string ghostId)
        {
            WinterCatches++;
            if (!string.IsNullOrEmpty(ghostId))
                _caughtKinds.Add(ghostId);
        }

        // True the first time only.
        public bool AwardTrophy()
        {
            if (HasTrophy)
                return false;

            HasTrophy = true;
            return true;
        }

        public bool IsClaimed(int day)
        {
            return _claimedDays.Contains(day);
        }

        public bool Claim(int day)
        {
            return _claimedDays.Add(day);
        }

        // True the first time only.
        public bool EarnStar()
        {
            if (IsStarEarned)
                return false;

            IsStarEarned = true;
            return true;
        }

        public void Invite(string ghostId)
        {
            PendingGhost = ghostId ?? string.Empty;
        }

        public string TakeInvite()
        {
            var ghost = PendingGhost;
            PendingGhost = string.Empty;
            return ghost;
        }

        public int LureCount(string lureId)
        {
            return !string.IsNullOrEmpty(lureId) && _lures.TryGetValue(lureId, out var count) ? count : 0;
        }

        public int TotalLures
        {
            get
            {
                var total = 0;
                foreach (var pair in _lures)
                    total += pair.Value;
                return total;
            }
        }

        public void AddLures(string lureId, int count)
        {
            if (string.IsNullOrEmpty(lureId) || count <= 0)
                return;

            _lures[lureId] = LureCount(lureId) + count;
        }

        public bool TakeLure(string lureId)
        {
            var count = LureCount(lureId);
            if (count <= 0)
                return false;

            if (count == 1)
                _lures.Remove(lureId);
            else
                _lures[lureId] = count - 1;
            return true;
        }

        public void OpenGift()
        {
            GiftsOpened++;
        }

        public void MarkAdLure(int day)
        {
            AdLureDay = day;
        }

        public void MarkBundleOwned()
        {
            OwnsBundle = true;
        }

        public bool Owns(string skinId)
        {
            return _ownedSkins.Contains(skinId);
        }

        // True when the skin was not owned before.
        public bool Unlock(string skinId)
        {
            return !string.IsNullOrEmpty(skinId) && _ownedSkins.Add(skinId);
        }

        public string WornIn(HolidaySkinSlot slot)
        {
            return _worn.TryGetValue(slot, out var id) ? id : string.Empty;
        }

        public void Wear(HolidaySkinSlot slot, string skinId)
        {
            if (string.IsNullOrEmpty(skinId))
                _worn.Remove(slot);
            else
                _worn[slot] = skinId;
        }
    }
}
