using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Hauntscope.Core.Services;
using Hauntscope.Gameplay.Ads;
using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.Feedback;
using Hauntscope.Gameplay.Holiday;
using Hauntscope.Gameplay.Hunt;
using Hauntscope.Gameplay.Iap;
using VContainer.Unity;

namespace Hauntscope.UI.Menu
{
    // The Holiday Nights screen (GDD 5.45). One shelf, top to bottom: the paid bundle (only once the store knows it), the
    // lures with their price in ectoplasm, a free lure a day for a rewarded ad, the free camera filters and the HUD skins.
    public sealed class HolidayPresenter : IStartable, IDisposable
    {
        private const string DaysKey = "holiday.days";
        private const string LastDayKey = "holiday.last_day";
        private const string OverKey = "holiday.over";
        private const string GoalKey = "holiday.goal";
        private const string HostWaitingKey = "holiday.host.waiting";
        private const string HostCalledKey = "holiday.host.called";
        private const string HostTrophyKey = "holiday.host.trophy";
        private const string SlotBundleKey = "holiday.slot.bundle";
        private const string SlotLureKey = "holiday.slot.lure";
        private const string SlotGiftKey = "holiday.slot.daily";
        private const string SlotFilterKey = "holiday.slot.filter";
        private const string SlotHudKey = "holiday.slot.hud";
        private const string BundleStatusKey = "holiday.bundle.status";
        private const string LureBuyKey = "holiday.lure.buy";
        private const string LureOwnedKey = "holiday.lure.owned";
        private const string AdLureNameKey = "holiday.ad_lure.name";
        private const string AdLureWatchKey = "holiday.ad_lure.watch";
        private const string AdLureLoadingKey = "holiday.ad_lure.loading";
        private const string AdLureTomorrowKey = "holiday.ad_lure.tomorrow";
        private const string WearKey = "holiday.state.wear";
        private const string WornKey = "holiday.state.worn";
        private const string BuyKey = "holiday.state.buy";
        private const string LockedKey = "holiday.state.over";
        private const string Source = "event_screen";

        private readonly HolidayView _view;
        private readonly HolidayCollection _collection;
        private readonly MenuNavigation _navigation;
        private readonly ILocalizationService _localization;
        private readonly UiFeedback _ui;
        private readonly IHaptics _haptics;
        private readonly HuntLauncher _launcher;
        private readonly IAdsService _ads;
        private readonly IapCheckout _checkout;
        private readonly IapConfig _iap;
        private readonly PaidStore _paid;
        private readonly List<Action> _actions = new List<Action>();
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        private bool _isWatching;

        public HolidayPresenter(HolidayView view, HolidayCollection collection, MenuNavigation navigation, ILocalizationService localization,
            UiFeedback ui, IHaptics haptics, HuntLauncher launcher, IAdsService ads, IapCheckout checkout, IapConfig iap, PaidStore paid)
        {
            _view = view;
            _collection = collection;
            _navigation = navigation;
            _localization = localization;
            _ui = ui;
            _haptics = haptics;
            _launcher = launcher;
            _ads = ads;
            _checkout = checkout;
            _iap = iap;
            _paid = paid;
        }

        private bool IsShown => _navigation.Current.Value == MenuScreen.Holiday;

        public void Start()
        {
            _navigation.Current.Changed += OnScreenChanged;
            _collection.Changed += Render;
            _localization.Changed += Render;
            _ads.AvailabilityChanged += Render;
            _paid.Changed += Render;
            _view.BackClicked += OnBackClicked;
            _view.EnterClicked += OnEnterClicked;
            _view.AdventClicked += OnAdventClicked;
            _view.RowClicked += OnRowClicked;
            OnScreenChanged(_navigation.Current.Value);
        }

        public void Dispose()
        {
            _navigation.Current.Changed -= OnScreenChanged;
            _collection.Changed -= Render;
            _localization.Changed -= Render;
            _ads.AvailabilityChanged -= Render;
            _paid.Changed -= Render;
            _view.BackClicked -= OnBackClicked;
            _view.EnterClicked -= OnEnterClicked;
            _view.AdventClicked -= OnAdventClicked;
            _view.RowClicked -= OnRowClicked;
            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        private void OnScreenChanged(MenuScreen screen)
        {
            _view.SetVisible(IsShown);
            if (IsShown)
                _collection.Join(Source);
            Render();
        }

        private void OnBackClicked()
        {
            _ui.PlayBack();
            _navigation.Back();
        }

        private void OnEnterClicked()
        {
            if (!_collection.IsRunning)
            {
                _ui.PlayDenied();
                return;
            }

            _ui.PlayClick();
            _collection.Join(Source);
            _launcher.LaunchFestiveAsync(_lifetime.Token).Forget();
        }

        private void OnAdventClicked()
        {
            _ui.PlayClick();
            _navigation.Show(MenuScreen.Advent);
        }

        private void OnRowClicked(int row)
        {
            if (row < _actions.Count)
                _actions[row]?.Invoke();
        }

        private void Render()
        {
            if (!IsShown)
                return;

            var running = _collection.IsRunning;
            var left = _collection.DaysLeft;
            var days = !running ? Ui(OverKey) : left > 0 ? Ui(DaysKey, left) : Ui(LastDayKey);
            var goal = _collection.Goal;
            var caught = Math.Min(_collection.WinterCatches, goal);
            var host = _collection.HasTrophy ? Ui(HostTrophyKey) : _collection.IsHostCalled ? Ui(HostCalledKey) : Ui(HostWaitingKey, goal - caught);
            _view.SetHeader(days, Ui(GoalKey, caught, goal), goal > 0 ? (float)caught / goal : 0f, host, _collection.Calendar.HasClaimable);

            _actions.Clear();
            var row = 0;
            row = RenderBundle(row);
            foreach (var lure in _collection.Lures)
                row = RenderLure(row, lure);
            row = RenderAdLure(row);
            foreach (var skin in _collection.Skins)
                row = RenderSkin(row, skin);

            for (; row < _view.RowCount; row++)
                _view.Row(row).gameObject.SetActive(false);
        }

        private int RenderBundle(int row)
        {
            var bundle = _iap.HolidayBundle;
            if (bundle == null || row >= _view.RowCount || !_collection.IsRunning || _collection.OwnsBundle || _paid.IsOwned(bundle)
                || !_checkout.IsAvailable(bundle))
                return row;

            var view = Show(row);
            view.SetContent(Ui(SlotBundleKey), Store(bundle.NameKey), Ui(BundleStatusKey, _checkout.PriceOf(bundle)), bundle.Icon, SkinRowState.Buyable);
            _actions.Add(() => BuyBundleAsync(bundle, row).Forget());
            return row + 1;
        }

        private int RenderLure(int row, HolidayLure lure)
        {
            if (row >= _view.RowCount)
                return row;

            var view = Show(row);
            var count = _collection.LureCount(lure.Id);
            var price = _collection.PriceOf(lure);
            var status = count > 0 ? Ui(LureOwnedKey, count, price) : Ui(LureBuyKey, price);
            var state = _collection.IsRunning ? SkinRowState.Buyable : SkinRowState.Locked;
            view.SetContent(Ui(SlotLureKey), Ui(lure.NameKey), _collection.IsRunning ? status : Ui(LockedKey), lure.Icon, state);
            _actions.Add(() => BuyLure(lure, row));
            return row + 1;
        }

        private int RenderAdLure(int row)
        {
            if (row >= _view.RowCount || !_collection.IsRunning)
                return row;

            var view = Show(row);
            var canTake = _collection.CanTakeAdLure;
            var status = !canTake ? Ui(AdLureTomorrowKey) : _ads.IsRewardedReady ? Ui(AdLureWatchKey) : Ui(AdLureLoadingKey);
            view.SetContent(Ui(SlotGiftKey), Ui(AdLureNameKey), status, _view.AdIcon, canTake ? SkinRowState.Owned : SkinRowState.Locked);
            _actions.Add(() => WatchForLureAsync(row).Forget());
            return row + 1;
        }

        private int RenderSkin(int row, HolidaySkin skin)
        {
            if (row >= _view.RowCount)
                return row;

            var view = Show(row);
            var slot = Ui(skin.Slot == HolidaySkinSlot.Filter ? SlotFilterKey : SlotHudKey);
            var name = Ui(skin.NameKey);
            if (_collection.IsWorn(skin))
                view.SetContent(slot, name, Ui(WornKey), skin.Icon, SkinRowState.Worn);
            else if (_collection.Owns(skin))
                view.SetContent(slot, name, Ui(WearKey), skin.Icon, SkinRowState.Owned);
            else if (!_collection.IsRunning)
                view.SetContent(slot, name, Ui(LockedKey), skin.Icon, SkinRowState.Locked);
            else
                view.SetContent(slot, name, Ui(BuyKey, _collection.PriceOf(skin)), skin.Icon, SkinRowState.Buyable);

            _actions.Add(() => TapSkin(skin, row));
            return row + 1;
        }

        private SkinRowView Show(int row)
        {
            var view = _view.Row(row);
            view.gameObject.SetActive(true);
            return view;
        }

        private void BuyLure(HolidayLure lure, int row)
        {
            if (_collection.BuyLure(lure) == HolidayPurchase.Bought)
            {
                _ui.PlayPurchase();
                _haptics.Play(HapticStrength.Medium);
                _view.Row(row).PlayBought();
                return;
            }

            _ui.PlayDenied();
            _view.Row(row).PlayDenied();
        }

        private void TapSkin(HolidaySkin skin, int row)
        {
            if (_collection.Owns(skin))
            {
                _ui.PlayClick();
                _collection.Toggle(skin);
                return;
            }

            if (_collection.BuySkin(skin) == HolidayPurchase.Bought)
            {
                _ui.PlayPurchase();
                _haptics.Play(HapticStrength.Medium);
                _view.Row(row).PlayBought();
                return;
            }

            _ui.PlayDenied();
            _view.Row(row).PlayDenied();
        }

        private async UniTaskVoid WatchForLureAsync(int row)
        {
            if (_isWatching || !_collection.CanTakeAdLure || !_ads.IsRewardedReady)
            {
                _ui.PlayDenied();
                _view.Row(row).PlayDenied();
                return;
            }

            _isWatching = true;
            _ui.PlayClick();
            try
            {
                var rewarded = await _ads.ShowRewardedAsync(_lifetime.Token, AdPlacements.HolidayLure);
                if (rewarded)
                {
                    _collection.GrantAdLure(_collection.FindLure(_collection.Lures.Length > 0 ? WelcomeLure() : string.Empty));
                    _haptics.Play(HapticStrength.Medium);
                }
            }
            finally
            {
                _isWatching = false;
                Render();
            }
        }

        private async UniTaskVoid BuyBundleAsync(IapProductData bundle, int row)
        {
            _ui.PlayClick();
            var status = await _checkout.BuyAsync(bundle, _lifetime.Token);
            if (status == IapPurchaseStatus.Purchased)
                _view.Row(row).PlayBought();
            Render();
        }

        // The daily lure is the gift: the one that pays back when a ghost is caught beside it.
        private string WelcomeLure()
        {
            foreach (var lure in _collection.Lures)
            {
                if (lure.IsGift)
                    return lure.Id;
            }

            return _collection.Lures[0].Id;
        }

        private string Ui(string key, params object[] args)
        {
            return _localization.Get(LocalizationTable.Ui, key, args);
        }

        private string Store(string key)
        {
            return _localization.Get(LocalizationTable.Store, key);
        }
    }
}
