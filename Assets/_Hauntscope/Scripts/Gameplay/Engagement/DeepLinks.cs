using System;

namespace Hauntscope.Gameplay.Engagement
{
    // Where a tapped push or reminder asks the game to open (GDD 5.45): "event" for the Holiday Nights screen, "advent"
    // for its calendar. The link waits here until the menu is up to follow it, and is followed once.
    public sealed class DeepLinks
    {
        public const string Event = "event";
        public const string Advent = "advent";

        private string _pending = string.Empty;

        public event Action Arrived;

        public bool HasPending => !string.IsNullOrEmpty(_pending);

        public void Offer(string link)
        {
            if (string.IsNullOrEmpty(link))
                return;

            _pending = link.Trim().ToLowerInvariant();
            Arrived?.Invoke();
        }

        public string Take()
        {
            var link = _pending;
            _pending = string.Empty;
            return link;
        }
    }
}
