using System;
using System.Collections.Generic;
using UnityEngine;

namespace SDKDemo
{
    [Serializable]
    public class PlayerData
    {
        private const string SaveKey = "player_data";

        public int Coins = 250;
        public int BestScore;
        public List<string> OwnedSkins = new() { "classic" };
        public string SelectedSkin = "classic";
        public bool AdsRemoved;
        public bool Sound = true;
        public bool Vibration = true;
        public int RunsPlayed;
        public List<string> GrantedTransactions = new();

        [field: NonSerialized] public event Action Changed;

        public static PlayerData Load()
        {
            var json = PlayerPrefs.GetString(SaveKey, string.Empty);
            return string.IsNullOrEmpty(json) ? new PlayerData() : JsonUtility.FromJson<PlayerData>(json);
        }

        public void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public void AddCoins(int amount)
        {
            Coins += amount;
            Save();
        }

        public bool TrySpend(int amount)
        {
            if (Coins < amount) return false;

            Coins -= amount;
            Save();
            return true;
        }

        public void ResetProgress()
        {
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new PlayerData()), this);
            Save();
        }
    }
}
