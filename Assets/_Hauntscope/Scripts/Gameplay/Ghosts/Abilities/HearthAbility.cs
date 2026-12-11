using UnityEngine;

namespace Hauntscope.Gameplay.Ghosts.Abilities
{
    // Winter ghosts of Holiday Nights (GDD 5.45) cannot keep away from festive things: beside the tree, the fireplace, a
    // gift or an AR lure they play with it now and then. The anchor answers (ornaments sway, the flame gutters) and the
    // ghost knocks, so an agent with the lens off still hears where it is busy.
    public sealed class HearthAbility : IGhostAbility
    {
        private readonly float _reach;
        private readonly float _intervalMin;
        private readonly float _intervalMax;
        private readonly bool _knocks;

        private float _untilPlay;

        public HearthAbility(float reach, float intervalMin, float intervalMax, bool knocks)
        {
            _reach = reach;
            _intervalMin = intervalMin;
            _intervalMax = intervalMax;
            _knocks = knocks;
            _untilPlay = intervalMin;
        }

        public void Tick(Ghost ghost, float deltaTime)
        {
            if (ghost.IsCaptured || ghost.IsEscaped || ghost.IsHiding)
                return;

            _untilPlay -= deltaTime;
            if (_untilPlay > 0f)
                return;

            var anchors = ghost.Context.Anchors;
            var index = Nearest(anchors.Positions, ghost.Position);
            if (index < 0)
            {
                _untilPlay = _intervalMin;
                return;
            }

            anchors.Disturb(index);
            if (_knocks)
                ghost.Knock();
            _untilPlay = ghost.Context.Random.Range(_intervalMin, _intervalMax);
        }

        private int Nearest(System.Collections.Generic.IReadOnlyList<Vector3> positions, Vector3 position)
        {
            var best = -1;
            var bestDistance = _reach * _reach;
            for (var i = 0; i < positions.Count; i++)
            {
                var dx = positions[i].x - position.x;
                var dz = positions[i].z - position.z;
                var distance = dx * dx + dz * dz;
                if (distance > bestDistance)
                    continue;

                best = i;
                bestDistance = distance;
            }

            return best;
        }
    }
}
