using System;
using Hauntscope.Core.Services;
using Hauntscope.Gameplay.Iap;
using VContainer.Unity;

namespace Hauntscope.UI.Menu
{
    // A buy button never just shakes: what stopped the purchase is said in words, wherever the button was. A player
    // who cancelled the store's window chose that, so it says nothing.
    public sealed class IapNoticePresenter : IStartable, IDisposable
    {
        private const string StoreKey = "iap.notice.store";
        private const string FailedKey = "iap.notice.failed";
        private const string PendingKey = "iap.notice.pending";
        private const string ConnectingKey = "iap.notice.connecting";
        private const string UpdatePlayKey = "iap.notice.update_play";

        private readonly IapNoticeView _view;
        private readonly IapCheckout _checkout;
        private readonly ILocalizationService _localization;
        private readonly PaidStore _paid;

        public IapNoticePresenter(IapNoticeView view, IapCheckout checkout, ILocalizationService localization, PaidStore paid)
        {
            _view = view;
            _checkout = checkout;
            _localization = localization;
            _paid = paid;
        }

        public void Start()
        {
            _view.Hide();
            _checkout.Finished += OnFinished;
            _paid.Connecting += OnConnecting;
        }

        public void Dispose()
        {
            _checkout.Finished -= OnFinished;
            _paid.Connecting -= OnConnecting;
        }

        // The tap is not refused: the purchase waits for the store and opens by itself.
        private void OnConnecting()
        {
            _view.Show(_localization.Get(LocalizationTable.Ui, ConnectingKey));
        }

        private void OnFinished(IapPurchaseStatus status)
        {
            if (status == IapPurchaseStatus.Purchased || status == IapPurchaseStatus.Cancelled)
                _view.Hide();
            var key = status == IapPurchaseStatus.Unavailable && _paid.IsBillingUnavailable ? UpdatePlayKey : KeyOf(status);
            if (key != null)
                _view.Show(_localization.Get(LocalizationTable.Ui, key));
        }

        private static string KeyOf(IapPurchaseStatus status)
        {
            switch (status)
            {
                case IapPurchaseStatus.Unavailable:
                    return StoreKey;
                case IapPurchaseStatus.Failed:
                    return FailedKey;
                case IapPurchaseStatus.Pending:
                    return PendingKey;
                default:
                    return null;
            }
        }
    }
}
