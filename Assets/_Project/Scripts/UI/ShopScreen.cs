using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SDKDemo
{
    public class ShopScreen : MonoBehaviour
    {
        [SerializeField] private Toast _toast;
        [SerializeField] private Button _freeCoinsButton;
        [SerializeField] private TMP_Text _freeCoinsLabel;
        [SerializeField] private Button _coins500Button;
        [SerializeField] private TMP_Text _coins500Price;
        [SerializeField] private Button _coins2500Button;
        [SerializeField] private TMP_Text _coins2500Price;
        [SerializeField] private Button _removeAdsButton;
        [SerializeField] private TMP_Text _removeAdsPrice;
        [SerializeField] private Button _restoreButton;

        private PlayerData _player;
        private IAPService _iap;
        private AdService _ads;
        private RemoteConfigService _remoteConfig;

        private void OnEnable()
        {
            Refresh();
        }

        private void OnDestroy()
        {
            if (_player != null)
                _player.Changed -= Refresh;

            if (_iap != null)
            {
                _iap.StateChanged -= Refresh;
                _iap.PurchaseSucceeded -= OnPurchaseSucceeded;
                _iap.Message -= _toast.Show;
            }
        }

        public void Bind(PlayerData player, IAPService iap, AdService ads, RemoteConfigService remoteConfig)
        {
            _player = player;
            _iap = iap;
            _ads = ads;
            _remoteConfig = remoteConfig;

            _freeCoinsButton.onClick.AddListener(OnFreeCoinsClicked);
            _coins500Button.onClick.AddListener(() => _iap.Purchase(IAPService.Coins500));
            _coins2500Button.onClick.AddListener(() => _iap.Purchase(IAPService.Coins2500));
            _removeAdsButton.onClick.AddListener(() => _iap.Purchase(IAPService.RemoveAds));
            _restoreButton.onClick.AddListener(_iap.Restore);
            _player.Changed += Refresh;
            _iap.StateChanged += Refresh;
            _iap.PurchaseSucceeded += OnPurchaseSucceeded;
            _iap.Message += _toast.Show;

            Refresh();
        }

        private void OnFreeCoinsClicked()
        {
            var reward = (int)_remoteConfig.RewardAmount;
            _ads.ShowRewarded("shop_free_coins", () =>
            {
                _player.AddCoins(reward);
                _toast.Show($"+{reward} Paw Coins");
            });
        }

        private void OnPurchaseSucceeded(string productId)
        {
            _toast.Show(productId == IAPService.RemoveAds ? "Forced ads removed" : "Purchase successful");
        }

        private void Refresh()
        {
            if (_player == null) return;

            _freeCoinsLabel.text = $"WATCH  +{_remoteConfig.RewardAmount}";
            _coins500Price.text = _iap.GetPrice(IAPService.Coins500);
            _coins2500Price.text = _iap.GetPrice(IAPService.Coins2500);
            _removeAdsPrice.text = _player.AdsRemoved ? "OWNED" : _iap.GetPrice(IAPService.RemoveAds);
            _coins500Button.interactable = _iap.CanBuy(IAPService.Coins500);
            _coins2500Button.interactable = _iap.CanBuy(IAPService.Coins2500);
            _removeAdsButton.interactable = !_player.AdsRemoved && _iap.CanBuy(IAPService.RemoveAds);
            _restoreButton.interactable = _iap.IsReady;
        }
    }
}
