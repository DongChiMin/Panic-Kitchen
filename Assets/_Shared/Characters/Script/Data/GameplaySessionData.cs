using System;

namespace DongChiMin.Shared
{
    [Serializable]
    public sealed class SessionPlayerInfo
    {
        public ulong ClientId;
        public string UserId = string.Empty;
        public string PlayerName = string.Empty;
        public string AvatarUrl = string.Empty;
        public int CharacterIndex;
        public bool IsReady;
    }

    [Serializable]
    public sealed class GameSessionSnapshot
    {
        public int Version;
        public string LobbyCode = string.Empty;
        public string MapId = string.Empty;
        public SessionPlayerInfo[] Players = Array.Empty<SessionPlayerInfo>();

        public bool TryGetPlayer(ulong clientId, out SessionPlayerInfo player)
        {
            foreach (var candidate in Players)
            {
                if (candidate.ClientId != clientId) continue;
                player = candidate;
                return true;
            }
            player = null;
            return false;
        }
    }

    // Local copy of the host's frozen NGO snapshot for scene initialization.
    public static class GameplaySessionData
    {
        public static GameSessionSnapshot Snapshot { get; private set; }
        public static string SelectedLevelName => Snapshot?.MapId ?? string.Empty;

        /// <summary>Ván chơi một mình ngoài lobby (tutorial offline): có snapshot nhưng không có mã phòng.</summary>
        public static bool IsSolo => Snapshot != null && string.IsNullOrEmpty(Snapshot.LobbyCode);

        public static void SetSnapshot(GameSessionSnapshot snapshot)
        {
            Snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
        }

        public static void Clear()
        {
            Snapshot = null;
        }
    }
}
