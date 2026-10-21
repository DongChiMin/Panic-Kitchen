using UnityEngine;
using DongChiMin.Shared;
using System.Collections.Generic;
namespace PanicKitchen.Data
{
    [CreateAssetMenu(fileName = "ClientConnectionEvent", menuName = "Events/UI/ClientConnectionEvent")]
    public class ClientListEvent : GameEvent<List<ulong>>
    {
        
    }
}
