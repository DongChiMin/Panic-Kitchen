using UnityEngine;

namespace PanicKitchen.Menu.Data
{
    [CreateAssetMenu(fileName = "CharacterDatabase", menuName = "PanicKitchen/CharacterDatabase")]
    public class CharacterDatabaseSO : ScriptableObject
    {
        [Tooltip("Danh sách toàn bộ các nhân vật có thể chọn trong game")]
        [SerializeField] private PlayerData[] _characters;

        public int CharacterCount => _characters != null ? _characters.Length : 0;

        public PlayerData GetCharacter(int index)
        {
            if (_characters == null || _characters.Length == 0)
            {
                return null;
            }

            int clampedIndex = ClampIndex(index);
            return _characters[clampedIndex];
        }

        public bool TryGetCharacter(int index, out PlayerData character)
        {
            character = GetCharacter(index);
            return character != null;
        }

        public int ClampIndex(int index)
        {
            if (_characters == null || _characters.Length == 0)
            {
                return 0;
            }

            int count = _characters.Length;
            return ((index % count) + count) % count;
        }
    }
}
