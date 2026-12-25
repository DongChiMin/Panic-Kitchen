using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using DongChiMin.Shared;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;

namespace PanicKitchen.Menu.Runtime
{
    public class LobbyController : MonoBehaviour
    {
        [SerializeField] private LobbyView view;
        [SerializeField] private MenuPanelEvent levelListPanelEvent;
        [SerializeField] private MenuPanelEvent friendPanelEvent;
        [SerializeField] private LobbyCharacterVisualManager visualManager;
        [SerializeField] private CharacterDatabaseSO characterDatabase;
        [SerializeField] private LevelDatabaseSO levelDatabase;

        private string _selectedMap = string.Empty; // chưa chọn level thì để trống, host phải chọn trước khi Start
        private bool _isLocalReady = false;
        private Coroutine _heartbeatCoroutine;
        private CharacterSelectView _cachedCharacterSelectView;
        private bool _isTransitioningToGameplay;
        private bool _isStartingGame;

        public string SelectedLevelName => _selectedMap;
        public bool IsStartingGame => _isStartingGame;

        private void Awake()
        {
            if (view == null) view = GetComponent<LobbyView>();
            if (visualManager == null) visualManager = GetComponentInChildren<LobbyCharacterVisualManager>(true);
            visualManager?.SetCharacterDatabase(characterDatabase);
            _cachedCharacterSelectView = GetComponentInChildren<CharacterSelectView>(true);
            EnsureLevelDatabase();
        }

        private void OnEnable()
        {
            _isTransitioningToGameplay = false;
            _isStartingGame = false;
            PanicKitchen.Feel.MusicEvents.Request(PanicKitchen.Feel.MusicCue.Lobby);
            if (view == null) view = GetComponent<LobbyView>();

            if (view != null)
            {
                if (view.Btn_Start != null) { view.Btn_Start.onClick.RemoveListener(OnStartGameClicked); view.Btn_Start.onClick.AddListener(OnStartGameClicked); }
                if (view.Btn_Ready != null) { view.Btn_Ready.onClick.RemoveListener(OnReadyClicked); view.Btn_Ready.onClick.AddListener(OnReadyClicked); }
                if (view.Btn_OutLobby != null) { view.Btn_OutLobby.onClick.RemoveListener(OnLeaveLobbyClicked); view.Btn_OutLobby.onClick.AddListener(OnLeaveLobbyClicked); }
                if (view.Btn_SelectLevel != null) { view.Btn_SelectLevel.onClick.RemoveListener(OnOpenSelectLevelClicked); view.Btn_SelectLevel.onClick.AddListener(OnOpenSelectLevelClicked); }
                if (view.Btn_CopyLobbyCode != null) { view.Btn_CopyLobbyCode.onClick.RemoveListener(OnCopyLobbyCodeClicked); view.Btn_CopyLobbyCode.onClick.AddListener(OnCopyLobbyCodeClicked); }
                if (view.Lv_View != null)
                {
                    var lvBtn = view.Lv_View.GetComponent<Button>();
                    if (lvBtn != null)
                    {
                        lvBtn.onClick.RemoveListener(OnOpenSelectLevelClicked);
                        lvBtn.onClick.AddListener(OnOpenSelectLevelClicked);
                    }
                }
                if (view.Btn_FriendList != null) { view.Btn_FriendList.onClick.RemoveListener(OnOpenInviteClicked); view.Btn_FriendList.onClick.AddListener(OnOpenInviteClicked); }

                if (view.PlayerSlots != null)
                {
                    foreach (var slot in view.PlayerSlots)
                    {
                        if (slot != null && slot.btnInvite != null)
                        {
                            slot.btnInvite.onClick.RemoveListener(OnOpenInviteClicked);
                            slot.btnInvite.onClick.AddListener(OnOpenInviteClicked);
                        }
                    }
                }
            }

            if (visualManager != null && view != null)
            {
                visualManager.SetLobbyView(view);
                visualManager.SetSpawnPoints(view.SpawnPoints);
                visualManager.UpdateVisualsFromList(LobbyNetworkManager.Instance != null ? LobbyNetworkManager.Instance.LobbyPlayers : null);
            }

            if (LobbyNetworkManager.Instance != null)
            {
                LobbyNetworkManager.Instance.OnPlayerListChanged += OnPlayerListChanged;
                LobbyNetworkManager.Instance.RebindMessageHandlers();
            }

            _pendingJoins.Clear();
            _starsPlayerCount = -1;
            if (LobbyInviteData.Instance != null) LobbyInviteData.Instance.OnJoinRequestAccepted += HandleJoinRequestAccepted;

            LevelProgressData.OnChanged += RefreshSelectedLevelStars;
            ResetUI();

            if (_cachedCharacterSelectView != null)
            {
                _cachedCharacterSelectView.Show();
            }

            if (LobbyData.Instance != null && LobbyData.Instance.IsHost)
            {
                _heartbeatCoroutine = StartCoroutine(HeartbeatRoutine());
                _ = RefreshAfterRoomReopensAsync();
            }

            _ = SetLobbyPresenceAsync();

            SendLocalPlayerInfo();
            UserSession.OnUsernameChanged += HandleLocalIdentityChanged;
            UserSession.OnAvatarUrlChanged += HandleLocalIdentityChanged;

            // Host vào lobby mà chưa có level: tự chọn theo level chơi gần nhất (không mở bảng chọn level nữa).
            if (LobbyData.Instance != null && LobbyData.Instance.IsHost && string.IsNullOrEmpty(_selectedMap)) AutoSelectLevel();
        }

        private async void AutoSelectLevel()
        {
            int maxUnlockedOrder = 1;
            ProfileResponseDto profile = await ProfileClient.GetProfileAsync();
            if (profile != null) maxUnlockedOrder = Mathf.Max(1, profile.MaxStage);
            if (this == null || !isActiveAndEnabled || !string.IsNullOrEmpty(_selectedMap) || _isStartingGame) return;
            if (LobbyData.Instance == null || !LobbyData.Instance.IsHost) return;

            PanicKitchen.Item.LevelSO level = PickAutoLevel(maxUnlockedOrder);
            if (level == null) return;
            string levelName = string.IsNullOrWhiteSpace(level.ID) ? "tutorial" : level.ID;
            SetSelectedLevel(levelName);

            // Ghi cả lên backend (như khi host tự chọn ở bảng level): client join sau đọc level từ phản hồi Join.
            string lobbyCode = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;
            if (string.IsNullOrEmpty(lobbyCode)) return;
            try
            {
                await LobbyManager.WhenBackendLobbyReopenedAsync();
                await LobbyApiClient.SetMapAsync(lobbyCode, levelName);
            }
            catch (System.Exception exception) { Debug.LogWarning($"[LobbyController] Could not sync auto-selected level: {exception.Message}"); }
        }

        // Chơi dở (chưa có sao) → chọn lại level đó; đã qua → level kế tiếp đã mở khoá; chưa chơi gì → level đầu tiên chưa có sao.
        private PanicKitchen.Item.LevelSO PickAutoLevel(int maxUnlockedOrder)
        {
            EnsureLevelDatabase();
            if (levelDatabase == null) return null;
            var ordered = new List<PanicKitchen.Item.LevelSO>();
            for (int c = 0; c < levelDatabase.ChapterCount; c++)
            {
                var chapter = levelDatabase.GetChapter(c);
                if (chapter == null) continue;
                foreach (var l in chapter.Levels)
                    if (l != null && !l.isDebug && !l.isTutorial) ordered.Add(l);
            }
            if (ordered.Count == 0) return null;

            // Mở khóa chỉ theo tiến trình; sao có sẵn ở level còn khóa (chơi cùng bạn bè) không làm nó mở.
            bool Unlocked(PanicKitchen.Item.LevelSO l) =>
                Mathf.Max(1, l.unlockOrder) <= maxUnlockedOrder;

            var last = FindLevel(LastPlayedLevelData.Get());
            int lastIndex = last != null ? ordered.IndexOf(last) : -1;
            // Level vừa chơi cùng bạn mà bản thân chưa mở khóa thì không tự chọn lại.
            if (lastIndex >= 0 && Unlocked(last))
            {
                if (LevelProgressData.GetStars(last.ID) <= 0) return last;
                for (int i = lastIndex + 1; i < ordered.Count; i++)
                    if (Unlocked(ordered[i])) return ordered[i];
                return last;
            }

            foreach (var l in ordered)
                if (Unlocked(l) && LevelProgressData.GetStars(l.ID) <= 0) return l;
            for (int i = ordered.Count - 1; i >= 0; i--)
                if (Unlocked(ordered[i])) return ordered[i];
            return ordered[0];
        }

        // Sao tốt nhất tải về / vừa cập nhật sau trận → vẽ lại thẻ level đang chọn.
        private void RefreshSelectedLevelStars()
        {
            var level = FindLevel(_selectedMap);
            if (view != null && level != null) view.SetLevelInfo(level);
        }

        private void OnDisable()
        {
            // Rời lobby về menu → nhạc menu; vào trận thì MusicDirector tự đổi theo scene Gameplay
            if (!_isStartingGame && !_isTransitioningToGameplay)
                PanicKitchen.Feel.MusicEvents.Request(PanicKitchen.Feel.MusicCue.Menu);
            LevelProgressData.OnChanged -= RefreshSelectedLevelStars;
            UserSession.OnUsernameChanged -= HandleLocalIdentityChanged;
            UserSession.OnAvatarUrlChanged -= HandleLocalIdentityChanged;
            if (LobbyInviteData.Instance != null) LobbyInviteData.Instance.OnJoinRequestAccepted -= HandleJoinRequestAccepted;
            if (view != null)
            {
                if (view.Btn_Start != null) view.Btn_Start.onClick.RemoveListener(OnStartGameClicked);
                if (view.Btn_Ready != null) view.Btn_Ready.onClick.RemoveListener(OnReadyClicked);
                if (view.Btn_OutLobby != null) view.Btn_OutLobby.onClick.RemoveListener(OnLeaveLobbyClicked);
                if (view.Btn_SelectLevel != null) view.Btn_SelectLevel.onClick.RemoveListener(OnOpenSelectLevelClicked);
                if (view.Btn_CopyLobbyCode != null) view.Btn_CopyLobbyCode.onClick.RemoveListener(OnCopyLobbyCodeClicked);
                if (view.Btn_FriendList != null) view.Btn_FriendList.onClick.RemoveListener(OnOpenInviteClicked);

                if (view.PlayerSlots != null)
                {
                    foreach (var slot in view.PlayerSlots)
                    {
                        if (slot != null && slot.btnInvite != null)
                        {
                            slot.btnInvite.onClick.RemoveListener(OnOpenInviteClicked);
                        }
                    }
                }
            }

            if (LobbyNetworkManager.Instance != null)
            {
                LobbyNetworkManager.Instance.OnPlayerListChanged -= OnPlayerListChanged;
            }

            if (_heartbeatCoroutine != null)
            {
                StopCoroutine(_heartbeatCoroutine);
                _heartbeatCoroutine = null;
            }

        }

        public void SetSelectedLevel(string levelName)
        {
            if (_isStartingGame || LobbyNetworkManager.Instance?.IsPreparingGame == true) return;
            ApplySelectedLevel(levelName);
            LobbyNetworkManager.Instance?.BroadcastSelectedMap(levelName);
        }

        private void OnCopyLobbyCodeClicked()
        {
            string lobbyCode = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;
            if (string.IsNullOrWhiteSpace(lobbyCode))
            {
                Debug.LogWarning("[LobbyController] Không thể copy LobbyID vì mã phòng đang trống.");
                return;
            }

            GUIUtility.systemCopyBuffer = lobbyCode;
            ToastData.Success("Lobby code copied!");
        }

        public void ApplySelectedLevelFromHost(string levelName)
        {
            if (LobbyNetworkManager.Instance?.IsPreparingGame == true) return;
            ApplySelectedLevel(levelName);
        }

        private void ApplySelectedLevel(string levelName)
        {
            _selectedMap = levelName;
            if (LobbyData.Instance != null)
            {
                LobbyData.Instance.SetSelectedMap(levelName);
            }
            if (view != null)
            {
                view.SetLevelName(levelName);
                var level = FindLevel(levelName);
                if (level != null)
                {
                    view.SetLevelInfo(level);
                }
            }
            UpdateUIWithPlayers(LobbyNetworkManager.Instance != null ? LobbyNetworkManager.Instance.LobbyPlayers : null);
        }

        private void ResetUI()
        {
            _isLocalReady = false;
            string code = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;
            _selectedMap = LobbyData.Instance != null && !string.IsNullOrEmpty(LobbyData.Instance.SelectedMap)
                ? LobbyData.Instance.SelectedMap
                : string.Empty;

            if (view != null)
            {
                view.SetLobbyCode(code);
                view.SetLevelName(_selectedMap);
                var level = FindLevel(_selectedMap);
                if (level != null)
                {
                    view.SetLevelInfo(level);
                }
                UpdateUIWithPlayers(LobbyNetworkManager.Instance != null ? LobbyNetworkManager.Instance.LobbyPlayers : null);
            }
        }

        public PanicKitchen.Item.LevelSO FindLevel(string levelName)
        {
            EnsureLevelDatabase();
            return levelDatabase != null ? levelDatabase.FindLevel(levelName) : null;
        }

        private void EnsureLevelDatabase()
        {
            if (levelDatabase != null) return;
#if UNITY_EDITOR
            levelDatabase = UnityEditor.AssetDatabase.LoadAssetAtPath<LevelDatabaseSO>(
                "Assets/_Menu/Modules/F3_Data/Level/LevelDatabase.asset");
#endif
        }

        // Đổi tên/avatar trong lúc đang ở lobby: gửi lại cho host để danh sách của mọi người cập nhật.
        private void HandleLocalIdentityChanged(string _) => SendLocalPlayerInfo();

        private void SendLocalPlayerInfo()
        {
            string username = !string.IsNullOrEmpty(UserSession.Username) ? UserSession.Username : "Chef";
            string avatarUrl = UserSession.AvatarUrl ?? string.Empty;
            LobbyNetworkManager.Instance?.SendPlayerInfo(username, avatarUrl, UserSession.UserId);
            // Vào phòng là báo luôn nhân vật đã lưu, không chờ người chơi bấm chọn lại.
            LobbyNetworkManager.Instance?.SendCharacterSelect(DongChiMin.Shared.CharacterSessionData.LocalCharacterIndex);
        }

        private async System.Threading.Tasks.Task SetLobbyPresenceAsync()
        {
            var lobbyCode = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;
            var hub = MenuRealtimeData.Instance?.HubClient;
            if (hub == null || string.IsNullOrEmpty(lobbyCode)) return;
            try { await hub.SendUpdateStatusAsync(OnlineStatus.InLobby, lobbyCode); }
            catch (System.Exception exception) { Debug.LogWarning($"[LobbyController] Could not update presence: {exception.Message}"); }
        }

        private int _starsPlayerCount = -1;
        private int _soundPlayerCount = -1;

        private void OnPlayerListChanged(List<PlayerLobbyState> players)
        {
            UpdateUIWithPlayers(players);

            // Âm "có người vào phòng": chỉ khi số người tăng so với lần trước (lần sync đầu khi mình mới vào thì bỏ qua)
            int playerCount = players != null ? players.Count : 0;
            if (_soundPlayerCount >= 0 && playerCount > _soundPlayerCount)
                PanicKitchen.Feel.UiSfxEvents.Play(PanicKitchen.Feel.UiSfx.PlayerJoined);
            else if (_soundPlayerCount >= 0 && playerCount < _soundPlayerCount)
                PanicKitchen.Feel.UiSfxEvents.Play(PanicKitchen.Feel.UiSfx.PlayerLeft);
            _soundPlayerCount = playerCount;

            // Mốc sao trên thẻ level đang chọn nhân theo số người: có người vào/rời (hoặc danh sách vừa sync lúc mới vào phòng)
            // thì vẽ lại thẻ, nếu không thẻ giữ mốc cũ cho tới lần chọn level kế tiếp.
            int count = Mathf.Max(1, players != null ? players.Count : 0);
            if (count == _starsPlayerCount) return;
            _starsPlayerCount = count;
            RefreshSelectedLevelStars();
        }

        // Slot "đang chờ người chơi vào": theo dõi người chơi mà host vừa đồng ý, tự gỡ khi họ vào hoặc hết thời gian chờ.
        // Dài hơn hạn 15s của phía người xin vào (LobbyManager.connectTimeoutSeconds) vài giây để không báo lỗi oan người vào sát giờ.
        private const float PendingJoinSeconds = 18f;

        private sealed class PendingJoin
        {
            public string UserId;
            public string PlayerName;
            public float ExpireAt;
        }

        private readonly List<PendingJoin> _pendingJoins = new();

        private void HandleJoinRequestAccepted(LobbyInviteDto request)
        {
            _pendingJoins.RemoveAll(p => p.UserId == request.SenderId);
            _pendingJoins.Add(new PendingJoin
            {
                UserId = request.SenderId,
                PlayerName = string.IsNullOrEmpty(request.SenderName) ? "The player" : request.SenderName,
                ExpireAt = Time.realtimeSinceStartup + PendingJoinSeconds
            });
            UpdateUIWithPlayers(LobbyNetworkManager.Instance != null ? LobbyNetworkManager.Instance.LobbyPlayers : null);
        }

        private void Update()
        {
            if (_pendingJoins.Count > 0 && _pendingJoins.Exists(p => p.ExpireAt <= Time.realtimeSinceStartup))
                UpdateUIWithPlayers(LobbyNetworkManager.Instance != null ? LobbyNetworkManager.Instance.LobbyPlayers : null);
        }

        /// <summary>
        /// Gỡ người đã vào phòng khỏi danh sách chờ; ai quá hạn mà chưa vào thì báo cho host. Trả số slot "đang vào" cần hiện.
        /// </summary>
        private int RefreshPendingJoins(IReadOnlyList<PlayerLobbyState> players)
        {
            // Người vừa kết nối gửi UserId chậm hơn một nhịp: trong lúc đó coi như một người đang chờ đã vào.
            int unidentified = 0;
            if (players != null)
            {
                foreach (var player in players)
                {
                    if (string.IsNullOrEmpty(player.UserId)) unidentified++;
                    else _pendingJoins.RemoveAll(p => string.Equals(p.UserId, player.UserId, System.StringComparison.OrdinalIgnoreCase));
                }
            }

            for (int i = _pendingJoins.Count - 1; i >= 0; i--)
            {
                if (_pendingJoins[i].ExpireAt > Time.realtimeSinceStartup) continue;
                string playerName = _pendingJoins[i].PlayerName;
                _pendingJoins.RemoveAt(i);
                if (unidentified == 0)
                    ToastData.Error($"{playerName} couldn't join the room. They may have lost connection or left the game.");
            }
            return Mathf.Max(0, _pendingJoins.Count - unidentified);
        }

        private void UpdateUIWithPlayers(IReadOnlyList<PlayerLobbyState> players)
        {
            if (view == null) return;

            int readyCount = 0;
            int total = players != null ? players.Count : 0;
            bool allClientsReady = true;

            ulong localId = NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClientId : 0;
            bool isHost = (LobbyData.Instance != null && LobbyData.Instance.IsHost) ||
                          (NetworkManager.Singleton != null && (NetworkManager.Singleton.IsServer || NetworkManager.Singleton.IsHost));

            int pendingJoins = RefreshPendingJoins(players);

            for (int i = 0; i < 4; i++)
            {
                if (players != null && i < players.Count)
                {
                    var p = players[i];
                    string pName = !string.IsNullOrEmpty(p.PlayerName) ? p.PlayerName : $"Player {p.ClientId}";
                    bool isSlotHost = (NetworkManager.Singleton != null && p.ClientId == NetworkManager.ServerClientId);
                    bool isLocal = (p.ClientId == localId);
                    string avatarUrl = !string.IsNullOrEmpty(p.AvatarUrl) ? p.AvatarUrl : (isLocal ? UserSession.AvatarUrl : string.Empty);

                    view.UpdateSlot(i, p.UserId, pName, avatarUrl, true, p.IsReady, isSlotHost, isLocal, isHost);

                    if (p.IsReady || isSlotHost) readyCount++;

                    if (!isSlotHost && !p.IsReady)
                    {
                        allClientsReady = false;
                    }

                    if (isLocal)
                    {
                        _isLocalReady = p.IsReady;
                    }
                }
                else
                {
                    view.UpdateSlot(i, string.Empty, string.Empty, string.Empty, false, false, false, false, isHost);
                }
            }

            view.SetReadyCount(readyCount, total);
            view.SetPendingJoins(isHost ? pendingJoins : 0);

            if (visualManager != null)
            {
                visualManager.UpdateVisualsFromList(players);
            }

            bool reopening = isHost && LobbyManager.IsReopeningBackendLobby;
            bool canStart = isHost && !_isStartingGame && !reopening && total > 0 && allClientsReady && FindLevel(_selectedMap) != null;
            view.UpdateButtons(isHost, canStart, _isLocalReady, !allClientsReady, reopening);
        }

        private async System.Threading.Tasks.Task RefreshAfterRoomReopensAsync()
        {
            try { await LobbyManager.WhenBackendLobbyReopenedAsync(); }
            catch
            {
                if (this != null && isActiveAndEnabled)
                    DongChiMin.Shared.ToastData.Error("Couldn't reopen the lobby. Start will try again.");
            }

            if (this != null && isActiveAndEnabled)
                UpdateUIWithPlayers(LobbyNetworkManager.Instance?.LobbyPlayers);
        }

        private async void OnReadyClicked()
        {
            if (_isStartingGame || LobbyNetworkManager.Instance?.IsPreparingGame == true) return;
            _isLocalReady = !_isLocalReady;
            LobbyNetworkManager.Instance?.SendReadyState(_isLocalReady);
            var lobbyCode = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;
            try
            {
                // Backend chỉ nhận ready khi lobby đang Pending — chờ end-game xong nếu vừa
                // quay về từ Level Summary, tránh trạng thái ready lệch giữa client và backend.
                await LobbyManager.WhenBackendLobbyReopenedAsync();
                var hub = MenuRealtimeData.Instance?.HubClient;
                if (hub != null) await hub.SetLobbyReadyAsync(lobbyCode, _isLocalReady);
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning($"[LobbyController] Could not sync ready state to server: {exception.Message}");
            }
            if (this == null) return; // Stop giữa chừng (Domain Reload tắt nên await vẫn chạy tiếp ở phiên sau)
            UpdateUIWithPlayers(LobbyNetworkManager.Instance?.LobbyPlayers);
        }

        // Domain Reload tắt: await dang dở của phiên Play trước vẫn chạy tiếp sau khi Stop → phải tự dừng.
        private bool IsStaleSession(int session) => this == null || DongChiMin.Shared.PlaySession.IsStale(session);

        private async void OnStartGameClicked()
        {
            if (_isStartingGame || _isTransitioningToGameplay) return;
            bool isHost = LobbyData.Instance != null && LobbyData.Instance.IsHost;
            if (!isHost) return;

            if (string.IsNullOrEmpty(_selectedMap))
            {
                OnOpenSelectLevelClicked();
                return;
            }

            var players = LobbyNetworkManager.Instance != null ? LobbyNetworkManager.Instance.LobbyPlayers : null;
            bool allClientsReady = true;
            if (players != null)
            {
                foreach (var p in players)
                {
                    if (p.ClientId != NetworkManager.ServerClientId && !p.IsReady)
                    {
                        allClientsReady = false;
                        break;
                    }
                }
            }

            if (!allClientsReady)
            {
                Debug.LogWarning("[LobbyController] Còn người chơi chưa sẵn sàng.");
                return;
            }

            var level = FindLevel(_selectedMap);
            if (level == null)
            {
                Debug.LogError($"[LobbyController] Level '{_selectedMap}' is not available in the local level database.");
                return;
            }

            string code = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;
            var lobbyNetwork = LobbyNetworkManager.Instance;
            if (string.IsNullOrEmpty(code) || lobbyNetwork == null) return;
            _isStartingGame = true;
            PanicKitchen.Feel.UiSfxEvents.Play(PanicKitchen.Feel.UiSfx.StartMatch);
            LobbyManager.NotifyGameplayStartRequested();
            bool backendStarted = false;
            int session = DongChiMin.Shared.PlaySession.Id;
            UpdateUIWithPlayers(players);
            try
            {
                // The UI can display its default level before anyone confirms it in the backend.
                // Nếu vừa quay về từ Level Summary, chờ backend mở lại lobby (Playing → Pending)
                // xong đã, nếu không SetMap sẽ bị từ chối.
                await LobbyManager.WhenBackendLobbyReopenedAsync();
                if (IsStaleSession(session)) return;
                await LobbyApiClient.SetMapAsync(code, _selectedMap);
                if (IsStaleSession(session)) return;
                if (!await lobbyNetwork.PrepareGameSessionAsync(code, _selectedMap, level))
                    throw new System.InvalidOperationException("A player did not receive the game session data.");
                if (IsStaleSession(session)) return;
                if (!lobbyNetwork.IsPreparedSessionValid)
                    throw new System.InvalidOperationException("The lobby changed while the game was starting.");
                await MenuRealtimeData.Instance.HubClient.StartLobbyGameAsync(code);
                if (IsStaleSession(session)) return;
                backendStarted = true;
                LastPlayedLevelData.Set(_selectedMap); // bỏ dở giữa chừng thì lần sau lobby vẫn chọn lại level này
                // Đợi màn đen che kín rồi mới đổi scene → lobby/gameplay không lộ trong lúc đen đang mờ vào.
                await PanicKitchen.UI.GameplayLoadingScreen.WhenCoveredAsync();
                if (IsStaleSession(session)) return;
                TransitionToGameplay();
            }
            catch (System.Exception exception)
            {
                if (IsStaleSession(session)) return;
                if (backendStarted)
                    await LobbyManager.LeaveLobbyAsync();
                else
                    lobbyNetwork.CancelGamePreparation();
                Debug.LogWarning($"[LobbyController] Server rejected game start: {exception.Message}");
                ServerNotificationData.Instance?.Add(new ServerNotificationDto
                {
                    Title = ServerNotificationTitle.FailedToJoinLobby,
                    Body = exception.Message
                });
            }
            finally
            {
                // Phiên Play đã đổi: không bắn event/cập nhật UI của phiên mới.
                if (!IsStaleSession(session) && !_isTransitioningToGameplay)
                {
                    LobbyManager.NotifyGameplayStartCancelled();
                    _isStartingGame = false;
                    UpdateUIWithPlayers(lobbyNetwork.LobbyPlayers);
                }
            }
        }

        private void OnLeaveLobbyClicked()
        {
            DongChiMin.Shared.ConfirmData.Ask("LEAVE LOBBY", "Are you sure you want to leave this lobby?", LeaveLobby, "LEAVE");
        }

        // Không che full màn hình: người chơi thấy chef đi bộ về chỗ cũ ở menu khi panel lobby đóng.
        private bool _isLeavingLobby;

        private async void LeaveLobby()
        {
            if (_isLeavingLobby) return;
            _isLeavingLobby = true;
            try
            {
                await LobbyManager.LeaveLobbyAsync();
                // LobbyUIController chuyển panel lobby → menu sau sự kiện ExitedLobby.
            }
            catch (System.Exception exception)
            {
                DongChiMin.Shared.ToastData.Error(exception.Message);
            }
            finally
            {
                _isLeavingLobby = false;
            }
        }

        private void OnOpenSelectLevelClicked()
        {
            if (_isStartingGame) return;
            if (LobbyData.Instance == null || !LobbyData.Instance.IsHost) return;
            levelListPanelEvent?.Raise(new MenuPanelCommand(MenuPanelAction.Open));
        }

        private void OnOpenInviteClicked()
        {
            if (_isStartingGame) return;
            friendPanelEvent?.Raise(new MenuPanelCommand(MenuPanelAction.Open));
        }

        private void OnDisconnectedFromHost()
        {
            ServerNotificationData.Instance?.Add(new ServerNotificationDto
            {
                Title = ServerNotificationTitle.FailedToJoinLobby,
                Body = "Connection to host lost or room has been disbanded"
            });
            _ = LobbyManager.LeaveLobbyAsync();
        }

        private IEnumerator HeartbeatRoutine()
        {
            var wait = new WaitForSeconds(15f);
            while (true)
            {
                yield return wait;
                string code = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;
                if (!string.IsNullOrEmpty(code))
                {
                    _ = LobbyApiClient.HeartbeatAsync(code);
                }
            }
        }
        private void TransitionToGameplay()
        {
            if (_isTransitioningToGameplay) return;
            if (GameFlowManager.Instance == null || !GameFlowManager.Instance.GoToGameplay())
                throw new System.InvalidOperationException("Could not start the network scene load.");
            _isTransitioningToGameplay = true;
        }

    }
}
