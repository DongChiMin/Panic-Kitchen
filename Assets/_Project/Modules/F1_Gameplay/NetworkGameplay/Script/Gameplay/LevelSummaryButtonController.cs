using PanicKitchen.Item;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Network.Gameplay
{
    /// <summary>
    /// Nút bấm trên panel tổng kết cuối level.
    /// Host thấy các nút (Return to Room / Retry / Select Level / Next Level — Select Level do LevelChangePanelUI xử lý); client chỉ thấy chữ
    /// "Waiting for host..." vì mọi quyết định đều do host đưa ra rồi sync scene.
    /// </summary>
    public class LevelSummaryButtonController : NetworkBehaviour
    {
        [Header("Buttons (host only)")]
        [SerializeField] private Button _btnReturnToRoom;
        [SerializeField] private Button _btnRetry;
        [SerializeField] private Button _btnNextLevel;
        [Tooltip("GO chứa nhóm nút — ẩn toàn bộ với client.")]
        [SerializeField] private GameObject _buttonsRoot;

        [Header("Waiting (client only)")]
        [SerializeField] private GameObject _waitingText;

        [Header("Data")]
        [SerializeField] private GamePauseEvent _gameResumeEvent;
        [Tooltip("Thứ tự các level dùng cho Retry/Next Level. Nạp cùng asset trên mọi máy vì là scene reference.")]
        [SerializeField] private LevelSO[] _levelOrder;

        [Header("Scene Names")]
        [SerializeField] private string _mainMenuScene = "MainMenu_Scene";
        [SerializeField] private string _gameplayScene = "Gameplay";

        /// <summary>Để menu tạm dừng gọi chung luồng "về lobby" với nút Return to Lobby của màn tổng kết.</summary>
        public static LevelSummaryButtonController Instance { get; private set; }

        /// <summary>Host đưa cả phòng về lobby (client chuyển scene theo). Client gọi sẽ bị bỏ qua.</summary>
        public void ReturnToLobby() => HandleReturnToRoom();

        public bool TryReturnToLobby()
        {
            if (!IsServer || !IsSpawned) return false;
            var status = NetworkManager.SceneManager.LoadScene(_mainMenuScene, UnityEngine.SceneManagement.LoadSceneMode.Single);
            if (status != SceneEventProgressStatus.Started) return false;
            _gameResumeEvent?.Raise();
            return true;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            Instance = this;

            bool isHost = IsServer;

            if (_buttonsRoot != null) _buttonsRoot.SetActive(isHost);
            if (_waitingText != null) _waitingText.SetActive(!isHost);

            if (isHost)
            {
                _btnReturnToRoom?.onClick.AddListener(HandleReturnToRoom);
                _btnRetry?.onClick.AddListener(HandleRetry);
                _btnNextLevel?.onClick.AddListener(HandleNextLevel);

                // Không còn level kế thì ẩn nút Next Level.
                if (_btnNextLevel != null && FindNextLevel() == null)
                    _btnNextLevel.gameObject.SetActive(false);
            }
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            if (Instance == this) Instance = null;
            if (_btnReturnToRoom != null) _btnReturnToRoom.onClick.RemoveListener(HandleReturnToRoom);
            if (_btnRetry != null) _btnRetry.onClick.RemoveListener(HandleRetry);
            if (_btnNextLevel != null) _btnNextLevel.onClick.RemoveListener(HandleNextLevel);
        }

        // ===== Host-only handlers =====

        private void HandleReturnToRoom()
        {
            if (IsServer && !TryReturnToLobby())
                DongChiMin.Shared.ToastData.Error("The room is still changing scenes. Please try again.");
        }

        private void HandleRetry()
        {
            if (!IsServer) return;

            _gameResumeEvent.Raise();
            // GameplayLevelSelection vẫn giữ level hiện tại (static) nên chỉ cần load lại scene.
            NetworkManager.SceneManager.LoadScene(_gameplayScene, UnityEngine.SceneManagement.LoadSceneMode.Single);
        }

        private void HandleNextLevel()
        {
            if (!IsServer) return;

            LevelSO next = FindNextLevel();
            if (next == null) return;

            string mapId = !string.IsNullOrWhiteSpace(next.ID) ? next.ID : next.name;
            if (!GameplayLevelSelection.Prepare(next, mapId)) return;

            // Client phải Prepare đúng level mới trước khi scene event tới
            // (cùng connection nên ClientRpc luôn được xử lý trước scene load).
            PrepareLevelClientRpc(mapId);

            _gameResumeEvent.Raise();
            NetworkManager.SceneManager.LoadScene(_gameplayScene, UnityEngine.SceneManagement.LoadSceneMode.Single);
        }

        [ClientRpc]
        private void PrepareLevelClientRpc(string mapId)
        {
            // Host đã Prepare riêng ở HandleNextLevel.
            if (IsServer) return;

            foreach (LevelSO level in _levelOrder)
            {
                if (level == null) continue;
                if (GameplayLevelSelection.Prepare(level, mapId)) return;
            }
            Debug.LogWarning($"[LevelSummaryButton] Client không tìm thấy level '{mapId}' trong _levelOrder.");
        }

        private LevelSO FindNextLevel()
        {
            string currentId = DongChiMin.Shared.GameplaySessionData.SelectedLevelName;
            bool foundCurrent = false;
            foreach (LevelSO level in _levelOrder)
            {
                if (level == null) continue;
                if (!foundCurrent)
                {
                    string id = !string.IsNullOrWhiteSpace(level.ID) ? level.ID : level.name;
                    if (string.Equals(id, currentId, System.StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(level.name, currentId, System.StringComparison.OrdinalIgnoreCase))
                    {
                        foundCurrent = true;
                    }
                    continue;
                }
                return level; // Level đầu tiên sau level hiện tại trong thứ tự đã serialize.
            }
            return null;
        }
    }
}
