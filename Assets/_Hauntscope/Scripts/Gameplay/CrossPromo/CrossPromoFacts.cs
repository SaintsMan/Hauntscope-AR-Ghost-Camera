using System;

namespace Hauntscope.Gameplay.CrossPromo
{
    // What the decision needs to know about this player right now. Sessions are hunts played, games are ghosts caught.
    public readonly struct CrossPromoFacts
    {
        public CrossPromoFacts(int sessions, int games, int shows, DateTime lastShownUtc, DateTime nowUtc, string country, bool isInstalled)
        {
            Sessions = sessions;
            Games = games;
            Shows = shows;
            LastShownUtc = lastShownUtc;
            NowUtc = nowUtc;
            Country = country;
            IsInstalled = isInstalled;
        }

        public int Sessions { get; }

        public int Games { get; }

        public int Shows { get; }

        public DateTime LastShownUtc { get; }

        public DateTime NowUtc { get; }

        public string Country { get; }

        public bool IsInstalled { get; }
    }
}
