using System;
using UnityEngine;

namespace Hauntscope.Gameplay.Config
{
    // A studio game the card may advertise. The package and the icon ship with the build, so Remote Config can only ever
    // choose between the games listed here; a new one also needs its package in the manifest's <queries>.
    [Serializable]
    public sealed class CrossPromoTarget
    {
        [SerializeField] private string _key;
        [SerializeField] private string _package;
        [SerializeField] private string _lineKey;
        [SerializeField] private Sprite _icon;

        public CrossPromoTarget(string key, string package, string lineKey)
        {
            _key = key;
            _package = package;
            _lineKey = lineKey;
        }

        public string Key => _key;

        public string Package => _package;

        // The built-in line for this game, used when Remote Config sends none for the player's language.
        public string LineKey => _lineKey;

        public Sprite Icon => _icon;
    }
}
