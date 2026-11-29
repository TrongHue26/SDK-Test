using System;
using System.Collections.Generic;
using UnityEngine;

namespace SDKDemo
{
    [CreateAssetMenu(menuName = "SDKDemo/Skin Catalog")]
    public class SkinCatalog : ScriptableObject
    {
        [Serializable]
        public class Skin
        {
            public string Id;
            public string Name;
            public int Cost;
            public Color Color;
        }

        [SerializeField] private Skin[] _skins;

        public IReadOnlyList<Skin> Skins => _skins;

        public Skin Get(string id) => Array.Find(_skins, s => s.Id == id) ?? _skins[0];
    }
}
