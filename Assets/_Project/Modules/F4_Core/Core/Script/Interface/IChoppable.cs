using System;
using UnityEngine;

namespace PanicKitchen.Core
{
    public interface IChoppable
    {
        bool CanBeChopped { get; }

        void Server_Chop(Action OnChopCompleted);
        void Server_StopChop();
    }
}
