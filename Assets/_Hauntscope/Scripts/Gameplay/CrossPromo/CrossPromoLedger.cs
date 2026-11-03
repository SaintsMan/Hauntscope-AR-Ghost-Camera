using System;

namespace Hauntscope.Gameplay.CrossPromo
{
    // How often this player has seen the card and when last, across launches.
    public sealed class CrossPromoLedger
    {
        public CrossPromoLedger()
        {
        }

        public CrossPromoLedger(int shows, DateTime lastShownUtc)
        {
            Shows = shows;
            LastShownUtc = lastShownUtc;
        }

        public int Shows { get; private set; }

        public DateTime LastShownUtc { get; private set; }

        public void RecordShow(DateTime nowUtc)
        {
            Shows++;
            LastShownUtc = nowUtc;
        }
    }
}
