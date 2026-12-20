using System;
using System.Collections.Generic;
using PanicKitchen.Core;
using PanicKitchen.Feel;
using PanicKitchen.Player;
using PanicKitchen.Stations;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    [Serializable]
    public struct DirtyDishesPos
    {
        public Transform Transform;
        public bool IsOccupied;
    }

    public class SinkNetworkAdapter : NetworkBehaviour, ICarrier, IInteractable
    {
        #region Properties and Fields
        public static event Action<SinkNetworkAdapter> OnWashCompleted;

        [SerializeField] private Sink _sink;
        [SerializeField] List<DirtyDishesPos> _dirtyPlatesPos;
        private ulong _networkId;
        private NetworkVariable<int> _dirtyPlatesCount = new NetworkVariable<int>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        //interactable
        private NetworkVariable<bool> _isInteracting = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        #endregion


        #region Methods
        void Awake()
        {
            for(int i = 0; i < _dirtyPlatesPos.Count; i++)
            {
                _dirtyPlatesPos[i].Transform.gameObject.SetActive(false);
                
                var platePos = _dirtyPlatesPos[i];
                platePos.IsOccupied = false;
                _dirtyPlatesPos[i] = platePos;
            }
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _networkId = NetworkObjectId;

            _dirtyPlatesCount.OnValueChanged += HandleDirtyPlatesCountChanged;
            _isInteracting.OnValueChanged += HandleIsInteractingChanged;
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();

            _dirtyPlatesCount.OnValueChanged -= HandleDirtyPlatesCountChanged;
            _isInteracting.OnValueChanged -= HandleIsInteractingChanged;
        }

        private void HandleDirtyPlatesCountChanged(int previousValue, int newValue)
        {
            // Đĩa bẩn đặt vào bồn bị despawn ngay → phát PutDown khi số đĩa tăng
            if (newValue > previousValue) GameFeelEvents.Raise(FeelEvent.PutDown, transform.position);

            //Cập nhật hình ảnh đĩa bẩn dựa theo số lượng _dirtyPlatesCount
            for(int i = 0; i < _dirtyPlatesPos.Count; i++)
            {
                if(i < newValue)
                {
                    _dirtyPlatesPos[i].Transform.gameObject.SetActive(true);
                    var platePos = _dirtyPlatesPos[i];
                    platePos.IsOccupied = true;
                    _dirtyPlatesPos[i] = platePos;
                }
                else if(i >= newValue)
                {
                    _dirtyPlatesPos[i].Transform.gameObject.SetActive(false);
                    var platePos = _dirtyPlatesPos[i];
                    platePos.IsOccupied = false;
                    _dirtyPlatesPos[i] = platePos;
                }
            }

            //Nếu còn đĩa bẩn: rửa tiếp
            if(newValue > 0 && IsInteracting)
            {
                _sink.WashPlate(onWashCompleted: () =>
                {
                    OnWashCompleted?.Invoke(this);
                    GameFeelEvents.Raise(FeelEvent.PlateWashed, transform.position, GetInstanceID());
                    if(IsServer) _dirtyPlatesCount.Value = Mathf.Max(0, _dirtyPlatesCount.Value - 1);
                });
            }


            //Nếu hết đĩa bẩn: dừng rửa
            if(newValue <= 0 && IsInteracting)
            {
                if(IsServer) _isInteracting.Value = false;
            }
        }

        private void HandleIsInteractingChanged(bool previousValue, bool newValue)
        {
            GameFeelEvents.Raise(newValue && _dirtyPlatesCount.Value > 0 ? FeelEvent.WashStart : FeelEvent.WashStop, transform.position, GetInstanceID());
            if(newValue && _dirtyPlatesCount.Value > 0)
            {
                _sink.WashPlate(onWashCompleted: () =>
                {
                    OnWashCompleted?.Invoke(this);
                    GameFeelEvents.Raise(FeelEvent.PlateWashed, transform.position, GetInstanceID());
                    if(IsServer) _dirtyPlatesCount.Value = Mathf.Max(0, _dirtyPlatesCount.Value - 1);
                });
            }
            else
            {
                _sink.StopWashPlate();
            }
        }

        #endregion

        #region ICarrier Implementation
        public ulong NetworkId => _networkId;
        public IHoldable CarryingItem => null;  //Không dùng tới
        public Transform Transform => transform;
        
        public bool CanCarry(IHoldable holdable)
        {
            //Nếu holdable là đĩa bẩn thì trả về true, ngược lại trả về false
            holdable.GetTransform().TryGetComponent(out PlateNetworkAdapter plate);
            if (plate != null)
            {
                return plate.IsDirty;
            }
            return false;
        }

        public void Server_CarryItem(IHoldable holdable)
        {
            //tắt hình ảnh của đĩa cầm trên tay ng chơi
            NetworkItemSpawner.Instance.Server_DespawnItem(holdable.GetTransform().gameObject);
            _dirtyPlatesCount.Value += 1;
        }

        public Transform GetHoldPoint()
        {
            Debug.LogWarning("SinkNetworkAdapter does not support GetHoldPoint. Use Server_DropSpecificItem instead.");
            return null;
        }
        #endregion

        #region IInteractable Implementation
        public bool IsInteracting => _isInteracting.Value;
        public PlayerInteractionType InteractionType => PlayerInteractionType.Wash;
        public Transform GetTransform() => transform;
        

        public bool CanInteract(ulong clientId)
        {
            //Nếu còn tồn tại đĩa bẩn thì cho phép tương tác
            return _dirtyPlatesCount.Value > 0;
        }

        public void Server_StartInteract()
        {                
            _isInteracting.Value = true;
        }

        public void Server_StopInteract()
        {
            _isInteracting.Value = false;
        }
        #endregion
    }
}