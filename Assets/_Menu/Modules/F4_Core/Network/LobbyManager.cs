using System;
using System.Collections;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using PanicKitchen.Core;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;
using PanicKitchen.Menu.Runtime;

namespace PanicKitchen.Menu.Core
{
    public sealed class LobbyManager : Singleton<LobbyManager>
    {
        public static event Action EnteredLobby;
        public static event Action ExitedLobby;
        public static event Action LobbyOperationStarted;
        public static event Action LobbyOperationFailed;
        public static event Action GameplayStartRequested;
        public static event Action GameplayStartCancelled;

        public static void NotifyGameplayStartRequested() => GameplayStartRequested?.Invoke();
        public static void NotifyGameplayStartCancelled() => GameplayStartCancelled?.Invoke();
        [SerializeField] private float connectTimeoutSeconds = 15f;

        private Coroutine _timeoutCoroutine;
        private Coroutine _heartbeatCoroutine;
        private Action<bool, string> _pendingJoinCallback;
        private bool _isConnecting = false;
        private bool _isCreating = false;
        private bool _switchingLobby;
        private bool _ugsReady = false;
        public bool IsConnecting => _isConnecting;

        public static LobbyManager EnsureInstance()
        {
            if (Instance == null)
            {
                var go = new GameObject("LobbyManager");
                return go.AddComponent<LobbyManager>();
            }
            return Instance;
        }

        /// <summary>
        /// Còn phiên lobby đang mở không: đã tạo/đã join lobby VÀ kết nối Netcode vẫn đang chạy.
        /// Dùng để quyết định mở UI nào sau khi MainMenu_Scene load xong — từ Gameplay quay về thì
        /// vào lại lobby ghép trận, còn lại (kể cả khi chủ phòng đã ngắt kết nối) thì vào menu chính.
        /// </summary>
        public static bool HasActiveLobbySession()
        {
            var lobbyData = LobbyData.Instance;
            if (lobbyData == null || string.IsNullOrEmpty(lobbyData.LobbyCode)) return false;

            NetworkManager networkManager = NetworkManager.Singleton;
            if (networkManager == null || !networkManager.IsListening) return false;

            return networkManager.IsServer || networkManager.IsConnectedClient;
        }

        /// <summary>
        /// Quay về lobby đang mở (Return to Room từ Level Summary): phiên lobby vẫn nguyên vẹn nên
        /// chỉ cần mở lại UI ghép trận — dùng chung đường event với lúc tạo/join lobby để
        /// LobbyUIController + LobbyController dựng lại đúng trạng thái.
        /// Event chỉ raise được từ trong class này nên phải đi qua helper.
        /// </summary>
        public static void NotifyReturnedToLobby()
        {
            Debug.Log("[LobbyManager] Quay về lobby đang mở — mở lại UI ghép trận.");
            ReopenBackendLobbyAfterGame();
            EnteredLobby?.Invoke();
        }

        /// <summary>
        /// Ván đã chạy xong nên backend đang giữ lobby ở trạng thái Playing: ở trạng thái đó
        /// SetMapAsync ("Map selection is closed after the game starts."), SetReadyAsync
        /// ("You are not a member of an open lobby.") và StartGameAsync ("Lobby is not pending.")
        /// đều bị từ chối → quay về lobby xong nhưng không start được ván thứ 2.
        /// Chỉ host gọi (endpoint kiểm tra HostUserId), chạy nền — lỗi chỉ log warning vì UI lobby
        /// vẫn mở được bình thường.
        /// </summary>
        private static void ReopenBackendLobbyAfterGame()
        {
            var lobbyData = LobbyData.Instance;
            if (lobbyData == null || !lobbyData.IsHost || string.IsNullOrEmpty(lobbyData.LobbyCode)) return;

            _endGameTask = LobbyApiClient.EndGameAsync(lobbyData.LobbyCode);
        }

        private static Task _endGameTask = Task.CompletedTask;

        /// <summary>
        /// Task mở lại lobby ở backend (xem <see cref="ReopenBackendLobbyAfterGame"/>). LobbyController
        /// chờ task này trước khi SetMap/Start để một cú click Start quá nhanh sau khi quay về không
        /// đua với request end-game.
        /// </summary>
        public static Task WhenBackendLobbyReopenedAsync() => _endGameTask ?? Task.CompletedTask;

        private Task _ugsInitTask;

        protected override void Awake()
        {
            base.Awake();
            if (Instance == this)
            {
                transform.SetParent(null);
                DontDestroyOnLoad(gameObject);
                _ = EnsureUgsAsync();
            }
        }

        private Task EnsureUgsAsync()
        {
            if (_ugsReady && HasUsableUgsToken())
                return Task.CompletedTask;

            if (_ugsInitTask != null && !_ugsInitTask.IsCompleted)
                return _ugsInitTask;

            _ugsInitTask = DoEnsureUgsAsync();
            return _ugsInitTask;
        }

        private async Task DoEnsureUgsAsync()
        {
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                {
                    var options = new InitializationOptions();
#if UNITY_EDITOR
                    string projectPath = Path.GetDirectoryName(Application.dataPath);
                    if (!string.IsNullOrEmpty(projectPath) && File.Exists(Path.Combine(projectPath, ".clone")))
                    {
                        string folderName = Path.GetFileName(projectPath);
                        int cloneIndex = folderName.LastIndexOf("_clone", StringComparison.OrdinalIgnoreCase);
                        string cloneTag = cloneIndex >= 0 ? folderName.Substring(cloneIndex + 1) : "clone_1";
                        cloneTag = System.Text.RegularExpressions.Regex.Replace(cloneTag, @"[^a-zA-Z0-9_\-]", "_");
                        if (cloneTag.Length > 20) cloneTag = cloneTag.Substring(0, 20);
                        options.SetProfile($"clone_{cloneTag}");
                    }
                    else
                    {
                        options.SetProfile("primary_editor");
                    }
#else
                    if (!string.IsNullOrEmpty(UserSession.UserId))
                    {
                        string safeId = System.Text.RegularExpressions.Regex.Replace(UserSession.UserId, @"[^a-zA-Z0-9_\-]", "");
                        if (safeId.Length > 20) safeId = safeId.Substring(0, 20);
                        options.SetProfile($"p_{safeId}");
                    }
#endif
                    await UnityServices.InitializeAsync(options);
                }

                if (AuthenticationService.Instance == null)
                    throw new Exception("Unity Authentication is unavailable after Unity Services initialization.");

                if (AuthenticationService.Instance.IsSignedIn && !HasUsableUgsToken())
                    AuthenticationService.Instance.SignOut();

                if (!AuthenticationService.Instance.IsAuthorized)
                {
                    // SignInAnonymouslyAsync resumes the cached UGS session when its access
                    // token expired, preserving the same UGS PlayerId.
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                }

                if (HasUsableUgsToken())
                {
                    Debug.Log($"[LobbyManager] UGS Ready. PlayerId: {AuthenticationService.Instance.PlayerId}, Profile: {AuthenticationService.Instance.Profile}");
                    _ugsReady = true;
                }
                else
                {
                    throw new Exception("Unity Authentication did not provide a valid access token.");
                }
            }
            catch (Exception ex)
            {
                _ugsInitTask = null;
                _ugsReady = false;
                Debug.LogError($"[LobbyManager] EnsureUgsAsync failed: {ex.Message}");
                throw;
            }
        }

        private static bool HasUsableUgsToken()
        {
            var auth = AuthenticationService.Instance;
            if (auth == null || !auth.IsAuthorized || string.IsNullOrEmpty(auth.AccessToken))
                return false;

            try
            {
                string[] parts = auth.AccessToken.Split('.');
                if (parts.Length != 3) return false;
                string payload = parts[1].Replace('-', '+').Replace('_', '/');
                payload = payload.PadRight((payload.Length + 3) / 4 * 4, '=');
                var claims = JObject.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(payload)));
                long? exp = claims.Value<long?>("exp");
                return exp.HasValue && DateTimeOffset.FromUnixTimeSeconds(exp.Value) > DateTimeOffset.UtcNow.AddSeconds(60);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LobbyManager] Could not read UGS token expiry: {ex.Message}");
                return false;
            }
        }

        private async Task<T> ExecuteRelayRequestWithAuthRefreshAsync<T>(Func<Task<T>> relayRequest)
        {
            try
            {
                return await relayRequest();
            }
            catch (RelayServiceException exception) when (exception.Reason == RelayExceptionReason.Unauthorized)
            {
                // Relay can reject a token as expired even when the local Authentication
                // SDK still reports it as authorized. Reauthenticate the cached UGS player
                // and retry this request once.
                Debug.LogWarning("[LobbyManager] Relay rejected the UGS token. Refreshing the cached UGS session and retrying once.");
                if (AuthenticationService.Instance == null) throw;

                AuthenticationService.Instance.SignOut();
                _ugsReady = false;
                _ugsInitTask = null;
                await EnsureUgsAsync();

                return await relayRequest();
            }
        }

        public static async Task<bool> CreateLobbyAsync(int maxPlayers = 4, Action<bool, string> onComplete = null)
        {
            return await EnsureInstance().InternalCreateLobbyAsync(maxPlayers, onComplete);
        }

        public static async Task<bool> JoinLobbyAsync(string lobbyCode, Action<bool, string> onComplete = null)
        {
            return await EnsureInstance().InternalJoinLobbyAsync(lobbyCode, onComplete);
        }

        public static async Task LeaveLobbyAsync(Action<bool, string> onComplete = null)
        {
            await EnsureInstance().InternalLeaveLobbyAsync(onComplete);
        }

        public static Task<bool> SwitchLobbyAsync(string lobbyCode, Action<bool, string> onComplete = null)
        {
            return EnsureInstance().InternalSwitchLobbyAsync(lobbyCode, onComplete);
        }

        private async Task<bool> InternalSwitchLobbyAsync(string lobbyCode, Action<bool, string> onComplete)
        {
            if (_isConnecting || _isCreating || _switchingLobby)
            {
                onComplete?.Invoke(false, "A lobby operation is already in progress.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(lobbyCode))
            {
                onComplete?.Invoke(false, "Lobby code is empty.");
                return false;
            }

            string currentCode = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : null;
            if (string.IsNullOrEmpty(currentCode))
                return await InternalJoinLobbyAsync(lobbyCode, onComplete);

            if (string.Equals(currentCode, lobbyCode.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                onComplete?.Invoke(true, null);
                return true;
            }

            _switchingLobby = true;
            try
            {
                // A host closes the old room on the backend before Netcode disconnects its members.
                if (!await InternalLeaveLobbyAsync(null, notifyExit: false, requireServerLeave: true))
                {
                    _switchingLobby = false;
                    onComplete?.Invoke(false, "Could not leave the current lobby.");
                    return false;
                }

                return await InternalJoinLobbyAsync(lobbyCode, onComplete);
            }
            catch (Exception ex)
            {
                _switchingLobby = false;
                Debug.LogException(ex);
                ExitedLobby?.Invoke();
                onComplete?.Invoke(false, ex.Message);
                return false;
            }
        }

        private async Task<bool> InternalCreateLobbyAsync(int maxPlayers, Action<bool, string> onComplete)
        {
            if (maxPlayers != 4)
            {
                onComplete?.Invoke(false, "Lobby luôn có tối đa 4 người chơi.");
                return false;
            }

            if (_isCreating || (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening))
            {
                const string error = "Đang tạo lobby hoặc bạn đã ở trong một lobby khác.";
                Debug.LogWarning($"[LobbyManager] Create lobby blocked: {error}");
                onComplete?.Invoke(false, error);
                return false;
            }

            if (string.IsNullOrWhiteSpace(UserSession.AccessToken))
            {
                const string error = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại trước khi tạo lobby.";
                Debug.LogWarning($"[LobbyManager] Create lobby blocked: {error}");
                onComplete?.Invoke(false, error);
                return false;
            }

            _isCreating = true;
            LobbyOperationStarted?.Invoke();
            bool created = false;
            try
            {
                Debug.Log("[LobbyManager] Initializing Unity Services before creating Relay allocation.");
                await EnsureUgsAsync();

                Allocation allocation = await ExecuteRelayRequestWithAuthRefreshAsync(
                    () => RelayService.Instance.CreateAllocationAsync(maxPlayers - 1));
                string relayJoinCode  = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

                Debug.Log("[LobbyManager] Relay allocation created. Registering lobby with backend.");
                var response = await LobbyApiClient.CreateLobbyAsync(relayJoinCode, maxPlayers);
                if (response == null || string.IsNullOrEmpty(response.LobbyCode))
                {
                    onComplete?.Invoke(false, "Không nhận được phản hồi hợp lệ từ máy chủ.");
                    return false;
                }

                LobbyData.EnsureInstance().SetupAsHost(response.LobbyCode, response.SessionId, relayJoinCode, response.MaxPlayers);

                if (LobbyNetworkManager.Instance == null || !LobbyNetworkManager.Instance.StartHost(allocation))
                {
                    try
                    {
                        await LobbyApiClient.CloseLobbyAsync(response.LobbyCode);
                    }
                    catch (Exception cleanupException)
                    {
                        Debug.LogWarning($"[LobbyManager] Failed to clean up lobby after host startup failure: {cleanupException.Message}");
                    }

                    LobbyData.Instance?.Clear();
                    onComplete?.Invoke(false, "Không thể khởi động host vì kết nối mạng đang chạy.");
                    return false;
                }

                StartHostHeartbeat(response.LobbyCode);

                EnteredLobby?.Invoke();

                created = true;
                onComplete?.Invoke(true, null);
                return true;
            }
            catch (LobbyApiException ex)
            {
                Debug.LogWarning($"[LobbyManager] CreateLobby API error: {ex.Message}");
                onComplete?.Invoke(false, ex.Message);
                return false;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                onComplete?.Invoke(false, $"Lỗi tạo phòng: {ex.Message}");
                return false;
            }
            finally
            {
                _isCreating = false;
                if (!created) LobbyOperationFailed?.Invoke();
            }
        }

        private async Task<bool> InternalJoinLobbyAsync(string lobbyCode, Action<bool, string> onComplete)
        {
            if (string.IsNullOrWhiteSpace(lobbyCode))
            {
                onComplete?.Invoke(false, "Mã phòng không được để trống.");
                return false;
            }

            lobbyCode = lobbyCode.Trim().ToUpperInvariant();

            if (_isConnecting)
            {
                onComplete?.Invoke(false, "Đang xử lý kết nối, vui lòng chờ.");
                return false;
            }

            _isConnecting = true;
            _pendingJoinCallback = onComplete;
            LobbyOperationStarted?.Invoke();

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                LobbyNetworkManager.Instance?.Shutdown();

            try
            {
                await EnsureUgsAsync();

                var response = await LobbyApiClient.JoinLobbyAsync(lobbyCode);
                if (response == null || string.IsNullOrEmpty(response.RelayJoinCode))
                {
                    FinishJoin(false, "Không tìm thấy dữ liệu phòng hoặc mã Relay không hợp lệ.");
                    return false;
                }

                JoinAllocation joinAlloc = await ExecuteRelayRequestWithAuthRefreshAsync(
                    () => RelayService.Instance.JoinAllocationAsync(response.RelayJoinCode));

                LobbyData.EnsureInstance().SetupAsClient(response.LobbyCode, response.SessionId, response.RelayJoinCode, response.MaxPlayers);
                LobbyData.Instance.SetSelectedMap(response.SelectedMap);

                BindNetworkCallbacks();
                StartTimeoutCheck();

                if (LobbyNetworkManager.Instance != null)
                {
                    LobbyNetworkManager.Instance.StartClient(joinAlloc);
                }
                else if (NetworkManager.Singleton != null)
                {
                    var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
                    if (transport != null)
                        transport.SetRelayServerData(new RelayServerData(joinAlloc, "dtls"));

                    if (NetworkManager.Singleton.NetworkConfig != null)
                        NetworkManager.Singleton.NetworkConfig.ConnectionApproval = true;

                    if (!NetworkManager.Singleton.StartClient())
                        throw new InvalidOperationException("Could not start the lobby connection.");
                }
                else
                    throw new InvalidOperationException("NetworkManager is unavailable.");

                return true;
            }
            catch (LobbyApiException ex)
            {
                CancelTimeoutCheck();
                UnbindNetworkCallbacks();
                FinishJoin(false, ex.Message);
                return false;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                CancelTimeoutCheck();
                UnbindNetworkCallbacks();
                FinishJoin(false, $"Lỗi tham gia phòng: {ex.Message}");
                return false;
            }
        }

        private async Task<bool> InternalLeaveLobbyAsync(Action<bool, string> onComplete,
            bool notifyExit = true, bool requireServerLeave = false)
        {
            string code  = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;
            bool   isHost = LobbyData.Instance != null && LobbyData.Instance.IsHost;

            if (!string.IsNullOrEmpty(code))
            {
                try
                {
                    if (isHost)
                        await LobbyApiClient.CloseLobbyAsync(code);
                    else
                        await LobbyApiClient.LeaveLobbyAsync(code);
                }
                catch (Exception ex)
                {
                    if (requireServerLeave)
                    {
                        Debug.LogWarning($"[LobbyManager] Could not leave old lobby: {ex.Message}");
                        onComplete?.Invoke(false, ex.Message);
                        return false;
                    }
                }
            }

            LobbyNetworkManager.Instance?.PrepareForShutdown();
            StopHostHeartbeat();
            if (LobbyNetworkManager.Instance != null)
                LobbyNetworkManager.Instance.Shutdown();

            if (LobbyData.Instance != null)
                LobbyData.Instance.Clear();

            try
            {
                var hub = MenuRealtimeData.Instance?.HubClient;
                if (hub != null) await hub.SendUpdateStatusAsync(OnlineStatus.Online);
            }
            catch { }

            if (notifyExit) ExitedLobby?.Invoke();

            onComplete?.Invoke(true, null);
            return true;
        }

        private void StartHostHeartbeat(string lobbyCode)
        {
            StopHostHeartbeat();
            _heartbeatCoroutine = StartCoroutine(HostHeartbeatRoutine(lobbyCode));
        }

        private void StopHostHeartbeat()
        {
            if (_heartbeatCoroutine == null) return;
            StopCoroutine(_heartbeatCoroutine);
            _heartbeatCoroutine = null;
        }

        private IEnumerator HostHeartbeatRoutine(string lobbyCode)
        {
            var wait = new WaitForSecondsRealtime(15f);
            while (LobbyData.Instance != null && LobbyData.Instance.IsHost && LobbyData.Instance.LobbyCode == lobbyCode)
            {
                _ = LobbyApiClient.HeartbeatAsync(lobbyCode);
                yield return wait;
            }
            _heartbeatCoroutine = null;
        }

        private void BindNetworkCallbacks()
        {
            if (NetworkManager.Singleton == null) return;
            NetworkManager.Singleton.OnClientConnectedCallback  -= OnNetcodeClientConnected;
            NetworkManager.Singleton.OnClientConnectedCallback  += OnNetcodeClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnNetcodeClientDisconnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += OnNetcodeClientDisconnected;
        }

        private void UnbindNetworkCallbacks()
        {
            if (NetworkManager.Singleton == null) return;
            NetworkManager.Singleton.OnClientConnectedCallback  -= OnNetcodeClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnNetcodeClientDisconnected;
        }

        private void OnNetcodeClientConnected(ulong clientId)
        {
            if (NetworkManager.Singleton == null) return;
            if (clientId != NetworkManager.Singleton.LocalClientId) return;

            CancelTimeoutCheck();
            UnbindNetworkCallbacks();

            EnteredLobby?.Invoke();

            FinishJoin(true, null);
        }

        private void OnNetcodeClientDisconnected(ulong clientId)
        {
            if (NetworkManager.Singleton == null) return;
            if (clientId == NetworkManager.Singleton.LocalClientId || clientId == NetworkManager.ServerClientId)
            {
                CancelTimeoutCheck();
                UnbindNetworkCallbacks();
                LobbyNetworkManager.Instance?.Shutdown();

                string code = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;
                if (!string.IsNullOrEmpty(code))
                    _ = LobbyApiClient.LeaveLobbyAsync(code);

                FinishJoin(false, "Không thể kết nối hoặc chủ phòng đã hủy kết nối.");
            }
        }

        private void StartTimeoutCheck()
        {
            CancelTimeoutCheck();
            _timeoutCoroutine = StartCoroutine(TimeoutCoroutine());
        }

        private void CancelTimeoutCheck()
        {
            if (_timeoutCoroutine != null)
            {
                StopCoroutine(_timeoutCoroutine);
                _timeoutCoroutine = null;
            }
        }

        private IEnumerator TimeoutCoroutine()
        {
            yield return new WaitForSecondsRealtime(connectTimeoutSeconds);
            UnbindNetworkCallbacks();
            LobbyNetworkManager.Instance?.Shutdown();

            string code = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;
            if (!string.IsNullOrEmpty(code))
                _ = LobbyApiClient.LeaveLobbyAsync(code);

            FinishJoin(false, "Quá thời gian kết nối tới phòng chơi.");
        }

        private void FinishJoin(bool success, string error)
        {
            _isConnecting = false;
            if (!success) LobbyOperationFailed?.Invoke();
            if (_switchingLobby)
            {
                _switchingLobby = false;
                if (!success)
                {
                    LobbyData.Instance?.Clear();
                    ExitedLobby?.Invoke();
                }
            }
            var cb = _pendingJoinCallback;
            _pendingJoinCallback = null;
            cb?.Invoke(success, error);
        }
    }
}
