using System;
using System.Collections.Generic;
using UnityEngine;

namespace PanicKitchen.Data
{
    /// <summary>
    /// Lưu PlayerProfile của người chơi hiện tại trong session (nhận từ login response).
    /// Auto-load mock data từ Resources/Data/players.json khi chưa có dữ liệu thật.
    /// Gọi Apply() để inject login response thật khi có backend.
    /// </summary>
    public static class SessionManager
    {
        private static PlayerProfile _current;

        public static PlayerProfile Current
        {
            get
            {
                if (_current == null) LoadDefault();
                return _current;
            }
        }

        /// <summary>Inject login response từ backend (JSON string).</summary>
        public static void Apply(string json)
        {
            var profile = JsonUtility.FromJson<PlayerProfile>(json);
            if (profile != null) _current = profile;
        }

        public static void Apply(PlayerProfile profile)
        {
            if (profile != null) _current = profile;
        }

        // Load profile đầu tiên trong danh sách mock (Resources/Data/players.json)
        private static void LoadDefault()
        {
            TextAsset asset = Resources.Load<TextAsset>("Data/players");
            if (asset != null)
            {
                PlayerProfileList list = JsonUtility.FromJson<PlayerProfileList>("{\"items\":" + asset.text + "}");
                if (list?.items != null && list.items.Count > 0)
                {
                    _current = list.items[0];
                    return;
                }
            }
            _current = new PlayerProfile { name = "Chef Anonymous", lvMax = 1 };
        }

        [Serializable]
        private class PlayerProfileList
        {
            public List<PlayerProfile> items;
        }
    }
}
