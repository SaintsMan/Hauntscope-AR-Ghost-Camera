using System;
using UnityEngine;

namespace Hauntscope.Gameplay.Config
{
    // The studio's own cross-promotion (LiveOps/Promo/CROSSPROMO.md). It stays silent until Remote Config sends the
    // crosspromo value; these limits apply when that value leaves one out.
    [Serializable]
    public sealed class CrossPromoConfig
    {
        [SerializeField] private string _source = "hauntscope";
        [SerializeField, Min(0)] private int _minSessions = 5;
        [SerializeField, Min(0)] private int _minGames = 3;
        [SerializeField, Min(0f)] private float _cooldownHours = 72f;
        [SerializeField, Min(0)] private int _maxShows = 3;
        [SerializeField] private CrossPromoTarget[] _targets =
        {
            new CrossPromoTarget("potter", "com.pavko.wizzardpotter", "crosspromo.line.potter"),
            new CrossPromoTarget("hawkins", "com.Pavko.HawkinsSecretsQuiz", "crosspromo.line.hawkins")
        };

        // This game's name in the utm_source of every link it sends out.
        public string Source => _source;

        public int MinSessions => _minSessions;

        public int MinGames => _minGames;

        public float CooldownHours => _cooldownHours;

        public int MaxShows => _maxShows;

        public CrossPromoTarget Find(string key)
        {
            foreach (var target in _targets)
            {
                if (target.Key == key)
                    return target;
            }

            return null;
        }
    }
}
