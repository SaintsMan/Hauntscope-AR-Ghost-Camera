using System;
using UnityEngine;

namespace Hauntscope.Gameplay.Config
{
    [Serializable]
    public sealed class TutorialConfig
    {
        [SerializeField, Min(0f)] private float _walkDistance = 1f;
        [SerializeField, Min(0)] private int _emfLevel = 3;
        [SerializeField, Range(0f, 1f)] private float _revealThreshold = 0.5f;
        [SerializeField, Min(0f)] private float _holdBeamStagger = 3f;
        [SerializeField, Min(0f)] private float _walkTimeout = 8f;
        [SerializeField, Min(0f)] private float _ghostCallTime = 25f;
        [SerializeField, Min(0f)] private float _ghostCallDistance = 2.2f;

        public TutorialConfig()
        {
        }

        public TutorialConfig(float walkDistance, int emfLevel, float revealThreshold, float holdBeamStagger, float walkTimeout = 0f,
            float ghostCallTime = 0f, float ghostCallDistance = 2.2f)
        {
            _walkTimeout = walkTimeout;
            _ghostCallTime = ghostCallTime;
            _ghostCallDistance = ghostCallDistance;
            _walkDistance = walkDistance;
            _emfLevel = emfLevel;
            _revealThreshold = revealThreshold;
            _holdBeamStagger = holdBeamStagger;
        }

        public float WalkDistance => _walkDistance;

        public int EmfLevel => _emfLevel;

        public float RevealThreshold => _revealThreshold;

        // The tutorial ghost has no ability of its own, so the lesson freezes it for the first beam.
        public float HoldBeamStagger => _holdBeamStagger;

        // A new agent who has not taken a step by then still gets the next hint (0 = wait for the step).
        public float WalkTimeout => _walkTimeout;

        // Seconds of a hunt with the ghost still unseen before it comes to the agent (0 = never).
        public float GhostCallTime => _ghostCallTime;

        public float GhostCallDistance => _ghostCallDistance;
    }
}
