using System.Collections.Generic;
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
        [Tooltip("Dự phòng khi scene không có LevelChangeController. Bình thường Next Level dùng LevelChangeController.Levels " +
                 "(danh sách đầy đủ) để không bị lệch như trước — list này từng chỉ có 2 level nên Next Level bị khoá.")]
        [SerializeField] private LevelSO[] _levelOrder;

        [Header("Scene Names")]
        [SerializeField] private string _mainMenuScene = "MainMenu_Scene";
        [SerializeField] private string _gameplayScene = "Gameplay";

        /// <summary>Để menu tạm dừng gọi chung luồng "về lobby" với nút Return to Lobby của màn tổng kết.</summary>
        public static LevelSummaryButtonController Instance { get; private set; }

        /// <summary>Host đưa cả phòng về lobby (client chuyển scene theo). Client gọi sẽ bị bỏ qua.</summary>
        public void ReturnToLobby() => HandleReturnToRoom();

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
                RefreshNextButton();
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
        }

        // Tính lại lúc hiện bảng tổng kết: lúc spawn LevelChangeController có thể chưa sẵn sàng.
        private void HandleSummaryReceived(LevelSummaryResult _) => RefreshNextButton();

        private void RefreshNextButton()
        {
            // Không còn level kế thì khóa nút Next Level thay vì bấm rồi chẳng xảy ra gì.
            if (_btnNextLevel != null) _btnNextLevel.interactable = FindNextLevel() != null;
        }

        // ===== Host-only handlers =====

        private void HandleReturnToRoom()
        {
            if (!IsServer) return;

            // Bỏ pause (timeScale là global, không tự reset khi đổi scene).
            _gameResumeEvent.Raise();
            GameplayCarryCleanup.Server_ReleaseAllCarriedItems();

            // Netcode SceneManager: host load thì mọi client tự chuyển theo.
            NetworkManager.SceneManager.LoadScene(_mainMenuScene, UnityEngine.SceneManagement.LoadSceneMode.Single);
        }

        private void HandleRetry()
        {
            if (!IsServer) return;

            _gameResumeEvent.Raise();
            GameplayCarryCleanup.Server_ReleaseAllCarriedItems();
            // GameplayLevelSelection vẫn giữ level hiện tại (static) nên chỉ cần load lại scene.
            NetworkManager.SceneManager.LoadScene(_gameplayScene, UnityEngine.SceneManagement.LoadSceneMode.Single);
        }

        private void HandleNextLevel()
        {
            if (!IsServer) return;

            LevelSO next = FindNextLevel();
            if (next == null) return;

            string mapId = GetMapId(next);
            if (!PrepareLocally(next, mapId)) return;

            // Client phải Prepare đúng level mới trước khi scene event tới
            // (cùng connection nên ClientRpc luôn được xử lý trước scene load).
            PrepareLevelClientRpc(mapId);

            _gameResumeEvent.Raise();
            GameplayCarryCleanup.Server_ReleaseAllCarriedItems();
            NetworkManager.SceneManager.LoadScene(_gameplayScene, UnityEngine.SceneManagement.LoadSceneMode.Single);
        }

        [ClientRpc]
        private void PrepareLevelClientRpc(string mapId)
        {
            // Host đã Prepare riêng ở HandleNextLevel.
            if (IsServer) return;

            foreach (LevelSO level in OrderedLevels())
            {
                if (string.Equals(GetMapId(level), mapId, System.StringComparison.OrdinalIgnoreCase) && PrepareLocally(level, mapId))
                    return;
            }
            Debug.LogWarning($"[LevelSummaryButton] Client không tìm thấy level '{mapId}' trong danh sách level.");
        }

        private static string GetMapId(LevelSO level) => !string.IsNullOrWhiteSpace(level.ID) ? level.ID : level.name;

        private static bool PrepareLocally(LevelSO level, string mapId)
        {
            if (level == null || !GameplayLevelSelection.Prepare(level, mapId)) return false;
            // Snapshot.MapId phải theo level đang chơi, nếu không lần Next Level sau tính từ level cũ (lặp lại level).
            if (DongChiMin.Shared.GameplaySessionData.Snapshot != null)
                DongChiMin.Shared.GameplaySessionData.Snapshot.MapId = mapId;
            return true;
        }

        /// <summary>Danh sách level (bỏ debug) sắp theo unlockOrder, ưu tiên danh sách đầy đủ của LevelChangeController.</summary>
        private List<LevelSO> OrderedLevels()
        {
            IEnumerable<LevelSO> source = LevelChangeController.Instance != null && LevelChangeController.Instance.Levels != null &&
                                          LevelChangeController.Instance.Levels.Count > 0
                ? LevelChangeController.Instance.Levels
                : (IEnumerable<LevelSO>)(_levelOrder ?? new LevelSO[0]);

            var result = new List<LevelSO>();
            foreach (LevelSO level in source)
                if (level != null && !level.isDebug && !result.Contains(level)) result.Add(level);
            // Sort ổn định theo unlockOrder (List.Sort không ổn định → dùng index phụ).
            var indexed = new List<(LevelSO level, int index)>();
            for (int i = 0; i < result.Count; i++) indexed.Add((result[i], i));
            indexed.Sort((a, b) =>
            {
                int byOrder = Mathf.Max(0, a.level.isTutorial ? 0 : a.level.unlockOrder)
                    .CompareTo(Mathf.Max(0, b.level.isTutorial ? 0 : b.level.unlockOrder));
                return byOrder != 0 ? byOrder : a.index.CompareTo(b.index);
            });
            result.Clear();
            foreach (var entry in indexed) result.Add(entry.level);
            return result;
        }

        private LevelSO FindNextLevel()
        {
            List<LevelSO> ordered = OrderedLevels();
            LevelSO current = GameplayLevelSelection.Resolve(null);
            int index = current != null ? ordered.IndexOf(current) : -1;
            if (index < 0)
            {
                string currentId = DongChiMin.Shared.GameplaySessionData.SelectedLevelName;
                for (int i = 0; i < ordered.Count; i++)
                {
                    if (string.Equals(GetMapId(ordered[i]), currentId, System.StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(ordered[i].name, currentId, System.StringComparison.OrdinalIgnoreCase))
                    {
                        index = i;
                        break;
                    }
                }
            }
            if (index < 0) return null;

            for (int i = index + 1; i < ordered.Count; i++)
                if (ordered[i].levelPrefab != null) return ordered[i]; // bỏ qua level "coming soon" chưa có map
            return null;
        }
    }
}
