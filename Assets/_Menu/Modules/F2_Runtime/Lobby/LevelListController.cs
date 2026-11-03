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

        private int _chapterIndex;
        private LevelSO _pendingLevel;
        private int _maxUnlockedOrder = 1;

        private void Awake()
        {
            if (view == null) view = GetComponent<LevelListView>();
            if (lobbyController == null) lobbyController = FindFirstObjectByType<LobbyController>();
        }

        private void OnEnable()
        {
            levelListPanelEvent?.Register(HandlePanelCommand);
            AddListeners();
        }

        private void OnDisable()
        {
            levelListPanelEvent?.Unregister(HandlePanelCommand);
            RemoveListeners();
        }

        private void AddListeners()
        {
            if (view == null) return;
            view.CloseButton?.onClick.AddListener(Close);
            view.PreviousChapterButton?.onClick.AddListener(PreviousChapter);
            view.NextChapterButton?.onClick.AddListener(NextChapter);
            view.ConfirmButton?.onClick.AddListener(ConfirmSelection);
        }

        private void RemoveListeners()
        {
            if (view == null) return;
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
            if (lobbyController == null) lobbyController = FindFirstObjectByType<LobbyController>();
            if (view == null || levelDatabase == null) return;

            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            _chapterIndex = FindSelectedChapter();
            _pendingLevel = lobbyController != null ? lobbyController.FindLevel(lobbyController.SelectedLevelName) : null;
            Refresh();
            view.Show();

            ProfileResponseDto profile = await ProfileClient.GetProfileAsync();
            if (profile != null)
            {
                _maxUnlockedOrder = Mathf.Max(1, profile.MaxStage);
                if (view != null && gameObject.activeInHierarchy) Refresh();
            }
        }

        private int FindSelectedChapter()
        {
            if (lobbyController == null || string.IsNullOrEmpty(lobbyController.SelectedLevelName)) return 0;
            LevelSO selected = levelDatabase.FindLevel(lobbyController.SelectedLevelName);

            for (int chapterIndex = 0; chapterIndex < levelDatabase.ChapterCount; chapterIndex++)
            {
                LevelChapter chapter = levelDatabase.GetChapter(chapterIndex);
                if (chapter == null) continue;
                foreach (LevelSO level in chapter.Levels)
                {
                    if (level == selected) return chapterIndex;
                }
            }
            return 0;
        }

        private void Refresh()
        {
            LevelChapter chapter = levelDatabase.GetChapter(_chapterIndex);
            view.SetChapter(chapter != null ? chapter.ChapterName : "NO CHAPTER", _chapterIndex, levelDatabase.ChapterCount);

            var visible = VisibleLevels(chapter);
            LevelCardView[] cards = view.LevelCards;
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i] == null) continue;
                LevelSO level = i < visible.Count ? visible[i] : null;
                if (level == null)
                {
                    cards[i].Clear();
                    continue;
                }

                LevelSO capturedLevel = level;
                bool unlocked = Mathf.Max(1, level.unlockOrder) <= _maxUnlockedOrder;
                cards[i].Bind(level, unlocked, unlocked && level == _pendingLevel,
                    () => SelectLevel(capturedLevel));
            }

            view.SetSelectedLevel(_pendingLevel);
        }

        private void SelectLevel(LevelSO level)
        {
            _pendingLevel = level;
            Refresh();
        }

        private void PreviousChapter()
        {
            if (_chapterIndex <= 0) return;
            _chapterIndex--;
            _pendingLevel = FirstLevelInCurrentChapter();
            Refresh();
        }

        private void NextChapter()
        {
            if (_chapterIndex + 1 >= levelDatabase.ChapterCount) return;
            _chapterIndex++;
            _pendingLevel = FirstLevelInCurrentChapter();
            Refresh();
        }

        private static System.Collections.Generic.List<LevelSO> VisibleLevels(LevelChapter chapter)
        {
            var result = new System.Collections.Generic.List<LevelSO>();
            if (chapter == null) return result;
            bool showDebug = Application.isEditor || Debug.isDebugBuild;
            foreach (LevelSO level in chapter.Levels)
            {
                if (level != null && (showDebug || !level.isDebug)) result.Add(level);
            }
            return result;
        }

        private LevelSO FirstLevelInCurrentChapter()
        {
            LevelChapter chapter = levelDatabase.GetChapter(_chapterIndex);
            if (chapter == null) return null;
            foreach (LevelSO level in VisibleLevels(chapter))
            {
                if (level != null) return level;
            }
            return null;
        }

        private async void ConfirmSelection()
        {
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
