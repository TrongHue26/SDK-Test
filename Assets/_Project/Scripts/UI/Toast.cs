using System.Collections;
using TMPro;
using UnityEngine;

namespace SDKDemo
{
    public class Toast : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private float _duration = 2f;

        private Coroutine _routine;

        private void Awake()
        {
            _group.alpha = 0f;
        }

        public void Show(string message)
        {
            _text.text = message;
            if (_routine != null)
                StopCoroutine(_routine);
            _routine = StartCoroutine(ShowRoutine());
        }

        private IEnumerator ShowRoutine()
        {
            _group.alpha = 1f;
            yield return new WaitForSeconds(_duration);

            for (var t = 1f; t > 0f; t -= Time.deltaTime * 4f)
            {
                _group.alpha = t;
                yield return null;
            }

            _group.alpha = 0f;
        }
    }
}
