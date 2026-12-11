using System;
using UnityEngine;

namespace Hauntscope.Gameplay.Holiday
{
    // A festive thing an agent sets on a real floor in AR (GDD 5.45): ghosts are drawn to it, and a gift opens when a
    // ghost is caught beside it. Bought for ectoplasm, a few come from the advent calendar, one a day for a rewarded ad.
    [Serializable]
    public sealed class HolidayLure
    {
        [SerializeField] private string _id;
        [SerializeField] private string _nameKey;
        [SerializeField, Min(0)] private int _price;
        [SerializeField] private bool _isGift;
        [SerializeField] private LureView _prefab;
        [SerializeField] private UnityEngine.Sprite _icon;

        public HolidayLure()
        {
        }

        public HolidayLure(string id, int price, bool isGift = false, string nameKey = "")
        {
            _id = id;
            _price = price;
            _isGift = isGift;
            _nameKey = nameKey;
        }

        public string Id => _id;

        public string NameKey => _nameKey;

        public int Price => _price;

        // A catch within the lure radius unwraps it for a reward (HolidayCollection.OpenGift).
        public bool IsGift => _isGift;

        // The light version of the festive model set down in AR.
        public LureView Prefab => _prefab;

        public UnityEngine.Sprite Icon => _icon;
    }
}
