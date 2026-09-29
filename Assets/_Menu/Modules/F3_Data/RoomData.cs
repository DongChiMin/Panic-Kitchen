using System.Collections.Generic;
using PanicKitchen.Core;
using UnityEngine;

namespace PanicKitchen.Data
{
    [System.Serializable]
    public class PlayerSessionData
    {
        public ulong ClientId;
        public int   CharacterIndex;
    }

    public sealed class RoomData : Singleton<RoomData>
    {
        public string LobbyCode   { get; private set; }
        public bool   IsHost      { get; private set; }
        public int    MaxPlayers  { get; private set; } = 4;
        public string SelectedMap { get; private set; } = string.Empty;

        public List<PlayerSessionData> RoomPlayers { get; private set; } = new List<PlayerSessionData>();

        // Decode mã 6 số thành IP: "001015" → "<subnet>.1.15" (dựa trên LAN IP của máy hiện tại)
        public static string DecodeLobbyCodeToIP(string code)
        {
            if (string.IsNullOrEmpty(code)) return "127.0.0.1";

            if (code.Contains(".")) return code;

            if (code.Length == 6 && int.TryParse(code, out _))
            {
                string localIP = "127.0.0.1";
                try
                {
                    var host = System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName());
                    foreach (var ip in host.AddressList)
                    {
                        if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                        {
                            localIP = ip.ToString();
                            break;
                        }
                    }
                }
                catch { }

                string[] parts = localIP.Split('.');
                if (parts.Length == 4)
                {
                    int p3 = int.Parse(code.Substring(0, 3));
                    int p4 = int.Parse(code.Substring(3, 3));
                    return $"{parts[0]}.{parts[1]}.{p3}.{p4}";
                }
            }
            return code;
        }

        protected override void Awake()
        {
            base.Awake();
            if (Instance == this)
            {
                transform.SetParent(null);
                DontDestroyOnLoad(gameObject);
            }
        }

        public void SetupAsHost(string lobbyCode, int maxPlayers = 4)
        {
            LobbyCode  = lobbyCode;
            IsHost     = true;
            MaxPlayers = maxPlayers;
        }

        public void SetupAsClient(string lobbyCode)
        {
            LobbyCode  = lobbyCode;
            IsHost     = false;
            MaxPlayers = 4;
        }

        public void SetSelectedMap(string mapName)
        {
            SelectedMap = mapName;
        }

        public void Clear()
        {
            LobbyCode   = string.Empty;
            IsHost      = false;
            MaxPlayers  = 4;
            SelectedMap = string.Empty;
            RoomPlayers.Clear();
        }
    }
}
