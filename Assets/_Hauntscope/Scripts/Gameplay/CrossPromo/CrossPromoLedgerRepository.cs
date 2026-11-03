using System;
using Hauntscope.Core.Services;

namespace Hauntscope.Gameplay.CrossPromo
{
    // A save of its own, so the game's progress files stay exactly as they were.
    public sealed class CrossPromoLedgerRepository
    {
        public const int CurrentVersion = 1;

        private const string Key = "crosspromo";

        private readonly ISaveService _save;

        public CrossPromoLedgerRepository(ISaveService save)
        {
            _save = save;
        }

        public CrossPromoLedger Load()
        {
            if (!_save.TryLoad<CrossPromoLedgerDto>(Key, out var dto) || dto.Version < 1 || dto.Version > CurrentVersion
                || dto.LastShownTicks < DateTime.MinValue.Ticks || dto.LastShownTicks > DateTime.MaxValue.Ticks)
                return new CrossPromoLedger();

            return new CrossPromoLedger(dto.Shows, new DateTime(dto.LastShownTicks, DateTimeKind.Utc));
        }

        public void Save(CrossPromoLedger ledger)
        {
            _save.Save(Key, new CrossPromoLedgerDto(CurrentVersion, ledger.Shows, ledger.LastShownUtc.Ticks));
        }
    }
}
