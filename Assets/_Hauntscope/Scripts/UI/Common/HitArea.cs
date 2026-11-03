using UnityEngine;
using UnityEngine.UI;

namespace Hauntscope.UI.Common
{
    // An invisible raycast target: a child that makes a small button easier to hit (48 dp) without changing how it looks.
    // Draws nothing, so views that tint every graphic of a button cannot make it show.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HitArea : Graphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
        }
    }
}
