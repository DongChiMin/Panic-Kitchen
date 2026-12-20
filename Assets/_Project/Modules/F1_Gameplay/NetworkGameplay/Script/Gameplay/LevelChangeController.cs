using System;
using System.Collections;
using System.Collections.Generic;
using PanicKitchen.Item;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    /// <summary>
    /// Host đề xuất đổi sang level khác từ màn tổng kết hoặc menu tạm dừng; chỉ khi MỌI client đồng ý mới chuyển thẳng
    /// sang level đó (nạp lại scene Gameplay như Retry/Next Level). Một client từ chối, hết thời gian chờ, host hủy
    /// hoặc client rời phòng thì đề xuất bị hủy và mọi người quay lại panel đang mở.
    ///
    /// Controller chỉ lo dữ liệu + đồng bộ; UI nằm ở <c>LevelChangePanelUI</c> và nghe các event bên dưới.
    /// </summary>
    public class LevelChangeController : NetworkBehaviour
    {
        public static LevelChangeController Instance { get; private set; }

        [Header("Data")]
        [Tooltip("Các level host được chọn. Nạp cùng asset trên mọi máy vì là scene reference.")]
        [SerializeField] private LevelSO[] _levels;
        [SerializeField] private GamePauseEvent _gameResumeEvent;
        [SerializeField] private string _gameplayScene = "Gameplay";
        [Tooltip("Quá thời gian này mà client chưa trả lời thì hủy đề xuất.")]
        [SerializeField] private float _voteTimeoutSeconds = 20f;

        public IReadOnlyList<LevelSO> Levels => _levels;

        /// <summary>Client: host vừa đề xuất đổi level (cần hiện popup Đồng ý/Từ chối).</summary>
        public event Action<LevelSO> ProposalReceived;
        /// <summary>Host: số client đã đồng ý / tổng số client cần đồng ý.</summary>
        public event Action<int, int> VoteProgressChanged;
        /// <summary>Mọi máy: đề xuất bị hủy (tham số là lý do hiển thị, có thể rỗng).</summary>
        public event Action<string> ProposalCancelled;

        // ----- server state -----
        private LevelSO _pending;
        private readonly HashSet<ulong> _accepted = new HashSet<ulong>();
        private Coroutine _timeout;

        public bool HasPendingProposal => _pending != null;

        private void Awake()
        {
            Instance = this;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            Instance = this;
            if (IsServer && NetworkManager != null)
            {
                _subscribedManager = NetworkManager;
                _subscribedManager.OnClientDisconnectCallback += HandleClientDisconnected;
            }
        }

        // NetworkManager sống qua scene: luôn gỡ callback kể cả khi despawn lúc shutdown hoặc bị huỷ ngoài Netcode.
        private NetworkManager _subscribedManager;

        private void UnsubscribeDisconnect()
        {
            if (_subscribedManager != null) _subscribedManager.OnClientDisconnectCallback -= HandleClientDisconnected;
            _subscribedManager = null;
        }

        public override void OnDestroy()
        {
            UnsubscribeDisconnect();
            base.OnDestroy();
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            UnsubscribeDisconnect();
            ResetServerState();
            if (Instance == this) Instance = null;
        }

        // ===== Host API =====

        /// <summary>Host gửi đề xuất. Không có client nào khác thì chuyển level ngay.</summary>
        public bool Host_Request(LevelSO level)
        {
            if (!IsServer || !IsSpawned || level == null || _pending != null) return false;

            _pending = level;
            _accepted.Clear();

            var remote = RemoteClientIds();
            if (remote.Count == 0)
            {
                Commit();
                return true;
            }

            ProposeClientRpc(GetMapId(level), new ClientRpcParams
            {
                Send = new ClientRpcSendParams { TargetClientIds = remote }
            });
            VoteProgressChanged?.Invoke(0, remote.Count);
            _timeout = StartCoroutine(TimeoutRoutine());
            return true;
        }

        public void Host_Cancel()
        {
            if (!IsServer || _pending == null) return;
            Cancel(string.Empty);
        }

        // ===== Client API =====

        /// <summary>Client trả lời đề xuất của host.</summary>
        public void Respond(bool accept) => RespondServerRpc(accept);

        [ServerRpc(RequireOwnership = false)]
        private void RespondServerRpc(bool accept, ServerRpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (_pending == null || sender == NetworkManager.ServerClientId) return;

            if (!accept)
            {
                Cancel($"{PlayerName(sender)} declined the level change");
                return;
            }

            _accepted.Add(sender);
            CheckVotes();
        }

        [ClientRpc]
        private void ProposeClientRpc(string mapId, ClientRpcParams rpcParams = default)
        {
            if (IsServer) return;
            LevelSO level = FindLevel(mapId);
            if (level == null)
            {
                Debug.LogWarning($"[LevelChange] Client không tìm thấy level '{mapId}' trong danh sách.");
                RespondServerRpc(false);
                return;
            }
            ProposalReceived?.Invoke(level);
        }

        [ClientRpc]
        private void CancelClientRpc(string reason)
        {
            ProposalCancelled?.Invoke(reason);
        }

        [ClientRpc]
        private void PrepareLevelClientRpc(string mapId)
        {
            if (IsServer) return; // host đã Prepare ở Commit
            PrepareLocally(FindLevel(mapId), mapId);
            _ = DongChiMin.Shared.SceneCover.CoverForGameplayAsync(); // che đen trước khi scene event tới
        }

        // ===== Server logic =====

        private void CheckVotes()
        {
            var remote = RemoteClientIds();
            int accepted = 0;
            foreach (ulong id in remote) if (_accepted.Contains(id)) accepted++;

            VoteProgressChanged?.Invoke(accepted, remote.Count);
            if (accepted >= remote.Count) Commit();
        }

        private void Commit()
        {
            LevelSO level = _pending;
            ResetServerState();
            if (level == null) return;

            string mapId = GetMapId(level);
            if (!PrepareLocally(level, mapId)) return;

            // Client phải Prepare đúng level mới trước khi scene event tới (cùng connection → ClientRpc xử lý trước).
            PrepareLevelClientRpc(mapId);

            if (_gameResumeEvent != null) _gameResumeEvent.Raise();
            LoadGameplayAfterCoverAsync();
        }

        // Che đen kín rồi mới đổi scene (client đã được PrepareLevelClientRpc báo che đen cùng lúc).
        private async void LoadGameplayAfterCoverAsync()
        {
            await DongChiMin.Shared.SceneCover.CoverForGameplayAsync();
            if (this == null || !IsServer || !IsSpawned) return;
            NetworkManager.SceneManager.LoadScene(_gameplayScene, UnityEngine.SceneManagement.LoadSceneMode.Single);
        }

        private void Cancel(string reason)
        {
            ResetServerState();
            CancelClientRpc(reason ?? string.Empty);
        }

        private void ResetServerState()
        {
            _pending = null;
            _accepted.Clear();
            if (_timeout != null)
            {
                StopCoroutine(_timeout);
                _timeout = null;
            }
        }

        private IEnumerator TimeoutRoutine()
        {
            // Unscaled: game đang pause (timeScale = 0) khi mở panel này.
            yield return new WaitForSecondsRealtime(_voteTimeoutSeconds);
            _timeout = null;
            if (_pending != null) Cancel("Some players did not respond in time");
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            if (_pending == null || clientId == NetworkManager.ServerClientId) return;
            _accepted.Remove(clientId);
            CheckVotes();
        }

        // ===== helpers =====

        private List<ulong> RemoteClientIds()
        {
            var ids = new List<ulong>();
            foreach (ulong id in NetworkManager.ConnectedClientsIds)
                if (id != NetworkManager.ServerClientId) ids.Add(id);
            return ids;
        }

        private static string GetMapId(LevelSO level) => !string.IsNullOrWhiteSpace(level.ID) ? level.ID : level.name;

        private LevelSO FindLevel(string mapId)
        {
            if (_levels == null) return null;
            // Không dùng Prepare để dò: nó đổi level đã chọn ngay cả khi người chơi sau đó từ chối.
            foreach (LevelSO level in _levels)
            {
                if (level != null && string.Equals(GetMapId(level), mapId, StringComparison.OrdinalIgnoreCase)) return level;
            }
            return null;
        }

        private static bool PrepareLocally(LevelSO level, string mapId)
        {
            if (level == null || !GameplayLevelSelection.Prepare(level, mapId)) return false;
            // Giữ snapshot phiên khớp với level đang chơi để Next Level tính từ đúng chỗ.
            if (DongChiMin.Shared.GameplaySessionData.Snapshot != null)
                DongChiMin.Shared.GameplaySessionData.Snapshot.MapId = mapId;
            return true;
        }

        private static string PlayerName(ulong clientId)
        {
            var snapshot = DongChiMin.Shared.GameplaySessionData.Snapshot;
            if (snapshot != null && snapshot.TryGetPlayer(clientId, out var player) && !string.IsNullOrEmpty(player.PlayerName))
                return player.PlayerName;
            return "A player";
        }
    }
}
