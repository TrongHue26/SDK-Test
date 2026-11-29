using TMPro;
using UnityEngine;

namespace SDKDemo
{
    public class WalletView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _coinsText;

        private PlayerData _player;

        private void OnDestroy()
        {
            if (_player != null)
                _player.Changed -= Refresh;
        }

        public void Bind(PlayerData player)
        {
            _player = player;
            _player.Changed += Refresh;
            Refresh();
        }

        private void Refresh()
        {
            _coinsText.text = _player.Coins.ToString("N0");
        }
    }
}
