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
        [SerializeField] private MenuPanelEvent lobbyPanelEvent;
        [SerializeField] private MenuPanelEvent levelListPanelEvent;
        [SerializeField] private MenuPanelEvent invitePanelEvent;

        private string _selectedMap = string.Empty;
        private bool _isLocalReady = false;
        private bool _isTransitioningToGameplay;

        private void Awake()
        {
            if (view == null) view = GetComponent<LobbyView>();
        }

        private void OnEnable()
        {
            _isTransitioningToGameplay = false;
            if (view == null) view = GetComponent<LobbyView>();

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
                LobbyNetworkManager.Instance.OnHostStartGame      += OnGameStartedByHost;
                LobbyNetworkManager.Instance.RebindMessageHandlers();
            }

            if (MenuRealtimeData.Instance != null)
                MenuRealtimeData.Instance.OnLobbyGameStarted += OnLobbyGameStarted;

            ResetUI();

            _ = SetLobbyPresenceAsync();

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
                LobbyNetworkManager.Instance.OnHostStartGame      -= OnGameStartedByHost;
            }
            if (MenuRealtimeData.Instance != null)
                MenuRealtimeData.Instance.OnLobbyGameStarted -= OnLobbyGameStarted;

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
            LobbyNetworkManager.Instance?.SendPlayerInfo(username, avatarUrl, UserSession.UserId);
        }

        private async System.Threading.Tasks.Task SetLobbyPresenceAsync()
        {
            var lobbyCode = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;
            var hub = MenuRealtimeData.Instance?.HubClient;
            if (hub == null || string.IsNullOrEmpty(lobbyCode)) return;
            try { await hub.SendUpdateStatusAsync(OnlineStatus.InLobby, lobbyCode); }
            catch (System.Exception exception) { Debug.LogWarning($"[LobbyController] Could not update presence: {exception.Message}"); }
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

            bool canStart = isHost && total > 0 && allClientsReady && !string.IsNullOrEmpty(_selectedMap);
            view.UpdateButtons(isHost, canStart, _isLocalReady);
        }

        private async void OnReadyClicked()
        {
            _isLocalReady = !_isLocalReady;
            LobbyNetworkManager.Instance?.SendReadyState(_isLocalReady);
            var lobbyCode = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;
            try
            {
                var hub = MenuRealtimeData.Instance?.HubClient;
                if (hub != null) await hub.SetLobbyReadyAsync(lobbyCode, _isLocalReady);
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning($"[LobbyController] Could not sync ready state to server: {exception.Message}");
            }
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
                if (string.IsNullOrEmpty(code)) return;
                await MenuRealtimeData.Instance.HubClient.StartLobbyGameAsync(code);
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning($"[LobbyController] Server rejected game start: {exception.Message}");
                ServerNotificationData.Instance?.Add(new ServerNotificationDto
                {
                    Title = ServerNotificationTitle.FailedToJoinLobby,
                    Body = exception.Message
                });
                return;
            }

            LobbyNetworkManager.Instance?.NotifyStartGame();
            TransitionToGameplay();
        }

        private async void OnLeaveLobbyClicked()
        {
            await LobbyManager.LeaveLobbyAsync();
        }

        private void OnOpenSelectLevelClicked()
        {
            lobbyPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: () => levelListPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open))));
        }

        private void OnOpenInviteClicked()
        {
            lobbyPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: () => invitePanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open))));
        }
        private void OnGameStartedByHost()
        {
            TransitionToGameplay();
        }

        private void OnLobbyGameStarted(string lobbyCode)
        {
            if (LobbyData.Instance == null || LobbyData.Instance.LobbyCode != lobbyCode) return;
            TransitionToGameplay();
        }

        private void TransitionToGameplay()
        {
            if (_isTransitioningToGameplay) return;
            _isTransitioningToGameplay = true;
            GameFlowManager.Instance?.GoToGameplay();
        }
        
    }
}

