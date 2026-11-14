using UnityEngine;

namespace DongChiMin.Shared
{
    /// <summary>
    /// Nhân vật người chơi đã chọn trên máy này. Được nhớ theo từng tài khoản (PlayerPrefs, khóa theo UserId) nên đăng nhập
    /// lại không phải chọn lại. Roster của host và NetworkVariable của player vẫn là nơi giữ trạng thái dùng chung.
    /// </summary>
    public static class CharacterSessionData
    {
        private const string PrefKeyPrefix = "PK_SelectedCharacter_";

        private static int _index;
        private static string _prefKey;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _index = 0;
            _prefKey = null;
        }

        public static int LocalCharacterIndex
        {
            get => _index;
            set
            {
                _index = value;
                if (_prefKey == null) return;
                PlayerPrefs.SetInt(_prefKey, value);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Gọi khi đăng nhập / đăng xuất: nạp nhân vật đã lưu của tài khoản (null = chưa đăng nhập → nhân vật 0).</summary>
        public static void LoadForUser(string userId)
        {
            _prefKey = string.IsNullOrEmpty(userId) ? null : PrefKeyPrefix + userId;
            _index = _prefKey != null ? PlayerPrefs.GetInt(_prefKey, 0) : 0;
        }

        /// <summary>Rời phòng: trở về nhân vật đã lưu của tài khoản (không còn reset về nhân vật đầu tiên).</summary>
        public static void Clear()
        {
            _index = _prefKey != null ? PlayerPrefs.GetInt(_prefKey, 0) : 0;
        }
    }
}
