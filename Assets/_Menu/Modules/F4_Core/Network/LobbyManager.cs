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

        // Domain Reload tắt: static (event, task) sống sót qua các phiên Play → reset ở đầu mỗi phiên.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            EnteredLobby = null;
            ExitedLobby = null;
            LobbyOperationStarted = null;
            LobbyOperationFailed = null;
            GameplayStartRequested = null;
            GameplayStartCancelled = null;
            _endGameTask = Task.CompletedTask;
        }

        public static void NotifyGameplayStartRequested() => GameplayStartRequested?.Invoke();
        public static void NotifyGameplayStartCancelled() => GameplayStartCancelled?.Invoke();
        // Hạn chung cho một lần tạo / vào phòng (UGS → Relay → Netcode). Quá hạn thì dọn dẹp và báo lỗi thay vì treo màn loading.
        [SerializeField] private float connectTimeoutSeconds = 15f;
        // Vào phòng mà các bước trước đã ngốn gần hết hạn thì vẫn chừa chừng này giây cho bước kết nối Netcode cuối.
        private const float MinNetcodeConnectSeconds = 3f;
        private const string RelayTimeoutMessage = "The relay server didn't respond in time. Check your connection and try again.";

        /// <summary>Chờ <paramref name="task"/> tới <paramref name="deadline"/> (Time.realtimeSinceStartup). Quá hạn ném <see cref="TimeoutException"/>;
        /// kết quả về muộn bị bỏ qua.</summary>
        private static async Task WaitUntilAsync(Task task, float deadline, string timeoutMessage)
        {
            float remaining = Mathf.Max(0f, deadline - Time.realtimeSinceStartup);
            if (!task.IsCompleted && await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(remaining))) != task)
            {
                _ = task.ContinueWith(late => _ = late.Exception, TaskContinuationOptions.OnlyOnFaulted); // đã quan sát lỗi muộn
                throw new TimeoutException(timeoutMessage);
            }
            await task;
        }

        private static async Task<T> WaitUntilAsync<T>(Task<T> task, float deadline, string timeoutMessage)
        {
            await WaitUntilAsync((Task)task, deadline, timeoutMessage);
            return await task;
        }

        private static string DescribeConnectionError(Exception exception)
        {
            switch (exception)
            {
                case TimeoutException _:
                    return exception.Message;
                case RelayServiceException relay when relay.Reason == RelayExceptionReason.JoinCodeNotFound ||
                                                      relay.Reason == RelayExceptionReason.AllocationNotFound:
                    return "That room is no longer available.";
                case RequestFailedException _: // Relay, Authentication, Unity Services
                    return "Couldn't reach the relay server. Check your connection and try again.";
                default:
                    return exception.Message;
            }
        }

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
                var created = go.AddComponent<LobbyManager>();
                // Awake của Singleton tự hủy bản trùng: nếu có instance khác đã đăng ký thì dùng nó,
                // không trả về bản vừa bị Destroy (gọi StartCoroutine trên bản đó sẽ ném MissingReferenceException).
                return Instance != null ? Instance : created;
            }
            return Instance;
        }
        
        public static bool HasActiveLobbySession()
        {
            var lobbyData = LobbyData.Instance;
            if (lobbyData == null || string.IsNullOrEmpty(lobbyData.LobbyCode)) return false;

            NetworkManager networkManager = NetworkManager.Singleton;
            if (networkManager == null || !networkManager.IsListening) return false;

            return networkManager.IsServer || networkManager.IsConnectedClient;
        }
        public static void NotifyReturnedToLobby()
        {
            Debug.Log("[LobbyManager] Quay về lobby đang mở — mở lại UI ghép trận.");
            ReopenBackendLobbyAfterGame();
            EnteredLobby?.Invoke();
        }
        private static void ReopenBackendLobbyAfterGame()
        {
            var lobbyData = LobbyData.Instance;
            if (lobbyData == null || !lobbyData.IsHost || string.IsNullOrEmpty(lobbyData.LobbyCode)) return;

            _endGameTask = LobbyApiClient.EndGameAsync(lobbyData.LobbyCode);
        }

        private static Task _endGameTask = Task.CompletedTask;
        public static bool IsReopeningBackendLobby => !_endGameTask.IsCompleted;

        public static Task WhenBackendLobbyReopenedAsync()
        {
            if (_endGameTask.IsFaulted) ReopenBackendLobbyAfterGame();
            return _endGameTask;
        }

        private Task _ugsInitTask;
        private Task _ugsRefreshTask;

        protected override void Awake()
        {
            base.Awake();
            if (Instance == this)
            {
                transform.SetParent(null);
                DontDestroyOnLoad(gameObject);
                _ = WarmUpUgsAsync();
            }
        }

        private async Task WarmUpUgsAsync()
        {
            try { await EnsureUgsAsync(); }
            catch (Exception ex) { Debug.LogWarning($"[LobbyManager] UGS warm-up failed (will retry on demand): {ex.Message}"); }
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
            await EnsureUgsAsync();
            string requestToken = AuthenticationService.Instance.AccessToken;
            try
            {
                return await relayRequest();
            }
            catch (RelayServiceException exception) when (exception.Reason == RelayExceptionReason.Unauthorized)
            {
                Debug.LogWarning($"[LobbyManager] Relay rejected the UGS token ({exception.Message}). {DescribeUgsToken(requestToken)}. Renewing the cached UGS session and retrying once.");
                await RefreshUgsAfterRelayUnauthorizedAsync(requestToken);
                try
                {
                    return await relayRequest();
                }
                catch (RelayServiceException retryException) when (retryException.Reason == RelayExceptionReason.Unauthorized)
                {
                    Debug.LogWarning($"[LobbyManager] Relay rejected the renewed UGS token ({retryException.Message}). {DescribeUgsToken(AuthenticationService.Instance.AccessToken)}. Clearing the cached UGS session and signing in again.");
                    await ResetUgsSessionAsync();
                    return await relayRequest();
                }
            }
        }

        // Diagnostic: shows token expiry vs. local clock so clock skew / stale tokens are visible in the log.
        private static string DescribeUgsToken(string token)
        {
            var auth = AuthenticationService.Instance;
            string state = $"IsAuthorized={auth?.IsAuthorized}, PlayerId={auth?.PlayerId}, LocalUtc={DateTimeOffset.UtcNow:O}";
            try
            {
                string[] parts = token?.Split('.');
                if (parts == null || parts.Length != 3) return $"{state}, token=<none>";
                string payload = parts[1].Replace('-', '+').Replace('_', '/');
                payload = payload.PadRight((payload.Length + 3) / 4 * 4, '=');
                var claims = JObject.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(payload)));
                long? iat = claims.Value<long?>("iat");
                long? exp = claims.Value<long?>("exp");
                string iatText = iat.HasValue ? DateTimeOffset.FromUnixTimeSeconds(iat.Value).ToString("O") : "?";
                string expText = exp.HasValue ? DateTimeOffset.FromUnixTimeSeconds(exp.Value).ToString("O") : "?";
                return $"{state}, tokenIat={iatText}, tokenExp={expText}";
            }
            catch (Exception ex)
            {
                return $"{state}, token decode failed: {ex.Message}";
            }
        }

        private async Task ResetUgsSessionAsync()
        {
            var auth = AuthenticationService.Instance;
            if (auth == null)
                throw new Exception("Unity Authentication is unavailable while resetting the UGS session.");

            auth.SignOut();
            auth.ClearSessionToken();
            _ugsReady = false;
            await EnsureUgsAsync();
        }

        private Task RefreshUgsAfterRelayUnauthorizedAsync(string rejectedToken)
        {
            if (_ugsRefreshTask != null && !_ugsRefreshTask.IsCompleted)
                return _ugsRefreshTask;

            _ugsRefreshTask = DoRefreshUgsAfterRelayUnauthorizedAsync(rejectedToken);
            return _ugsRefreshTask;
        }

        private async Task DoRefreshUgsAfterRelayUnauthorizedAsync(string rejectedToken)
        {
            if (_ugsInitTask != null && !_ugsInitTask.IsCompleted)
                await _ugsInitTask;

            var auth = AuthenticationService.Instance;
            if (auth == null)
                throw new Exception("Unity Authentication is unavailable while renewing the Relay session.");

            if (HasUsableUgsToken() && auth.AccessToken != rejectedToken)
                return;

            auth.SignOut(); // Keep the cached session token and PlayerId.
            _ugsReady = false;
            await EnsureUgsAsync();

            if (auth.AccessToken == rejectedToken)
                throw new Exception("Unity Authentication returned the same access token rejected by Relay.");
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
            // Bấm Stop giữa chừng: Domain Reload tắt nên await này vẫn chạy tiếp ở phiên Play sau (lúc này `this` đã bị Destroy).
            int session = DongChiMin.Shared.PlaySession.Id;
            bool IsStale() => this == null || DongChiMin.Shared.PlaySession.IsStale(session);
            try
            {
                Debug.Log("[LobbyManager] Initializing Unity Services before creating Relay allocation.");
                float deadline = Time.realtimeSinceStartup + connectTimeoutSeconds;
                await WaitUntilAsync(EnsureUgsAsync(), deadline, RelayTimeoutMessage);
                if (IsStale()) return false;

                Allocation allocation = await WaitUntilAsync(ExecuteRelayRequestWithAuthRefreshAsync(
                    () => RelayService.Instance.CreateAllocationAsync(maxPlayers - 1)), deadline, RelayTimeoutMessage);
                if (IsStale()) return false;
                string relayJoinCode = await WaitUntilAsync(ExecuteRelayRequestWithAuthRefreshAsync(
                    () => RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId)), deadline, RelayTimeoutMessage);
                if (IsStale()) return false;

                Debug.Log("[LobbyManager] Relay allocation created. Registering lobby with backend.");
                var response = await LobbyApiClient.CreateLobbyAsync(relayJoinCode, maxPlayers);
                if (IsStale())
                {
                    // Phòng đã đăng ký trên backend nhưng phiên đã kết thúc: đóng lại thay vì để treo tới khi hết heartbeat.
                    if (response != null && !string.IsNullOrEmpty(response.LobbyCode))
                        _ = LobbyApiClient.CloseLobbyAsync(response.LobbyCode);
                    return false;
                }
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
                if (IsStale()) return false;
                Debug.LogWarning($"[LobbyManager] CreateLobby API error: {ex.Message}");
                onComplete?.Invoke(false, ex.Message);
                return false;
            }
            catch (Exception ex)
            {
                if (IsStale()) return false;
                Debug.LogException(ex);
                onComplete?.Invoke(false, $"Couldn't create the room. {DescribeConnectionError(ex)}");
                return false;
            }
            finally
            {
                _isCreating = false;
                if (!created && !IsStale()) LobbyOperationFailed?.Invoke();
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
            int session = DongChiMin.Shared.PlaySession.Id;
            bool IsStale() => this == null || DongChiMin.Shared.PlaySession.IsStale(session);

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                LobbyNetworkManager.Instance?.Shutdown();

            float deadline = Time.realtimeSinceStartup + connectTimeoutSeconds;
            int attempt = ++_joinAttempt;
            Task<LobbyResponseDto> membership = null; // khác null = có thể đã là thành viên trên backend, thất bại sau đó phải rời
            try
            {
                await WaitUntilAsync(EnsureUgsAsync(), deadline, RelayTimeoutMessage);
                if (IsStale()) return false;

                membership = LobbyApiClient.JoinLobbyAsync(lobbyCode);
                var response = await WaitUntilAsync(membership, deadline, "The server didn't respond in time. Please try again.");
                if (IsStale()) return false;
                if (response == null || string.IsNullOrEmpty(response.RelayJoinCode))
                {
                    FinishJoin(false, "Không tìm thấy dữ liệu phòng hoặc mã Relay không hợp lệ.");
                    return false;
                }

                JoinAllocation joinAlloc = await WaitUntilAsync(ExecuteRelayRequestWithAuthRefreshAsync(
                    () => RelayService.Instance.JoinAllocationAsync(response.RelayJoinCode)), deadline, RelayTimeoutMessage);
                if (IsStale()) return false;

                LobbyData.EnsureInstance().SetupAsClient(response.LobbyCode, response.SessionId, response.RelayJoinCode, response.MaxPlayers);
                LobbyData.Instance.SetSelectedMap(response.SelectedMap);

                BindNetworkCallbacks();
                StartTimeoutCheck(Mathf.Max(MinNetcodeConnectSeconds, deadline - Time.realtimeSinceStartup));

                if (LobbyNetworkManager.Instance != null)
                {
                    if (!LobbyNetworkManager.Instance.StartClient(joinAlloc))
                        throw new InvalidOperationException("Could not start the lobby connection.");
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
                if (IsStale()) return false;
                await AbortJoinAsync(membership, lobbyCode, attempt);
                if (IsStale()) return false;
                FinishJoin(false, ex.Message);
                return false;
            }
            catch (Exception ex)
            {
                if (IsStale()) return false;
                Debug.LogException(ex);
                await AbortJoinAsync(membership, lobbyCode, attempt);
                if (IsStale()) return false;
                FinishJoin(false, $"Couldn't join the room. {DescribeConnectionError(ex)}");
                return false;
            }
        }

        private int _joinAttempt;

        // Vào phòng dở dang (Relay lỗi / quá hạn): tắt Netcode và rời phòng trên backend, nếu không host vẫn thấy
        // một thành viên không bao giờ kết nối và người này kẹt trong phòng cũ.
        private async Task AbortJoinAsync(Task<LobbyResponseDto> membership, string lobbyCode, int attempt)
        {
            CancelTimeoutCheck();
            UnbindNetworkCallbacks();
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                LobbyNetworkManager.Instance?.Shutdown();
            if (membership == null) return;

            Task leave = LeaveAfterFailedJoinAsync(membership, lobbyCode, attempt);
            // Chờ có hạn để lần thử lại ngay sau đó không bị lệnh rời phòng này đuổi ra; quá hạn thì cho chạy nền.
            await Task.WhenAny(leave, Task.Delay(TimeSpan.FromSeconds(3)));
        }

        private async Task LeaveAfterFailedJoinAsync(Task<LobbyResponseDto> membership, string lobbyCode, int attempt)
        {
            try
            {
                if (await membership == null) return;
                if (attempt != _joinAttempt) return; // người chơi đã thử vào phòng lại: lần mới tự quản lý
                await LobbyApiClient.LeaveLobbyAsync(lobbyCode);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[LobbyManager] Cleanup after failed join: {exception.Message}");
            }
        }

        private async Task<bool> InternalLeaveLobbyAsync(Action<bool, string> onComplete,
            bool notifyExit = true, bool requireServerLeave = false)
        {
            string code  = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;
            bool   isHost = LobbyData.Instance != null && LobbyData.Instance.IsHost;
            int session = DongChiMin.Shared.PlaySession.Id;
            bool IsStale() => this == null || DongChiMin.Shared.PlaySession.IsStale(session);

            // Client rời phòng: ngắt Netcode TRƯỚC khi gọi backend. Nếu chờ backend, host có thể bấm Return to Lobby / Retry trong lúc đó
            // và kéo người đã bấm rời quay lại phòng; danh sách của host cũng cập nhật ngay. (Đổi phòng thì phải chắc backend đã cho rời.)
            if (!isHost && !requireServerLeave)
            {
                LobbyNetworkManager.Instance?.PrepareForShutdown();
                LobbyNetworkManager.Instance?.Shutdown();
            }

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
                    if (IsStale()) return false;
                    if (requireServerLeave)
                    {
                        Debug.LogWarning($"[LobbyManager] Could not leave old lobby: {ex.Message}");
                        onComplete?.Invoke(false, ex.Message);
                        return false;
                    }
                }
            }

            if (IsStale()) return false; // phiên Play đã kết thúc giữa chừng: không đụng tới NetworkManager/LobbyData của phiên mới
            LobbyNetworkManager.Instance?.PrepareForShutdown();
            _endGameTask = Task.CompletedTask;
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

            if (IsStale()) return false;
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
                string reason = NetworkManager.Singleton.DisconnectReason; // lý do host từ chối (phòng đầy, ván đang bắt đầu...)
                CancelTimeoutCheck();
                UnbindNetworkCallbacks();
                LobbyNetworkManager.Instance?.Shutdown();

                string code = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;
                if (!string.IsNullOrEmpty(code))
                    _ = LobbyApiClient.LeaveLobbyAsync(code);

                FinishJoin(false, string.IsNullOrEmpty(reason)
                    ? "Couldn't connect to the host, or the host closed the connection."
                    : reason);
            }
        }

        private void StartTimeoutCheck(float seconds)
        {
            CancelTimeoutCheck();
            _timeoutCoroutine = StartCoroutine(TimeoutCoroutine(seconds));
        }

        private void CancelTimeoutCheck()
        {
            if (_timeoutCoroutine != null)
            {
                StopCoroutine(_timeoutCoroutine);
                _timeoutCoroutine = null;
            }
        }

        private IEnumerator TimeoutCoroutine(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            _timeoutCoroutine = null;
            UnbindNetworkCallbacks();
            LobbyNetworkManager.Instance?.Shutdown();

            string code = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;
            if (!string.IsNullOrEmpty(code))
                _ = LobbyApiClient.LeaveLobbyAsync(code);

            FinishJoin(false, "Connecting to the room timed out. Check your connection and try again.");
        }

        private void FinishJoin(bool success, string error)
        {
            _isConnecting = false;
            if (!success)
            {
                LobbyData.Instance?.Clear(); // mã phòng chưa vào được không được sót lại, nếu không máy này tưởng đang ở trong phòng
                LobbyOperationFailed?.Invoke();
            }
            if (_switchingLobby)
            {
                _switchingLobby = false;
                if (!success) ExitedLobby?.Invoke();
            }
            var cb = _pendingJoinCallback;
            _pendingJoinCallback = null;
            cb?.Invoke(success, error);
        }
    }
}
