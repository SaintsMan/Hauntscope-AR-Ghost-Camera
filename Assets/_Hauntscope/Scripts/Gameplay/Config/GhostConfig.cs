using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hauntscope.Gameplay.Config
{
    [Serializable]
    public sealed class GhostConfig
    {
        [SerializeField] private GhostData[] _ghosts = Array.Empty<GhostData>();
        [SerializeField] private string _firstGhostId = "wisp";
        [SerializeField] private string _secondGhostId = "poltergeist";
        [SerializeField, Min(0f)] private float _commonWeight = 60f;
        [SerializeField, Min(0f)] private float _rareWeight = 30f;
        [SerializeField, Min(0f)] private float _legendaryWeight = 10f;
        [SerializeField, Min(0f)] private float _wanderIntervalMin = 3f;
        [SerializeField, Min(0f)] private float _wanderIntervalMax = 6f;
        [SerializeField, Range(0f, 1f)] private float _anchorPull = 0.55f;
        [SerializeField, Min(0f)] private float _anchorSpread = 0.7f;
        [SerializeField, Min(0.01f)] private float _moveSmoothTime = 0.8f;
        [SerializeField, Min(0f)] private float _bobAmplitude = 0.05f;
        [SerializeField, Min(0f)] private float _bobFrequency = 0.5f;
        [SerializeField, Range(0f, 1f)] private float _alertRevealThreshold = 0.5f;
        [SerializeField, Min(0f)] private float _alertedPauseDuration = 0.5f;
        [SerializeField, Min(1f)] private float _alertedSpeedMultiplier = 1.5f;
        [SerializeField, Min(0f)] private float _fleeCalmDownTime = 2f;
        [SerializeField, Min(0.1f)] private float _fleeDistance = 2.5f;
        [SerializeField, Min(0.05f)] private float _fleeRetargetInterval = 0.6f;
        [SerializeField, Range(0.05f, 1f)] private float _beamedFleeScale = 1f;
        [SerializeField, Min(0.1f)] private float _captureDuration = 1.2f;
        [SerializeField, Min(0f)] private float _captureSpiralTurns = 2f;
        [SerializeField, Min(0f)] private float _captureSpiralRadius = 0.3f;
        [SerializeField, Min(0.1f)] private float _escapeDuration = 1f;

        public GhostConfig()
        {
        }

        public GhostConfig(
            GhostData[] ghosts,
            string firstGhostId,
            float commonWeight,
            float rareWeight,
            float legendaryWeight,
            string secondGhostId = null)
        {
            _ghosts = ghosts;
            _firstGhostId = firstGhostId;
            _secondGhostId = secondGhostId;
            _commonWeight = commonWeight;
            _rareWeight = rareWeight;
            _legendaryWeight = legendaryWeight;
        }

        public GhostConfig(
            float wanderIntervalMin,
            float wanderIntervalMax,
            float moveSmoothTime,
            float bobAmplitude,
            float bobFrequency,
            float alertRevealThreshold,
            float alertedPauseDuration,
            float alertedSpeedMultiplier,
            float fleeCalmDownTime,
            float fleeDistance,
            float fleeRetargetInterval,
            float captureDuration,
            float captureSpiralTurns,
            float captureSpiralRadius,
            float escapeDuration)
        {
            _wanderIntervalMin = wanderIntervalMin;
            _wanderIntervalMax = wanderIntervalMax;
            _moveSmoothTime = moveSmoothTime;
            _bobAmplitude = bobAmplitude;
            _bobFrequency = bobFrequency;
            _alertRevealThreshold = alertRevealThreshold;
            _alertedPauseDuration = alertedPauseDuration;
            _alertedSpeedMultiplier = alertedSpeedMultiplier;
            _fleeCalmDownTime = fleeCalmDownTime;
            _fleeDistance = fleeDistance;
            _fleeRetargetInterval = fleeRetargetInterval;
            _captureDuration = captureDuration;
            _captureSpiralTurns = captureSpiralTurns;
            _captureSpiralRadius = captureSpiralRadius;
            _escapeDuration = escapeDuration;
        }

        public IReadOnlyList<GhostData> Ghosts => _ghosts;

        public string FirstGhostId => _firstGhostId;

        // The second hunt always brings this one: it teaches vulnerability after a teleport, and photos.
        public string SecondGhostId => _secondGhostId;

        public float GetRarityWeight(GhostRarity rarity)
        {
            return rarity switch
            {
                GhostRarity.Common => _commonWeight,
                GhostRarity.Rare => _rareWeight,
                _ => _legendaryWeight
            };
        }

        public float WanderIntervalMin => _wanderIntervalMin;

        public float WanderIntervalMax => _wanderIntervalMax;

        // Share of wander targets picked beside a haunt anchor (a festive prop, an AR lure) when the room has any.
        public float AnchorPull => _anchorPull;

        // How far (meters) around the anchor such a target may lie.
        public float AnchorSpread => _anchorSpread;

        public float MoveSmoothTime => _moveSmoothTime;

        public float BobAmplitude => _bobAmplitude;

        public float BobFrequency => _bobFrequency;

        public float AlertRevealThreshold => _alertRevealThreshold;

        public float AlertedPauseDuration => _alertedPauseDuration;

        public float AlertedSpeedMultiplier => _alertedSpeedMultiplier;

        public float FleeCalmDownTime => _fleeCalmDownTime;

        public float FleeDistance => _fleeDistance;

        public float FleeRetargetInterval => _fleeRetargetInterval;

        // Every ghost's speed under the beam, before any laser or rookie help: 1 keeps the full flee speed. A knob for
        // the console (beamed_flee_scale) in case veterans turn out to need it too.
        public float BeamedFleeScale => _beamedFleeScale;

        public float CaptureDuration => _captureDuration;

        public float CaptureSpiralTurns => _captureSpiralTurns;

        public float CaptureSpiralRadius => _captureSpiralRadius;

        public float EscapeDuration => _escapeDuration;
    }
}
