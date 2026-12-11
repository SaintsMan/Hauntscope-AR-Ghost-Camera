using Hauntscope.Core.Services;

namespace Hauntscope.Gameplay.Holiday
{
    public sealed class HolidayRepository
    {
        public const int CurrentVersion = 1;

        private const string Key = "holiday";

        private readonly ISaveService _save;

        public HolidayRepository(ISaveService save)
        {
            _save = save;
        }

        // Unknown (newer or missing) versions start fresh: a bought bundle comes back through the store restore.
        public HolidayProgress Load()
        {
            if (!_save.TryLoad<HolidayDto>(Key, out var dto) || dto.Version < 1 || dto.Version > CurrentVersion)
                return new HolidayProgress();

            return dto.ToProgress();
        }

        public void Save(HolidayProgress progress)
        {
            _save.Save(Key, new HolidayDto(CurrentVersion, progress));
        }
    }
}
