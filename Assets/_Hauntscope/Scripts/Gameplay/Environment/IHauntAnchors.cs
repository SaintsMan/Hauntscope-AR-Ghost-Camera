using System.Collections.Generic;
using UnityEngine;

namespace Hauntscope.Gameplay.Environment
{
    // Things in the room ghosts are drawn to (GDD 5.45): the tree, the fireplace and the gifts of the festive parlor, or
    // the lures an agent set down in AR. Ghosts wander toward them and winter ghosts play with them.
    public interface IHauntAnchors
    {
        IReadOnlyList<Vector3> Positions { get; }

        // A ghost brushed against the anchor: the ornaments sway, the candle gutters, the gift rustles.
        void Disturb(int index);
    }
}
