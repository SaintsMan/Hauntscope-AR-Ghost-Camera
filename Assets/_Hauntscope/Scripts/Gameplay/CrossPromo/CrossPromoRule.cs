using System;
using Hauntscope.Gameplay.Config;
using UnityEngine;

namespace Hauntscope.Gameplay.CrossPromo
{
    // The Remote Config value crosspromo. Field names are the JSON keys JsonUtility binds to, the format every Pavko game
    // shares, so they stay snake_case. Limits the value leaves out keep the build's defaults; "enabled" never does.
    [Serializable]
    public sealed class CrossPromoRule
    {
        [SerializeField] private bool enabled;
        [SerializeField] private string target;
        [SerializeField] private string image;
        [SerializeField] private int min_sessions;
        [SerializeField] private int min_games;
        [SerializeField] private float cooldown_hours;
        [SerializeField] private int max_shows;
        [SerializeField] private string[] countries;
        [SerializeField] private CrossPromoTexts texts;

        private CrossPromoRule(CrossPromoConfig defaults)
        {
            min_sessions = defaults.MinSessions;
            min_games = defaults.MinGames;
            cooldown_hours = defaults.CooldownHours;
            max_shows = defaults.MaxShows;
        }

        public bool Enabled => enabled;

        public string Target => target;

        // Another target's icon from the build; empty keeps the target's own.
        public string Image => image;

        public int MinSessions => min_sessions;

        public int MinGames => min_games;

        public float CooldownHours => cooldown_hours;

        public int MaxShows => max_shows;

        public string[] Countries => countries;

        public CrossPromoTexts Texts => texts;

        // False for anything that is not a JSON object: a typo in the console means no card, never a broken screen.
        public static bool TryParse(string json, CrossPromoConfig defaults, out CrossPromoRule rule)
        {
            rule = new CrossPromoRule(defaults);
            try
            {
                JsonUtility.FromJsonOverwrite(json, rule);
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }
    }
}
