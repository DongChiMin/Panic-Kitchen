using System.Collections.Generic;
using PanicKitchen.Data;
using PanicKitchen.UI;
using Unity.Netcode;
using UnityEngine;

public class LobbyController : MonoBehaviour
{
    [SerializeField] private LobbyView lobbyView;
    [SerializeField] private MapView   mapView;

    private string _selectedMap  = string.Empty;
    private bool   _isLocalReady = false;
    private bool   _isAllReady   = false;
    private bool   _nameSent     = false;

    private readonly List<GameObject> _spawnedObjects   = new List<GameObject>();
    private List<PlayerLobbyState>    _lastKnownPlayers = new List<PlayerLobbyState>();

    private void OnEnable()
    {
        if (lobbyView != null)
        {
            if (lobbyView.ReadyBtn != null) lobbyView.ReadyBtn.onClick.AddListener(OnReadyClicked);
            if (lobbyView.OutBtn   != null) lobbyView.OutBtn.onClick.AddListener(OnLeaveLobbyClicked);
        }

        if (mapView != null)
        {
            if (mapView.ConfirmBtn != null) mapView.ConfirmBtn.onClick.AddListener(OnMapConfirmed);
            if (mapView.BackBtn   != null) mapView.BackBtn.onClick.AddListener(OnMapBackClicked);
            BindMapButtons();
        }
    }

    private void OnDisable()
    {
        if (lobbyView != null)
        {
            if (lobbyView.ReadyBtn != null) lobbyView.ReadyBtn.onClick.RemoveListener(OnReadyClicked);
            if (lobbyView.OutBtn   != null) lobbyView.OutBtn.onClick.RemoveListener(OnLeaveLobbyClicked);
        }

        if (mapView != null)
        {
            if (mapView.ConfirmBtn != null) mapView.ConfirmBtn.onClick.RemoveListener(OnMapConfirmed);
            if (mapView.BackBtn   != null) mapView.BackBtn.onClick.RemoveListener(OnMapBackClicked);
        }

        if (LobbyNetworkManager.Instance != null)
        {
            LobbyNetworkManager.Instance.OnPlayerListChanged -= OnPlayerListChanged;
            LobbyNetworkManager.Instance.OnDisconnected      -= OnDisconnectedFromHost;
            LobbyNetworkManager.Instance.OnHostStartGame     -= OnGameStartedByHost;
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
        LobbyNetworkManager.Instance.OnHostStartGame     += OnGameStartedByHost;

        bool isHost = RoomData.Instance != null && RoomData.Instance.IsHost;
        if (isHost)
        {
            LobbyNetworkManager.Instance.StartHost();
            SendLocalPlayerName();
        }
        else
        {
            bool alreadyConnected = NetworkManager.Singleton != null
                && NetworkManager.Singleton.IsConnectedClient;

            if (alreadyConnected)
            {
                LobbyNetworkManager.Instance.RebindMessageHandlers();
                SendLocalPlayerName();
            }
            else
            {
                LobbyNetworkManager.Instance.StartClient();
            }
        }
    }

    private void ResetUI()
    {
        if (lobbyView == null) return;
        lobbyView.RefreshPlayerList(new List<(string, bool)>());
        lobbyView.UpdateReadyCount(0, 0);
        bool isHost = RoomData.Instance != null && RoomData.Instance.IsHost;
        lobbyView.UpdateReadyButtonState(isHost, false, false);
    }

    private void OnPlayerListChanged(List<PlayerLobbyState> players)
    {
        if (!_nameSent)
            SendLocalPlayerName();

        if (players == null || players.Count == 0)
        {
            ResetUI();
            return;
        }

        _lastKnownPlayers = players;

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

            if (isLocal) _isLocalReady = p.IsReady;
            if (p.IsReady) readyCount++;

            string displayName = !string.IsNullOrEmpty(p.PlayerName)
                ? p.PlayerName
                : $"Chef #{i + 1}";

            if (isLocal) displayName += " (Bạn)";
            
            viewPlayers.Add((displayName, p.IsReady));
            viewNames.Add(displayName);

            if (needRespawn)
                SpawnPlayerVisual(i, p.CharacterIndex);
        }

        _isAllReady = (readyCount == totalCount) && (totalCount > 0);

        lobbyView.UpdatePlayerNames(viewNames);
        lobbyView.RefreshPlayerList(viewPlayers);
        lobbyView.UpdateReadyCount(readyCount, totalCount);
        lobbyView.UpdateReadyButtonState(isHost, _isAllReady, _isLocalReady);
    }

    private async void SendLocalPlayerName()
    {
        if (_nameSent) return;
        _nameSent = true;
        
        string name = "Chef";
        var profile = await ProfileClient.GetProfileAsync();
        
        if (profile != null && !string.IsNullOrEmpty(profile.FullName))
        {
            name = profile.FullName;
        }
        else if (SessionManager.Current != null && !string.IsNullOrEmpty(SessionManager.Current.name))
        {
            name = SessionManager.Current.name;
        }

        LobbyNetworkManager.Instance?.SendPlayerInfo(name);
    }

    private void SpawnPlayerVisual(int slotIndex, int characterIndex)
    {
        if (lobbyView == null) return;

        Transform spawnPoint = lobbyView.GetSpawnPoint(slotIndex);
        if (spawnPoint == null) return;

        GameObject prefab = NetworkManager.Singleton != null
            ? NetworkManager.Singleton.NetworkConfig.PlayerPrefab
            : null;

        if (prefab == null) return;

        GameObject go = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation);
        go.SetActive(true);

        foreach (var rb in go.GetComponentsInChildren<Rigidbody>())
        {
            rb.isKinematic = true;
            rb.useGravity  = false;
        }

        var netObj = go.GetComponent<NetworkObject>();
        if (netObj != null) netObj.enabled = false;

        _spawnedObjects.Add(go);
    }

    private void DespawnAllPlayers()
    {
        foreach (var go in _spawnedObjects)
            if (go != null) Destroy(go);
        _spawnedObjects.Clear();
    }

    private void OnReadyClicked()
    {
        bool isHost = RoomData.Instance != null && RoomData.Instance.IsHost;

        if (isHost && _isAllReady)
        {
            if (mapView != null) mapView.gameObject.SetActive(true);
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

    private void BindMapButtons()
    {
        if (mapView == null || mapView.MapButtons == null) return;

        string[] mapNames = { "Kitchen 1", "Kitchen 2", "Kitchen 3" };
        for (int i = 0; i < mapView.MapButtons.Length; i++)
        {
            string name = (i < mapNames.Length) ? mapNames[i] : $"Map {i + 1}";
            mapView.MapButtons[i].onClick.AddListener(() =>
            {
                _selectedMap = name;
                mapView.SetSelectedMapName(name);
            });
        }
    }

    private void OnMapConfirmed()
    {
        if (string.IsNullOrEmpty(_selectedMap)) return;

        RoomData.Instance?.SetSelectedMap(_selectedMap);
        SaveLobbyDataToRoom();

        LobbyNetworkManager.Instance?.NotifyStartGame();
        GameFlowManager.Instance?.GoToGameplay();
    }

    private void OnMapBackClicked() => mapView.gameObject.SetActive(false);

    private void OnGameStartedByHost()
    {
        SaveLobbyDataToRoom();
        GameFlowManager.Instance?.GoToGameplay();
    }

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
