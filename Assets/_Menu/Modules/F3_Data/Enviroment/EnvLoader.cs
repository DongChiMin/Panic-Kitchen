using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PanicKitchen.Menu.Data
{
    public static class EnvLoader
    {
        private static Dictionary<string, string> _values;
        private const string EnvFileName = "client.env";

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetOnPlay() => _values = null;

        private static Dictionary<string, string> Values
        {
            get
            {
                if (_values == null) Load();
                return _values;
            }
        }

        private static void Load()
        {
            _values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            var path = Path.Combine(Application.streamingAssetsPath, EnvFileName);
            if (!File.Exists(path))
            {
                Debug.LogWarning($"[EnvLoader] {EnvFileName} not found at {path}. Copy client.env.example and fill in your values.");
                return;
            }

            foreach (var line in File.ReadAllLines(path))
            {
                var trimmed = line.Trim();
                if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("#")) continue;

                var separatorIndex = trimmed.IndexOf('=');
                if (separatorIndex <= 0) continue;

                var key = trimmed.Substring(0, separatorIndex).Trim();
                var value = trimmed.Substring(separatorIndex + 1).Trim();

                if (value.Length >= 2 && value[0] == '"' && value[^1] == '"')
                    value = value[1..^1];

                _values[key] = value;
            }
        }

        public static string Get(string key, string defaultValue = "")
        {
            return Values.TryGetValue(key, out var value) ? value : defaultValue;
        }
    }
}
