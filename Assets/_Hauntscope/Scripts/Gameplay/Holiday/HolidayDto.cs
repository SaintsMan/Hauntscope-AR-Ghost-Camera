using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hauntscope.Gameplay.Holiday
{
    [Serializable]
    public sealed class HolidayDto
    {
        [SerializeField] private int _version;
        [SerializeField] private bool _joined;
        [SerializeField] private int _winterCatches;
        [SerializeField] private bool _trophy;
        [SerializeField] private bool _star;
        [SerializeField] private string _pendingGhost = string.Empty;
        [SerializeField] private int _giftsOpened;
        [SerializeField] private int _adLureDay;
        [SerializeField] private bool _bundle;
        [SerializeField] private List<string> _caughtKinds = new List<string>();
        [SerializeField] private List<int> _claimedDays = new List<int>();
        [SerializeField] private List<string> _lureIds = new List<string>();
        [SerializeField] private List<int> _lureCounts = new List<int>();
        [SerializeField] private List<string> _ownedSkins = new List<string>();
        [SerializeField] private string _filter = string.Empty;
        [SerializeField] private string _hud = string.Empty;

        // Required by JsonUtility, which creates DTOs through the parameterless constructor.
        public HolidayDto()
        {
        }

        public HolidayDto(int version, HolidayProgress progress)
        {
            _version = version;
            _joined = progress.IsJoined;
            _winterCatches = progress.WinterCatches;
            _trophy = progress.HasTrophy;
            _star = progress.IsStarEarned;
            _pendingGhost = progress.PendingGhost;
            _giftsOpened = progress.GiftsOpened;
            _adLureDay = progress.AdLureDay;
            _bundle = progress.OwnsBundle;
            _caughtKinds = new List<string>(progress.CaughtKinds);
            _claimedDays = new List<int>(progress.ClaimedDays);
            foreach (var pair in progress.Lures)
            {
                _lureIds.Add(pair.Key);
                _lureCounts.Add(pair.Value);
            }

            _ownedSkins = new List<string>(progress.OwnedSkins);
            _filter = progress.WornIn(HolidaySkinSlot.Filter);
            _hud = progress.WornIn(HolidaySkinSlot.Hud);
        }

        public int Version => _version;

        public HolidayProgress ToProgress()
        {
            var lures = new List<KeyValuePair<string, int>>();
            var count = Math.Min(_lureIds?.Count ?? 0, _lureCounts?.Count ?? 0);
            for (var i = 0; i < count; i++)
                lures.Add(new KeyValuePair<string, int>(_lureIds[i], _lureCounts[i]));

            var progress = new HolidayProgress();
            progress.Restore(_joined, _winterCatches, _trophy, _star, _pendingGhost, _giftsOpened, _adLureDay, _bundle, _caughtKinds, _claimedDays,
                lures, _ownedSkins, _filter, _hud);
            return progress;
        }
    }
}
