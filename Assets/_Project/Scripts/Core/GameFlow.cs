using System;
using Firebase.Analytics;
using UnityEngine;

namespace SDKDemo
{
    public class GameFlow : MonoBehaviour
    {
        [SerializeField] private StackGame _game;
        [SerializeField] private ScreenRouter _router;
        [SerializeField] private GameFeedback _feedback;
        [SerializeField] private float _resultDelay = 0.6f;
        [SerializeField] private int _interstitialEveryRuns = 3;

        private PlayerData _player;
        private AdService _ads;
        private AnalyticsService _analytics;
        private RemoteConfigService _remoteConfig;
        private bool _revived;
        private bool _doubled;
        private bool _settled;

        public StackGame Game => _game;
        public bool IsNewBest { get; private set; }
        public bool CanRevive => !_revived && !_settled;
        public bool CanDouble => !_doubled;
        public int EarnedCoins => _doubled ? _game.Coins * 2 : _game.Coins;

        private void OnDestroy()
        {
            _game.Placed -= OnPlaced;
            _game.Missed -= OnMissed;
        }

        public void Bind(PlayerData player, AdService ads, AnalyticsService analytics, RemoteConfigService remoteConfig)
        {
            _player = player;
            _ads = ads;
            _analytics = analytics;
            _remoteConfig = remoteConfig;

            _game.Placed += OnPlaced;
            _game.Missed += OnMissed;
        }

        public void StartRun()
        {
            _revived = false;
            _doubled = false;
            _settled = false;
            IsNewBest = false;

            _game.StartRun(_remoteConfig.BlockSpeed);
            _router.Show(ScreenId.Game);
            _analytics.LogEvent("game_start");
        }

        public void Revive()
        {
            if (!CanRevive) return;

            _ads.ShowRewarded("revive", () =>
            {
                _revived = true;
                _game.Revive();
                _router.Show(ScreenId.Game);
                _analytics.LogEvent("revive_completed");
            });
        }

        public void DoubleCoins(Action onDone)
        {
            if (!CanDouble) return;

            _ads.ShowRewarded("double_coins", () =>
            {
                Settle();
                _doubled = true;
                _player.AddCoins(_game.Coins);
                onDone?.Invoke();
            });
        }

        // Pays out the run, then shows an interstitial every few runs before moving on
        public void LeaveRun(bool playAgain)
        {
            Settle();

            Action next = playAgain ? StartRun : GoHome;
            if (_player.RunsPlayed % _interstitialEveryRuns == 0)
                _ads.ShowInterstitial("run_end", next);
            else
                next();
        }

        public void SetPaused(bool paused) => _game.IsPaused = paused;

        public void QuitRun()
        {
            GoHome();
        }

        private void OnPlaced()
        {
            _feedback.PlayPlace(_game.Combo);
        }

        private void OnMissed()
        {
            _feedback.PlayMiss();

            IsNewBest = _game.Score > _player.BestScore;
            if (IsNewBest)
            {
                _player.BestScore = _game.Score;
                _player.Save();
            }

            _analytics.LogEvent("game_over", new Parameter("score", _game.Score));
            Invoke(nameof(ShowResult), _resultDelay);
        }

        private void ShowResult()
        {
            _router.Show(ScreenId.Result);
        }

        private void Settle()
        {
            if (_settled) return;

            _settled = true;
            _player.Coins += _game.Coins;
            _player.RunsPlayed++;
            _player.Save();
        }

        private void GoHome()
        {
            _game.ResetTower();
            _router.Show(ScreenId.Home);
        }
    }
}
