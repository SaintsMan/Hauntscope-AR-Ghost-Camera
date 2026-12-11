using System.Collections.Generic;
using Hauntscope.Gameplay.Environment;
using UnityEngine;

namespace Hauntscope.VirtualRoom
{
    // The festive props of a virtual room (the parlor tree, fireplace, gifts) read once from their markers (GDD 5.45).
    // The studio has none, so its ghosts wander as before.
    public sealed class VirtualHauntAnchors : IHauntAnchors
    {
        private readonly List<Vector3> _positions = new List<Vector3>();
        private readonly List<VirtualHauntAnchor> _anchors = new List<VirtualHauntAnchor>();

        public VirtualHauntAnchors(Transform room)
        {
            foreach (var anchor in room.GetComponentsInChildren<VirtualHauntAnchor>(false))
            {
                _anchors.Add(anchor);
                _positions.Add(anchor.transform.position);
            }
        }

        public IReadOnlyList<Vector3> Positions => _positions;

        public void Disturb(int index)
        {
            if (index >= 0 && index < _anchors.Count)
                _anchors[index].Disturb();
        }
    }
}
