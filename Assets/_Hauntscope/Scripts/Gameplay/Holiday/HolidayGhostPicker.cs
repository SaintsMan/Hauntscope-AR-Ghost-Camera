using System.Collections.Generic;
using Hauntscope.Core.Services;
using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.Hunt;

namespace Hauntscope.Gameplay.Holiday
{
    // Which winter ghost, if any, a hunt is against while «Holiday Nights» runs (GDD 5.45). An invited ghost (advent
    // visitor, the streak star) always comes first. The festive parlor is all winter: the host once the goal is met,
    // otherwise a kind not caught yet. Elsewhere a winter ghost only comes by the event chance, and never the host.
    public sealed class HolidayGhostPicker
    {
        private readonly HolidayCollection _collection;
        private readonly HolidayEvent _event;
        private readonly HolidayConfig _config;
        private readonly GhostConfig _ghosts;
        private readonly IRandom _random;
        private readonly HuntLaunchOptions _launch;
        private readonly List<GhostData> _pool = new List<GhostData>();

        public HolidayGhostPicker(HolidayCollection collection, HolidayEvent holidayEvent, HolidayConfig config, GhostConfig ghosts,
            IRandom random, HuntLaunchOptions launch)
        {
            _collection = collection;
            _event = holidayEvent;
            _config = config;
            _ghosts = ghosts;
            _random = random;
            _launch = launch;
        }

        // Null when the hunt goes to the ordinary draw.
        public GhostData Pick(int huntNumber)
        {
            if (!_event.IsRunning)
                return null;

            var invited = Find(_collection.PendingInvite);
            if (invited != null)
            {
                _collection.TakeInvite();
                return invited;
            }

            if (_launch.IsFestive)
            {
                var host = Find(_config.HostGhostId);
                return _collection.IsHostCalled && host != null ? host : PickWinter();
            }

            if (huntNumber < _event.GhostFromHunt)
                return null;

            var percent = _event.GhostPercent;
            return percent > 0 && _random.Range(0f, 100f) < percent ? PickWinter() : null;
        }

        // A kind not caught yet when there is one, so the parlor shows the whole winter cast before repeating.
        private GhostData PickWinter()
        {
            FillPool(true);
            if (_pool.Count == 0)
                FillPool(false);
            if (_pool.Count == 0)
                return null;

            return _pool[_random.Range(0, _pool.Count)];
        }

        private void FillPool(bool uncaughtOnly)
        {
            _pool.Clear();
            var ghosts = _ghosts.Ghosts;
            for (var i = 0; i < ghosts.Count; i++)
            {
                var ghost = ghosts[i];
                if (!_collection.IsWinterGhost(ghost) || ghost.Id == _config.HostGhostId || ghost.Id == _config.StarGhostId)
                    continue;
                if (uncaughtOnly && _collection.HasCaught(ghost.Id))
                    continue;

                _pool.Add(ghost);
            }
        }

        private GhostData Find(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;

            var ghosts = _ghosts.Ghosts;
            for (var i = 0; i < ghosts.Count; i++)
            {
                if (ghosts[i].Id == id)
                    return ghosts[i];
            }

            return null;
        }
    }
}
