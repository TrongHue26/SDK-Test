using UnityEngine;

namespace SDKDemo
{
    public class GameFeedback : MonoBehaviour
    {
        private const int SampleRate = 44100;

        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private float _pitchPerCombo = 0.12f;
        [SerializeField] private int _maxComboPitchSteps = 7;

        private PlayerData _player;
        private AudioClip _placeClip;
        private AudioClip _missClip;

        private void Awake()
        {
            _placeClip = CreateSweep("place", 420f, 740f, 0.15f);
            _missClip = CreateSweep("miss", 160f, 75f, 0.2f);
        }

        public void Bind(PlayerData player)
        {
            _player = player;
        }

        public void PlayPlace(int combo)
        {
            if (!_player.Sound) return;

            _audioSource.pitch = 1f + Mathf.Min(combo, _maxComboPitchSteps) * _pitchPerCombo;
            _audioSource.PlayOneShot(_placeClip);
        }

        public void PlayMiss()
        {
            if (_player.Sound)
            {
                _audioSource.pitch = 1f;
                _audioSource.PlayOneShot(_missClip);
            }

            if (_player.Vibration)
                Handheld.Vibrate();
        }

        // Short sine sweep with a fade out, avoids shipping audio files for two beeps
        private static AudioClip CreateSweep(string clipName, float fromHz, float toHz, float duration)
        {
            var samples = new float[Mathf.CeilToInt(SampleRate * duration)];
            var phase = 0f;

            for (var i = 0; i < samples.Length; i++)
            {
                var t = (float)i / samples.Length;
                var frequency = fromHz * Mathf.Pow(toHz / fromHz, t);
                phase += 2f * Mathf.PI * frequency / SampleRate;
                samples[i] = Mathf.Sin(phase) * 0.25f * (1f - t) * (1f - t);
            }

            var clip = AudioClip.Create(clipName, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
