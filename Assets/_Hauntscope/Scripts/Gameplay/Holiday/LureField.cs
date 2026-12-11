using System;
using System.Collections.Generic;
using Hauntscope.Gameplay.Environment;
using UnityEngine;

namespace Hauntscope.Gameplay.Holiday
{
    // The lures an agent set down on the real floor this hunt (GDD 5.45). They are the AR room haunt anchors: ghosts
    // wander toward them and appear beside them, and a catch beside a gift unwraps it.
    public sealed class LureField : IHauntAnchors, IDisposable
    {
        private readonly HolidayCollection _collection;
        private readonly IPlaneProvider _planes;
        private readonly ICameraPose _camera;
        private readonly ILureViewFactory _views;
        private readonly List<Vector3> _positions = new List<Vector3>();
        private readonly List<HolidayLure> _lures = new List<HolidayLure>();
        private readonly List<ILureView> _placed = new List<ILureView>();
        private readonly List<bool> _opened = new List<bool>();

        public LureField(HolidayCollection collection, IPlaneProvider planes, ICameraPose camera, ILureViewFactory views)
        {
            _collection = collection;
            _planes = planes;
            _camera = camera;
            _views = views;
        }

        public event Action Changed;

        public IReadOnlyList<Vector3> Positions => _positions;

        public int PlacedCount => _positions.Count;

        public bool HasRoomForMore => _positions.Count < _collection.MaxLuresPerHunt;

        public bool CanPlace => _collection.IsRunning && HasRoomForMore && _collection.TotalLures > 0;

        public bool Place(string lureId)
        {
            var lure = _collection.FindLure(lureId);
            if (lure == null || !HasRoomForMore || !_collection.PlaceLure(lureId))
                return false;

            var forward = _camera.Forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
                forward = Vector3.forward;
            forward.Normalize();

            var spot = _camera.Position + forward * _collection.LurePlaceDistance;
            var bounds = _planes.RoomBounds;
            spot.x = Mathf.Clamp(spot.x, bounds.min.x, bounds.max.x);
            spot.z = Mathf.Clamp(spot.z, bounds.min.z, bounds.max.z);
            spot.y = _planes.FloorHeight;

            // Facing the agent, so the gift bow and the candle flame are in the shot.
            var facing = Quaternion.LookRotation(-forward, Vector3.up);
            _positions.Add(spot);
            _lures.Add(lure);
            _opened.Add(false);
            _placed.Add(_views.Spawn(lure, spot, facing));
            Changed?.Invoke();
            return true;
        }

        public void Disturb(int index)
        {
            if (index >= 0 && index < _placed.Count)
                _placed[index]?.Disturb();
        }

        // The first unopened gift within the lure radius of the point, or -1.
        public int GiftBeside(Vector3 point)
        {
            var radius = _collection.LureRadius;
            for (var i = 0; i < _positions.Count; i++)
            {
                if (!_lures[i].IsGift || _opened[i])
                    continue;

                var dx = _positions[i].x - point.x;
                var dz = _positions[i].z - point.z;
                if (dx * dx + dz * dz <= radius * radius)
                    return i;
            }

            return -1;
        }

        public void MarkOpened(int index)
        {
            if (index < 0 || index >= _opened.Count)
                return;

            _opened[index] = true;
            _placed[index]?.Open();
        }

        public void Dispose()
        {
            foreach (var view in _placed)
                view?.Remove();
            _placed.Clear();
            _positions.Clear();
        }
    }
}
