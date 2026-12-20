using PanicKitchen.Item;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    public sealed class LevelListController : MonoBehaviour
    {
        [Header("MVC References")]
        [SerializeField] private LevelListView view;
        [SerializeField] private LevelDatabaseSO levelDatabase;
        [SerializeField] private LobbyController lobbyController;

        [Header("Events")]
        [SerializeField] private MenuPanelEvent levelListPanelEvent;

        [Header("Trong ván (Select Level của host ở màn tổng kết / tạm dừng)")]
        [Tooltip("Bật = không đi qua lobby: mở khi host bấm Select Level, Confirm gửi đề xuất đổi level cho các client.")]
        [SerializeField] private bool inGameMode;

        private int _chapterIndex;
        private LevelSO _pendingLevel;
        private int _maxUnlockedOrder = 1;
        // UNLOCK ALL (DEBUG): mở mọi level và hiện cả level debug (Mechanic Test). Chỉ có nút này ở Editor / Development Build.
        private bool _debugUnlockAll
        {
            get => PanicKitchen.Menu.Data.DebugUnlockState.UnlockAll;
            set => PanicKitchen.Menu.Data.DebugUnlockState.UnlockAll = value;
        }

        private void Awake()
        {
            if (view == null) view = GetComponent<LevelListView>();
            if (lobbyController == null) lobbyController = FindFirstObjectByType<LobbyController>();
        }

        private void OnEnable()
        {
            levelListPanelEvent?.Register(HandlePanelCommand);
            AddListeners();
            LevelProgressData.OnChanged += HandleProgressChanged;
            if (inGameMode) PanicKitchen.Gameplay.UI.LevelChangePanelUI.SelectRequested += Open;
            else
            {
                // Host đang mở danh sách level mà có người vào/rời: mốc sao trên thẻ phải đổi theo số người.
                _lobbyNetwork = LobbyNetworkManager.Instance;
                if (_lobbyNetwork != null) _lobbyNetwork.OnPlayerListChanged += HandlePlayersChanged;
            }
        }

        private LobbyNetworkManager _lobbyNetwork;

        private void HandlePlayersChanged(System.Collections.Generic.List<PlayerLobbyState> _)
        {
            if (view != null && gameObject.activeInHierarchy) Refresh();
        }

        private void HandleProgressChanged()
        {
            if (view != null && gameObject.activeInHierarchy) Refresh();
        }

        private void OnDisable()
        {
            LevelProgressData.OnChanged -= HandleProgressChanged;
            if (inGameMode) PanicKitchen.Gameplay.UI.LevelChangePanelUI.SelectRequested -= Open;
            if (_lobbyNetwork != null) _lobbyNetwork.OnPlayerListChanged -= HandlePlayersChanged;
            _lobbyNetwork = null;
            levelListPanelEvent?.Unregister(HandlePanelCommand);
            RemoveListeners();
        }

        private void AddListeners()
        {
            if (view == null) return;
            view.DebugUnlockButton?.onClick.AddListener(UnlockAllDebug);
            view.CloseButton?.onClick.AddListener(Close);
            view.PreviousChapterButton?.onClick.AddListener(PreviousChapter);
            view.NextChapterButton?.onClick.AddListener(NextChapter);
            view.ConfirmButton?.onClick.AddListener(ConfirmSelection);
        }

        private void RemoveListeners()
        {
            if (view == null) return;
            view.DebugUnlockButton?.onClick.RemoveListener(UnlockAllDebug);
            view.CloseButton?.onClick.RemoveListener(Close);
            view.PreviousChapterButton?.onClick.RemoveListener(PreviousChapter);
            view.NextChapterButton?.onClick.RemoveListener(NextChapter);
            view.ConfirmButton?.onClick.RemoveListener(ConfirmSelection);
        }

        private void HandlePanelCommand(MenuPanelCommand command)
        {
            if (command.action == MenuPanelAction.Open) Open();
            else if (command.action == MenuPanelAction.Close) view.Hide(command.onComplete);
        }

        public async void Open()
        {
            if (lobbyController == null && !inGameMode) lobbyController = FindFirstObjectByType<LobbyController>();
            if (view == null || levelDatabase == null) return;

            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            _pendingLevel = ResolveCurrentLevel();
            _chapterIndex = FindSelectedChapter();
            Refresh();
            view.Show();

            ProfileResponseDto profile = await ProfileClient.GetProfileAsync();
            if (profile != null)
            {
                _maxUnlockedOrder = Mathf.Max(1, profile.MaxStage);
                if (view != null && gameObject.activeInHierarchy) Refresh();
            }
        }

        private void Refresh()
        {
            int chapterCount = levelDatabase.ChapterCount;
            // Mốc sao trên thẻ theo số người: lobby = số người đang trong phòng, trong ván = số người của ván.
            int playerCount = inGameMode
                ? PanicKitchen.Network.Gameplay.SessionPlayerCount.Current
                : LobbyNetworkManager.Instance != null ? Mathf.Max(1, LobbyNetworkManager.Instance.LobbyPlayers.Count) : 1;
            var sections = view.EnsureSections(chapterCount);
            for (int c = 0; c < chapterCount; c++)
            {
                LevelChapter chapter = levelDatabase.GetChapter(c);
                LevelChapterView section = sections[c];
                section.SetTitle(chapter != null ? chapter.ChapterName : "NO CHAPTER");

                var visible = VisibleLevels(chapter);
                section.SetComingSoon(visible.Count == 0);
                var cards = section.EnsureCards(view.CardPrefab, visible.Count);
                for (int i = 0; i < visible.Count && i < cards.Count; i++)
                {
                    LevelSO level = visible[i];
                    int earnedStars = LevelProgressData.GetStars(level.ID);
                    // Mở khóa CHỈ theo tiến trình (MaxStage do server tính). Sao kiếm được ở level còn khóa (chơi cùng bạn bè)
                    // vẫn được lưu, nhưng chưa hiện và không mở level; khi tới lượt mở thì sao hiện ra.
                    bool unlocked = Mathf.Max(1, level.unlockOrder) <= _maxUnlockedOrder || _debugUnlockAll;
                    cards[i].Bind(level, unlocked, unlocked && level == _pendingLevel, () => SelectLevel(level), unlocked ? earnedStars : 0, playerCount);
                }
            }

            _chapterIndex = Mathf.Clamp(_chapterIndex, 0, Mathf.Max(0, chapterCount - 1));
            LevelChapter current = levelDatabase.GetChapter(_chapterIndex);
            view.ShowChapter(_chapterIndex, chapterCount, current != null ? current.ChapterName : "NO CHAPTER");
            view.SetSelectedLevel(_pendingLevel);
            view.SetDetail(_pendingLevel, _pendingLevel != null ? LevelProgressData.GetStars(_pendingLevel.ID) : 0, playerCount);
        }

        private int FindSelectedChapter()
        {
            if (_pendingLevel == null) return 0;
            for (int c = 0; c < levelDatabase.ChapterCount; c++)
            {
                LevelChapter chapter = levelDatabase.GetChapter(c);
                if (chapter == null) continue;
                foreach (LevelSO level in chapter.Levels)
                    if (level == _pendingLevel) return c;
            }
            return 0;
        }

        private void ChangeChapter(int delta)
        {
            _chapterIndex += delta;
            Refresh();
        }

        private void PreviousChapter() => ChangeChapter(-1);
        private void NextChapter() => ChangeChapter(1);

        private void SelectLevel(LevelSO level)
        {
            _pendingLevel = level;
            Refresh();
        }

        // Level đang áp dụng (lobby: level host đã chọn; trong ván: level của ván).
        private LevelSO ResolveCurrentLevel()
        {
            return inGameMode
                ? GameplayLevelSelection.Resolve(null)
                : lobbyController != null ? lobbyController.FindLevel(lobbyController.SelectedLevelName) : null;
        }

        private bool IsUnlockedByProgress(LevelSO level) =>
            level != null && !level.isDebug && Mathf.Max(1, level.unlockOrder) <= _maxUnlockedOrder;

        // Bấm lần nữa để khóa lại; tiến trình mở khóa thật (MaxStage) không bị ảnh hưởng.
        private void UnlockAllDebug()
        {
            if (!Debug.isDebugBuild) return;
            _debugUnlockAll = !_debugUnlockAll;
            // Bỏ chọn nút để nó không kẹt ở trạng thái Selected/Pressed sau khi bấm.
            if (UnityEngine.EventSystems.EventSystem.current != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            if (!_debugUnlockAll && !IsUnlockedByProgress(_pendingLevel))
            {
                // Level đang chọn chỉ mở nhờ debug → quay về level đang áp dụng (hoặc bỏ chọn nếu nó cũng không hợp lệ).
                LevelSO current = ResolveCurrentLevel();
                _pendingLevel = IsUnlockedByProgress(current) ? current : null;
                _chapterIndex = FindSelectedChapter();
            }
            Refresh();
        }

        // Level debug (vd Mechanic Test) mặc định ẩn; chỉ hiện sau khi bấm UNLOCK ALL (DEBUG).
        private System.Collections.Generic.List<LevelSO> VisibleLevels(LevelChapter chapter)
        {
            var result = new System.Collections.Generic.List<LevelSO>();
            if (chapter == null) return result;
            foreach (LevelSO level in chapter.Levels)
            {
                // Tutorial chơi riêng từ nút ở menu chính, không phải level để chọn / tính sao.
                if (level != null && !level.isTutorial && (!level.isDebug || _debugUnlockAll)) result.Add(level);
            }
            return result;
        }

        private void ConfirmInGame()
        {
            var controller = PanicKitchen.Network.Gameplay.LevelChangeController.Instance;
            if (_pendingLevel == null || controller == null) return;
            if (!controller.Host_Request(_pendingLevel)) return;

            Close();
            PanicKitchen.Gameplay.UI.LevelChangePanelUI.NotifyProposalSent();
        }

        private async void ConfirmSelection()
        {
            // Level khóa (hoặc level debug khi đã khóa lại) không được xác nhận.
            if (_pendingLevel != null && !_debugUnlockAll && !IsUnlockedByProgress(_pendingLevel)) return;
            if (inGameMode) { ConfirmInGame(); return; }
            if (_pendingLevel == null || lobbyController == null || lobbyController.IsStartingGame ||
                LobbyData.Instance == null || !LobbyData.Instance.IsHost) return;

            string levelName = string.IsNullOrWhiteSpace(_pendingLevel.ID)
                ? $"tutorial"
                : _pendingLevel.ID;

            // Apply locally first so the lobby preview updates immediately. Network/API
            // synchronization must not leave the UI showing the previous level.
            lobbyController.SetSelectedLevel(levelName);
            Close();

            string lobbyCode = LobbyData.Instance != null ? LobbyData.Instance.LobbyCode : string.Empty;
            if (!string.IsNullOrEmpty(lobbyCode))
            {
                try
                {
                    await LobbyApiClient.SetMapAsync(lobbyCode, levelName);
                }
                catch (System.Exception exception)
                {
                    Debug.LogWarning($"[LevelListController] Could not sync selected level: {exception.Message}");
                }
            }
        }

        private void Close()
        {
            view?.Hide();
        }
    }
}
