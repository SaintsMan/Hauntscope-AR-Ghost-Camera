using System;
using System.Globalization;
using Hauntscope.Core.Services;
using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.Season;

namespace Hauntscope.Gameplay.Holiday
{
    // Whether «Holiday Nights» runs today (GDD 5.45). Unlike Halloween it needs no console switch to start: the dates and
    // the switch ship in HolidayConfig, and Remote Config only overrides them (xmas_enabled, xmas_start, xmas_end).
    // Read where it is used, so a fetch mid-session applies from the next decision on.
    public sealed class HolidayEvent
    {
        public const string Season = "xmas";

        private const string DateFormat = "yyyy-MM-dd";

        private readonly RemoteTuning _tuning;
        private readonly HolidayConfig _config;
        private readonly IClock _clock;
        private readonly DemoSwitches _demo;

        public HolidayEvent(RemoteTuning tuning, HolidayConfig config, IClock clock, DemoSwitches demo)
        {
            _tuning = tuning;
            _config = config;
            _clock = clock;
            _demo = demo;
        }

        public bool IsRunning
        {
            get
            {
                if (_demo.Holiday)
                    return true;

                if (!_tuning.Bool(RemoteKeys.XmasEnabled, _config.Enabled))
                    return false;

                var today = _clock.Today.Date;
                return today >= Start && today <= End;
            }
        }

        public DateTime Start => ReadDate(RemoteKeys.XmasStart, _config.StartDate, new DateTime(2026, 12, 15));

        public DateTime End => ReadDate(RemoteKeys.XmasEnd, _config.EndDate, new DateTime(2027, 1, 14));

        // 1 on the first day of the event; a demo run before the start counts as day 1.
        public int Day => Math.Max(1, (_clock.Today.Date - Start).Days + 1);

        public int TotalDays => Math.Max(1, (End - Start).Days + 1);

        // Whole days from today to the last day: 0 on the last day itself.
        public int DaysLeft => Math.Max(0, (End - _clock.Today.Date).Days);

        public int GhostPercent => _tuning.Int(RemoteKeys.XmasGhostPercent, _config.GhostPercent, 0, RemoteKeys.MaxPercent);

        public int GhostFromHunt => _tuning.Int(RemoteKeys.XmasGhostFromHunt, _config.GhostFromHunt, 1, RemoteKeys.MaxHunts);

        public int Goal => _tuning.Int(RemoteKeys.XmasGoal, _config.Goal, 1, RemoteKeys.MaxHolidayGoal);

        public int LurePrice(HolidayLure lure)
        {
            return _tuning.Int(RemoteKeys.XmasPricePrefix + lure.Id, lure.Price, 0, RemoteKeys.MaxEctoplasmPrice);
        }

        public int SkinPrice(HolidaySkin skin)
        {
            return _tuning.Int(RemoteKeys.XmasPricePrefix + skin.Id, skin.Price, 0, RemoteKeys.MaxEctoplasmPrice);
        }

        private DateTime ReadDate(string key, string configured, DateTime fallback)
        {
            var raw = _tuning.Text(key, string.Empty);
            if (TryParse(raw, out var remote))
                return remote;

            return TryParse(configured, out var local) ? local : fallback;
        }

        private static bool TryParse(string raw, out DateTime date)
        {
            var ok = DateTime.TryParseExact(raw, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
            date = date.Date;
            return ok;
        }
    }
}
