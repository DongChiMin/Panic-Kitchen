using System;
using System.Collections.Generic;

namespace PanicKitchen.Menu.Data
{
    [Serializable]
    public class TopPlayerDTO
    {
        public int Rank;
        public string UserId;
        public string FullName;
        public string AvatarUrl;
        public int MaxStage;
        public int TotalStars;

        public string Id { get => UserId; set => UserId = value; }
        public string Name { get => !string.IsNullOrEmpty(FullName) ? FullName : UserId; set => FullName = value; }
        public int Score { get => TotalStars; set => TotalStars = value; }
    }

    [Serializable]
    public class TopPlayerListDTO
    {
        public List<TopPlayerDTO> Players;
    }
}
