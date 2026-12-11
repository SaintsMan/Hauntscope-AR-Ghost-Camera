using System;
using System.Collections.Generic;
using Hauntscope.Core.Services;
using Hauntscope.Gameplay.Feedback;
using Hauntscope.Gameplay.Holiday;
using Hauntscope.Gameplay.Hunt;
using Hauntscope.Gameplay.Environment;
using VContainer.Unity;

namespace Hauntscope.UI.Hunt
{
    // Sets Holiday Nights lures down in an AR hunt (GDD 5.45). Shown only in AR while the event runs and the agent owns a
    // lure; the tray lists the kinds owned, and each tap spends one and stands it on the floor ahead of the camera.
    public sealed class LureHudPresenter : IStartable, IDisposable
    {
        private readonly LureHudView _view;
        private readonly LureField _field;
        private readonly HolidayCollection _collection;
        private readonly HuntLaunchOptions _launch;
        private readonly HuntSession _session;
        private readonly UiFeedback _ui;
        private readonly IHaptics _haptics;
        private readonly List<HolidayLure> _shown = new List<HolidayLure>();

        public LureHudPresenter(LureHudView view, LureField field, HolidayCollection collection, HuntLaunchOptions launch, HuntSession session,
            UiFeedback ui, IHaptics haptics)
        {
            _view = view;
            _field = field;
            _collection = collection;
            _launch = launch;
            _session = session;
            _ui = ui;
            _haptics = haptics;
        }

        private bool IsAvailable => _launch.Environment == HuntEnvironment.Ar && _collection.IsRunning;

        public void Start()
        {
            _view.Clicked += OnClicked;
            _view.OptionClicked += OnOptionClicked;
            _collection.Changed += Render;
            _field.Changed += Render;
            _session.Result.Changed += OnResult;
            _view.SetTrayOpen(false);
            Render();
        }

        public void Dispose()
        {
            _view.Clicked -= OnClicked;
            _view.OptionClicked -= OnOptionClicked;
            _collection.Changed -= Render;
            _field.Changed -= Render;
            _session.Result.Changed -= OnResult;
        }

        private void OnResult(HuntResult result)
        {
            _view.SetTrayOpen(false);
            Render();
        }

        private void OnClicked()
        {
            if (!_field.CanPlace)
            {
                _ui.PlayDenied();
                return;
            }

            _ui.PlayClick();
            _view.SetTrayOpen(!_view.IsTrayOpen);
            Render();
        }

        private void OnOptionClicked(int index)
        {
            if (index >= _shown.Count || !_field.Place(_shown[index].Id))
            {
                _ui.PlayDenied();
                return;
            }

            _ui.PlayPurchase();
            _haptics.Play(HapticStrength.Medium);
            _view.SetTrayOpen(false);
            _view.PlayPlaced();
            Render();
        }

        private void Render()
        {
            var visible = IsAvailable && _session.Result.Value == null && (_collection.TotalLures > 0 || _field.PlacedCount > 0);
            _view.SetVisible(visible);
            if (!visible)
                return;

            _view.SetCount(_collection.TotalLures, _field.CanPlace);
            _shown.Clear();
            foreach (var lure in _collection.Lures)
            {
                if (_collection.LureCount(lure.Id) > 0)
                    _shown.Add(lure);
            }

            for (var i = 0; i < _view.OptionCount; i++)
            {
                var shown = i < _shown.Count;
                _view.SetOption(i, shown ? _shown[i].Icon : null, shown ? _collection.LureCount(_shown[i].Id).ToString() : string.Empty, shown);
            }
        }
    }
}
