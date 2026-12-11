using Hauntscope.Core.Services;
using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.Environment;
using Hauntscope.Gameplay.Ghosts.Abilities;
using Hauntscope.Gameplay.Store;
using Hauntscope.Gameplay.Tools;
using UnityEngine;

namespace Hauntscope.Gameplay.Ghosts
{
    public sealed class GhostFactory
    {
        private readonly IPlaneProvider _planes;
        private readonly ICameraPose _camera;
        private readonly IRandom _random;
        private readonly GhostConfig _config;
        private readonly SpawnPointSelector _spawnPoints;
        private readonly ScareConfig _scare;
        private readonly CaptureConfig _capture;
        private readonly HuntModifiers _modifiers;
        private readonly HideConfig _hide;
        private readonly IHideSpotProvider _hideSpots;
        private readonly ILensSight _lens;
        private readonly RemoteTuning _tuning;
        private readonly IHauntAnchors _anchors;

        public GhostFactory(
            IPlaneProvider planes,
            ICameraPose camera,
            IRandom random,
            GhostConfig config,
            SpawnPointSelector spawnPoints,
            ScareConfig scare,
            CaptureConfig capture,
            HuntModifiers modifiers,
            HideConfig hide,
            IHideSpotProvider hideSpots,
            ILensSight lens,
            RemoteTuning tuning,
            IHauntAnchors anchors = null)
        {
            _anchors = anchors;
            _tuning = tuning;
            _lens = lens;
            _hide = hide;
            _hideSpots = hideSpots;
            _capture = capture;
            _modifiers = modifiers;
            _planes = planes;
            _camera = camera;
            _random = random;
            _config = config;
            _spawnPoints = spawnPoints;
            _scare = scare;
        }

        // Above zero, the ghost starts that far straight ahead of the camera instead of somewhere in the room.
        public Ghost Create(GhostData data, float aheadDistance = 0f)
        {
            var position = aheadDistance > 0f
                ? _spawnPoints.SelectAhead(_camera.Position, _camera.Forward, aheadDistance)
                : _spawnPoints.Select(_camera.Position);
            position.y = _planes.FloorHeight + _random.Range(data.Motion.HoverHeightMin, data.Motion.HoverHeightMax);

            var mover = new GhostMover(_planes, _config);
            mover.Teleport(position);

            var view = Object.Instantiate(data.Prefab, position, Quaternion.identity);
            view.name = data.Id;
            view.SetRimColor(data.RimColor);

            var context = new GhostContext(data.Motion, data.Detection, data.Capture, _config, _scare, _capture, mover, _random, _planes,
                _camera, data.HasOwnHide ? data.Hide : _hide, _hideSpots, data.CanHide, data.PhotoOnly, _lens, _anchors);
            var ghost = new Ghost(context, view, CreateAbilities(data));
            var beamedScale = _tuning.Float(RemoteKeys.BeamedFleeScale, _config.BeamedFleeScale, 0.05f, 1f);
            ghost.SetSpeedModifiers(_modifiers.GhostSpeed, _modifiers.BeamedGhostSpeed * beamedScale);
            ghost.SetBeamedLeash(_modifiers.BeamedLeash);
            ghost.Start();
            return ghost;
        }

        private static IGhostAbility[] CreateAbilities(GhostData data)
        {
            var abilities = new IGhostAbility[data.Abilities.Count];
            for (var i = 0; i < abilities.Length; i++)
                abilities[i] = data.Abilities[i].CreateAbility();

            return abilities;
        }
    }
}
