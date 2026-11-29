using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SDKDemo
{
    public class ResultScreen : MonoBehaviour
    {
        [SerializeField] private GameFlow _flow;
        [SerializeField] private TMP_Text _badgeText;
        [SerializeField] private TMP_Text _scoreText;
        [SerializeField] private TMP_Text _bestText;
        [SerializeField] private TMP_Text _earnedText;
        [SerializeField] private Button _reviveButton;
        [SerializeField] private Button _doubleButton;
        [SerializeField] private Button _playAgainButton;
        [SerializeField] private Button _homeButton;

        private PlayerData _player;

        private void Awake()
        {
            _reviveButton.onClick.AddListener(() => _flow.Revive());
            _doubleButton.onClick.AddListener(() => _flow.DoubleCoins(Refresh));
            _playAgainButton.onClick.AddListener(() => _flow.LeaveRun(true));
            _homeButton.onClick.AddListener(() => _flow.LeaveRun(false));
        }

        private void OnEnable()
        {
            Refresh();
        }

        public void Bind(PlayerData player)
        {
            _player = player;
        }

        private void Refresh()
        {
            if (_player == null) return;

            _badgeText.text = _flow.IsNewBest ? "NEW PERSONAL BEST!" : "NICE TRY!";
            _scoreText.text = _flow.Game.Score.ToString();
            _bestText.text = $"BEST  {_player.BestScore}";
            _earnedText.text = $"+{_flow.EarnedCoins} PAW COINS";
            _reviveButton.gameObject.SetActive(_flow.CanRevive);
            _doubleButton.interactable = _flow.CanDouble;
        }
    }
}
