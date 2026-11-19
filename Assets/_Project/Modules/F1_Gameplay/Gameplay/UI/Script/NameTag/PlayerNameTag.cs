using DongChiMin.Shared;
using PanicKitchen.Network.Gameplay;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PanicKitchen.Gameplay.UI
{
    /// <summary>
    /// Tên người chơi (chủ sở hữu nhân vật) trên đầu nhân vật. Gắn trên child "NameTag" (canvas world-space + FaceCamera)
    /// của Player.prefab. Tên lấy từ GameplaySessionData.Snapshot theo OwnerClientId (mọi máy đều có snapshot) → không cần
    /// thêm biến mạng; nhân vật được tái sử dụng/đổi chủ khi Retry/Next Level vẫn đúng tên vì đọc lại định kỳ.
    /// </summary>
    public sealed class PlayerNameTag : MonoBehaviour
    {
        private const string GameplaySceneName = "Gameplay";
        private const float RefreshInterval = 0.5f;

        [SerializeField] private GameObject _canvasRoot;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private Color _localColor = new Color(1f, 0.85f, 0.35f);
        [SerializeField] private Color _remoteColor = Color.white;

        private PlayerInputNetworkAdapter _player;
        private float _nextRefresh;
        private ulong _lastOwner = ulong.MaxValue;

        private void Awake()
        {
            _player = GetComponentInParent<PlayerInputNetworkAdapter>();
            if (_canvasRoot != null) _canvasRoot.SetActive(false);
        }

        private void LateUpdate()
        {
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + RefreshInterval;
            Refresh();
        }

        private void Refresh()
        {
            if (_canvasRoot == null || _label == null) return;

            // Chỉ hiện trong Gameplay khi nhân vật đã spawn (về lobby nhân vật bị ẩn rồi despawn).
            bool inGameplay = string.Equals(SceneManager.GetActiveScene().name, GameplaySceneName, System.StringComparison.OrdinalIgnoreCase);
            bool show = inGameplay && _player != null && _player.IsSpawned;
            if (_canvasRoot.activeSelf != show) _canvasRoot.SetActive(show);
            if (!show) { _lastOwner = ulong.MaxValue; return; }

            ulong owner = _player.OwnerClientId;
            if (owner == _lastOwner) return;
            _lastOwner = owner;

            string displayName = null;
            var snapshot = GameplaySessionData.Snapshot;
            if (snapshot != null && snapshot.TryGetPlayer(owner, out var info)) displayName = info.PlayerName;
            if (string.IsNullOrWhiteSpace(displayName)) displayName = owner == NetworkManager.ServerClientId ? "Host" : $"Player {owner}";
            _label.text = displayName;

            bool isLocal = NetworkManager.Singleton != null && owner == NetworkManager.Singleton.LocalClientId;
            _label.color = isLocal ? _localColor : _remoteColor;
        }
    }
}
