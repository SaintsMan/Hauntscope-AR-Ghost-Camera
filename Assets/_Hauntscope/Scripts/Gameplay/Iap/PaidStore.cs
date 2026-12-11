using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Hauntscope.Core.Services;
using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.Store;
using VContainer.Unity;

namespace Hauntscope.Gameplay.Iap
{
    // The game's side of real-money purchases: which products exist, what they cost in the player's currency, and the
    // one place an order turns into ectoplasm, gear or the full version.
    public sealed class PaidStore : IStartable, IDisposable
    {
        private readonly IIapStore _store;
        private readonly IapConfig _config;
        private readonly PurchaseHistory _history;
        private readonly PurchaseHistoryRepository _repository;
        private readonly IapGrant _grant;
        private readonly List<IapProductData> _products = new List<IapProductData>();
        private readonly IapPriceCache _cache;

        public PaidStore(IIapStore store, IapConfig config, PurchaseHistory history, PurchaseHistoryRepository repository, IapGrant grant)
            : this(store, config, history, repository, grant, null)
        {
        }

        public PaidStore(IIapStore store, IapConfig config, PurchaseHistory history, PurchaseHistoryRepository repository, IapGrant grant,
            IapPriceCache cache)
        {
            _cache = cache;
            _store = store;
            _config = config;
            _history = history;
            _repository = repository;
            _grant = grant;
        }

        // Prices arrived or something was bought.
        public event Action Changed;

        public event Action<IapProductData> Delivered;

        public IReadOnlyList<IapProductData> Products => _products;

        public bool IsReady => _store.IsReady;

        // A tap on «buy» found the store still connecting and waits for it (GDD 5.37, Pavko 2026-11-22).
        public event Action Connecting;

        // The last connect failure said Google Play Billing is missing or too old on this device: the player is asked to
        // update Google Play instead of being told to try again.
        public bool IsBillingUnavailable { get; private set; }

        public bool IsPremium => _history.IsPremium;

        public void Start()
        {
            _config.CollectProducts(_products);
            var definitions = new List<IapProduct>(_products.Count);
            foreach (var product in _products)
                definitions.Add(new IapProduct(product.ProductId, product.IsConsumable, product.ReferencePriceUsd));

            _store.Changed += OnChanged;
            _store.ConnectFailed += OnConnectFailed;
            _history.Changed += OnChanged;
            _store.Initialize(definitions, Deliver);
        }

        public void Dispose()
        {
            _store.Changed -= OnChanged;
            _store.ConnectFailed -= OnConnectFailed;
            _history.Changed -= OnChanged;
        }

        // The store price, or the one from last session while the store is still connecting.
        public string PriceOf(IapProductData product)
        {
            var live = _store.PriceOf(product.ProductId);
            if (live.Length > 0 || _store.IsReady || _cache == null)
                return live;

            return _cache.PriceOf(product.ProductId);
        }

        public bool IsOwned(IapProductData product)
        {
            return !product.IsConsumable && _history.Owns(product.ProductId);
        }

        // The product that sells this laser for money; null for a laser bought with ectoplasm.
        public IapProductData FindByLaser(LaserData laser)
        {
            foreach (var product in _products)
            {
                if (product.ExclusiveLaser == laser)
                    return product;
            }

            return null;
        }

        public UniTask<IapPurchaseStatus> BuyAsync(IapProductData product, CancellationToken cancellationToken)
        {
            if (IsOwned(product))
                return UniTask.FromResult(IapPurchaseStatus.Purchased);

            return _store.IsReady ? _store.PurchaseAsync(product.ProductId, cancellationToken) : BuyWhenReadyAsync(product, cancellationToken);
        }

        // A tap before the store is ready is not refused: it waits a few seconds and opens the payment by itself.
        private async UniTask<IapPurchaseStatus> BuyWhenReadyAsync(IapProductData product, CancellationToken cancellationToken)
        {
            Connecting?.Invoke();
            var timeout = TimeSpan.FromSeconds(_config.BuyWaitSeconds);
            await UniTask.WaitUntil(() => _store.IsReady, cancellationToken: cancellationToken).TimeoutWithoutException(timeout);
            if (cancellationToken.IsCancellationRequested)
                return IapPurchaseStatus.Cancelled;

            // Still not ready: the store refuses with StoreNotReady, which the notice and purchase_failed both explain.
            return await _store.PurchaseAsync(product.ProductId, cancellationToken);
        }

        private void OnConnectFailed(string reason)
        {
            IsBillingUnavailable = reason != null && reason.IndexOf("BillingUnavailable", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private bool Deliver(IapOrder order)
        {
            var product = Find(order.ProductId);
            if (product == null)
                return false;
            if (_history.WasDelivered(order.TransactionId) || IsOwned(product))
                return true;

            product.Grant(_grant);
            _history.RecordDelivery(product.ProductId, !product.IsConsumable, order.TransactionId);
            _repository.Save(_history);
            Delivered?.Invoke(product);
            return true;
        }

        private IapProductData Find(string productId)
        {
            foreach (var product in _products)
            {
                if (product.ProductId == productId)
                    return product;
            }

            return null;
        }

        private void OnChanged()
        {
            if (_store.IsReady)
            {
                IsBillingUnavailable = false;
                _cache?.Remember(_products, product => _store.PriceOf(product.ProductId));
            }

            Changed?.Invoke();
        }
    }
}
