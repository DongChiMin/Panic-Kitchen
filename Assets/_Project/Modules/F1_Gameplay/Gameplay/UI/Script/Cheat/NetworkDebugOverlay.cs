#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Text;
using PanicKitchen.Item;
using PanicKitchen.Network.Gameplay;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace PanicKitchen.Gameplay.UI
{
    /// <summary>
    /// Bảng debug mạng (chỉ Editor / Development Build) — bấm F3 để bật/tắt, có ở cả menu/lobby lẫn gameplay.
    /// Dùng khi playtest nhiều máy để chụp màn hình gửi kèm báo lỗi: vai trò, clientId, ping, scene, timeScale,
    /// level đã sẵn sàng chưa, nhân vật mình sở hữu đang cầm gì và vị trí đồ trên các station (so lệch host/client).
    /// IMGUI vì chỉ là công cụ debug, không phải UI game.
    /// </summary>
    public sealed class NetworkDebugOverlay : MonoBehaviour
    {
        private bool _visible;
        private bool _showItems;
        private GUIStyle _style;
        private readonly StringBuilder _sb = new StringBuilder(1024);
        private float _nextBuild;
        private string _cached = string.Empty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var go = new GameObject("[Debug] NetworkDebugOverlay");
            DontDestroyOnLoad(go);
            go.AddComponent<NetworkDebugOverlay>();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.f3Key.wasPressedThisFrame) _visible = !_visible;
            if (_visible && keyboard.f4Key.wasPressedThisFrame) _showItems = !_showItems;
        }

        private void OnGUI()
        {
            if (!_visible) return;
            if (_style == null)
            {
                // Nền đen đặc 80% để đọc được trên sàn bếp sáng màu.
                var background = new Texture2D(1, 1);
                background.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.8f));
                background.Apply();
                _style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.UpperLeft, fontSize = 15, richText = false, wordWrap = true,
                    padding = new RectOffset(10, 10, 8, 8)
                };
                _style.normal.textColor = Color.white;
                _style.normal.background = background;
            }

            if (Time.unscaledTime >= _nextBuild)
            {
                _nextBuild = Time.unscaledTime + 0.25f;
                _cached = BuildText();
            }

            var content = new GUIContent(_cached);
            float width = Mathf.Min(560f, Screen.width - 20f);
            float height = Mathf.Min(_style.CalcHeight(content, width), Screen.height - 20f);
            GUI.Label(new Rect(10, 10, width, height), content, _style);
        }

        private string BuildText()
        {
            _sb.Clear();
            _sb.AppendLine("[F3] Network debug   [F4] item positions");
            _sb.AppendLine($"Scene: {SceneManager.GetActiveScene().name}   timeScale: {Time.timeScale:0.##}   FPS: {(1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime)):0}");

            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening)
            {
                _sb.AppendLine("Netcode: not running");
                return _sb.ToString();
            }

            string role = nm.IsHost ? "HOST" : nm.IsServer ? "SERVER" : "CLIENT";
            _sb.AppendLine($"Role: {role}   LocalClientId: {nm.LocalClientId}   Connected: {nm.IsConnectedClient}");
            if (nm.NetworkConfig.NetworkTransport is UnityTransport transport && !nm.IsServer)
                _sb.AppendLine($"RTT to host: {transport.GetCurrentRtt(NetworkManager.ServerClientId)} ms");
            if (nm.IsServer)
            {
                _sb.Append("Clients:");
                foreach (ulong id in nm.ConnectedClientsIds)
                {
                    _sb.Append($" {id}");
                    if (id != NetworkManager.ServerClientId && nm.NetworkConfig.NetworkTransport is UnityTransport t)
                        _sb.Append($"({t.GetCurrentRtt(id)}ms)");
                }
                _sb.AppendLine();
                _sb.AppendLine($"Level ready (server): {LevelLoader.IsCurrentLevelReady}");
            }
            _sb.AppendLine($"Spawned NetworkObjects: {nm.SpawnManager.SpawnedObjectsList.Count}");
            _sb.AppendLine($"Level: {(GameplayLevelSelection.Resolve(null) != null ? GameplayLevelSelection.Resolve(null).name : "-")}   " +
                           $"Snapshot map: {DongChiMin.Shared.GameplaySessionData.SelectedLevelName}");
            _sb.AppendLine($"Level ended: {LevelEndController.HasLevelEnded}");

            _sb.AppendLine("— Characters —");
            foreach (var player in FindObjectsByType<PlayerInputNetworkAdapter>(FindObjectsSortMode.None))
            {
                if (player == null || !player.IsSpawned) continue;
                var action = player.GetComponent<PlayerActionNetworkAdapter>();
                string carrying = "-";
                if (action != null && action.CarryingItem != null) carrying = action.CarryingItem.GetTransform().name;
                else if (player._isCarrying.Value) carrying = "(carrying)";
                Vector3 p = player.transform.position;
                _sb.AppendLine($"#{player.NetworkObjectId} owner={player.OwnerClientId}{(player.IsOwner ? " (me)" : "")} " +
                               $"ctrl={player.IsControlled} carry={carrying} pos=({p.x:0.00},{p.y:0.00},{p.z:0.00})");
            }

            if (_showItems)
            {
                _sb.AppendLine("— Items on stations (world pos) —");
                int shown = 0;
                foreach (var no in nm.SpawnManager.SpawnedObjectsList)
                {
                    if (no == null || no.transform.parent == null) continue;
                    if (no.GetComponent<PlayerInputNetworkAdapter>() != null) continue;
                    if (no.transform.parent.GetComponent<NetworkObject>() == null) continue;
                    if (no.transform.parent.GetComponent<PlayerActionNetworkAdapter>() != null) continue;
                    if (no.transform.parent.GetComponent<NetworkItemSpawner>() != null) continue; // item đang nằm trong pool
                    Vector3 p = no.transform.position;
                    _sb.AppendLine($"{no.name} on {no.transform.parent.name}: ({p.x:0.000},{p.y:0.000},{p.z:0.000})");
                    if (++shown >= 25) break;
                }
            }

            return _sb.ToString();
        }
    }
}
#endif
