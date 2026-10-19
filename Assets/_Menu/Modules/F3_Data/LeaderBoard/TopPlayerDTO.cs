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
    }

    [Serializable]
    public class TopPlayerListDTO
    {
        public List<TopPlayerDTO> Players;
    }
}
