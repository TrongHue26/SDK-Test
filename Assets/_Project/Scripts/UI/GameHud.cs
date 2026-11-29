using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SDKDemo
{
    public class GameHud : MonoBehaviour
    {
        [SerializeField] private GameFlow _flow;
        [SerializeField] private Button _tapArea;
        [SerializeField] private Button _pauseButton;
        [SerializeField] private TMP_Text _scoreText;
        [SerializeField] private TMP_Text _coinsText;
        [SerializeField] private TMP_Text _comboText;
        [SerializeField] private TMP_Text _hintText;

        [Header("Pause")]
        [SerializeField] private GameObject _pausePanel;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _quitButton;

        private StackGame Game => _flow.Game;

        private void Awake()
        {
            _tapArea.onClick.AddListener(() => Game.Place());
            _pauseButton.onClick.AddListener(() => SetPaused(true));
            _resumeButton.onClick.AddListener(() => SetPaused(false));
            _quitButton.onClick.AddListener(OnQuitClicked);
            Game.Placed += Refresh;
        }

        private void OnDestroy()
        {
            Game.Placed -= Refresh;
        }

        private void OnEnable()
        {
            _pausePanel.SetActive(false);
            _comboText.text = Game.Score > 0 ? "SECOND CHANCE!" : string.Empty;
            Refresh();
        }

        private void Refresh()
        {
            _scoreText.text = Game.Score.ToString();
            _coinsText.text = Game.Coins.ToString();
            _hintText.text = Game.Score < 3 ? "TAP TO STACK" : string.Empty;

            if (Game.Combo > 0)
                _comboText.text = Game.Combo > 1 ? $"PERFECT x{Game.Combo}" : "PERFECT";
            else if (Game.Score > 0)
                _comboText.text = string.Empty;
        }

        private void SetPaused(bool paused)
        {
            _flow.SetPaused(paused);
            _pausePanel.SetActive(paused);
        }

        private void OnQuitClicked()
        {
            _flow.SetPaused(false);
            _flow.QuitRun();
        }
    }
}
