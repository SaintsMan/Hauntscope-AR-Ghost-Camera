using System;
using UnityEngine;

namespace Hauntscope.Gameplay.CrossPromo
{
    [Serializable]
    public sealed class CrossPromoLedgerDto
    {
        [SerializeField] private int _version;
        [SerializeField] private int _shows;
        [SerializeField] private long _lastShownTicks;

        // Required by JsonUtility, which creates DTOs through the parameterless constructor.
        public CrossPromoLedgerDto()
        {
        }

        public CrossPromoLedgerDto(int version, int shows, long lastShownTicks)
        {
            _version = version;
            _shows = shows;
            _lastShownTicks = lastShownTicks;
        }

        public int Version => _version;

        public int Shows => _shows;

        public long LastShownTicks => _lastShownTicks;
    }
}
