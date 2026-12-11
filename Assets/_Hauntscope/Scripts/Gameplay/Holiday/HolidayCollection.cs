using System;
using Hauntscope.Core.Services;
using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.Engagement;
using Hauntscope.Gameplay.Progress;
using VContainer.Unity;

namespace Hauntscope.Gameplay.Holiday
{
    // Everything the agent does with «Holiday Nights» (GDD 5.45), in one place: joining, winter catches toward the host,
    // the advent calendar, lures, gifts, skins and the paid bundle. Screens and the hunt talk to it; it saves after each
    // change and says so through Changed and the narrower events analytics listen to.
    public sealed class HolidayCollection : IStartable, IDisposable
    {
        private readonly HolidayProgress _progress;
        private readonly HolidayRepository _repository;
        private readonly HolidayEvent _event;
        private readonly HolidayConfig _config;
        private readonly RewardGranter _granter;
        private readonly PlayerProgress _player;
        private readonly PlayerProgressRepository _playerRepository;
        private readonly IRandom _random;
        private readonly IRemoteValues _remote;

        public HolidayCollection(HolidayProgress progress, HolidayRepository repository, HolidayEvent holidayEvent, HolidayConfig config,
            RewardGranter granter, PlayerProgress player, PlayerProgressRepository playerRepository, IRandom random, IRemoteValues remote)
        {
            _progress = progress;
            _repository = repository;
            _event = holidayEvent;
            _config = config;
            _granter = granter;
            _player = player;
            _playerRepository = playerRepository;
            _random = random;
            _remote = remote;
            Calendar = new AdventCalendar(holidayEvent, progress, config);
        }

        // Anything shown about the event may have changed (also when Remote Config moved the dates).
        public event Action Changed;

        // The agent joined the event for the first time; the argument says from where (event_join source).
        public event Action<string> Joined;

        public event Action<AdventClaim> AdventClaimed;

        // A winter ghost was caught: its id, the catch count after it, and whether it was the host.
        public event Action<string, int, bool> WinterCaptured;

        public event Action<string> LurePlaced;

        public AdventCalendar Calendar { get; }

        public bool IsRunning => _event.IsRunning;

        public int DaysLeft => _event.DaysLeft;

        public int Goal => _event.Goal;

        public int WinterCatches => _progress.WinterCatches;

        public bool HasTrophy => _progress.HasTrophy;

        // The goal is met and the host waits in the parlor.
        public bool IsHostCalled => _progress.WinterCatches >= Goal && !_progress.HasTrophy;

        public bool IsJoined => _progress.IsJoined;

        public bool OwnsBundle => _progress.OwnsBundle;

        public string BundleProductId => _config.BundleProductId;

        public HolidayLure[] Lures => _config.Lures;

        public HolidaySkin[] Skins => _config.Skins;

        public int TotalLures => _progress.TotalLures;

        public float LureRadius => _config.LureRadius;

        public int MaxLuresPerHunt => _config.MaxLuresPerHunt;

        public float LurePlaceDistance => _config.LurePlaceDistance;

        public int CaptureEctoplasmBonus => _config.CaptureEctoplasmBonus;

        public void Start()
        {
            _remote.Applied += OnRemoteApplied;
        }

        public void Dispose()
        {
            _remote.Applied -= OnRemoteApplied;
        }

        public bool IsWinterGhost(GhostData ghost)
        {
            return ghost != null && string.Equals(ghost.SeasonEvent, HolidayEvent.Season, StringComparison.OrdinalIgnoreCase);
        }

        public bool IsHost(GhostData ghost)
        {
            return ghost != null && ghost.Id == _config.HostGhostId;
        }

        public bool HasCaught(string ghostId)
        {
            foreach (var id in _progress.CaughtKinds)
            {
                if (id == ghostId)
                    return true;
            }

            return false;
        }

        // The first visit (menu card, festive room, a push) hands out the welcome lures.
        public void Join(string source)
        {
            if (!IsRunning || !_progress.Join())
                return;

            _progress.AddLures(_config.WelcomeLureId, _config.WelcomeLures);
            Save();
            Joined?.Invoke(source);
        }

        public void RecordCapture(GhostData ghost)
        {
            if (!IsWinterGhost(ghost))
                return;

            _progress.RecordWinterCatch(ghost.Id);
            var isHost = IsHost(ghost);
            if (isHost)
                _progress.AwardTrophy();
            Save();
            WinterCaptured?.Invoke(ghost.Id, _progress.WinterCatches, isHost);
        }

        public string TakeInvite()
        {
            if (string.IsNullOrEmpty(_progress.PendingGhost))
                return string.Empty;

            var ghost = _progress.TakeInvite();
            Save();
            return ghost;
        }

        public string PendingInvite => _progress.PendingGhost;

        public AdventClaim ClaimAdvent(int day)
        {
            if (Calendar.StateOf(day) != AdventDayState.Claimable)
                return null;

            var reward = Calendar.RewardOf(day);
            _progress.Claim(day);
            var ectoplasm = 0;
            if (reward != null)
            {
                ectoplasm = _granter.Grant(reward.ToBundle());
                _progress.AddLures(reward.LureId, reward.LureCount);
                _progress.Unlock(reward.SkinId);
                if (!string.IsNullOrEmpty(reward.GhostId))
                    _progress.Invite(reward.GhostId);
            }

            var streak = Calendar.Streak;
            var star = streak >= Calendar.StreakForStar && _progress.EarnStar();
            if (star)
                _progress.Invite(_config.StarGhostId);
            Save();
            var claim = new AdventClaim(day, reward, ectoplasm, streak, star);
            AdventClaimed?.Invoke(claim);
            return claim;
        }

        public int LureCount(string lureId)
        {
            return _progress.LureCount(lureId);
        }

        public int PriceOf(HolidayLure lure)
        {
            return _event.LurePrice(lure);
        }

        public HolidayPurchase BuyLure(HolidayLure lure)
        {
            if (!IsRunning)
                return HolidayPurchase.EventOver;
            if (!Spend(PriceOf(lure)))
                return HolidayPurchase.NotEnoughEctoplasm;

            _progress.AddLures(lure.Id, 1);
            Save();
            return HolidayPurchase.Bought;
        }

        // One lure a day for a rewarded ad.
        public bool CanTakeAdLure => IsRunning && _progress.AdLureDay != _event.Day;

        public void GrantAdLure(HolidayLure lure)
        {
            if (!CanTakeAdLure || lure == null)
                return;

            _progress.MarkAdLure(_event.Day);
            _progress.AddLures(lure.Id, 1);
            Save();
        }

        // Spends one lure set down in the room.
        public bool PlaceLure(string lureId)
        {
            if (!IsRunning || !_progress.TakeLure(lureId))
                return false;

            Save();
            LurePlaced?.Invoke(lureId);
            return true;
        }

        public HolidayLure FindLure(string lureId)
        {
            foreach (var lure in _config.Lures)
            {
                if (lure.Id == lureId)
                    return lure;
            }

            return null;
        }

        // A catch beside a gift lure unwraps it: mostly ectoplasm, sometimes another lure.
        public GiftReward OpenGift()
        {
            _progress.OpenGift();
            GiftReward gift;
            var lure = PickGiftLure();
            if (lure != null && _random.Range(0f, 100f) < _config.GiftLurePercent)
            {
                _progress.AddLures(lure.Id, 1);
                gift = new GiftReward(0, lure.Id);
            }
            else
            {
                _player.AddEctoplasm(_config.GiftEctoplasm);
                _playerRepository.Save(_player);
                gift = new GiftReward(_config.GiftEctoplasm, string.Empty);
            }

            Save();
            return gift;
        }

        public bool Owns(HolidaySkin skin)
        {
            return skin != null && (skin.Price == 0 && IsRunning || _progress.Owns(skin.Id));
        }

        public int PriceOf(HolidaySkin skin)
        {
            return _event.SkinPrice(skin);
        }

        public HolidayPurchase BuySkin(HolidaySkin skin)
        {
            if (_progress.Owns(skin.Id))
                return HolidayPurchase.AlreadyOwned;
            if (!IsRunning)
                return HolidayPurchase.EventOver;
            if (!Spend(PriceOf(skin)))
                return HolidayPurchase.NotEnoughEctoplasm;

            _progress.Unlock(skin.Id);
            _progress.Wear(skin.Slot, skin.Id);
            Save();
            return HolidayPurchase.Bought;
        }

        public bool IsWorn(HolidaySkin skin)
        {
            return skin != null && _progress.WornIn(skin.Slot) == skin.Id;
        }

        // Wears an owned skin, or takes it off again when it is already worn; one per slot.
        public void Toggle(HolidaySkin skin)
        {
            if (!Owns(skin))
                return;

            _progress.Wear(skin.Slot, IsWorn(skin) ? string.Empty : skin.Id);
            Save();
        }

        // The skin worn in the slot, or null. A free filter is only worn while the event runs.
        public HolidaySkin WornIn(HolidaySkinSlot slot)
        {
            var id = _progress.WornIn(slot);
            if (string.IsNullOrEmpty(id))
                return null;

            foreach (var skin in _config.Skins)
            {
                if (skin.Id == id && Owns(skin))
                    return skin;
            }

            return null;
        }

        // The paid «Holiday bundle» (IapGrant): every HUD skin, ectoplasm and lures. Once per player.
        public void GrantBundle()
        {
            if (_progress.OwnsBundle)
                return;

            _progress.MarkBundleOwned();
            foreach (var skin in _config.Skins)
            {
                if (skin.Slot == HolidaySkinSlot.Hud)
                    _progress.Unlock(skin.Id);
            }

            foreach (var lure in _config.Lures)
                _progress.AddLures(lure.Id, _config.BundleLuresEach);

            _player.AddEctoplasm(_config.BundleEctoplasm);
            _playerRepository.Save(_player);
            Save();
        }

        private HolidayLure PickGiftLure()
        {
            var lures = _config.Lures;
            if (lures == null || lures.Length == 0)
                return null;

            return lures[_random.Range(0, lures.Length)];
        }

        private bool Spend(int price)
        {
            if (price <= 0)
                return true;
            if (!_player.TrySpend(price))
                return false;

            _playerRepository.Save(_player);
            return true;
        }

        private void Save()
        {
            _repository.Save(_progress);
            Changed?.Invoke();
        }

        private void OnRemoteApplied()
        {
            Changed?.Invoke();
        }
    }
}
