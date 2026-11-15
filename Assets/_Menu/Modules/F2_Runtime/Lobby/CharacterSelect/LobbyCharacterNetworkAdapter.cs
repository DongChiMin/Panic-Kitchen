using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;

namespace PanicKitchen.Menu.Runtime
{
    public class LobbyCharacterNetworkAdapter : MonoBehaviour
    {
        [Header("Events")]
        [SerializeField] private CharacterSelectEvent _characterSelectRequestedEvent;
        [SerializeField] private CharacterSelectEvent _characterSelectChangedEvent;

        private void OnEnable()
        {
            if (LobbyNetworkManager.Instance != null)
            {
                LobbyNetworkManager.Instance.OnPlayerListChanged += HandlePlayerListChanged;
            }
        }

        private void OnDisable()
        {
            if (LobbyNetworkManager.Instance != null)
            {
                LobbyNetworkManager.Instance.OnPlayerListChanged -= HandlePlayerListChanged;
            }
        }

        private void HandlePlayerListChanged(List<PlayerLobbyState> players)
        {
            if (players == null || NetworkManager.Singleton == null)
            {
                return;
            }

            ulong localId = NetworkManager.Singleton.LocalClientId;
            var localPlayer = players.Find(p => p.ClientId == localId);
            if (localPlayer == null) return;

            // Lựa chọn trên máy này là chuẩn: danh sách từ host có thể còn chỉ số mặc định (0) khi vừa vào phòng.
            // Lệch thì gửi lại cho host thay vì để danh sách kéo nhân vật về nhân vật đầu tiên.
            int localIndex = DongChiMin.Shared.CharacterSessionData.LocalCharacterIndex;
            if (localPlayer.CharacterIndex != localIndex)
            {
                LobbyNetworkManager.Instance?.SendCharacterSelect(localIndex);
                return;
            }
            _characterSelectChangedEvent?.Raise(localPlayer.CharacterIndex);
        }
    }
}
