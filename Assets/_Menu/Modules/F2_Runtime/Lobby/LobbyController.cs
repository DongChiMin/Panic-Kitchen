using System.Collections.Generic;
using PanicKitchen.Data;
using PanicKitchen.UI;
using Unity.Netcode;
using UnityEngine;

public class LobbyController : MonoBehaviour
{
    [SerializeField] private LobbyView lobbyView;
    [SerializeField] private MapView   mapView;

    private bool   _isLocalReady = false;
    private bool   _isAllReady   = false;
    private bool   _nameSent     = false;
    private int _localCharacterIndex;
    private readonly List<int> _visualCharacters = new List<int>();

    private readonly List<GameObject> _spawnedObjects   = new List<GameObject>();

    private void OnEnable()
    {
        if (lobbyView != null)
        {
            lobbyView.CharacterStepRequested += OnCharacterStep;
            if (lobbyView.ReadyBtn != null) lobbyView.ReadyBtn.onClick.AddListener(OnReadyClicked);
            if (lobbyView.OutBtn   != null) lobbyView.OutBtn.onClick.AddListener(OnLeaveLobbyClicked);
        }


    }

    private void OnDisable()
    {
        if (lobbyView != null)
        {
            lobbyView.CharacterStepRequested -= OnCharacterStep;
            if (lobbyView.ReadyBtn != null) lobbyView.ReadyBtn.onClick.RemoveListener(OnReadyClicked);
            if (lobbyView.OutBtn   != null) lobbyView.OutBtn.onClick.RemoveListener(OnLeaveLobbyClicked);
        }


        if (LobbyNetworkManager.Instance != null)
        {
            LobbyNetworkManager.Instance.OnPlayerListChanged -= OnPlayerListChanged;
            LobbyNetworkManager.Instance.OnDisconnected      -= OnDisconnectedFromHost;
        }
    }

    private void Start()
    {
        if (mapView != null) mapView.gameObject.SetActive(false);

        if (lobbyView != null)
            lobbyView.SetLobbyCode(RoomData.Instance != null ? RoomData.Instance.LobbyCode : "???");

        ResetUI();

        if (LobbyNetworkManager.Instance == null)
        {
            Debug.LogWarning("[LobbyController] LobbyNetworkManager not found in scene.");
            return;
        }

        LobbyNetworkManager.Instance.OnPlayerListChanged += OnPlayerListChanged;
        LobbyNetworkManager.Instance.OnDisconnected      += OnDisconnectedFromHost;

        bool isHost = RoomData.Instance != null && RoomData.Instance.IsHost;
        if (isHost)
        {
            LobbyNetworkManager.Instance.StartHost();
            // Host kết nối thành công — gửi tên ngay lập tức
            SendLocalPlayerName();
        }
        else
        {
            // Client đã StartClient từ JoinLobbyController — chỉ rebind các message handlers
            bool alreadyConnected = NetworkManager.Singleton != null
                && NetworkManager.Singleton.IsConnectedClient;

            if (alreadyConnected)
            {
                LobbyNetworkManager.Instance.RebindMessageHandlers();
                SendLocalPlayerName();
            }
            else
            {
                LobbyNetworkManager.Instance.StartClient(); // dự phòng: trường hợp vào thẳng scene Lobby
                // Tên sẽ được gửi trong lần gọi OnPlayerListChanged đầu tiên (khi nhận được đồng bộ từ server)
            }
        }
    }

    private void ResetUI()
    {
        if (lobbyView == null) return;
        DespawnAllPlayers();
        lobbyView.UpdatePlayerNames(new List<string>());
        lobbyView.UpdateCharacterSelection(0, false);
        lobbyView.RefreshPlayerList(new List<(string, bool)>());
        lobbyView.UpdateReadyCount(0, 0);
        bool isHost = RoomData.Instance != null && RoomData.Instance.IsHost;
        lobbyView.UpdateReadyButtonState(isHost, false, false);
    }

    // --- Các Callback Mạng ---

    private void OnPlayerListChanged(List<PlayerLobbyState> players)
    {
        // Dự phòng: gửi tên khi nhận được đồng bộ đầu tiên (bao gồm cả trường hợp vào thẳng scene Lobby)
        if (!_nameSent)
            SendLocalPlayerName();

        if (players == null || players.Count == 0)
        {
            ResetUI();
            return;
        }

        SaveLobbyDataToRoom();

        ulong localId = NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClientId : 0;
        bool  isHost  = RoomData.Instance != null && RoomData.Instance.IsHost;

        int readyCount = 0;
        int totalCount = players.Count;
        var viewPlayers = new List<(string name, bool isReady)>();
        var viewNames = new List<string>();

        bool needRespawn = (_spawnedObjects.Count != players.Count);
        if (needRespawn) DespawnAllPlayers();

        for (int i = 0; i < players.Count; i++)
        {
            var p = players[i];
            bool isLocal = p.ClientId == localId;

            if (isLocal)
            {
                _isLocalReady = p.IsReady;
                _localCharacterIndex = p.CharacterIndex;
                lobbyView.UpdateCharacterSelection(p.CharacterIndex, true);
            }
            if (p.IsReady) readyCount++;

            // Dùng PlayerName từ SessionManager — fallback "Chef #i" nếu chưa sync
            string displayName = !string.IsNullOrEmpty(p.PlayerName)
                ? p.PlayerName
                : $"Chef #{i + 1}";

            if (isLocal) displayName += " (Bạn)";
            
            viewPlayers.Add((displayName, p.IsReady));
            viewNames.Add(displayName);

            if (needRespawn)
                SpawnPlayerVisual(i, p.CharacterIndex);
            else if (_visualCharacters[i] != p.CharacterIndex)
            {
                if (_spawnedObjects[i] != null) Destroy(_spawnedObjects[i]);
                _spawnedObjects[i] = CreatePlayerVisual(i, p.CharacterIndex);
                _visualCharacters[i] = p.CharacterIndex;
            }
        }

        _isAllReady = (readyCount == totalCount) && (totalCount > 0);
        if (!_isAllReady && mapView != null) mapView.gameObject.SetActive(false);

        lobbyView.UpdatePlayerNames(viewNames);
        lobbyView.RefreshPlayerList(viewPlayers);
        lobbyView.UpdateReadyCount(readyCount, totalCount);
        lobbyView.UpdateReadyButtonState(isHost, _isAllReady, _isLocalReady);
    }

    private void SendLocalPlayerName()
    {
        _nameSent = true;
        string name = SessionManager.Current?.name ?? "Chef";
        LobbyNetworkManager.Instance?.SendPlayerInfo(name);
    }

    // --- Hiển thị Người chơi ---

    private void SpawnPlayerVisual(int slotIndex, int characterIndex)
    {
        _spawnedObjects.Add(CreatePlayerVisual(slotIndex, characterIndex));
        _visualCharacters.Add(characterIndex);
    }

    private GameObject CreatePlayerVisual(int slotIndex, int characterIndex)
    {
        if (lobbyView == null) return null;

        Transform spawnPoint = lobbyView.GetSpawnPoint(slotIndex);
        if (spawnPoint == null) return null;

        // Dùng PlayerPrefab từ NetworkManager — chỉ để hiển thị (visual-only), không spawn qua network
        GameObject prefab = NetworkManager.Singleton != null
            ? NetworkManager.Singleton.NetworkConfig.PlayerPrefab
            : null;

        var characters = GameFlowManager.Instance != null ? GameFlowManager.Instance.AvailableCharacters : null;
        bool hasModel = characters != null && characterIndex >= 0 && characterIndex < characters.Length
            && characters[characterIndex] != null && characters[characterIndex].ModelPrefab != null;
        if (hasModel) prefab = characters[characterIndex].ModelPrefab;
        if (prefab == null) return null;

        // Instantiate inactive so gameplay input/network scripts cannot run in the lobby.
        var staging = new GameObject("Preview staging");
        staging.SetActive(false);
        GameObject go = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation, staging.transform);
        foreach (var script in go.GetComponentsInChildren<MonoBehaviour>(true)) script.enabled = false;
        foreach (var collider in go.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        go.transform.SetParent(spawnPoint, true);
        Destroy(staging);
        go.SetActive(true);

        if (!hasModel)
        {
            var properties = new MaterialPropertyBlock();
            Color color = GameFlowManager.GetCharacterColor(characterIndex);
            foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
            {
                renderer.GetPropertyBlock(properties);
                properties.SetColor("_BaseColor", color);
                properties.SetColor("_Color", color);
                renderer.SetPropertyBlock(properties);
            }
        }

        foreach (var rb in go.GetComponentsInChildren<Rigidbody>())
        {
            rb.isKinematic = true;
            rb.useGravity  = false;
        }

        var netObj = go.GetComponent<NetworkObject>();
        if (netObj != null) netObj.enabled = false;

        return go;
    }

    private void DespawnAllPlayers()
    {
        foreach (var go in _spawnedObjects)
            if (go != null) Destroy(go);
        _spawnedObjects.Clear();
        _visualCharacters.Clear();
    }

    private void OnDestroy() => DespawnAllPlayers();

    private void OnCharacterStep(int direction)
    {
        int count = GameFlowManager.CharacterCount;
        LobbyNetworkManager.Instance?.SendCharacterSelection((_localCharacterIndex + direction + count) % count);
    }

    // --- Các Trình xử lý Nút bấm ---

    private void OnReadyClicked()
    {
        bool isHost = RoomData.Instance != null && RoomData.Instance.IsHost;

        if (isHost && _isAllReady)
        {
            LevelSelectionSession.Instance?.OpenWorldMap();
        }
        else
        {
            _isLocalReady = !_isLocalReady;
            LobbyNetworkManager.Instance?.SendReadyState(_isLocalReady);
        }
    }

    private void OnLeaveLobbyClicked()
    {
        LobbyNetworkManager.Instance?.Shutdown();
        RoomData.Instance?.Clear();
        GameFlowManager.Instance?.GoToMainMenu();
    }

    private void OnDisconnectedFromHost()
    {
        DespawnAllPlayers();
        GameFlowManager.Instance?.GoToMainMenu();
    }

    // --- Chọn Bản đồ ---

    private void SaveLobbyDataToRoom()
    {
        if (RoomData.Instance == null || LobbyNetworkManager.Instance == null) return;

        RoomData.Instance.RoomPlayers.Clear();
        foreach (var p in LobbyNetworkManager.Instance.LobbyPlayers)
        {
            RoomData.Instance.RoomPlayers.Add(new PlayerSessionData
            {
                ClientId       = p.ClientId,
                CharacterIndex = p.CharacterIndex
            });
        }
    }
}
