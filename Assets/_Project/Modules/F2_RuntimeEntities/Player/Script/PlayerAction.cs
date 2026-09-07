using System;
using PanicKitchen.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PanicKitchen.Player
{
    public class PlayerAction : MonoBehaviour, ICarrier
    {
        [SerializeField] private InteractZone _interactZone;
        [SerializeField] private Transform _holdPoint;

        public Transform GetHoldPoint()
        {
            return _holdPoint;
        }

        public void PerformInteract(ulong clientId)
        {
            Debug.Log($"Client {clientId} performed interact action.");
        }

        public void PerformPickDrop(ulong clientId)
        {
            IHoldable holdable = _interactZone.CurrentHoldable;
            if (holdable != null)
            {
                if (holdable.IsPickedUp)
                {
                    // Nếu vật phẩm đang được cầm, thực hiện hành động thả
                    holdable.OnDropped();
                    _interactZone.ToggleHighlight(true);
                }
                else
                {
                    // Nếu vật phẩm chưa được cầm, thực hiện hành động nhặt
                    if (holdable.CanBePickedUp(clientId))
                    {
                        holdable.OnPickedUp(this);
                        _interactZone.ToggleHighlight(false);
                    }
                }
            }
        }
    }
}
