using System;
using Hauntscope.Gameplay.Holiday;
using UnityEngine;

namespace Hauntscope.Gameplay.Config
{
    // The winter event «Holiday Nights» (GDD 5.45): when it runs, how often its ghosts come, the goal that calls the host
    // of the parlor, the advent calendar, lures and skins. The event runs on these defaults even if the console is never
    // touched; Remote Config (RemoteKeys.Xmas*) can move the dates, switch it off or retune it without a new build.
    [Serializable]
    public sealed class HolidayConfig
    {
        [SerializeField] private bool _enabled = true;
        [SerializeField] private string _startDate = "2026-12-15";
        [SerializeField] private string _endDate = "2027-01-14";
        [SerializeField, Range(0, 100)] private int _ghostPercent = 35;
        [SerializeField, Min(1)] private int _ghostFromHunt = 2;
        [SerializeField, Min(1)] private int _goal = 12;
        [SerializeField] private string _hostGhostId = "xmas_host";
        [SerializeField] private string _starGhostId = "xmas_star";
        [SerializeField, Min(2)] private int _streakForStar = 7;
        [SerializeField, Min(0)] private int _welcomeLures = 2;
        [SerializeField] private string _welcomeLureId = "lure_gift";
        [SerializeField, Min(0)] private int _giftEctoplasm = 60;
        [SerializeField, Range(0, 100)] private int _giftLurePercent = 25;
        [SerializeField, Min(0)] private int _captureEctoplasmBonus = 25;
        [SerializeField, Min(0.5f)] private float _lureRadius = 1.6f;
        [SerializeField, Min(0)] private int _maxLuresPerHunt = 2;
        [SerializeField, Min(0.3f)] private float _lurePlaceDistance = 1.4f;
        [SerializeField] private string _bundleProductId = "holiday_bundle";
        [SerializeField, Min(0)] private int _bundleEctoplasm = 1500;
        [SerializeField, Min(0)] private int _bundleLuresEach = 3;
        [SerializeField] private HolidayLure[] _lures = Array.Empty<HolidayLure>();
        [SerializeField] private HolidaySkin[] _skins = Array.Empty<HolidaySkin>();
        [SerializeField] private AdventDay[] _advent = Array.Empty<AdventDay>();

        public HolidayConfig()
        {
        }

        public HolidayConfig(string startDate, string endDate, HolidayLure[] lures, HolidaySkin[] skins, AdventDay[] advent, int goal = 12,
            int streakForStar = 7, int ghostPercent = 35)
        {
            _startDate = startDate;
            _endDate = endDate;
            _lures = lures;
            _skins = skins;
            _advent = advent;
            _goal = goal;
            _streakForStar = streakForStar;
            _ghostPercent = ghostPercent;
        }

        public bool Enabled => _enabled;

        // yyyy-MM-dd, both days inclusive.
        public string StartDate => _startDate;

        public string EndDate => _endDate;

        // Chance, in percent, that an ordinary hunt (AR or the studio) is against a winter ghost while the event runs.
        public int GhostPercent => _ghostPercent;

        public int GhostFromHunt => _ghostFromHunt;

        // Winter catches that call the host of the parlor (GDD 5.45).
        public int Goal => _goal;

        public string HostGhostId => _hostGhostId;

        // The ghost a 7-day advent streak brings.
        public string StarGhostId => _starGhostId;

        public int StreakForStar => _streakForStar;

        // Lures every agent finds in the kit when joining the event, so the first AR hunt can try one.
        public int WelcomeLures => _welcomeLures;

        public string WelcomeLureId => _welcomeLureId;

        // A gift lure opened by a catch beside it pays this, or (by GiftLurePercent) a lure instead.
        public int GiftEctoplasm => _giftEctoplasm;

        public int GiftLurePercent => _giftLurePercent;

        // Paid on top of the ordinary capture reward for a winter ghost; the result card can double it for a rewarded ad.
        public int CaptureEctoplasmBonus => _captureEctoplasmBonus;

        // How close to a lure (meters) a ghost is drawn and a catch counts as "by the gift".
        public float LureRadius => _lureRadius;

        public int MaxLuresPerHunt => _maxLuresPerHunt;

        // Lures are set on the floor this far ahead of the camera.
        public float LurePlaceDistance => _lurePlaceDistance;

        // The paid «Holiday bundle»; the menu only offers it when the store knows the product.
        public string BundleProductId => _bundleProductId;

        // What the bundle holds besides every HUD skin: ectoplasm and this many of each lure.
        public int BundleEctoplasm => _bundleEctoplasm;

        public int BundleLuresEach => _bundleLuresEach;

        public HolidayLure[] Lures => _lures;

        public HolidaySkin[] Skins => _skins;

        // One entry per event day (day 1 = StartDate); a calendar longer than the list repeats it.
        public AdventDay[] Advent => _advent;
    }
}
