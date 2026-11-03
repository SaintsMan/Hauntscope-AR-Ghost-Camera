using System;

namespace Hauntscope.Gameplay.CrossPromo
{
    // When the card may appear. Every limit has to agree; the reasons to stay silent are all here and nowhere else.
    public static class CrossPromoPolicy
    {
        public static bool Allows(CrossPromoRule rule, CrossPromoFacts facts)
        {
            return rule.Enabled
                && !facts.IsInstalled
                && facts.Sessions >= rule.MinSessions
                && facts.Games >= rule.MinGames
                && facts.Shows < rule.MaxShows
                && IsCooledDown(rule, facts)
                && IsInCountry(rule.Countries, facts.Country);
        }

        private static bool IsCooledDown(CrossPromoRule rule, CrossPromoFacts facts)
        {
            return facts.Shows == 0 || facts.NowUtc - facts.LastShownUtc >= TimeSpan.FromHours(rule.CooldownHours);
        }

        // An empty list means every country; with a list, a device that does not say where it is stays out.
        private static bool IsInCountry(string[] countries, string country)
        {
            if (countries == null || countries.Length == 0)
                return true;

            foreach (var allowed in countries)
            {
                if (string.Equals(allowed, country, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }
    }
}
