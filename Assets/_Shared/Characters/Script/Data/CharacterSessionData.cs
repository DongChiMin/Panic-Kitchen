using System.Collections.Generic;

namespace DongChiMin.Shared
{
    /// <summary>
    /// Lưu trữ thông tin nhân vật được chọn của từng người chơi giữa các Scene (Lobby -> Gameplay).
    /// Nằm trong _Shared để cả Menu và Gameplay assemblies đều truy cập được mà không gây lỗi asmdef reference.
    /// </summary>
    public static class CharacterSessionData
    {
        private static readonly Dictionary<ulong, int> _playerCharacters = new Dictionary<ulong, int>();

        public static int LocalCharacterIndex { get; set; } = 0;

        public static void SetCharacter(ulong clientId, int characterIndex)
        {
            _playerCharacters[clientId] = characterIndex;
        }

        public static int GetCharacter(ulong clientId)
        {
            return _playerCharacters.TryGetValue(clientId, out int charIndex) ? charIndex : 0;
        }

        public static void Clear()
        {
            _playerCharacters.Clear();
            LocalCharacterIndex = 0;
        }
    }
}
