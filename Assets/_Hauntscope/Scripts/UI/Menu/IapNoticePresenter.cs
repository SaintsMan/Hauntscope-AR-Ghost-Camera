using System;
using Hauntscope.Core.Services;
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

        private readonly IapNoticeView _view;
        private readonly IapCheckout _checkout;
        private readonly ILocalizationService _localization;

        public IapNoticePresenter(IapNoticeView view, IapCheckout checkout, ILocalizationService localization)
        {
            _view = view;
            _checkout = checkout;
            _localization = localization;
        }

        public void Start()
        {
            _view.Hide();
            _checkout.Finished += OnFinished;
        }

        public void Dispose()
        {
            _checkout.Finished -= OnFinished;
        }

        private void OnFinished(IapPurchaseStatus status)
        {
            var key = KeyOf(status);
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
