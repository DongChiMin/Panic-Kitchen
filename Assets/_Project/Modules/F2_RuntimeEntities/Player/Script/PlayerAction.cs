using System;
using PanicKitchen.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PanicKitchen.Player
{
    public class PlayerAction : MonoBehaviour, ICarrier
    {   
        public HoldableZone HoldableZone => _holdableZone;
        public InteractableZone InteractableZone => _interactableZone;
        public bool IsCarrying => _isCarrying;

        [SerializeField] private HoldableZone _holdableZone;
        [SerializeField] private InteractableZone _interactableZone;
        [SerializeField] private Transform _holdPoint;

        [Header("DEBUG")]
        [SerializeField] private bool _isCarrying;
        [SerializeField] private bool _isOwner;
        private ulong _networkId;
        public ulong NetworkId => _networkId;
        public Transform Transform => transform;

        public void SetNetworkId(ulong networkId)
        {
            _networkId = networkId;
        }

        public void SetIsOwner(bool isOwner)
        {
            _isOwner = isOwner;

            _holdableZone.ToggleHighlight(isOwner);
            _holdableZone.enabled = isOwner;

            _interactableZone.ToggleHighlight(isOwner);
            _interactableZone.enabled = isOwner;
        }

        public Transform GetHoldPoint()
        {
            return _holdPoint;
        }

        public void PerformInteract(ulong clientId)
        {
            _networkId = clientId;
            Debug.Log($"Client {clientId} performed interact action.");
        }

        //Chạy trên Server
        public void PerformPickDrop(ulong clientId)
        {
            _networkId = clientId;
        }

        public void SetCarryingState(bool isCarrying)
        {
            _isCarrying = isCarrying;

            // Nếu đang cầm vật phẩm, tắt highlight của vùng tương tác để tránh nhầm lẫn
            if(_isOwner) _holdableZone.ToggleHighlight(!isCarrying);
        } 
    }
}
