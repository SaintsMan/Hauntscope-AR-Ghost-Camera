using System;
using Hauntscope.Gameplay.Engagement;
using Hauntscope.Gameplay.Holiday;
using VContainer.Unity;

namespace Hauntscope.UI.Menu
{
    // Follows a deep link from a tapped push or reminder once the menu is up (GDD 5.45): "event" opens the Holiday Nights
    // screen, "advent" its calendar. Links to an event that is not running land on the main menu.
    public sealed class DeepLinkPresenter : IStartable, IDisposable
    {
        private const string Source = "deeplink";

        private readonly DeepLinks _links;
        private readonly MenuNavigation _navigation;
        private readonly HolidayCollection _holiday;

        public DeepLinkPresenter(DeepLinks links, MenuNavigation navigation, HolidayCollection holiday)
        {
            _links = links;
            _navigation = navigation;
            _holiday = holiday;
        }

        public void Start()
        {
            _links.Arrived += Follow;
            Follow();
        }

        public void Dispose()
        {
            _links.Arrived -= Follow;
        }

        private void Follow()
        {
            if (!_links.HasPending)
                return;

            var link = _links.Take();
            if (!_holiday.IsRunning)
                return;

            if (link == DeepLinks.Event)
            {
                _holiday.Join(Source);
                _navigation.Show(MenuScreen.Holiday);
            }
            else if (link == DeepLinks.Advent)
            {
                _holiday.Join(Source);
                _navigation.Show(MenuScreen.Advent);
            }
        }
    }
}
