using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Gameplay.UI
{
    /// <summary>Nút Cheat + panel chức năng debug. Chỉ hiện với host của bản Editor/Development.</summary>
    public class CheatPanelUI : MonoBehaviour
    {
        [SerializeField] private CheatController _cheat;
        [SerializeField] private Button _toggleButton;
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _addScore100Button;
        [SerializeField] private Button _addScore1000Button;
        [SerializeField] private Button _spawnOrderButton;
        [SerializeField] private Button _skipTimeButton;
        [SerializeField] private Button _endLevelButton;
        [SerializeField] private float _skipSeconds = 30f;

        private void OnEnable()
        {
            _toggleButton.onClick.AddListener(TogglePanel);
            _closeButton.onClick.AddListener(ClosePanel);
            _addScore100Button.onClick.AddListener(() => _cheat.AddScore(100));
            _addScore1000Button.onClick.AddListener(() => _cheat.AddScore(1000));
            _spawnOrderButton.onClick.AddListener(_cheat.SpawnOrder);
            _skipTimeButton.onClick.AddListener(() => _cheat.SkipTime(_skipSeconds));
            _endLevelButton.onClick.AddListener(_cheat.EndLevel);
        }

        private void OnDisable()
        {
            _toggleButton.onClick.RemoveAllListeners();
            _closeButton.onClick.RemoveAllListeners();
            _addScore100Button.onClick.RemoveAllListeners();
            _addScore1000Button.onClick.RemoveAllListeners();
            _spawnOrderButton.onClick.RemoveAllListeners();
            _skipTimeButton.onClick.RemoveAllListeners();
            _endLevelButton.onClick.RemoveAllListeners();
        }

        private void Update()
        {
            // Mạng khởi động sau scene nên kiểm tra mỗi frame (rẻ): chỉ host debug mới thấy nút.
            bool available = CheatController.IsAvailable;
            if (_toggleButton.gameObject.activeSelf != available) _toggleButton.gameObject.SetActive(available);
            if (!available && _panel.activeSelf) _panel.SetActive(false);
        }

        private void TogglePanel() => _panel.SetActive(!_panel.activeSelf);

        private void ClosePanel() => _panel.SetActive(false);
    }
}
