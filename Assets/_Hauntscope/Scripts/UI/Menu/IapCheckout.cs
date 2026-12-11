using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Hauntscope.Core.Services;
using Hauntscope.Gameplay.Analytics;
using Hauntscope.Gameplay.Feedback;
using Hauntscope.Gameplay.Iap;

namespace Hauntscope.UI.Menu
{
    // What every "buy for money" button in the menu shares: the price text, one purchase at a time and the sounds.
    public sealed class IapCheckout
    {
        private const string PriceUnknownKey = "iap.price_unknown";
        private const string StoreUnavailableKey = "iap.store_unavailable";
        private const string TimerKey = "iap.offer.ends";

        private readonly PaidStore _paid;
        private readonly ILocalizationService _localization;
        private readonly UiFeedback _ui;
        private readonly IAnalyticsService _analytics;
        private bool _busy;

        public IapCheckout(PaidStore paid, ILocalizationService localization, UiFeedback ui, IAnalyticsService analytics)
        {
            _paid = paid;
            _localization = localization;
            _ui = ui;
            _analytics = analytics;
        }

        // How a purchase ended, for whatever shows the reason.
        public event Action<IapPurchaseStatus> Finished;

        public bool IsAvailable(IapProductData product)
        {
            return _paid.PriceOf(product).Length > 0;
        }

        // Before the store answers there is no honest price to show, only a dash; a store that is not there says so,
        // and the button comes alive by itself once the store reconnects.
        public string PriceOf(IapProductData product)
        {
            var price = _paid.PriceOf(product);
            if (price.Length > 0)
                return price;

            return _localization.Get(LocalizationTable.Ui, _paid.IsReady ? PriceUnknownKey : StoreUnavailableKey);
        }

        public string TimeLeft(TimeSpan left)
        {
            var clock = $"{(int)left.TotalHours:00}:{left.Minutes:00}:{left.Seconds:00}";
            return _localization.Get(LocalizationTable.Ui, TimerKey, clock);
        }

        // Null while another purchase is still with the store; a cancelled or pending one is neither a win nor an error.
        public async UniTask<IapPurchaseStatus?> BuyAsync(IapProductData product, CancellationToken cancellationToken)
        {
            if (_busy)
                return null;

            _busy = true;
            try
            {
                _ui.PlayClick();
                _analytics.Log(AnalyticsNames.PurchaseStart, AnalyticsParameter.Of(AnalyticsNames.ProductId, product.ProductId));
                var status = await _paid.BuyAsync(product, cancellationToken);
                if (status == IapPurchaseStatus.Pending)
                    _analytics.Log(AnalyticsNames.PurchasePending, AnalyticsParameter.Of(AnalyticsNames.ProductId, product.ProductId));
                if (status == IapPurchaseStatus.Purchased)
                    _ui.PlayPurchase();
                else if (status == IapPurchaseStatus.Failed || status == IapPurchaseStatus.Unavailable)
                    _ui.PlayDenied();
                _analytics.Log(AnalyticsNames.IapCheckout, AnalyticsParameter.Of(AnalyticsNames.Product, product.ProductId),
                    AnalyticsParameter.Of(AnalyticsNames.Result, AnalyticsNames.Of(status)));
                Finished?.Invoke(status);
                return status;
            }
            finally
            {
                _busy = false;
            }
        }
    }
}
