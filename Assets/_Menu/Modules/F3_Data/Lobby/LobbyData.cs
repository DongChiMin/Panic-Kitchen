using System.Collections.Generic;
using UnityEngine;
using PanicKitchen.Core;

namespace PanicKitchen.Menu.Data
{
    [System.Serializable]
    public class PlayerSessionData
    {
        public ulong ClientId;
        public int   CharacterIndex;
    }

    public sealed class LobbyData : Singleton<LobbyData>
    {
        public new static LobbyData Instance
        {
            get
            {
                var inst = Singleton<LobbyData>.Instance;
                if (inst != null) return inst;
                return EnsureInstance();
            }
        }

        public static LobbyData EnsureInstance()
        {
            var inst = Singleton<LobbyData>.Instance;
            if (inst != null) return inst;

            var go = new GameObject("LobbyData");
            return go.AddComponent<LobbyData>();
        }

        public string LobbyCode     { get; private set; } = string.Empty;
        public string SessionId     { get; private set; } = string.Empty;
        public string RelayJoinCode { get; private set; } = string.Empty;
        public bool   IsHost        { get; private set; }
        public int    MaxPlayers    { get; private set; } = 4;
        public string SelectedMap   { get; private set; } = string.Empty;

        public List<PlayerSessionData> RoomPlayers { get; private set; } = new List<PlayerSessionData>();

        protected override void Awake()
        {
            base.Awake();
            if (Instance == this)
            {
                transform.SetParent(null);
                DontDestroyOnLoad(gameObject);
            }
        }

        public void SetupAsHost(string lobbyCode, string sessionId = "", string relayJoinCode = "", int maxPlayers = 4)
        {
            LobbyCode     = lobbyCode;
            SessionId     = sessionId;
            RelayJoinCode = relayJoinCode;
            IsHost        = true;
            MaxPlayers    = maxPlayers;
        }

        public void SetupAsClient(string lobbyCode, string sessionId = "", string relayJoinCode = "", int maxPlayers = 4)
        {
            LobbyCode     = lobbyCode;
            SessionId     = sessionId;
            RelayJoinCode = relayJoinCode;
            IsHost        = false;
            MaxPlayers    = maxPlayers;
        }

        public void SetSelectedMap(string mapName)
        {
            SelectedMap = mapName;
        }

        public void Clear()
        {
            LobbyCode     = string.Empty;
            SessionId     = string.Empty;
            RelayJoinCode = string.Empty;
            IsHost        = false;
            MaxPlayers    = 4;
            SelectedMap   = string.Empty;
            RoomPlayers.Clear();
        }
    }
}
