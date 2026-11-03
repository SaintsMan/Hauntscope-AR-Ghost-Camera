using System;
using UnityEngine;

namespace Hauntscope.Gameplay.Config
{
    // One more try for a video after a ghost got away: how much battery it comes back to and how close.
    [Serializable]
    public sealed class SecondChanceConfig
    {
        [SerializeField] private bool _enabled = true;
        [SerializeField, Range(0f, 1f)] private float _battery = 0.5f;
        [SerializeField, Min(0f)] private float _distance = 3f;

        public SecondChanceConfig()
        {
        }

        public SecondChanceConfig(bool enabled, float battery, float distance)
        {
            _enabled = enabled;
            _battery = battery;
            _distance = distance;
        }

        public bool Enabled => _enabled;

        public float Battery => _battery;

        public float Distance => _distance;
    }
}
