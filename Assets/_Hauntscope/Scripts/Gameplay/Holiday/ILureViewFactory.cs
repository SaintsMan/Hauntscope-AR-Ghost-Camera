using UnityEngine;

namespace Hauntscope.Gameplay.Holiday
{
    public interface ILureViewFactory
    {
        ILureView Spawn(HolidayLure lure, Vector3 position, Quaternion rotation);
    }
}
