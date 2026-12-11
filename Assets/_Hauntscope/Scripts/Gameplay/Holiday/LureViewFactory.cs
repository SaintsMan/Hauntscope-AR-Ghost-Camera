using UnityEngine;

namespace Hauntscope.Gameplay.Holiday
{
    public sealed class LureViewFactory : ILureViewFactory
    {
        public ILureView Spawn(HolidayLure lure, Vector3 position, Quaternion rotation)
        {
            if (lure.Prefab == null)
                return null;

            var view = Object.Instantiate(lure.Prefab, position, rotation);
            view.name = lure.Id;
            return view;
        }
    }
}
