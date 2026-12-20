using System.Collections.Generic;
using PanicKitchen.Data;
using PanicKitchen.Feel;
using PanicKitchen.Network.Gameplay;
using PanicKitchen.UI;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.UI
{
    public class LevelIntroUIController : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private ClientListEvent _onConnectedClientListChanged;
        [SerializeField] private ClientListEvent _onReadyClientIdsChanged;
        [SerializeField] private ClientEvent _onClientReady;
        [SerializeField] private LevelIntroEvent _onStartLevelIntro;
        [SerializeField] private LevelIntroEvent _onAllClientReady;
        [SerializeField] private GamePauseEvent _gameResumeEvent;
        [Tooltip("Bắn ra khi countdown chạy xong. Đồng hồ level chỉ bắt đầu đếm từ lúc này.")]
        [SerializeField] private LevelTimerEvent _onStartLevelTimer;

        [Header("References")]
        [SerializeField] private LevelIntroUIView _view;

        [Header("Countdown Texts")]
        [SerializeField] private List<string> _countdownTexts;

        private bool _countdownStarted;

        void OnEnable()
        {
            ConnectionController.OnLoadProgressChanged += RefreshStartState;
            _onStartLevelIntro.Register(HandleLevelIntroStarted);
            _onConnectedClientListChanged.Register(HandleClientIdsChanged);
            _onAllClientReady.Register(HandleCountdownStarted);
            _onReadyClientIdsChanged.Register(HandleReadyClientIdsChanged);
            _view.BtnReady.onClick.AddListener(HandleBtnReadyClicked);
        }

        void OnDisable()
        {
            ConnectionController.OnLoadProgressChanged -= RefreshStartState;
            _onStartLevelIntro.Unregister(HandleLevelIntroStarted);
            _onConnectedClientListChanged.Unregister(HandleClientIdsChanged);
            _onAllClientReady.Unregister(HandleCountdownStarted);
            _onReadyClientIdsChanged.Unregister(HandleReadyClientIdsChanged);
            _view.BtnReady.onClick.RemoveListener(HandleBtnReadyClicked);
        }

        private void HandleLevelIntroStarted()
        {
            _countdownStarted = false;
            _view.ToggleIntroRoot(true);
            _view.Show();
            RefreshStartState();
        }

        // Chỉ host được bắt đầu level, và chỉ khi mọi client đang kết nối đã load xong; còn lại hiện trạng thái chờ.
        private void RefreshStartState()
        {
            if (_countdownStarted) return;

            NetworkManager network = NetworkManager.Singleton;
            ConnectionController connection = ConnectionController.Instance;
            if (network == null || connection == null || connection.ExpectedCount <= 0)
            {
                _view.ToggleReadyButton(false);
                _view.SetStatus("Connecting...");
                return;
            }

            int loaded = connection.LoadedCount, expected = connection.ExpectedCount;
            if (loaded < expected)
            {
                _view.ToggleReadyButton(false);
                _view.SetStatus($"Waiting for players... ({loaded}/{expected})");
            }
            else if (network.IsServer)
            {
                _view.ToggleReadyButton(true);
                _view.SetStatus("Everyone is here. Press START!");
            }
            else
            {
                _view.ToggleReadyButton(false);
                _view.SetStatus("Waiting for the host to start...");
            }
        }

        private void HandleClientIdsChanged(List<ulong> clientIds)
        {
            _view.RefreshPlayerList(clientIds);
        }

        private void HandleReadyClientIdsChanged(List<ulong> readyClientIds)
        {
            _view.RefreshReadyPlayerList(readyClientIds);
        }

        private void HandleBtnReadyClicked()
        {
            _view.ToggleReadyButton(false);
            ulong clientId = NetworkManager.Singleton.LocalClientId;
            _onClientReady.Raise(clientId);
        }

        private void HandleCountdownStarted()
        {
            _countdownStarted = true;
            _view.ToggleCountdownRoot(true);
            _view.StartCountdown(_countdownTexts, () =>
            {
                _view.Hide();

                // Countdown đã chạy xong -> giờ mới bắt đầu tính giờ cho level.
                MusicEvents.Request(MusicCue.Gameplay);
                _onStartLevelTimer.Raise();
                _gameResumeEvent.Raise();
            });
        }

    }
}
