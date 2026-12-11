using System;
using Hauntscope.Core.Services;
using Hauntscope.Gameplay.Feedback;
using Hauntscope.Gameplay.Holiday;
using VContainer.Unity;

namespace Hauntscope.UI.Menu
{
    // Shows the Holiday Nights card while the event runs (GDD 5.45). Tapping it joins the event and opens its screen.
    public sealed class HolidayBannerPresenter : IStartable, IDisposable
    {
        private const string TitleKey = "holiday.banner.title";
        private const string DaysKey = "holiday.banner.days";
        private const string LastDayKey = "holiday.banner.last_day";
        private const string ProgressKey = "holiday.banner.progress";
        private const string TrophyKey = "holiday.banner.trophy";
        private const string Source = "menu_card";

        private readonly HolidayBannerView _view;
        private readonly HolidayCollection _collection;
        private readonly MenuNavigation _navigation;
        private readonly ILocalizationService _localization;
        private readonly UiFeedback _ui;

        public HolidayBannerPresenter(HolidayBannerView view, HolidayCollection collection, MenuNavigation navigation,
            ILocalizationService localization, UiFeedback ui)
        {
            _view = view;
            _collection = collection;
            _navigation = navigation;
            _localization = localization;
            _ui = ui;
        }

        public void Start()
        {
            _collection.Changed += Render;
            _localization.Changed += Render;
            _view.Clicked += OnClicked;
            Render();
        }

        public void Dispose()
        {
            _collection.Changed -= Render;
            _localization.Changed -= Render;
            _view.Clicked -= OnClicked;
        }

        private void OnClicked()
        {
            _ui.PlayClick();
            _collection.Join(Source);
            _navigation.Show(MenuScreen.Holiday);
        }

        private void Render()
        {
            _view.SetVisible(_collection.IsRunning);
            if (!_collection.IsRunning)
                return;

            var left = _collection.DaysLeft;
            var days = left > 0 ? Ui(DaysKey, left) : Ui(LastDayKey);
            var progress = _collection.HasTrophy ? Ui(TrophyKey) : Ui(ProgressKey, Math.Min(_collection.WinterCatches, _collection.Goal), _collection.Goal);
            _view.SetContent(Ui(TitleKey), days, progress, _collection.Calendar.HasClaimable);
        }

        private string Ui(string key, params object[] args)
        {
            return _localization.Get(LocalizationTable.Ui, key, args);
        }
    }
}
