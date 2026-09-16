using System;
using PanicKitchen.Core;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public partial class PlayerActionNetworkAdapter : NetworkBehaviour
    {   
        [Header("DEBUG")]
        [SerializeField] private GameObject _carryingObject;
    }
}
