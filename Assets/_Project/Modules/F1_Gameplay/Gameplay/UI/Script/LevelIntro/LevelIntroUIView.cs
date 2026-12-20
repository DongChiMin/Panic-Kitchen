using System;
using System.Collections.Generic;
using DG.Tweening;
using PanicKitchen.Feel;
using DongChiMin.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.UI
{
    public class LevelIntroUIView : BasePanel
    {
        // Intro tự hiện/ẩn lúc vào màn, không phải người chơi mở panel
        public override bool PlaysUiSound => false;

        public Button BtnReady => _btnReady;

        [Header("References")]
        [SerializeField] private TextMeshProUGUI _textCountdown;
        [SerializeField] private GameObject _levelIntroRoot;
        [SerializeField] private Button _btnReady;
        [Tooltip("Dòng trạng thái: đang chờ người chơi / chờ host / đã đủ người.")]
        [SerializeField] private TextMeshProUGUI _textStatus;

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
            _textCountdown.gameObject.SetActive(!isActive);
        }

        public void ToggleReadyButton(bool isActive)
        {
            _btnReady.gameObject.SetActive(isActive);
        }

        public void SetStatus(string text)
        {
            if (_textStatus != null) _textStatus.text = text;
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

        #region Countdown
        [Header("Countdown")]
        [SerializeField] private float _countdownScale = 1f;
        [SerializeField] private Ease _countdownEase = Ease.OutBack;
        [SerializeField] private float _countdownPopDuration = 0.3f;
        [SerializeField] private float _countdownHoldDuration = 0.4f;
        [SerializeField] private float _countdownFadeOutDuration = 0.2f;

        private Tween _countdownTween;

        public void ToggleCountdownRoot(bool isActive)
        {
            _textCountdown.gameObject.SetActive(isActive);
            _levelIntroRoot.SetActive(!isActive);
        }

        public void StartCountdown(List<string> countdownTexts, Action onComplete)
        {
            _countdownTween?.Kill();

            Transform countdownTransform = _textCountdown.transform;

            // Nếu list rỗng thì không có gì để diễn, trả callback ngay để luồng gameplay không bị treo.
            if (countdownTexts == null || countdownTexts.Count == 0)
            {
                onComplete?.Invoke();
                return;
            }

            // Bắt đầu từ scale 0 để item đầu tiên cũng có hiệu ứng pop.
            ResetCountdownState();

            Sequence sequence = DOTween.Sequence().SetLink(gameObject);

            for (int i = 0; i < countdownTexts.Count; i++)
            {
                string countdownText = countdownTexts[i];

                bool isFinal = i == countdownTexts.Count - 1;
                sequence.AppendCallback(() => _textCountdown.text = countdownText);
                sequence.AppendCallback(() => GameFeelEvents.Raise(isFinal ? FeelEvent.LevelGo : FeelEvent.CountdownTick, Vector3.zero));
                sequence.Append(countdownTransform.DOScale(_countdownScale, _countdownPopDuration).SetEase(_countdownEase));

                // Item cuối giữ nguyên trên màn hình, không fade out.
                bool isLast = i == countdownTexts.Count - 1;
                if (isLast)
                    break;

                sequence.AppendInterval(_countdownHoldDuration);
                sequence.Append(countdownTransform.DOScale(0f, _countdownFadeOutDuration).SetEase(Ease.InBack));
            }

            sequence.OnComplete(() => onComplete?.Invoke());

            // Pause tự động khi pause game / mất focus app, giống các UI effect khác trong project.
            _countdownTween = sequence.SetUpdate(true);
        }

        public void StopCountdown()
        {
            _countdownTween?.Kill();

            ResetCountdownState();
        }

        private void ResetCountdownState()
        {
            _textCountdown.transform.DOKill();
            _textCountdown.transform.localScale = Vector3.zero;
        }

        private void OnDisable()
        {
            // Kill tween khi view bị ẩn/hủy để không giữ reference tới object đã disable.
            _countdownTween?.Kill();
        }
        #endregion
    }
}
