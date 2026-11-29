using UnityEngine;

namespace SDKDemo
{
    public class Corgi : MonoBehaviour
    {
        [SerializeField] private Transform _model;
        [SerializeField] private Renderer[] _furRenderers;
        [SerializeField] private float _hopHeight = 0.35f;
        [SerializeField] private float _hopDuration = 0.3f;

        private Material _furMaterial;
        private float _hopProgress = 1f;

        private void Awake()
        {
            _furMaterial = new Material(_furRenderers[0].sharedMaterial);
            foreach (var furRenderer in _furRenderers)
                furRenderer.sharedMaterial = _furMaterial;
        }

        private void Update()
        {
            if (_hopProgress >= 1f) return;

            _hopProgress = Mathf.Min(1f, _hopProgress + Time.deltaTime / _hopDuration);
            _model.localPosition = Vector3.up * (Mathf.Sin(_hopProgress * Mathf.PI) * _hopHeight);
        }

        public void SetColor(Color color) => _furMaterial.color = color;

        public void Hop() => _hopProgress = 0f;
    }
}
