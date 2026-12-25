using PanicKitchen.Item;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DongChiMin.Shared;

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
        [Tooltip("Label hiển thị trạng thái host (đổi theo hành động host chọn). Để trống thì lấy TMP_Text trên _waitingText.")]
        [SerializeField] private TMP_Text _waitingLabel;
        [Tooltip("Nút client tự rời phòng. Chỉ hiện với client.")]
        [SerializeField] private Button _btnLeave;

        [Header("Data")]
        [SerializeField] private GamePauseEvent _gameResumeEvent;
        [Tooltip("Thứ tự các level dùng cho Retry/Next Level. Nạp cùng asset trên mọi máy vì là scene reference.")]
        [SerializeField] private LevelSO[] _levelOrder;

        [Header("Scene Names")]
        [SerializeField] private string _mainMenuScene = "MainMenu_Scene";
        [SerializeField] private string _gameplayScene = "Gameplay";

        /// <summary>Để menu tạm dừng gọi chung luồng "về lobby" với nút Return to Lobby của màn tổng kết.</summary>
        public static LevelSummaryButtonController Instance { get; private set; }

        private enum HostAction : byte { ReturnToRoom, Retry, NextLevel, Cancelled }

        private string _defaultWaitingMessage;

        /// <summary>Ván vừa xong đạt ít nhất 1 sao và còn level kế (chỉ host dùng).</summary>
        private bool _canGoNext;

        /// <summary>Host đưa cả phòng về lobby (client chuyển scene theo). Client gọi sẽ bị bỏ qua.</summary>
        public void ReturnToLobby() => HandleReturnToRoom();

        // Đang che đen chờ đổi scene: chặn bấm lặp trong 0.2–0.3s đó.
        private bool _isChangingScene;

        public bool TryReturnToLobby()
        {
            if (!IsServer || !IsSpawned || _isChangingScene) return false;
            _isChangingScene = true;
            ReturnToLobbyAfterCoverAsync();
            return true;
        }

        private async void ReturnToLobbyAfterCoverAsync()
        {
            // Client được báo trước để cũng che đen kịp, rồi host mới đổi scene sau khi đã che kín.
            NotifyHostActionClientRpc(HostAction.ReturnToRoom);
            await SceneCover.CoverForMenuAsync("Returning to lobby…");
            if (this == null || !IsServer || !IsSpawned) return;

            var status = NetworkManager.SceneManager.LoadScene(_mainMenuScene, UnityEngine.SceneManagement.LoadSceneMode.Single);
            if (status != SceneEventProgressStatus.Started)
            {
                SceneCover.CancelCover();
                NotifyHostActionClientRpc(HostAction.Cancelled);
                _isChangingScene = false;
                DongChiMin.Shared.ToastData.Error("The room is still changing scenes. Please try again.");
                return;
            }
            _gameResumeEvent?.Raise();
        }

        private async void LoadGameplayAfterCoverAsync()
        {
            await SceneCover.CoverForGameplayAsync();
            if (this == null || !IsServer || !IsSpawned) return;
            NetworkManager.SceneManager.LoadScene(_gameplayScene, UnityEngine.SceneManagement.LoadSceneMode.Single);
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            Instance = this;

            bool isHost = IsServer;

            if (_buttonsRoot != null) _buttonsRoot.SetActive(isHost);
            if (_waitingText != null) _waitingText.SetActive(!isHost);
            if (_btnLeave != null) _btnLeave.gameObject.SetActive(!isHost);

            if (_waitingLabel == null && _waitingText != null) _waitingLabel = _waitingText.GetComponentInChildren<TMP_Text>(true);
            if (_waitingLabel != null)
            {
                if (_defaultWaitingMessage == null) _defaultWaitingMessage = _waitingLabel.text;
                else _waitingLabel.text = _defaultWaitingMessage;
            }

            if (!isHost) _btnLeave?.onClick.AddListener(HandleLeaveClicked);

            if (isHost)
            {
                _btnReturnToRoom?.onClick.AddListener(HandleReturnToRoom);
                _btnRetry?.onClick.AddListener(HandleRetry);
                _btnNextLevel?.onClick.AddListener(HandleNextLevel);

                // Next Level chỉ hiện khi có kết quả đạt ít nhất 1 sao.
                SetCanGoNext(false);

                // Tutorial một mình: chỉ còn Return to Menu + Retry (không có phòng để quay về, không có level kế).
                if (GameplaySessionData.IsSolo && _btnReturnToRoom != null)
                {
                    TMP_Text label = _btnReturnToRoom.GetComponentInChildren<TMP_Text>(true);
                    if (label != null) label.text = "RETURN TO MENU";
                }
                LevelSummaryController.OnSummaryReceived += HandleSummaryReceived;
            }
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            if (Instance == this) Instance = null;
            LevelSummaryController.OnSummaryReceived -= HandleSummaryReceived;
            if (_btnReturnToRoom != null) _btnReturnToRoom.onClick.RemoveListener(HandleReturnToRoom);
            if (_btnRetry != null) _btnRetry.onClick.RemoveListener(HandleRetry);
            if (_btnNextLevel != null) _btnNextLevel.onClick.RemoveListener(HandleNextLevel);
            if (_btnLeave != null) _btnLeave.onClick.RemoveListener(HandleLeaveClicked);
        }

        // ===== Client-only =====

        private void HandleLeaveClicked() =>
            ConfirmData.Ask("LEAVE GAME", "Are you sure you want to leave this game?", ConfirmLeave, "LEAVE");

        // Hộp hỏi có thể còn mở khi host đã đưa cả phòng về lobby: lúc đó scene này không còn, nút Leave của lobby mới là chỗ rời phòng.
        private void ConfirmLeave()
        {
            if (this == null) return;
            GameSessionExit.Leave();
        }

        [ClientRpc]
        private void NotifyHostActionClientRpc(HostAction action)
        {
            if (IsServer) return;

            // Che đen ngay khi host báo, để lúc scene event tới màn đen đã kín (không lộ scene mới/lobby).
            if (action == HostAction.Cancelled) SceneCover.CancelCover();
            else if (action == HostAction.ReturnToRoom) _ = SceneCover.CoverForMenuAsync("Returning to lobby…");
            else _ = SceneCover.CoverForGameplayAsync();

            if (_waitingLabel == null) return;
            _waitingLabel.text = action switch
            {
                HostAction.ReturnToRoom => "Host is returning to the room...",
                HostAction.Retry => "Host chose Retry. Restarting level...",
                HostAction.NextLevel => "Host chose Next Level. Loading...",
                _ => _defaultWaitingMessage
            };
            // Host đã quyết định xong, scene sắp đổi: bỏ nút Leave để khỏi rời nhầm giữa lúc load (huỷ thì hiện lại).
            if (_btnLeave != null) _btnLeave.gameObject.SetActive(action == HostAction.Cancelled);
        }

        // ===== Host-only handlers =====

        private void HandleSummaryReceived(LevelSummaryResult result) =>
            SetCanGoNext(!GameplaySessionData.IsSolo && result.StarCount >= 1 && FindNextLevel() != null);

        private void SetCanGoNext(bool canGoNext)
        {
            _canGoNext = canGoNext;
            if (_btnNextLevel != null) _btnNextLevel.gameObject.SetActive(canGoNext);
        }

        private void HandleReturnToRoom()
        {
            // Tutorial một mình không có phòng để quay về: thoát thẳng ra menu chính.
            if (DongChiMin.Shared.GameplaySessionData.IsSolo)
            {
                DongChiMin.Shared.GameSessionExit.Leave();
                return;
            }

            if (IsServer && !TryReturnToLobby())
                DongChiMin.Shared.ToastData.Error("The room is still changing scenes. Please try again.");
        }

        private void HandleRetry()
        {
            if (!IsServer || _isChangingScene) return;
            _isChangingScene = true;

            NotifyHostActionClientRpc(HostAction.Retry);
            _gameResumeEvent.Raise();
            // GameplayLevelSelection vẫn giữ level hiện tại (static) nên chỉ cần load lại scene (sau khi màn đen che kín).
            LoadGameplayAfterCoverAsync();
        }

        private void HandleNextLevel()
        {
            if (!IsServer || !_canGoNext || _isChangingScene) return;

            LevelSO next = FindNextLevel();
            if (next == null) return;

            string mapId = !string.IsNullOrWhiteSpace(next.ID) ? next.ID : next.name;
            if (!GameplayLevelSelection.Prepare(next, mapId)) return;
            SyncSnapshotMapId(mapId); // FindNextLevel tính từ Snapshot.MapId: không cập nhật thì Next lần sau lặp lại cùng level.
            _isChangingScene = true;

            // Client phải Prepare đúng level mới trước khi scene event tới
            // (cùng connection nên ClientRpc luôn được xử lý trước scene load).
            PrepareLevelClientRpc(mapId);
            NotifyHostActionClientRpc(HostAction.NextLevel);

            _gameResumeEvent.Raise();
            LoadGameplayAfterCoverAsync();
        }

        [ClientRpc]
        private void PrepareLevelClientRpc(string mapId)
        {
            // Host đã Prepare riêng ở HandleNextLevel.
            if (IsServer) return;

            foreach (LevelSO level in _levelOrder)
            {
                if (level == null) continue;
                if (GameplayLevelSelection.Prepare(level, mapId))
                {
                    SyncSnapshotMapId(mapId);
                    return;
                }
            }
            Debug.LogWarning($"[LevelSummaryButton] Client không tìm thấy level '{mapId}' trong _levelOrder.");
        }

        private static void SyncSnapshotMapId(string mapId)
        {
            if (GameplaySessionData.Snapshot != null) GameplaySessionData.Snapshot.MapId = mapId;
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
