using System;
using System.Collections.Generic;
using System.Linq;
using Firebase.Analytics;
using UnityEngine;
using UnityEngine.Purchasing;

namespace SDKDemo
{
    public class IAPService
    {
        public const string Coins500 = "coins_500";
        public const string Coins2500 = "coins_2500";
        public const string RemoveAds = "remove_ads";
        private const string TestStoreName = "fake"; // FakeAppStore is internal

        private static readonly List<ProductDefinition> Products = new()
        {
            new ProductDefinition(Coins500, ProductType.Consumable),
            new ProductDefinition(Coins2500, ProductType.Consumable),
            new ProductDefinition(RemoveAds, ProductType.NonConsumable)
        };

        public event Action StateChanged;
        public event Action<string> PurchaseSucceeded;
        public event Action<string> Message;

        public bool IsReady { get; private set; }
        public bool IsPurchasing { get; private set; }
        public string Status { get; private set; } = "Connecting...";

        private readonly PlayerData _player;
        private readonly AnalyticsService _analytics;
        private StoreController _store;
        private bool _usingTestStore;

        public IAPService(PlayerData player, AnalyticsService analytics)
        {
            _player = player;
            _analytics = analytics;
        }

        public void Initialize()
        {
            Connect(null);
        }

        public string GetPrice(string productId)
        {
            if (!IsReady) return "...";

            var product = _store.GetProductById(productId);
            return product != null && product.availableToPurchase ? product.metadata.localizedPriceString : "N/A";
        }

        public bool CanBuy(string productId)
        {
            if (!IsReady || IsPurchasing) return false;

            var product = _store.GetProductById(productId);
            return product != null && product.availableToPurchase;
        }

        public void Purchase(string productId)
        {
            if (!CanBuy(productId)) return;

            IsPurchasing = true;
            StateChanged?.Invoke();
            _analytics.LogEvent($"iap_click_{productId}", new Parameter("product_id", productId));
            _store.PurchaseProduct(productId);
        }

        public void Restore()
        {
            if (!IsReady)
            {
                Message?.Invoke("Store is not ready");
                return;
            }

            // RestoreTransactions only exists on Google Play / App Store
            if (_usingTestStore)
            {
                _store.FetchPurchases();
                Message?.Invoke("Purchases restored");
                return;
            }

            _store.RestoreTransactions((success, error) =>
            {
                Debug.Log(success ? "[IAP] Restore finished" : $"[IAP] Restore failed: {error}");
                Message?.Invoke(success ? "Purchases restored" : "Restore failed");
            });
        }

        private async void Connect(string storeName)
        {
            try
            {
                _store = UnityIAPServices.StoreController(storeName);
                _usingTestStore = (storeName ?? UnityIAPServices.GetDefaultStore()) == TestStoreName;

                // subscribe before Connect, pending orders can arrive right away
                _store.OnStoreConnected += OnStoreConnected;
                _store.OnStoreDisconnected += OnStoreDisconnected;
                _store.OnProductsFetched += OnProductsFetched;
                _store.OnProductsFetchFailed += OnProductsFetchFailed;
                _store.OnPurchasesFetched += OnPurchasesFetched;
                _store.OnPurchasesFetchFailed += OnPurchasesFetchFailed;
                _store.OnPurchasePending += OnPurchasePending;
                _store.OnPurchaseConfirmed += OnPurchaseConfirmed;
                _store.OnPurchaseFailed += OnPurchaseFailed;
                _store.OnPurchaseDeferred += OnPurchaseDeferred;

                Debug.Log($"[IAP] Connecting to {storeName ?? UnityIAPServices.GetDefaultStore()}");
                await _store.Connect();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                SetStatus("Store unavailable");
            }
        }

        // Play Billing fails while the app is not on Play Console, fall back to Unity's test store
        private void UseTestStore(string reason)
        {
            if (_usingTestStore)
            {
                SetStatus("Store unavailable");
                return;
            }

            Debug.LogWarning($"[IAP] {reason}, switching to Unity test store");
            _store.OnStoreConnected -= OnStoreConnected;
            _store.OnStoreDisconnected -= OnStoreDisconnected;
            _store.OnProductsFetched -= OnProductsFetched;
            _store.OnProductsFetchFailed -= OnProductsFetchFailed;
            _store.OnPurchasesFetched -= OnPurchasesFetched;
            _store.OnPurchasesFetchFailed -= OnPurchasesFetchFailed;
            _store.OnPurchasePending -= OnPurchasePending;
            _store.OnPurchaseConfirmed -= OnPurchaseConfirmed;
            _store.OnPurchaseFailed -= OnPurchaseFailed;
            _store.OnPurchaseDeferred -= OnPurchaseDeferred;

            IsReady = false;
            Connect(TestStoreName);
        }

        private void OnStoreConnected()
        {
            Debug.Log("[IAP] Store connected, fetching products");
            _store.FetchProducts(Products);
        }

        private void OnStoreDisconnected(StoreConnectionFailureDescription failure)
        {
            Debug.LogWarning($"[IAP] Store disconnected: {failure.Message}");
            if (!IsReady)
            {
                UseTestStore($"Store unavailable ({failure.Message})");
                return;
            }

            IsReady = false;
            SetStatus("Disconnected");
        }

        private void OnProductsFetched(List<Product> products)
        {
            if (!products.Any(p => p.availableToPurchase))
            {
                UseTestStore("No products available");
                return;
            }

            IsReady = true;
            SetStatus(_usingTestStore
                ? "Ready · test store, no real charge"
                : $"Ready · {UnityIAPServices.GetDefaultStore()}");
            Debug.Log($"[IAP] Products ready: {string.Join(", ", products.Select(p => $"{p.definition.id}={p.metadata.localizedPriceString}"))}");

            _store.FetchPurchases();
        }

        private void OnProductsFetchFailed(ProductFetchFailed failure)
        {
            Debug.LogWarning($"[IAP] Product fetch failed: {failure.FailureReason}");
            UseTestStore("Product fetch failed");
        }

        private void OnPurchasesFetched(Orders orders)
        {
            if (orders.ConfirmedOrders.Any(order => Contains(order, RemoveAds)) && !_player.AdsRemoved)
            {
                _player.AdsRemoved = true;
                _player.Save();
                Debug.Log("[IAP] remove_ads restored from store");
            }
        }

        private void OnPurchasesFetchFailed(PurchasesFetchFailureDescription failure)
        {
            Debug.LogWarning($"[IAP] Purchases fetch failed: {failure.Message}");
        }

        // grant + save before confirm, a crash in between re-delivers the order
        private void OnPurchasePending(PendingOrder order)
        {
            var transactionId = order.Info.TransactionID;
            var alreadyGranted = !string.IsNullOrEmpty(transactionId) && _player.GrantedTransactions.Contains(transactionId);

            foreach (var item in order.CartOrdered.Items())
            {
                var productId = item.Product.definition.id;
                if (!alreadyGranted)
                {
                    Grant(productId);
                    _analytics.LogEvent($"iap_success_{productId}",
                        new Parameter("product_id", productId),
                        new Parameter("value", (double)item.Product.metadata.localizedPrice),
                        new Parameter("currency", item.Product.metadata.isoCurrencyCode ?? string.Empty),
                        new Parameter("transaction_id", transactionId ?? string.Empty));
                }

                Debug.Log($"[IAP] Purchase pending: {productId}, already granted: {alreadyGranted}");
            }

            if (!alreadyGranted && !string.IsNullOrEmpty(transactionId))
                _player.GrantedTransactions.Add(transactionId);
            _player.Save();

            _store.ConfirmPurchase(order);
        }

        private void OnPurchaseConfirmed(Order order)
        {
            IsPurchasing = false;
            var productId = order.CartOrdered.Items().FirstOrDefault()?.Product.definition.id;

            if (order is FailedOrder failed)
            {
                Debug.LogError($"[IAP] Confirm failed: {failed.FailureReason} {failed.Details}");
                Message?.Invoke("Purchase could not be confirmed");
            }
            else
            {
                Debug.Log($"[IAP] Purchase confirmed: {productId}");
                PurchaseSucceeded?.Invoke(productId);
            }

            StateChanged?.Invoke();
        }

        private void OnPurchaseFailed(FailedOrder order)
        {
            IsPurchasing = false;
            Debug.LogWarning($"[IAP] Purchase failed: {order.FailureReason} {order.Details}");

            var cancelled = order.FailureReason == PurchaseFailureReason.UserCancelled;
            var productId = order.CartOrdered?.Items().FirstOrDefault()?.Product.definition.id ?? "unknown";
            _analytics.LogEvent(cancelled ? $"iap_cancel_{productId}" : $"iap_failed_{productId}",
                new Parameter("product_id", productId),
                new Parameter("reason", order.FailureReason.ToString()));

            Message?.Invoke(cancelled ? "Purchase cancelled" : "Purchase failed");
            StateChanged?.Invoke();
        }

        private void OnPurchaseDeferred(DeferredOrder order)
        {
            IsPurchasing = false;
            Debug.Log("[IAP] Purchase deferred, waiting for approval");
            Message?.Invoke("Purchase pending approval");
            StateChanged?.Invoke();
        }

        private void Grant(string productId)
        {
            switch (productId)
            {
                case Coins500:
                    _player.Coins += 500;
                    break;
                case Coins2500:
                    _player.Coins += 2500;
                    break;
                case RemoveAds:
                    _player.AdsRemoved = true;
                    break;
            }
        }

        private static bool Contains(Order order, string productId) =>
            order.CartOrdered.Items().Any(item => item.Product.definition.id == productId);

        private void SetStatus(string status)
        {
            Status = status;
            Debug.Log($"[IAP] {status}");
            StateChanged?.Invoke();
        }
    }
}
