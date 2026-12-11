using System;
using Hauntscope.Gameplay.Config;

namespace Hauntscope.Gameplay.Holiday
{
    // The advent calendar of «Holiday Nights» (GDD 5.45): one window per event day. A window opens on its day and may
    // still be taken the day after (a late evening must not cost the streak); older ones are missed. Seven windows in a
    // row bring the star ghost.
    public sealed class AdventCalendar
    {
        private readonly HolidayEvent _event;
        private readonly HolidayProgress _progress;
        private readonly HolidayConfig _config;

        public AdventCalendar(HolidayEvent holidayEvent, HolidayProgress progress, HolidayConfig config)
        {
            _event = holidayEvent;
            _progress = progress;
            _config = config;
        }

        public int TotalDays => _event.TotalDays;

        // The event day it is now, never past the last one.
        public int Today => Math.Min(_event.Day, _event.TotalDays);

        public int StreakForStar => _config.StreakForStar;

        public AdventDayState StateOf(int day)
        {
            if (day < 1 || day > TotalDays)
                return AdventDayState.Locked;
            if (_progress.IsClaimed(day))
                return AdventDayState.Claimed;
            if (!_event.IsRunning || day > Today)
                return AdventDayState.Locked;

            return day >= Today - 1 ? AdventDayState.Claimable : AdventDayState.Missed;
        }

        public bool HasClaimable => StateOf(Today) == AdventDayState.Claimable || StateOf(Today - 1) == AdventDayState.Claimable;

        // The earliest window still open, so «yesterday» is not lost by opening today first.
        public int FirstClaimable
        {
            get
            {
                if (StateOf(Today - 1) == AdventDayState.Claimable)
                    return Today - 1;

                return StateOf(Today) == AdventDayState.Claimable ? Today : 0;
            }
        }

        public AdventDay RewardOf(int day)
        {
            var days = _config.Advent;
            if (days == null || days.Length == 0 || day < 1)
                return null;

            return days[(day - 1) % days.Length];
        }

        // Windows opened in an unbroken row up to today (or up to yesterday while today is still open).
        public int Streak
        {
            get
            {
                var day = _progress.IsClaimed(Today) ? Today : Today - 1;
                var streak = 0;
                while (day >= 1 && _progress.IsClaimed(day))
                {
                    streak++;
                    day--;
                }

                return streak;
            }
        }
    }
}
