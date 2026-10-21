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
        [SerializeField] private MenuPanelEvent lobbyPanelEvent;
        [SerializeField] private MenuPanelEvent menuPanelEvent;
        [SerializeField] private MenuPanelEvent levelListPanelEvent;
        [SerializeField] private MenuPanelEvent invitePanelEvent;
        [SerializeField] private CharacterPanelEvent characterPanelOpenEvent;
        [SerializeField] private GameObject characterSelectPanelPrefab;
        [SerializeField] private LobbyCharacterVisualManager visualManager;
        [SerializeField] private CharacterDatabaseSO characterDatabase;
        [SerializeField] private PanicKitchen.Item.LevelSO[] levelDatabase;

        private string _selectedMap = "Level 1";
        private bool _isLocalReady = false;
        private Coroutine _heartbeatCoroutine;
        private UnityEngine.UI.Button _localPlayerButton;
        private CharacterSelectView _cachedCharacterSelectView;
        private bool _isTransitioningToGameplay;

        private void Awake()
        {
            if (view == null) view = GetComponent<LobbyView>();
            if (visualManager == null) visualManager = GetComponent<LobbyCharacterVisualManager>();
            if (visualManager == null) visualManager = gameObject.AddComponent<LobbyCharacterVisualManager>();
            visualManager.SetCharacterDatabase(characterDatabase);
            EnsureCharacterSelectionDependencies();
            EnsureLevelDatabase();
        }

        private void EnsureCharacterSelectionDependencies()
        {
#if UNITY_EDITOR
            if (characterPanelOpenEvent == null)
            {
                characterPanelOpenEvent = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterPanelEvent>(
                    "Assets/_Shared/Characters/Data/CharacterPanelOpen.asset");
            }
            if (characterSelectPanelPrefab == null)
            {
                characterSelectPanelPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/_Menu/Prefabs/CharacterSelect/CharacterSelectPanel.prefab");
            }
#endif
            EnsureCharacterSelectView();
        }

        private void EnsureCharacterSelectView()
        {
            if (_cachedCharacterSelectView == null)
            {
                _cachedCharacterSelectView = GetComponentInChildren<CharacterSelectView>(true);
                if (_cachedCharacterSelectView == null)
                {
                    _cachedCharacterSelectView = FindAnyObjectByType<CharacterSelectView>(FindObjectsInactive.Include);
                }
            }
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
                if (view.Lv_View != null)
                {
                    var lvBtn = view.Lv_View.GetComponent<Button>();
                    if (lvBtn == null) lvBtn = view.Lv_View.AddComponent<Button>();
                    foreach (var g in view.Lv_View.GetComponentsInChildren<Graphic>(true))
                    {
                        g.raycastTarget = true;
                    }
                    lvBtn.onClick.RemoveListener(OnOpenSelectLevelClicked);
                    lvBtn.onClick.AddListener(OnOpenSelectLevelClicked);
                }
                if (view.Btn_FriendList != null) { view.Btn_FriendList.onClick.RemoveListener(OnOpenInviteClicked); view.Btn_FriendList.onClick.AddListener(OnOpenInviteClicked); }
                if (view.Btn_SelectCharacter != null) { view.Btn_SelectCharacter.onClick.RemoveListener(OnOpenCharacterSelectClicked); view.Btn_SelectCharacter.onClick.AddListener(OnOpenCharacterSelectClicked); }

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
                if (view != null) LobbyNetworkManager.Instance.SetSpawnPoints(view.SpawnPoints);
                LobbyNetworkManager.Instance.OnPlayerListChanged += OnPlayerListChanged;
                LobbyNetworkManager.Instance.OnHostStartGame      += OnGameStartedByHost;
                LobbyNetworkManager.Instance.RebindMessageHandlers();
            }

            if (MenuRealtimeData.Instance != null)
                MenuRealtimeData.Instance.OnLobbyGameStarted += OnLobbyGameStarted;

            ResetUI();

            EnsureCharacterSelectView();
            if (_cachedCharacterSelectView != null)
            {
                _cachedCharacterSelectView.gameObject.SetActive(true);
            }

            if (LobbyData.Instance != null && LobbyData.Instance.IsHost)
            {
                _heartbeatCoroutine = StartCoroutine(HeartbeatRoutine());
            }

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
                if (view.Btn_SelectCharacter != null) view.Btn_SelectCharacter.onClick.RemoveListener(OnOpenCharacterSelectClicked);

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

                if (_localPlayerButton != null)
                {
                    _localPlayerButton.onClick.RemoveListener(OnOpenCharacterSelectClicked);
                    _localPlayerButton = null;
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
                : "Level 1";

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
            if (levelDatabase == null)
            {
                return null;
            }

            foreach (var level in levelDatabase)
            {
                if (level != null &&
                    (level.levelName == levelName ||
                     level.name == levelName ||
                     $"Level {Mathf.Max(1, level.unlockOrder)}" == levelName))
                {
                    return level;
                }
            }
            return null;
        }

        private void EnsureLevelDatabase()
        {
            if (levelDatabase != null && levelDatabase.Length > 0)
            {
                return;
            }
#if UNITY_EDITOR
            var level = UnityEditor.AssetDatabase.LoadAssetAtPath<PanicKitchen.Item.LevelSO>(
                "Assets/_Project/Modules/F3_ItemData/Data/Level/Level_1.asset");
            if (level != null)
            {
                levelDatabase = new[] { level };
            }
#endif

            if (levelDatabase == null || levelDatabase.Length == 0)
            {
                levelDatabase = Resources.LoadAll<PanicKitchen.Item.LevelSO>("Levels");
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
            bool isHost = (LobbyData.Instance != null && LobbyData.Instance.IsHost) ||
                          (NetworkManager.Singleton != null && (NetworkManager.Singleton.IsServer || NetworkManager.Singleton.IsHost));

            for (int i = 0; i < 4; i++)
            {
                if (players != null && i < players.Count)
                {
                    var p = players[i];
                    string pName = !string.IsNullOrEmpty(p.PlayerName) ? p.PlayerName : $"Player {p.ClientId}";
                    bool isSlotHost = (NetworkManager.Singleton != null && p.ClientId == NetworkManager.ServerClientId);
                    bool isLocal = (p.ClientId == localId);
                    string avatarUrl = !string.IsNullOrEmpty(p.AvatarUrl) ? p.AvatarUrl : (isLocal ? UserSession.AvatarUrl : string.Empty);

                    view.UpdateSlot(i, p.UserId, pName, avatarUrl, true, p.IsReady, isSlotHost, isLocal);

                    if (p.IsReady || isSlotHost) readyCount++;

                    if (!isSlotHost && !p.IsReady)
                    {
                        allClientsReady = false;
                    }

                    if (isLocal)
                    {
                        _isLocalReady = p.IsReady;

                        // Hook local player button to open character select (once)
                        var frame = view.PlayerSlots[i].frame;
                        if (frame != null && frame.PlayerButton != null && _localPlayerButton != frame.PlayerButton)
                        {
                            if (_localPlayerButton != null)
                                _localPlayerButton.onClick.RemoveListener(OnOpenCharacterSelectClicked);

                            _localPlayerButton = frame.PlayerButton;
                            _localPlayerButton.onClick.RemoveListener(OnOpenCharacterSelectClicked);
                            _localPlayerButton.onClick.AddListener(OnOpenCharacterSelectClicked);
                        }
                    }
                }
                else
                {
                    view.UpdateSlot(i, string.Empty, string.Empty, string.Empty, false, false, false, false);
                }
            }

            view.SetReadyCount(readyCount, total);

            if (visualManager != null)
            {
                visualManager.UpdateVisualsFromList(players);
            }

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
            DongChiMin.Shared.GameplaySessionData.SetSelectedLevel(_selectedMap);
            LobbyNetworkManager.Instance?.NotifyStartGame(_selectedMap);
            TransitionToGameplay();
        }

        private async void OnLeaveLobbyClicked()
        {
            await LobbyManager.LeaveLobbyAsync();
        }

        private void OnOpenSelectLevelClicked()
        {
            if (levelListPanelEvent != null)
            {
                levelListPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open));
            }

            var levelList = FindAnyObjectByType<LevelListController>(FindObjectsInactive.Include);
            if (levelList != null)
            {
                levelList.gameObject.SetActive(true);
                levelList.transform.SetAsLastSibling();

                var panel = levelList.transform.Find("Panel");
                if (panel != null) panel.gameObject.SetActive(true);

                var bg = levelList.transform.Find("background");
                if (bg != null) bg.gameObject.SetActive(true);

                var bp = levelList.GetComponent<BasePanel>();
                if (bp != null)
                {
                    bp.Show();
                }
            }
        }

        private void OnOpenInviteClicked()
        {
            lobbyPanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Close, onComplete: () => invitePanelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open))));
        }

        private void OnOpenCharacterSelectClicked()
        {
            EnsureCharacterSelectView();

            if (_cachedCharacterSelectView != null)
            {
                _cachedCharacterSelectView.Show();
            }

            characterPanelOpenEvent?.Raise();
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
