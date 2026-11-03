namespace Hauntscope.Gameplay.CrossPromo
{
    // The same tags go on the link itself and into Play's referrer, so the install is counted by the store listing's
    // report and by the Install Referrer of the advertised game.
    public static class CrossPromoLink
    {
        private const string MarketPrefix = "market://details?id=";
        private const string WebPrefix = "https://play.google.com/store/apps/details?id=";
        private const string Medium = "crosspromo";

        public static string Market(string package, string source, string placement)
        {
            return MarketPrefix + package + Query(source, placement);
        }

        public static string Web(string package, string source, string placement)
        {
            return WebPrefix + package + Query(source, placement);
        }

        private static string Query(string source, string placement)
        {
            var tags = $"utm_source={source}&utm_medium={Medium}&utm_campaign={placement}";
            return "&" + tags + "&referrer=" + System.Uri.EscapeDataString(tags);
        }
    }
}
