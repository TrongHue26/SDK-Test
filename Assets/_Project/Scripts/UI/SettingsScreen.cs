using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SDKDemo
{
    public class SettingsScreen : MonoBehaviour
    {
        [SerializeField] private Toast _toast;
        [SerializeField] private Button _soundButton;
        [SerializeField] private TMP_Text _soundLabel;
        [SerializeField] private Button _vibrationButton;
        [SerializeField] private TMP_Text _vibrationLabel;
        [SerializeField] private Button _resetButton;

        private PlayerData _player;

        private void OnEnable()
        {
            Refresh();
        }

        public void Bind(PlayerData player)
        {
            _player = player;

            _soundButton.onClick.AddListener(() =>
            {
                _player.Sound = !_player.Sound;
                _player.Save();
                Refresh();
            });

            _vibrationButton.onClick.AddListener(() =>
            {
                _player.Vibration = !_player.Vibration;
                _player.Save();
                Refresh();
            });

            _resetButton.onClick.AddListener(() =>
            {
                _player.ResetProgress();
                _toast.Show("Save data reset");
            });

            Refresh();
        }

        private void Refresh()
        {
            if (_player == null) return;

            _soundLabel.text = _player.Sound ? "Sound effects: ON" : "Sound effects: OFF";
            _vibrationLabel.text = _player.Vibration ? "Vibration: ON" : "Vibration: OFF";
        }
    }
}
