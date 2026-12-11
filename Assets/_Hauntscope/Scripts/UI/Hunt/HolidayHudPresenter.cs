using System;
using Hauntscope.Gameplay.Holiday;
using VContainer.Unity;

namespace Hauntscope.UI.Hunt
{
    // Puts the worn Holiday Nights filter and HUD skin on the viewfinder (GDD 5.45). Post-start, so a HUD skin paints the
    // EMF LEDs after anything the plain HUD set up.
    public sealed class HolidayHudPresenter : IPostStartable, IDisposable
    {
        private readonly HolidayHudView _view;
        private readonly HuntHudView _hud;
        private readonly HolidayCollection _collection;

        public HolidayHudPresenter(HolidayHudView view, HuntHudView hud, HolidayCollection collection)
        {
            _view = view;
            _hud = hud;
            _collection = collection;
        }

        public void PostStart()
        {
            _collection.Changed += Render;
            Render();
        }

        public void Dispose()
        {
            _collection.Changed -= Render;
        }

        private void Render()
        {
            var filter = _collection.WornIn(HolidaySkinSlot.Filter);
            var look = filter != null ? filter.Look : HolidayFilterLook.None;
            _view.SetFilter(look == HolidayFilterLook.Frost ? filter.Overlay : null,
                look == HolidayFilterLook.Snow && filter.Overlay != null ? filter.Overlay.texture : null,
                look == HolidayFilterLook.Frame);

            var skin = _collection.WornIn(HolidaySkinSlot.Hud);
            _view.SetSkin(skin?.Overlay, skin != null ? skin.Tint : UnityEngine.Color.white, skin != null);
            if (skin != null)
                _hud.SetEmfTint(skin.Tint);
        }
    }
}
