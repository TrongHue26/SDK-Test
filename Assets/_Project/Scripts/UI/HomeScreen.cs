using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SDKDemo
{
    public class HomeScreen : MonoBehaviour
    {
        [SerializeField] private GameFlow _flow;
        [SerializeField] private Button _playButton;
        [SerializeField] private TMP_Text _bestText;
        [SerializeField] private GameObject _bannerSlot;

        private PlayerData _player;
        private AdService _ads;

        private void Awake()
        {
            _playButton.onClick.AddListener(() => _flow.StartRun());
        }

        private void OnEnable()
        {
            Refresh();
            _ads?.SetBannerVisible(true);
        }

        private void OnDisable()
        {
            _ads?.SetBannerVisible(false);
        }

        public void Bind(PlayerData player, AdService ads)
        {
            _player = player;
            _ads = ads;
            _ads.SetBannerVisible(isActiveAndEnabled);
            Refresh();
        }

        private void Refresh()
        {
            if (_player == null) return;

            _bestText.text = $"BEST SCORE  {_player.BestScore}";
            _bannerSlot.SetActive(!_player.AdsRemoved);
        }
    }
}
