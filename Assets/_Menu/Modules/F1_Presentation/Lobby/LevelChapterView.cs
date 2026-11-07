using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace PanicKitchen.Menu.Presentation
{
    /// <summary>Một chương trong Select Level: tiêu đề + lưới level, hoặc chữ COMING SOON khi chưa có level.</summary>
    public sealed class LevelChapterView : MonoBehaviour
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private Transform grid;
        [SerializeField] private GameObject comingSoon;

        private readonly List<LevelCardView> _cards = new List<LevelCardView>();

        public void SetTitle(string text)
        {
            if (title != null) title.text = text;
        }

        public void SetComingSoon(bool value)
        {
            if (comingSoon != null) comingSoon.SetActive(value);
            if (grid != null) grid.gameObject.SetActive(!value);
        }

        /// <summary>Trả về danh sách card (tạo thêm từ prefab khi thiếu); card thừa được ẩn.</summary>
        public IReadOnlyList<LevelCardView> EnsureCards(LevelCardView prefab, int count)
        {
            _cards.RemoveAll(card => card == null);
            while (_cards.Count < count && prefab != null && grid != null)
                _cards.Add(Instantiate(prefab, grid));
            for (int i = 0; i < _cards.Count; i++)
                if (i >= count) _cards[i].gameObject.SetActive(false);
            return _cards;
        }
    }
}
