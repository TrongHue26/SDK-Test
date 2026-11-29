using UnityEngine;

namespace SDKDemo
{
    public enum ScreenId
    {
        Home,
        Game,
        Result,
        Shop,
        Skins,
        Settings,
        SdkLab
    }

    public class ScreenRouter : MonoBehaviour
    {
        // Order must match ScreenId
        [SerializeField] private GameObject[] _screens;

        // Screens stay active in the scene so their Awake runs, hidden here once everything is bound
        private void Start()
        {
            Show(ScreenId.Home);
        }

        public void Show(ScreenId id)
        {
            for (var i = 0; i < _screens.Length; i++)
                _screens[i].SetActive(i == (int)id);
        }
    }
}
