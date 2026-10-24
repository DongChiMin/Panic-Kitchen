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

            foreach (var p in players)
            {
                DongChiMin.Shared.CharacterSessionData.SetCharacter(p.ClientId, p.CharacterIndex);
            }

            ulong localId = NetworkManager.Singleton.LocalClientId;
            var localPlayer = players.Find(p => p.ClientId == localId);
            if (localPlayer != null && _characterSelectChangedEvent != null)
            {
                _characterSelectChangedEvent.Raise(localPlayer.CharacterIndex);
            }
        }
    }
}
