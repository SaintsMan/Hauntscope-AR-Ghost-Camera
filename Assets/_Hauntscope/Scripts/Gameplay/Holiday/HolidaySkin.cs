using System;
using UnityEngine;

namespace Hauntscope.Gameplay.Holiday
{
    [Serializable]
    public sealed class HolidaySkin
    {
        [SerializeField] private string _id;
        [SerializeField] private string _nameKey;
        [SerializeField] private HolidaySkinSlot _slot;
        [SerializeField, Min(0)] private int _price;
        [SerializeField] private Color _tint = Color.white;
        [SerializeField] private Sprite _icon;
        [SerializeField] private Sprite _overlay;
        [SerializeField] private HolidayFilterLook _look;

        public HolidaySkin()
        {
        }

        public HolidaySkin(string id, HolidaySkinSlot slot, int price, Color tint, string nameKey = "")
        {
            _id = id;
            _slot = slot;
            _price = price;
            _tint = tint;
            _nameKey = nameKey;
        }

        public string Id => _id;

        public string NameKey => _nameKey;

        public HolidaySkinSlot Slot => _slot;

        // 0 = free for everyone while the event runs.
        public int Price => _price;

        // What a HUD skin paints the EMF LEDs, the reticle and the lens vignette.
        public Color Tint => _tint;

        public Sprite Icon => _icon;

        // What the filter lays over the viewfinder (frost corner, snowflakes, garland), or the HUD skin frame.
        public Sprite Overlay => _overlay;

        public HolidayFilterLook Look => _look;
    }
}
