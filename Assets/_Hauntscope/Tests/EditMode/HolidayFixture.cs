using System;
using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.Engagement;
using Hauntscope.Gameplay.Environment;
using Hauntscope.Gameplay.Ghosts;
using Hauntscope.Gameplay.Holiday;
using Hauntscope.Gameplay.Hunt;
using Hauntscope.Gameplay.Season;
using Hauntscope.Tests.EditMode.Fakes;
using UnityEditor;
using UnityEngine;

namespace Hauntscope.Tests.EditMode
{
    // Holiday Nights as it runs in a test: 15.12–14.01, today is the first day; two lures (a tree and a gift), a free
    // filter and a paid HUD skin; three advent windows that repeat (ectoplasm, a lure, a visitor ghost).
    public sealed class HolidayFixture
    {
        public const string TreeId = "lure_tree";
        public const string GiftId = "lure_gift";
        public const string FrostId = "filter_frost";
        public const string GarlandId = "hud_garland";
        public const int TreePrice = 80;
        public const int GarlandPrice = 400;
        public const int AdventEcto = 50;
        public const string WispId = "xmas_snow_wisp";
        public const string PoltergeistId = "xmas_frost_poltergeist";
        public const string HostId = "xmas_host";
        public const string StarId = "xmas_star";

        public HolidayFixture(int ectoplasm = 0, int goal = 3, int ghostPercent = 35)
        {
            Store = new StoreFixture(ectoplasm);
            Remote = new FakeRemoteValues();
            Clock = new FakeClock { Today = new DateTime(2026, 12, 15) };
            Random = new FakeRandom();
            Lures = new[] { new HolidayLure(TreeId, TreePrice), new HolidayLure(GiftId, TreePrice, isGift: true) };
            Skins = new[]
            {
                new HolidaySkin(FrostId, HolidaySkinSlot.Filter, 0, Color.white),
                new HolidaySkin(GarlandId, HolidaySkinSlot.Hud, GarlandPrice, Color.red)
            };
            Advent = new[]
            {
                new AdventDay(AdventEcto),
                new AdventDay(0, TreeId, 2),
                new AdventDay(0, ghostId: PoltergeistId)
            };
            Config = new HolidayConfig("2026-12-15", "2027-01-14", Lures, Skins, Advent, goal, 7, ghostPercent);
            Event = new HolidayEvent(new RemoteTuning(Remote), Config, Clock, DemoSwitches.Off);
            Repository = new HolidayRepository(Store.Save);
            Progress = Repository.Load();
            Granter = new RewardGranter(Store.Progress, Store.ProgressRepository, Store.Inventory, Store.InventoryRepository, Store.Config);
            Collection = new HolidayCollection(Progress, Repository, Event, Config, Granter, Store.Progress, Store.ProgressRepository, Random, Remote);
            Collection.Start();

            Wisp = Ghost(WispId, HolidayEvent.Season);
            Poltergeist = Ghost(PoltergeistId, HolidayEvent.Season);
            Host = Ghost(HostId, HolidayEvent.Season);
            Star = Ghost(StarId, HolidayEvent.Season);
            Plain = Ghost("wisp", string.Empty);
            Ghosts = new GhostConfig(new[] { Plain, Wisp, Poltergeist, Host, Star }, "wisp", 60f, 30f, 10f);
            Launch = new HuntLaunchOptions();
            Picker = new HolidayGhostPicker(Collection, Event, Config, Ghosts, Random, Launch);
        }

        public StoreFixture Store { get; }

        public FakeRemoteValues Remote { get; }

        public FakeClock Clock { get; }

        public FakeRandom Random { get; }

        public HolidayLure[] Lures { get; }

        public HolidaySkin[] Skins { get; }

        public AdventDay[] Advent { get; }

        public HolidayConfig Config { get; }

        public HolidayEvent Event { get; }

        public HolidayRepository Repository { get; }

        public HolidayProgress Progress { get; }

        public RewardGranter Granter { get; }

        public HolidayCollection Collection { get; }

        public GhostData Wisp { get; }

        public GhostData Poltergeist { get; }

        public GhostData Host { get; }

        public GhostData Star { get; }

        public GhostData Plain { get; }

        public GhostConfig Ghosts { get; }

        public HuntLaunchOptions Launch { get; }

        public HolidayGhostPicker Picker { get; }

        public HolidayLure Tree => Lures[0];

        public HolidayLure Gift => Lures[1];

        public HolidaySkin Frost => Skins[0];

        public HolidaySkin Garland => Skins[1];

        public void GoFestive()
        {
            Launch.Select(HuntEnvironment.Virtual);
            Launch.SelectRoom(VirtualRoomId.FestiveParlor);
        }

        // A second launch of the game: the same save, a fresh collection.
        public HolidayCollection Reload()
        {
            var collection = new HolidayCollection(Repository.Load(), Repository, Event, Config, Granter, Store.Progress, Store.ProgressRepository,
                Random, Remote);
            collection.Start();
            return collection;
        }

        public static GhostData Ghost(string id, string season)
        {
            var ghost = ScriptableObject.CreateInstance<GhostData>();
            var serialized = new SerializedObject(ghost);
            serialized.FindProperty("_id").stringValue = id;
            serialized.FindProperty("_seasonEvent").stringValue = season;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return ghost;
        }
    }
}
