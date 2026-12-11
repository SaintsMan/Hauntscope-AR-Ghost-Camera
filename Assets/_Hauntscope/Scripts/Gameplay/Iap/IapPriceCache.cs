using System;
using System.Collections.Generic;
using Hauntscope.Core.Services;
using UnityEngine;

namespace Hauntscope.Gameplay.Iap
{
    // Prices the store gave last session, shown at once on the next launch while Google Play is still connecting
    // (Pavko 2026-11-22: a reliable store shows a price, never a dash, to a returning player). Replaced as soon as the
    // store answers again.
    public sealed class IapPriceCache
    {
        private const string Key = "iap_prices";
        private const int CurrentVersion = 1;

        private readonly ISaveService _save;
        private readonly Dictionary<string, string> _prices = new Dictionary<string, string>();

        public IapPriceCache(ISaveService save)
        {
            _save = save;
            if (!_save.TryLoad<PriceCacheDto>(Key, out var dto) || dto.Version != CurrentVersion)
                return;

            var count = Math.Min(dto.Ids.Count, dto.Prices.Count);
            for (var i = 0; i < count; i++)
                _prices[dto.Ids[i]] = dto.Prices[i];
        }

        public string PriceOf(string productId)
        {
            return _prices.TryGetValue(productId, out var price) ? price : string.Empty;
        }

        // Called with what the store says now; saved only when something changed.
        public void Remember(IReadOnlyList<IapProductData> products, Func<IapProductData, string> livePrice)
        {
            var changed = false;
            foreach (var product in products)
            {
                var price = livePrice(product);
                if (string.IsNullOrEmpty(price) || PriceOf(product.ProductId) == price)
                    continue;

                _prices[product.ProductId] = price;
                changed = true;
            }

            if (!changed)
                return;

            var save = new PriceCacheDto { Version = CurrentVersion };
            foreach (var pair in _prices)
            {
                save.Ids.Add(pair.Key);
                save.Prices.Add(pair.Value);
            }

            _save.Save(Key, save);
        }

        [Serializable]
        private sealed class PriceCacheDto
        {
            [SerializeField] private int _version;
            [SerializeField] private List<string> _ids = new List<string>();
            [SerializeField] private List<string> _prices = new List<string>();

            public int Version
            {
                get => _version;
                set => _version = value;
            }

            public List<string> Ids => _ids;

            public List<string> Prices => _prices;
        }
    }
}
