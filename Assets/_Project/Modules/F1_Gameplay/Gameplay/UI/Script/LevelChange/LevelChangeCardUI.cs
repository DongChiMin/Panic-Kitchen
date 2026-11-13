using System;
using PanicKitchen.Item;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Gameplay.UI
{
    /// <summary>
    /// Một ô level trong panel chọn level (cùng bố cục với LevelCard ở menu): ảnh + tên + mốc điểm 3 sao,
    /// khung viền khi được chọn và nhãn "CURRENT". Hình dạng do prefab quyết định, script chỉ đổ dữ liệu.
    /// </summary>
    public class LevelChangeCardUI : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _thumbnail;
        [SerializeField] private TMP_Text _name;
        [Tooltip("Điểm yêu cầu của sao 1/2/3.")]
        [SerializeField] private TMP_Text[] _starPoints = new TMP_Text[3];
        [SerializeField] private GameObject _selectedMark;
        [SerializeField] private GameObject _currentMark;

        public LevelSO Level { get; private set; }

        public void Bind(LevelSO level, bool isCurrent, Action<LevelChangeCardUI> onClick)
        {
            Level = level;
            if (_name != null) _name.text = string.IsNullOrWhiteSpace(level.levelName) ? level.name : level.levelName;
            if (_thumbnail != null && level.thumbnail != null) _thumbnail.sprite = level.thumbnail;

            int[] thresholds = { level.oneStarScore, level.twoStarScore, level.threeStarScore };
            for (int i = 0; i < _starPoints.Length && i < thresholds.Length; i++)
                if (_starPoints[i] != null) _starPoints[i].text = thresholds[i].ToString();

            if (_currentMark != null) _currentMark.SetActive(isCurrent);
            SetSelected(false);

            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(() => onClick?.Invoke(this));
        }

        public void SetSelected(bool selected)
        {
            if (_selectedMark != null) _selectedMark.SetActive(selected);
        }
    }
}
