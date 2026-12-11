using System;
using Hauntscope.Core.StateMachines;
using UnityEngine;

namespace Hauntscope.Gameplay.Ghosts.States
{
    public sealed class GhostWanderState : IState
    {
        private readonly GhostContext _context;
        private readonly float _speedMultiplier;
        private float _timeUntilNextTarget;

        public GhostWanderState(GhostContext context, float speedMultiplier)
        {
            _context = context;
            _speedMultiplier = speedMultiplier;
        }

        // Each new wander target is a moment of choice for the ghost, e.g. to go into hiding instead.
        public event Action TargetPicked;

        public void Enter()
        {
            PickNextTarget();
        }

        public void Exit()
        {
        }

        public void Tick(float deltaTime)
        {
            _timeUntilNextTarget -= deltaTime;
            if (_timeUntilNextTarget <= 0f)
                PickNextTarget();

            _context.Mover.Tick(deltaTime, _context.Motion.MoveSpeed * _speedMultiplier);
        }

        private void PickNextTarget()
        {
            var bounds = _context.Planes.RoomBounds;
            var random = _context.Random;
            var height = _context.Planes.FloorHeight + random.Range(_context.Motion.HoverHeightMin, _context.Motion.HoverHeightMax);
            var target = new Vector3(random.Range(bounds.min.x, bounds.max.x), height, random.Range(bounds.min.z, bounds.max.z));

            // A festive prop or a lure draws the ghost: most wander targets fall beside one.
            var anchors = _context.Anchors.Positions;
            if (anchors.Count > 0 && random.Range(0f, 1f) < _context.Config.AnchorPull)
            {
                var anchor = anchors[random.Range(0, anchors.Count)];
                var spread = _context.Config.AnchorSpread;
                target = new Vector3(anchor.x + random.Range(-spread, spread), height, anchor.z + random.Range(-spread, spread));
            }

            _context.Mover.SetTarget(target);
            _timeUntilNextTarget = random.Range(_context.Config.WanderIntervalMin, _context.Config.WanderIntervalMax);
            TargetPicked?.Invoke();
        }
    }
}
