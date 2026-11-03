using System;
using Hauntscope.Core.Services;
using Hauntscope.Gameplay.CrossPromo;
using Hauntscope.Gameplay.Feedback;
using Hauntscope.Gameplay.Hunt;
using Hauntscope.Gameplay.Shift;
using Hauntscope.UI.Common;
using VContainer.Unity;

namespace Hauntscope.UI.Hunt
{
    // Asks for a card once per result: a doubled reward replaces the result object, and must not count as a second show.
    public sealed class CrossPromoPresenter : IStartable, IDisposable
    {
        private readonly CrossPromoView _view;
        private readonly CrossPromoOffers _offers;
        private readonly HuntSession _session;
        private readonly NightShift _shift;
        private readonly ILocalizationService _localization;
        private readonly UiFeedback _ui;

        private CrossPromoOffer _offer;
        private bool _decided;

        public CrossPromoPresenter(
            CrossPromoView view,
            CrossPromoOffers offers,
            HuntSession session,
            NightShift shift,
            ILocalizationService localization,
            UiFeedback ui)
        {
            _view = view;
            _offers = offers;
            _session = session;
            _shift = shift;
            _localization = localization;
            _ui = ui;
        }

        public void Start()
        {
            _session.Result.Changed += OnResultChanged;
            _view.OpenClicked += OnOpenClicked;
            _view.CloseClicked += OnCloseClicked;
            _view.SetVisible(false);
        }

        public void Dispose()
        {
            _session.Result.Changed -= OnResultChanged;
            _view.OpenClicked -= OnOpenClicked;
            _view.CloseClicked -= OnCloseClicked;
        }

        private void OnResultChanged(HuntResult result)
        {
            if (result == null)
            {
                _decided = false;
                Hide();
                return;
            }

            if (_decided)
                return;

            _decided = true;
            // A night shift is one long game: its results lead straight into the next round.
            if (result.Outcome == HuntOutcome.Captured && _shift.Phase.Value == ShiftPhase.Off)
                Show(_offers.Find(CrossPromoPlacements.Catch));
        }

        private void Show(CrossPromoOffer offer)
        {
            if (offer == null)
                return;

            _offer = offer;
            _view.SetOffer(offer.Icon, string.IsNullOrEmpty(offer.Line) ? _localization.Get(LocalizationTable.Ui, offer.LineKey) : offer.Line);
            _view.SetVisible(true);
            _offers.ReportShown(offer);
        }

        private void Hide()
        {
            _offer = null;
            _view.SetVisible(false);
        }

        private void OnOpenClicked()
        {
            if (_offer == null)
                return;

            _ui.PlayClick();
            var offer = _offer;
            Hide();
            _offers.Open(offer);
        }

        private void OnCloseClicked()
        {
            if (_offer == null)
                return;

            _ui.PlayBack();
            var offer = _offer;
            Hide();
            _offers.ReportDismissed(offer);
        }
    }
}
