using System;
using Hauntscope.Gameplay.Engagement;
using UnityEngine;

namespace Hauntscope.Gameplay.Holiday
{
    // One window of the advent calendar: ectoplasm, gear, lures, a skin, or a winter ghost that comes to the next hunt.
    [Serializable]
    public sealed class AdventDay
    {
        [SerializeField, Min(0)] private int _ectoplasm;
        [SerializeField] private GearReward[] _gear = Array.Empty<GearReward>();
        [SerializeField] private string _lureId = string.Empty;
        [SerializeField, Min(0)] private int _lureCount;
        [SerializeField] private string _skinId = string.Empty;
        [SerializeField] private string _ghostId = string.Empty;

        public AdventDay()
        {
        }

        public AdventDay(int ectoplasm, string lureId = "", int lureCount = 0, string skinId = "", string ghostId = "", params GearReward[] gear)
        {
            _ectoplasm = ectoplasm;
            _lureId = lureId;
            _lureCount = lureCount;
            _skinId = skinId;
            _ghostId = ghostId;
            _gear = gear ?? Array.Empty<GearReward>();
        }

        public int Ectoplasm => _ectoplasm;

        public string LureId => _lureId ?? string.Empty;

        public int LureCount => _lureCount;

        public string SkinId => _skinId ?? string.Empty;

        // A winter ghost invited to the next hunt (the «visitor of the day»).
        public string GhostId => _ghostId ?? string.Empty;

        public RewardBundle ToBundle()
        {
            return new RewardBundle(_ectoplasm, _gear ?? Array.Empty<GearReward>());
        }
    }
}
