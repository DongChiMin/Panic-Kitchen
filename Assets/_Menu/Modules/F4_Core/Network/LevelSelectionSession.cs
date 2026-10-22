using System;
using System.Collections.Generic;
using PanicKitchen.Data;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PanicKitchen.UI
{
    // Lives across Lobby -> World Map -> Gameplay. Only the server owns selection/progression.
    public sealed class LevelSelectionSession : MonoBehaviour
    {
        public const string WorldScene = "LevelSelect_Scene";
        private const string StateMessage = "Levels.State";
        private const string RequestMessage = "Levels.Request";
        public static LevelSelectionSession Instance { get; private set; }
        public event Action Changed;
        public int UnlockedCount { get; private set; }
        public int SelectedIndex { get; private set; } = -1;
        public string HostName { get; private set; } = "Host";
        public bool IsLoading { get; private set; }
        public bool HasStarted { get; private set; }
        public bool IsHost => _network != null && _network.IsHost;
        private NetworkManager _network;
        private bool _inSelection;
        private bool _sceneReady;

        public static void EnsureCreated()
        {
            if (Instance != null) return;
            new GameObject("Level Selection Session").AddComponent<LevelSelectionSession>();
        }

        private void Awake()
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _network = NetworkManager.Singleton;
            _network.CustomMessagingManager.RegisterNamedMessageHandler(StateMessage, ReceiveState);
            _network.CustomMessagingManager.RegisterNamedMessageHandler(RequestMessage, ReceiveRequest);
            _network.SceneManager.OnLoadEventCompleted += LoadCompleted;
            _network.OnClientDisconnectCallback += Disconnected;
            SceneManager.sceneLoaded += SceneLoaded;
        }

        public void OpenWorldMap()
        {
            var lobby = LobbyNetworkManager.Instance;
            var catalog = LevelCatalog.Current;
            if (!IsHost || IsLoading || _inSelection || lobby == null || catalog == null || catalog.levels.Length == 0) return;
            foreach (var player in lobby.LobbyPlayers) if (!player.IsReady) return;
            if (lobby.LobbyPlayers.Count == 0) return;
            UnlockedCount = Mathf.Clamp(SessionManager.Current.lvMax, 1, catalog.levels.Length);
            HostName = SessionManager.Current.name ?? "Host";
            SelectedIndex = -1;
            _inSelection = true;
            _sceneReady = false;
            if (!LoadNetworkScene(WorldScene)) _inSelection = false;
            else HasStarted = true;
            Broadcast();
        }

        public void SelectLevel(int index)
        {
            if (!IsHost || !_inSelection || IsLoading || index < 0 || index >= UnlockedCount) return;
            SelectedIndex = index;
            ApplySelection();
            Broadcast();
        }

        public bool CanPlay => IsHost && _inSelection && _sceneReady && !IsLoading
            && SelectedIndex >= 0 && SelectedIndex < UnlockedCount;

        public void PlaySelected()
        {
            if (!CanPlay) return;
            var level = LevelCatalog.Current.levels[SelectedIndex];
            if (LoadNetworkScene(level.sceneName)) _inSelection = false;
            Broadcast();
        }

        private bool LoadNetworkScene(string scene)
        {
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError($"[Levels] Scene '{scene}' is missing from Build Settings.");
                return false;
            }
            var status = _network.SceneManager.LoadScene(scene, LoadSceneMode.Single);
            IsLoading = status == SceneEventProgressStatus.Started;
            if (!IsLoading) Debug.LogWarning($"[Levels] Could not load {scene}: {status}");
            return IsLoading;
        }

        private void LoadCompleted(string scene, LoadSceneMode mode, List<ulong> completed, List<ulong> timedOut)
        {
            if (!IsHost) return;
            IsLoading = false;
            _sceneReady = scene == WorldScene;
            // A peer that timed out cannot safely follow the next scene transition.
            foreach (ulong id in timedOut) if (id != NetworkManager.ServerClientId) _network.DisconnectClient(id);
            if (SelectedIndex >= 0 && scene == LevelCatalog.Current.levels[SelectedIndex].sceneName)
                SpawnGameplayPlayers(completed);
            Broadcast();
        }

        private void SpawnGameplayPlayers(List<ulong> clients)
        {
            var catalog = LevelCatalog.Current;
            if (catalog.gameplayPlayerPrefab == null) return;
            int slot = 0;
            foreach (ulong id in clients)
            {
                if (!_network.ConnectedClients.TryGetValue(id, out var client) || client.PlayerObject != null) continue;
                Vector3 position = catalog.levels[SelectedIndex].spawnOrigin + new Vector3((slot % 2) * 1.5f, 0, (slot / 2) * 1.5f);
                var player = Instantiate(catalog.gameplayPlayerPrefab, position, Quaternion.identity);
                player.GetComponent<NetworkObject>().SpawnAsPlayerObject(id, true);
                var appearance = player.GetComponent<PanicKitchen.Network.Gameplay.PlayerInputNetworkAdapter>();
                var data = RoomData.Instance?.RoomPlayers.Find(p => p.ClientId == id);
                if (appearance != null && data != null) appearance._playerColor.Value = GameFlowManager.GetCharacterColor(data.CharacterIndex);
                slot++;
            }
        }

        private void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "MainMenu_Scene") { Destroy(gameObject); return; }
            if (LevelCatalog.Current != null && Array.Exists(LevelCatalog.Current.levels, level => level.sceneName == scene.name))
            {
                // Gameplay also supports standalone testing. Hide its connection controls
                // when the existing lobby connection brings us here.
                foreach (var panel in FindObjectsByType<NetworkRolePanel>(FindObjectsSortMode.None))
                    panel.gameObject.SetActive(false);
                foreach (var manager in FindObjectsByType<NetworkManager>(FindObjectsSortMode.None))
                    if (manager != _network) Destroy(manager.gameObject);
            }
            if (scene.name != WorldScene || IsHost) return;
            using var writer = new FastBufferWriter(0, Allocator.Temp);
            _network.CustomMessagingManager.SendNamedMessage(RequestMessage, NetworkManager.ServerClientId, writer);
        }

        private void ReceiveRequest(ulong sender, FastBufferReader reader)
        {
            if (IsHost && _network.ConnectedClients.ContainsKey(sender)) Broadcast();
        }

        private void Broadcast()
        {
            if (!IsHost) return;
            using var writer = new FastBufferWriter(256, Allocator.Temp);
            writer.WriteValueSafe(UnlockedCount);
            writer.WriteValueSafe(SelectedIndex);
            writer.WriteValueSafe(IsLoading);
            writer.WriteValueSafe(new FixedString128Bytes(HostName.Length > 24 ? HostName.Substring(0, 24) : HostName));
            _network.CustomMessagingManager.SendNamedMessageToAll(StateMessage, writer, NetworkDelivery.ReliableSequenced);
            Changed?.Invoke();
        }

        private void ReceiveState(ulong sender, FastBufferReader reader)
        {
            if (IsHost || sender != NetworkManager.ServerClientId) return;
            reader.ReadValueSafe(out int unlocked);
            reader.ReadValueSafe(out int selected);
            reader.ReadValueSafe(out bool loading);
            reader.ReadValueSafe(out FixedString128Bytes host);
            int count = LevelCatalog.Current != null ? LevelCatalog.Current.levels.Length : 0;
            UnlockedCount = Mathf.Clamp(unlocked, 0, count);
            SelectedIndex = selected >= 0 && selected < UnlockedCount ? selected : -1;
            HostName = host.ToString();
            IsLoading = loading;
            ApplySelection();
            Changed?.Invoke();
        }

        private void ApplySelection()
        {
            if (RoomData.Instance != null && SelectedIndex >= 0)
                RoomData.Instance.SetSelectedMap(LevelCatalog.Current.levels[SelectedIndex].title);
        }

        public void Leave()
        {
            _network.Shutdown();
            RoomData.Instance?.Clear();
            SceneManager.LoadScene("MainMenu_Scene");
        }

        private void Disconnected(ulong id)
        {
            if (!IsHost && (id == _network.LocalClientId || id == NetworkManager.ServerClientId)
                && SceneManager.GetActiveScene().name == WorldScene) Leave();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            SceneManager.sceneLoaded -= SceneLoaded;
            if (_network == null) return;
            _network.OnClientDisconnectCallback -= Disconnected;
            if (_network.SceneManager != null) _network.SceneManager.OnLoadEventCompleted -= LoadCompleted;
            if (_network.CustomMessagingManager == null) return;
            _network.CustomMessagingManager.UnregisterNamedMessageHandler(StateMessage);
            _network.CustomMessagingManager.UnregisterNamedMessageHandler(RequestMessage);
        }
    }
}
