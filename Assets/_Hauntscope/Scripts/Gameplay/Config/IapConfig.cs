using System;
using System.Collections.Generic;
using Hauntscope.Gameplay.Iap;
using UnityEngine;

namespace Hauntscope.Gameplay.Config
{
    // Paid products and the moments the game offers them (GDD 5.37).
    [Serializable]
    public sealed class IapConfig
    {
        [SerializeField] private FullVersionData _fullVersion;
        [SerializeField] private SupplyBundleData _starterPack;
        [SerializeField] private EctoplasmPackData[] _ectoplasmPacks = Array.Empty<EctoplasmPackData>();
        [SerializeField] private IapProductData[] _supplies = Array.Empty<IapProductData>();
        [SerializeField] private bool _offersEnabled = true;
        [SerializeField, Min(0)] private int _starterOfferAfterHunts = 2;
        [SerializeField, Min(1f)] private float _starterOfferHours = 48f;
        [SerializeField, Min(0)] private int _starterOfferFallbackHunts = 2;
        [SerializeField] private bool _starterOfferOnCatch = true;
        [SerializeField] private SupplyBundleData _kitOffer;
        [SerializeField] private HolidayBundleData _holidayBundle;
        [SerializeField] private float[] _storeRetrySchedule = { 5f, 30f, 120f, 300f };
        [SerializeField, Min(1f)] private float _buyWaitSeconds = 10f;
        [SerializeField, Min(1)] private int _kitOfferEveryDays = 2;
        [SerializeField, Min(0)] private int _premiumOfferAfterHunts = 6;
        [SerializeField, Min(1)] private int _premiumOfferEveryDays = 3;
        [SerializeField, Min(0)] private int _premiumOfferAtCaptures = 3;
        [SerializeField, Min(0f)] private float _topUpDelay = 0.45f;
        [SerializeField, Min(1f)] private float _storeRetryDelay = 15f;
        [SerializeField, Min(0)] private int _storeRetries = 5;

        public IapConfig()
        {
        }

        public IapConfig(FullVersionData fullVersion, SupplyBundleData starterPack, EctoplasmPackData[] ectoplasmPacks,
            IapProductData[] supplies, int starterOfferAfterHunts = 2, float starterOfferHours = 48f,
            int premiumOfferAfterHunts = 6, int premiumOfferEveryDays = 3, SupplyBundleData kitOffer = null,
            int starterOfferFallbackHunts = 2, int kitOfferEveryDays = 2, int premiumOfferAtCaptures = 3)
        {
            _premiumOfferAtCaptures = premiumOfferAtCaptures;
            _kitOffer = kitOffer;
            _starterOfferFallbackHunts = starterOfferFallbackHunts;
            _kitOfferEveryDays = kitOfferEveryDays;
            _fullVersion = fullVersion;
            _starterPack = starterPack;
            _ectoplasmPacks = ectoplasmPacks;
            _supplies = supplies;
            _starterOfferAfterHunts = starterOfferAfterHunts;
            _starterOfferHours = starterOfferHours;
            _premiumOfferAfterHunts = premiumOfferAfterHunts;
            _premiumOfferEveryDays = premiumOfferEveryDays;
        }

        public FullVersionData FullVersion => _fullVersion;
        public SupplyBundleData StarterPack => _starterPack;
        public IReadOnlyList<EctoplasmPackData> EctoplasmPacks => _ectoplasmPacks;
        // Everything else sold for money: the field kit, the lasers.
        public IReadOnlyList<IapProductData> Supplies => _supplies;
        // The rookie kit opens after this many hunts, once the player knows what gear is for.
        // Whether the menu pitches paid offers by itself at all; the store always sells.
        public bool OffersEnabled => _offersEnabled;

        public int StarterOfferAfterHunts => _starterOfferAfterHunts;
        public float StarterOfferHours => _starterOfferHours;
        // A player who catches every ghost still hears about the kit this many hunts later.
        public int StarterOfferFallbackHunts => _starterOfferFallbackHunts;

        // A catch from the qualifying hunt on is a moment for the kit too, not only a ghost that got away.
        public bool StarterOfferOnCatch => _starterOfferOnCatch;
        // Pitched after a ghost escaped while no spare battery was left.
        public SupplyBundleData KitOffer => _kitOffer;

        // The «Holiday bundle» of Holiday Nights (GDD 5.45): sold only on the event screen, and only once the store knows it.
        public HolidayBundleData HolidayBundle => _holidayBundle;
        public int KitOfferEveryDays => _kitOfferEveryDays;
        public int PremiumOfferAfterHunts => _premiumOfferAfterHunts;
        public int PremiumOfferEveryDays => _premiumOfferEveryDays;

        // The catch that brings the full version's pitch (0 = only after ad breaks).
        public int PremiumOfferAtCaptures => _premiumOfferAtCaptures;
        // A purchase refused for lack of ectoplasm turns the shop to the ectoplasm packs after this pause.
        public float TopUpDelay => _topUpDelay;

        // Seconds before the store connection or the product list is tried again, doubled with each attempt.
        public float StoreRetryDelay => _storeRetryDelay;

        // The pause before the n-th (1-based) reconnect: the schedule grows and then holds its last step.
        public float StoreRetryDelayFor(int attempt)
        {
            if (_storeRetrySchedule == null || _storeRetrySchedule.Length == 0)
                return _storeRetryDelay;

            var index = attempt < 1 ? 0 : attempt - 1;
            return _storeRetrySchedule[index < _storeRetrySchedule.Length ? index : _storeRetrySchedule.Length - 1];
        }

        // How long a tap on «buy» waits for a store that is still connecting before it says so.
        public float BuyWaitSeconds => _buyWaitSeconds;

        // Timed retries per run; coming back to the game always tries once more.
        public int StoreRetries => _storeRetries;

        public void CollectProducts(List<IapProductData> result)
        {
            Add(result, _fullVersion);
            Add(result, _starterPack);
            foreach (var pack in _ectoplasmPacks)
                Add(result, pack);
            foreach (var product in _supplies)
                Add(result, product);
            Add(result, _holidayBundle);
        }

        private static void Add(List<IapProductData> result, IapProductData product)
        {
            if (product != null)
                result.Add(product);
        }
    }
}
