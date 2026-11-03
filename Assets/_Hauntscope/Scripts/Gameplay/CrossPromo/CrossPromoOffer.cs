using UnityEngine;

namespace Hauntscope.Gameplay.CrossPromo
{
    // One card ready to show. Line is empty when Remote Config has none for the player's language: then the screen
    // uses LineKey, the build's own text.
    public sealed class CrossPromoOffer
    {
        public CrossPromoOffer(string target, string placement, Sprite icon, string line, string lineKey, string marketUrl, string webUrl)
        {
            Target = target;
            Placement = placement;
            Icon = icon;
            Line = line;
            LineKey = lineKey;
            MarketUrl = marketUrl;
            WebUrl = webUrl;
        }

        public string Target { get; }

        public string Placement { get; }

        public Sprite Icon { get; }

        public string Line { get; }

        public string LineKey { get; }

        public string MarketUrl { get; }

        public string WebUrl { get; }
    }
}
