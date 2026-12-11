using Hauntscope.Core.Services;
using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.Environment;
using UnityEngine;

namespace Hauntscope.Gameplay.Ghosts
{
    public sealed class SpawnPointSelector
    {
        private const int MaxAttempts = 30;

        // Meters around an anchor a ghost may appear: close enough that the prop is in the same shot.
        private const float AnchorSpawnSpread = 0.9f;

        private readonly IPlaneProvider _planes;
        private readonly IRandom _random;
        private readonly RoomConfig _config;
        private readonly IHauntAnchors _anchors;

        public SpawnPointSelector(IPlaneProvider planes, IRandom random, RoomConfig config, IHauntAnchors anchors = null)
        {
            _anchors = anchors;
            _planes = planes;
            _random = random;
            _config = config;
        }

        public Vector3 Select(Vector3 origin)
        {
            var bounds = _planes.RoomBounds;
            var floor = _planes.FloorHeight;

            // Ghosts turn up beside a festive prop or a lure when the room has one (GDD 5.45).
            var anchors = _anchors != null ? _anchors.Positions : null;
            if (anchors != null && anchors.Count > 0)
            {
                for (var attempt = 0; attempt < MaxAttempts; attempt++)
                {
                    var anchor = anchors[_random.Range(0, anchors.Count)];
                    var candidate = new Vector3(
                        Mathf.Clamp(anchor.x + _random.Range(-AnchorSpawnSpread, AnchorSpawnSpread), bounds.min.x, bounds.max.x),
                        floor,
                        Mathf.Clamp(anchor.z + _random.Range(-AnchorSpawnSpread, AnchorSpawnSpread), bounds.min.z, bounds.max.z));
                    if (HorizontalDistance(origin, candidate) >= _config.SpawnMinDistance)
                        return candidate;
                }
            }

            for (var attempt = 0; attempt < MaxAttempts; attempt++)
            {
                var candidate = new Vector3(
                    _random.Range(bounds.min.x, bounds.max.x),
                    floor,
                    _random.Range(bounds.min.z, bounds.max.z));

                var distance = HorizontalDistance(origin, candidate);
                if (distance >= _config.SpawnMinDistance && distance <= _config.SpawnMaxDistance)
                    return candidate;
            }

            return FarthestCorner(origin, bounds, floor);
        }

        // On the floor straight ahead of the camera; the ghost's mover keeps it inside the room.
        public Vector3 SelectAhead(Vector3 origin, Vector3 forward, float distance)
        {
            forward.y = 0f;
            if (forward.sqrMagnitude <= 0f)
                return Select(origin);

            var spot = origin + forward.normalized * distance;
            spot.y = _planes.FloorHeight;
            return spot;
        }

        private static Vector3 FarthestCorner(Vector3 origin, Bounds bounds, float floor)
        {
            var x = Mathf.Abs(bounds.min.x - origin.x) > Mathf.Abs(bounds.max.x - origin.x) ? bounds.min.x : bounds.max.x;
            var z = Mathf.Abs(bounds.min.z - origin.z) > Mathf.Abs(bounds.max.z - origin.z) ? bounds.min.z : bounds.max.z;
            return new Vector3(x, floor, z);
        }

        private static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            var dx = a.x - b.x;
            var dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
