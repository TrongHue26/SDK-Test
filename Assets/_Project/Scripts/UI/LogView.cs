using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SDKDemo
{
    // Mirrors Debug.Log to the screen so SDK callbacks are visible on device
    public class LogView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _text;
        [SerializeField] private int _maxLines = 20;

        private readonly Queue<string> _lines = new();

        private void OnEnable()
        {
            Application.logMessageReceived += HandleLog;
        }

        private void OnDisable()
        {
            Application.logMessageReceived -= HandleLog;
        }

        private void HandleLog(string message, string stackTrace, LogType type)
        {
            var color = type switch
            {
                LogType.Warning => "yellow",
                LogType.Log => "white",
                _ => "red"
            };

            _lines.Enqueue($"<color={color}>{message}</color>");
            while (_lines.Count > _maxLines)
                _lines.Dequeue();

            _text.text = string.Join("\n", _lines);
        }
    }
}
