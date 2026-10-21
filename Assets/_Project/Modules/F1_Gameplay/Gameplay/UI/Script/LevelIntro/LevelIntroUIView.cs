using System.Collections.Generic;
using DongChiMin.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.UI
{
    public class LevelIntroUIView : BasePanel
    {
        public Button BtnReady => _btnReady;

        [Header("References")]
        [SerializeField] private TextMeshProUGUI _textCountdown;
        [SerializeField] private GameObject _levelIntroRoot;
        [SerializeField] private Button _btnReady;

        [Header("Player Ready Item")]
        [SerializeField] private PlayerReadyItem _playerReadyItemPrefab;
        [SerializeField] private Transform _playerReadyItemContainer;

        Dictionary<ulong, PlayerReadyItem> _connectedClientIds = new Dictionary<ulong, PlayerReadyItem>();
        private readonly List<ulong> _toRemove = new List<ulong>();
        private readonly HashSet<ulong> _incoming = new HashSet<ulong>();

        protected override void Start()
        {
            base.Start();
            ClearAll();
        }

        public void UpdateCountdownUI(string countdownText)
        {
            _textCountdown.text = countdownText;
        }

        public void ToggleIntroRoot(bool isActive)
        {
            _levelIntroRoot.SetActive(isActive);
        }

        public void ToggleReadyButton(bool isActive)
        {
            _btnReady.gameObject.SetActive(isActive);
        }

        public void RefreshPlayerList(IReadOnlyList<ulong> clientIds)
        {
            _incoming.Clear();
            for (int i = 0; i < clientIds.Count; i++)
                _incoming.Add(clientIds[i]);

            // 1. Xóa item của client không còn trong danh sách mới
            _toRemove.Clear();
            foreach (var pair in _connectedClientIds)
            {
                if (!_incoming.Contains(pair.Key))
                    _toRemove.Add(pair.Key);
            }

            for (int i = 0; i < _toRemove.Count; i++)
                RemovePlayerReadyItem(_toRemove[i]);

            // 2. Thêm item cho client mới (giữ nguyên item đã có)
            for (int i = 0; i < clientIds.Count; i++)
            {
                if (!_connectedClientIds.ContainsKey(clientIds[i]))
                    AddPlayerReadyItem(clientIds[i]);
            }
        }

        public void RefreshReadyPlayerList(List<ulong> readyClientIds)
        {
            for (int i = 0; i < readyClientIds.Count; i++)
            {
                if (_connectedClientIds.TryGetValue(readyClientIds[i], out var item))
                {
                    item.SetReady(true);
                }
            }

            // Reset trạng thái ready cho các client không còn trong danh sách ready
            foreach (var pair in _connectedClientIds)
            {
                if (!readyClientIds.Contains(pair.Key))
                {
                    pair.Value.SetReady(false);
                }
            }
        }

        private void AddPlayerReadyItem(ulong clientId)
        {
            PlayerReadyItem newItem = Instantiate(_playerReadyItemPrefab, _playerReadyItemContainer);
            newItem.Setup(clientId);
            _connectedClientIds.Add(clientId, newItem);
        }

        private void RemovePlayerReadyItem(ulong clientId)
        {
            if (_connectedClientIds.TryGetValue(clientId, out var item))
            {
                if (item != null) Destroy(item.gameObject);
                _connectedClientIds.Remove(clientId);
            }
        }

        private void ClearAll()
        {
            foreach (Transform child in _playerReadyItemContainer)
                Destroy(child.gameObject);
            _connectedClientIds.Clear();
        }
    }
}
