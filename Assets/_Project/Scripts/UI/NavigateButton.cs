using UnityEngine;
using UnityEngine.UI;

namespace SDKDemo
{
    [RequireComponent(typeof(Button))]
    public class NavigateButton : MonoBehaviour
    {
        [SerializeField] private ScreenRouter _router;
        [SerializeField] private ScreenId _target;

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(() => _router.Show(_target));
        }
    }
}
