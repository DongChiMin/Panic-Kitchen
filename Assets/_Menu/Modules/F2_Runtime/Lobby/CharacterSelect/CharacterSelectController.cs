using UnityEngine;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;

namespace PanicKitchen.Menu.Runtime
{
    public class CharacterSelectController : MonoBehaviour
    {
        [Header("View Reference")]
        [SerializeField] private CharacterSelectView _view;

        [Header("Data")]
        [SerializeField] private CharacterDatabaseSO _characterDatabase;
        [SerializeField] private LobbyCharacterVisualManager _visualManager;

        [Header("Events")]
        [SerializeField] private CharacterSelectEvent _characterSelectRequestedEvent;
        [SerializeField] private CharacterSelectEvent _characterSelectChangedEvent;
        [SerializeField] private CharacterPanelEvent _characterPanelOpenEvent;
        [SerializeField] private CharacterPanelEvent _characterPanelCloseEvent;

        private int _currentIndex = 0;

        public int CurrentIndex => _currentIndex;

        private void Awake()
        {
            if (_view == null)
            {
                _view = GetComponent<CharacterSelectView>();
            }

            if (_characterDatabase == null)
            {
#if UNITY_EDITOR
                _characterDatabase = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterDatabaseSO>(
                    "Assets/_Shared/Characters/Data/CharacterDatabase.asset");
#endif
            }
        }

        private void OnEnable()
        {
            if (_view != null)
            {
                if (_view.PrevBtn != null)
                {
                    _view.PrevBtn.onClick.AddListener(OnPreviousClicked);
                }

                if (_view.NextBtn != null)
                {
                    _view.NextBtn.onClick.AddListener(OnNextClicked);
                }

                if (_view.ConfirmBtn != null)
                {
                    _view.ConfirmBtn.onClick.AddListener(OnConfirmClicked);
                }

                if (_view.CloseBtn != null)
                {
                    _view.CloseBtn.onClick.AddListener(OnCloseClicked);
                }
            }

            if (_characterSelectChangedEvent != null)
            {
                _characterSelectChangedEvent.Register(OnExternalCharacterChanged);
            }

            if (_characterPanelOpenEvent != null)
            {
                _characterPanelOpenEvent.Register(HandleOpenPanel);
            }

            if (_characterPanelCloseEvent != null)
            {
                _characterPanelCloseEvent.Register(HandleClosePanel);
            }

            _currentIndex = _characterDatabase != null 
                ? _characterDatabase.ClampIndex(DongChiMin.Shared.CharacterSessionData.LocalCharacterIndex)
                : DongChiMin.Shared.CharacterSessionData.LocalCharacterIndex;
            DongChiMin.Shared.CharacterSessionData.LocalCharacterIndex = _currentIndex;
            UpdateDisplay();

            if (_visualManager == null)
            {
                _visualManager = GetComponent<LobbyCharacterVisualManager>();
                if (_visualManager == null)
                {
                    _visualManager = FindAnyObjectByType<LobbyCharacterVisualManager>(FindObjectsInactive.Include);
                }
            }
            _visualManager?.ShowCharacterAtSlot(0, _currentIndex);
        }

        private void OnDisable()
        {
            if (_view != null)
            {
                if (_view.PrevBtn != null)
                {
                    _view.PrevBtn.onClick.RemoveListener(OnPreviousClicked);
                }

                if (_view.NextBtn != null)
                {
                    _view.NextBtn.onClick.RemoveListener(OnNextClicked);
                }

                if (_view.ConfirmBtn != null)
                {
                    _view.ConfirmBtn.onClick.RemoveListener(OnConfirmClicked);
                }

                if (_view.CloseBtn != null)
                {
                    _view.CloseBtn.onClick.RemoveListener(OnCloseClicked);
                }
            }

            if (_characterSelectChangedEvent != null)
            {
                _characterSelectChangedEvent.Unregister(OnExternalCharacterChanged);
            }

            if (_characterPanelOpenEvent != null)
            {
                _characterPanelOpenEvent.Unregister(HandleOpenPanel);
            }

            if (_characterPanelCloseEvent != null)
            {
                _characterPanelCloseEvent.Unregister(HandleClosePanel);
            }
        }

        public void SelectCharacter(int index)
        {
            if (_characterDatabase == null || _characterDatabase.CharacterCount == 0)
            {
                return;
            }

            _currentIndex = _characterDatabase.ClampIndex(index);
            UpdateDisplay();
            _characterSelectRequestedEvent?.Raise(_currentIndex);

            DongChiMin.Shared.CharacterSessionData.LocalCharacterIndex = _currentIndex;
            LobbyNetworkManager.Instance?.SendCharacterSelect(_currentIndex);

            if (_visualManager == null)
            {
                _visualManager = GetComponent<LobbyCharacterVisualManager>();
                if (_visualManager == null)
                {
                    _visualManager = FindAnyObjectByType<LobbyCharacterVisualManager>(FindObjectsInactive.Include);
                }
            }
            _visualManager?.ShowCharacterAtSlot(0, _currentIndex);
        }

        private void OnPreviousClicked()
        {
            SelectCharacter(_currentIndex - 1);
        }

        private void OnNextClicked()
        {
            SelectCharacter(_currentIndex + 1);
        }

        private void OnConfirmClicked()
        {
            _characterSelectRequestedEvent?.Raise(_currentIndex);
            HandleClosePanel();
        }

        private void OnCloseClicked()
        {
            HandleClosePanel();
        }

        private void OnExternalCharacterChanged(int newIndex)
        {
            if (_characterDatabase != null)
            {
                _currentIndex = _characterDatabase.ClampIndex(newIndex);
                UpdateDisplay();
            }
        }

        private void UpdateDisplay()
        {
            if (_view == null || _characterDatabase == null || _characterDatabase.CharacterCount == 0)
            {
                return;
            }

            var character = _characterDatabase.GetCharacter(_currentIndex);
            if (character != null)
            {
                _view.SetCharacterInfo(character.CharacterName);
            }
        }

        private void HandleOpenPanel()
        {
            if (_view != null)
            {
                _view.Show();
            }
        }

        private void HandleClosePanel()
        {
            if (_view != null)
            {
                _view.Hide();
            }
        }
    }
}
