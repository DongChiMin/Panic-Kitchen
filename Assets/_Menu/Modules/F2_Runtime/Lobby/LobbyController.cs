using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;

namespace PanicKitchen.Menu.Runtime
{
    public class LobbyController : MonoBehaviour
    {
        [SerializeField] private LobbyView view;
        [SerializeField] private PanelController panelController;

        private string _selectedMap = string.Empty;
        private bool _isLocalReady = false;
        private Coroutine _heartbeatCoroutine;

        private void Awake()
        {
            if (view == null) view = GetComponent<LobbyView>();
            if (panelController == null) panelController = FindAnyObjectByType<PanelController>(FindObjectsInactive.Include);
        }

        private void OnEnable()
        {
            if (view == null) view = GetComponent<LobbyView>();
            if (panelController == null) panelController = FindAnyObjectByType<PanelController>(FindObjectsInactive.Include);

            if (view != null)
            {
                if (view.Btn_Start != null) { view.Btn_Start.onClick.RemoveListener(OnStartGameClicked); view.Btn_Start.onClick.AddListener(OnStartGameClicked); }
                if (view.Btn_Ready != null) { view.Btn_Ready.onClick.RemoveListener(OnReadyClicked); view.Btn_Ready.onClick.AddListener(OnReadyClicked); }
                if (view.Btn_OutLobby != null) { view.Btn_OutLobby.onClick.RemoveListener(OnLeaveLobbyClicked); view.Btn_OutLobby.onClick.AddListener(OnLeaveLobbyClicked); }
                if (view.Btn_SelectLevel != null) { view.Btn_SelectLevel.onClick.RemoveListener(OnOpenSelectLevelClicked); view.Btn_SelectLevel.onClick.AddListener(OnOpenSelectLevelClicked); }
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

            if (LobbyNetworkManager.Instance != null)
            {
                if (view != null) LobbyNetworkManager.Instance.SetSpawnPoints(view.SpawnPoints);
                LobbyNetworkManager.Instance.OnPlayerListChanged += OnPlayerListChanged;
                LobbyNetworkManager.Instance.OnDisconnected       += OnDisconnectedFromHost;
                LobbyNetworkManager.Instance.OnHostStartGame      += OnGameStartedByHost;
                LobbyNetworkManager.Instance.RebindMessageHandlers();
            }

            ResetUI();

            if (LobbyData.Instance != null && LobbyData.Instance.IsHost)
            {
                _heartbeatCoroutine = StartCoroutine(HeartbeatRoutine());
            }

            SendLocalPlayerInfo();
        }

        private void OnDisable()
        {
            if (view != null)
            {
                if (view.Btn_Start != null) view.Btn_Start.onClick.RemoveListener(OnStartGameClicked);
                if (view.Btn_Ready != null) view.Btn_Ready.onClick.RemoveListener(OnReadyClicked);
                if (view.Btn_OutLobby != null) view.Btn_OutLobby.onClick.RemoveListener(OnLeaveLobbyClicked);
                if (view.Btn_SelectLevel != null) view.Btn_SelectLevel.onClick.RemoveListener(OnOpenSelectLevelClicked);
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
                LobbyNetworkManager.Instance.OnDisconnected       -= OnDisconnectedFromHost;
                LobbyNetworkManager.Instance.OnHostStartGame      -= OnGameStartedByHost;
            }

            if (_heartbeatCoroutine != null)
            {
                StopCoroutine(_heartbeatCoroutine);
                _heartbeatCoroutine = null;
            }
        }

        public void SetSelectedLevel(string levelName)
        {
            _selectedMap = levelName;
            if (LobbyData.Instance != null)
            {
                LobbyData.Instance.SetSelectedMap(levelName);
            }
            if (view != null)
            {
                view.SetLevelName(levelName);
            }
            UpdateUIWithPlayers(LobbyNetworkManager.Instance != null ? LobbyNetworkManager.Instance.LobbyPlayers : null);
        }

        private void ResetUI()
        {
            _isLocalReady = false;
            string code = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;
            _selectedMap = LobbyData.Instance != null ? LobbyData.Instance.SelectedMap : string.Empty;

            if (view != null)
            {
                view.SetLobbyCode(code);
                view.SetLevelName(_selectedMap);
                UpdateUIWithPlayers(LobbyNetworkManager.Instance != null ? LobbyNetworkManager.Instance.LobbyPlayers : null);
            }
        }

        private void SendLocalPlayerInfo()
        {
            string username = !string.IsNullOrEmpty(UserSession.Username) ? UserSession.Username : "Chef";
            string avatarUrl = UserSession.AvatarUrl ?? string.Empty;
            LobbyNetworkManager.Instance?.SendPlayerInfo(username, avatarUrl);
        }

        private void OnPlayerListChanged(List<PlayerLobbyState> players)
        {
            UpdateUIWithPlayers(players);
            LobbyNetworkManager.Instance?.UpdateAllPlayers3DNames(players);
        }

        private void UpdateUIWithPlayers(IReadOnlyList<PlayerLobbyState> players)
        {
            if (view == null) return;

            int readyCount = 0;
            int total = players != null ? players.Count : 0;
            bool allClientsReady = true;

            ulong localId = NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClientId : 0;
            bool isHost = LobbyData.Instance != null && LobbyData.Instance.IsHost;

            for (int i = 0; i < 4; i++)
            {
                if (players != null && i < players.Count)
                {
                    var p = players[i];
                    string pName = !string.IsNullOrEmpty(p.PlayerName) ? p.PlayerName : $"Player {p.ClientId}";
                    bool isSlotHost = (NetworkManager.Singleton != null && p.ClientId == NetworkManager.ServerClientId);
                    bool isLocal = (p.ClientId == localId);
                    string avatarUrl = !string.IsNullOrEmpty(p.AvatarUrl) ? p.AvatarUrl : (isLocal ? UserSession.AvatarUrl : string.Empty);

                    view.UpdateSlot(i, pName, avatarUrl, true, p.IsReady, isSlotHost, isLocal);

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
                    view.UpdateSlot(i, string.Empty, string.Empty, false, false, false, false);
                }
            }

            view.SetReadyCount(readyCount, total);

            bool canStart = isHost && total > 0 && allClientsReady && !string.IsNullOrEmpty(_selectedMap);
            view.UpdateButtons(isHost, canStart, _isLocalReady);
        }

        private void OnReadyClicked()
        {
            _isLocalReady = !_isLocalReady;
            LobbyNetworkManager.Instance?.SendReadyState(_isLocalReady);
            UpdateUIWithPlayers(LobbyNetworkManager.Instance?.LobbyPlayers);
        }

        private async void OnStartGameClicked()
        {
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

            try
            {
                string code = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;
                if (!string.IsNullOrEmpty(code))
                {
                    await LobbyApiClient.StartGameAsync(code);
                }
            }
            catch { }

            LobbyNetworkManager.Instance?.NotifyStartGame();
            GameFlowManager.Instance?.GoToGameplay();
        }

        private async void OnLeaveLobbyClicked()
        {
            await LobbyManager.LeaveLobbyAsync();
        }

        private void OnOpenSelectLevelClicked()
        {
            if (panelController != null)
            {
                panelController.SetOnLobbyMenu(LobbyMenu.LevelList);
            }
        }

        private void OnOpenInviteClicked()
        {
            if (panelController != null)
            {
                panelController.SetOnLobbyMenu(LobbyMenu.Invite);
            }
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

        private void OnGameStartedByHost()
        {
            GameFlowManager.Instance?.GoToGameplay();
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
    }
}

