using System;
using Firebase.Analytics;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SDKDemo
{
    public class SkinsScreen : MonoBehaviour
    {
        [Serializable]
        private class SkinItem
        {
            public Image Swatch;
            public TMP_Text NameText;
            public TMP_Text StatusText;
            public Button Button;
            public TMP_Text ButtonLabel;
        }

        [SerializeField] private SkinCatalog _catalog;
        [SerializeField] private Corgi _corgi;
        [SerializeField] private Toast _toast;
        // Order must match the catalog
        [SerializeField] private SkinItem[] _items;

        private PlayerData _player;
        private AnalyticsService _analytics;

        private void OnEnable()
        {
            Refresh();
        }

        private void OnDestroy()
        {
            if (_player != null)
                _player.Changed -= Refresh;
        }

        public void Bind(PlayerData player, AnalyticsService analytics)
        {
            _player = player;
            _analytics = analytics;

            for (var i = 0; i < _items.Length; i++)
            {
                var skin = _catalog.Skins[i];
                _items[i].Button.onClick.AddListener(() => Select(skin));
            }

            _player.Changed += Refresh;
            Refresh();
        }

        // Unlocks with coins on first tap, equips if already owned
        private void Select(SkinCatalog.Skin skin)
        {
            if (!_player.OwnedSkins.Contains(skin.Id))
            {
                if (!_player.TrySpend(skin.Cost))
                {
                    _toast.Show("Not enough Paw Coins");
                    return;
                }

                _player.OwnedSkins.Add(skin.Id);
                _analytics.LogEvent("skin_unlocked", new Parameter("skin_id", skin.Id));
            }

            _player.SelectedSkin = skin.Id;
            _player.Save();
        }

        private void Refresh()
        {
            if (_player == null) return;

            _corgi.SetColor(_catalog.Get(_player.SelectedSkin).Color);

            for (var i = 0; i < _items.Length; i++)
            {
                var skin = _catalog.Skins[i];
                var item = _items[i];
                var owned = _player.OwnedSkins.Contains(skin.Id);
                var equipped = _player.SelectedSkin == skin.Id;

                item.Swatch.color = skin.Color;
                item.NameText.text = skin.Name;
                item.StatusText.text = equipped ? "Equipped" : owned ? "Unlocked" : $"{skin.Cost} coins";
                item.ButtonLabel.text = equipped ? "EQUIPPED" : owned ? "EQUIP" : "UNLOCK";
                item.Button.interactable = !equipped;
            }
        }
    }
}
