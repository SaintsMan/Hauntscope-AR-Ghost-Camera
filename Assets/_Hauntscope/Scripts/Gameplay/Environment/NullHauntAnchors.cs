using System.Collections.Generic;
using UnityEngine;

namespace Hauntscope.Gameplay.Environment
{
    // A room with nothing to draw ghosts: the studio, an AR room without lures, tests.
    public sealed class NullHauntAnchors : IHauntAnchors
    {
        private static readonly Vector3[] None = new Vector3[0];

        public IReadOnlyList<Vector3> Positions => None;

        public void Disturb(int index)
        {
        }
    }
}
