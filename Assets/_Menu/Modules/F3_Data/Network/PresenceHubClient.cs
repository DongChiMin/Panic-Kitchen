using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace PanicKitchen.Menu.Data
{
    public class PresenceHubClient : IDisposable
    {
        private const char RecordSeparator = '\u001e';

        private ClientWebSocket _webSocket;
        private CancellationTokenSource _cts;
        private bool _isConnected;
        private bool _isConnecting;
        private SynchronizationContext _mainContext;

        public bool IsConnected => _isConnected && _webSocket != null && _webSocket.State == WebSocketState.Open;

        public event Action<FriendRequestDto> OnReceiveFriendRequest;
        public event Action<LobbyInviteDto> OnReceiveLobbyInvite;
        public event Action<ServerNotificationDto> OnReceiveServerNotification;
        public event Action<string> OnUserIsOnline;
        public event Action<string> OnUserIsOffline;
        public event Action<string, string> OnUserStatusChanged;

        public PresenceHubClient()
        {
            _mainContext = SynchronizationContext.Current;
        }

        public async Task ConnectAsync()
        {
            if (IsConnected || _isConnecting)
            {
                Debug.Log("[PresenceHubClient] Already connected.");
                return;
            }

            if (_mainContext == null)
                _mainContext = SynchronizationContext.Current;

            string token = UserSession.AccessToken;
            if (string.IsNullOrEmpty(token))
            {
                Debug.LogWarning("[PresenceHubClient] AccessToken is null or empty. Skipping connect.");
                return;
            }

            Disconnect();
            _isConnecting = true;

            _cts = new CancellationTokenSource();
            _webSocket = new ClientWebSocket();

            try
            {
                string baseUrl = ApiConfig.BaseServerUrl;
                string wsUrl = baseUrl.Replace("https://", "wss://").Replace("http://", "ws://");
                string hubUri = $"{wsUrl}/hubs/presence?access_token={Uri.EscapeDataString(token)}";

                Debug.Log($"[PresenceHubClient] Connecting to {wsUrl}/hubs/presence...");
                await _webSocket.ConnectAsync(new Uri(hubUri), _cts.Token);

                // Send SignalR Handshake
                string handshake = $"{{\"protocol\":\"json\",\"version\":1}}{RecordSeparator}";
                byte[] handshakeBytes = Encoding.UTF8.GetBytes(handshake);
                await _webSocket.SendAsync(new ArraySegment<byte>(handshakeBytes), WebSocketMessageType.Text, true, _cts.Token);

                _isConnected = true;
                Debug.Log("[PresenceHubClient] Handshake sent, connected!");

                // Start Listen loop
                _ = ReceiveLoopAsync(_cts.Token);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PresenceHubClient] Connect error: {ex.Message}");
                _isConnected = false;
            }
            finally
            {
                _isConnecting = false;
            }
        }

        public void Disconnect()
        {
            DisconnectAsync().GetAwaiter().GetResult();
        }

        public async Task DisconnectAsync()
        {
            _isConnected = false;
            var socket = _webSocket;
            var cts = _cts;
            _webSocket = null;
            _cts = null;
            try
            {
                if (socket != null && socket.State == WebSocketState.Open)
                {
                    // Send the close frame before cancelling the receive loop.
                    // Do not wait for the server handshake on Unity's main thread.
                    using var closeTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(1));
                    await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Closing", closeTimeout.Token)
                        .ConfigureAwait(false);
                }
            }
            catch { }
            finally
            {
                try { cts?.Cancel(); } catch { }
                socket?.Abort();
                socket?.Dispose();
                cts?.Dispose();
            }
        }

        public async Task SendUpdateStatusAsync(int status, string roomId = null)
        {
            if (!IsConnected) return;

            try
            {
                string roomParam = string.IsNullOrEmpty(roomId) ? "null" : $"\"{roomId}\"";
                string json = $"{{\"type\":1,\"target\":\"UpdateStatus\",\"arguments\":[{status},{roomParam}]}}{RecordSeparator}";
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                await _webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PresenceHubClient] SendUpdateStatus error: {ex.Message}");
            }
        }

        private async Task ReceiveLoopAsync(CancellationToken token)
        {
            var socket = _webSocket;
            var buffer = new byte[8192];
            var ms = new MemoryStream();

            try
            {
                while (!token.IsCancellationRequested && socket != null && socket.State == WebSocketState.Open)
                {
                    var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), token);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        Debug.Log("[PresenceHubClient] Server closed connection.");
                        break;
                    }

                    ms.Write(buffer, 0, result.Count);

                    if (result.EndOfMessage)
                    {
                        string raw = Encoding.UTF8.GetString(ms.ToArray());
                        ms.SetLength(0);

                        string[] messages = raw.Split(RecordSeparator, StringSplitOptions.RemoveEmptyEntries);
                        foreach (var msg in messages)
                        {
                            HandleMessage(msg);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (!token.IsCancellationRequested)
                {
                    Debug.LogWarning($"[PresenceHubClient] Receive loop terminated: {ex.Message}");
                }
            }
            finally
            {
                if (ReferenceEquals(_webSocket, socket)) _isConnected = false;
                ms.Dispose();
            }
        }

        private void HandleMessage(string json)
        {
            if (string.IsNullOrWhiteSpace(json) || json == "{}") return;

            try
            {
                // Ping message: {"type":6}
                if (json.Contains("\"type\":6") || json.Contains("\"type\": 6"))
                {
                    _ = SendPingPongAsync();
                    return;
                }

                // Check invocation target:
                // e.g. {"type":1,"target":"ReceiveLobbyInvite","arguments":[{...}]}
                if (json.Contains("\"ReceiveServerNotification\""))
                {
                    int argStart = json.IndexOf("\"arguments\":[", StringComparison.Ordinal);
                    string itemJson = argStart >= 0 ? ExtractFirstJsonObject(json, argStart) : null;
                    if (!string.IsNullOrEmpty(itemJson))
                    {
                        var notification = JsonUtility.FromJson<ServerNotificationDto>(itemJson);
                        if (notification != null)
                        {
                            notification.Normalize();
                            DispatchToMain(() => OnReceiveServerNotification?.Invoke(notification));
                        }
                    }
                }
                else if (json.Contains("\"ReceiveLobbyInvite\""))
                {
                    int argStart = json.IndexOf("\"arguments\":[", StringComparison.Ordinal);
                    if (argStart >= 0)
                    {
                        string itemJson = ExtractFirstJsonObject(json, argStart);
                        if (!string.IsNullOrEmpty(itemJson))
                        {
                            var invite = JsonUtility.FromJson<LobbyInviteDto>(itemJson);
                            if (invite != null)
                            {
                                invite.Normalize();
                                Debug.Log($"[PresenceHubClient] Successfully received Lobby Invite for room {invite.LobbyCode} from {invite.SenderName}");
                                DispatchToMain(() => OnReceiveLobbyInvite?.Invoke(invite));
                            }
                        }
                    }
                }
                else if (json.Contains("\"ReceiveFriendRequest\""))
                {
                    int argStart = json.IndexOf("\"arguments\":[", StringComparison.Ordinal);
                    if (argStart >= 0)
                    {
                        string itemJson = ExtractFirstJsonObject(json, argStart);
                        if (!string.IsNullOrEmpty(itemJson))
                        {
                            var req = JsonUtility.FromJson<FriendRequestDto>(itemJson);
                            if (req != null)
                            {
                                req.Normalize();
                                Debug.Log($"[PresenceHubClient] Successfully received Friend Request from {req.FullName}");
                                DispatchToMain(() => OnReceiveFriendRequest?.Invoke(req));
                            }
                        }
                    }
                }
                else if (json.Contains("\"UserIsOnline\""))
                {
                    ExtractSingleStringArgument(json, userId => DispatchToMain(() => OnUserIsOnline?.Invoke(userId)));
                }
                else if (json.Contains("\"UserIsOffline\""))
                {
                    ExtractSingleStringArgument(json, userId => DispatchToMain(() => OnUserIsOffline?.Invoke(userId)));
                }
                else if (json.Contains("\"UserStatusChanged\""))
                {
                    ExtractTwoStringArguments(json, (userId, status) => DispatchToMain(() => OnUserStatusChanged?.Invoke(userId, status)));
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PresenceHubClient] Error parsing message: {ex.Message} -> {json}");
            }
        }

        private static string ExtractFirstJsonObject(string json, int searchStart = 0)
        {
            if (string.IsNullOrEmpty(json)) return null;

            int start = json.IndexOf('{', searchStart);
            if (start < 0) return null;

            int depth = 0;
            bool inString = false;
            bool escape = false;

            for (int i = start; i < json.Length; i++)
            {
                char c = json[i];
                if (escape)
                {
                    escape = false;
                    continue;
                }
                if (c == '\\')
                {
                    escape = true;
                    continue;
                }
                if (c == '"')
                {
                    inString = !inString;
                    continue;
                }
                if (!inString)
                {
                    if (c == '{')
                    {
                        depth++;
                    }
                    else if (c == '}')
                    {
                        depth--;
                        if (depth == 0)
                        {
                            return json.Substring(start, i - start + 1);
                        }
                    }
                }
            }
            return null;
        }

        private void ExtractSingleStringArgument(string json, Action<string> callback)
        {
            int argStart = json.IndexOf("\"arguments\":[\"", StringComparison.Ordinal);
            if (argStart >= 0)
            {
                int valStart = argStart + "\"arguments\":[\"".Length;
                int valEnd = json.IndexOf('"', valStart);
                if (valEnd > valStart)
                {
                    string val = json.Substring(valStart, valEnd - valStart);
                    callback?.Invoke(val);
                }
            }
        }

        private void ExtractTwoStringArguments(string json, Action<string, string> callback)
        {
            int argStart = json.IndexOf("\"arguments\":[", StringComparison.Ordinal);
            if (argStart < 0) return;

            int firstQuote = json.IndexOf('"', argStart + "\"arguments\":[".Length);
            if (firstQuote < 0) return;
            int secondQuote = json.IndexOf('"', firstQuote + 1);
            if (secondQuote < 0) return;

            string arg1 = json.Substring(firstQuote + 1, secondQuote - firstQuote - 1);

            int thirdQuote = json.IndexOf('"', secondQuote + 1);
            if (thirdQuote < 0) return;
            int fourthQuote = json.IndexOf('"', thirdQuote + 1);
            if (fourthQuote < 0) return;

            string arg2 = json.Substring(thirdQuote + 1, fourthQuote - thirdQuote - 1);

            callback?.Invoke(arg1, arg2);
        }

        private async Task SendPingPongAsync()
        {
            if (!IsConnected) return;
            try
            {
                string ping = $"{{\"type\":6}}{RecordSeparator}";
                byte[] bytes = Encoding.UTF8.GetBytes(ping);
                await _webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
            }
            catch { }
        }

        private void DispatchToMain(Action action)
        {
            if (_mainContext != null)
            {
                _mainContext.Post(_ => action(), null);
            }
            else
            {
                action();
            }
        }

        public void Dispose()
        {
            Disconnect();
        }
    }
}
