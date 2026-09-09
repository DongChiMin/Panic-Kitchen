using PanicKitchen.Core;
using PanicKitchen.Player;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    [RequireComponent(typeof(PlayerInputHandler))]
    [RequireComponent(typeof(PlayerMover))]
    public class PlayerNetworkAdapter : NetworkBehaviour
    {
        [SerializeField] private PlayerInputHandler inputHandler;
        [SerializeField] private PlayerMover playerMover;
        [SerializeField] private PlayerAction _playerAction;
        [SerializeField] private PlayerSkin _playerSkin;
        
        public NetworkVariable<Color> _playerColor = new NetworkVariable<Color>(Color.white, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<bool> _isCarrying = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private Vector3 currentMoveDirection;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            // Nếu không phải là chủ sở hữu nhãn vật này, tắt phần đọc Input Local
            if (!IsOwner)
            {
                inputHandler.enabled = false;
            }
            else
            {
                // Đăng ký nhận sự kiện bấm nút từ Input Handler local
                inputHandler.OnInteractPressed += HandleInteractInput;
                inputHandler.OnPickDropPressed += HandlePickDropInput;
            }

            _isCarrying.OnValueChanged += OnCarryStateChange; 

            _playerAction.SetNetworkId(NetworkObjectId); // Thiết lập NetworkId cho PlayerAction
            _playerAction.SetIsOwner(IsOwner); // Thiết lập trạng thái IsOwner cho PlayerAction

            //TODO: chạy phần gán skin vào đây
            _playerColor.OnValueChanged += OnSkinChanged;
            _playerSkin.SetColor(_playerColor.Value);
            //Chỉ server chạy đoạn lệnh này: gán cho chủ phòng màu đỏ và còn lại màu xanh
            if (IsServer)
            {
                if(IsOwner)
                {
                    _playerColor.Value = new Color (0.8f, 0.2f, 0.2f); // Red
                }
                else
                {
                    _playerColor.Value = new Color (0.2f, 0.2f, 0.8f); // Blue
                }
            }
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();

            if (IsOwner)
            {
                inputHandler.OnInteractPressed -= HandleInteractInput;
                inputHandler.OnPickDropPressed -= HandlePickDropInput;
            }

            _playerColor.OnValueChanged -= OnSkinChanged;
            _isCarrying.OnValueChanged -= OnCarryStateChange;
        }

        private void Update()
        {
            // 1. Phía Owner Client: Bắn gói tin Input di chuyển lên Server
            if (IsOwner)
            {
                Vector2 moveInput = inputHandler.MovementInput;
                Vector3 moveDir = new Vector3(moveInput.x, 0f, moveInput.y).normalized;
                
                SubmitMovementServerRpc(moveDir);
            }

            // 2. Phía Server: Gọi PlayerMover thực thi di chuyển
            if (IsServer)
            {
                playerMover.SetMoveDirection(currentMoveDirection);
            }
        }

        #region RPCs - Movement
        [ServerRpc]
        private void SubmitMovementServerRpc(Vector3 moveDirection)
        {
            currentMoveDirection = moveDirection;
        }
        #endregion

        #region RPCs - Actions & Interactions
        private void HandleInteractInput()
        {
            RequestInteractServerRpc();
        }

        private void HandlePickDropInput()
        {
            RequestPickDropServerRpc();
        }

        [ServerRpc]
        private void RequestInteractServerRpc(ServerRpcParams rpcParams = default)
        {
            // Server nhận gói tin -> Yêu cầu PlayerAction xử lý
            ulong senderClientId = rpcParams.Receive.SenderClientId;
            _playerAction.PerformInteract(senderClientId);
        }

        [ServerRpc]
        private void RequestPickDropServerRpc(ServerRpcParams rpcParams = default)
        {
            // Server nhận gói tin -> Yêu cầu PlayerAction xử lý Cầm/Thả
            ulong senderClientId = rpcParams.Receive.SenderClientId;
            
            //Xử lý logic
            HoldableZone holdableZone = _playerAction.HoldableZone;
            IHoldable holdable = holdableZone.CurrentHoldable;
            CarrierZone carrierZone = _playerAction.CarrierZone;
            ICarrier carrier = carrierZone.CurrentCarrier;

            //Nếu đang đứng gần một carrier thì ưu tiên tương tác với carrier trước
            if(carrier != null)
            {
                //Nếu player đang cầm đồ thì đưa đồ cho carrier
                if(_playerAction.IsCarrying)
                {
                    IHoldable itemToGive = _playerAction.CarryingItem;
                    if(carrier.CanCarry(senderClientId))
                    {
                        //thả item ra khỏi tay
                        holdable.Server_OnDropped();
                        _playerAction.DropItem();
                        
                        //carrier nhận item
                        carrier.CarryItem(itemToGive);

                        _isCarrying.Value = false;
                    }

                    return;
                }
                //Nếu player không cầm đồ thì thử lấy đồ từ carrier
                else
                {
                    if(carrier.CanGiveItem)
                    {
                        IHoldable itemToTake = carrier.ItemToGive;
                        if(itemToTake.CanBePickedUp(senderClientId))
                        {
                            //carrier thả item
                            carrier.DropItem();

                            //Thực hiện hành động lấy item từ carrier
                            itemToTake.Server_OnPickedUp(_playerAction);
                            _playerAction.CarryItem(itemToTake);



                            _isCarrying.Value = true;
                        }
                    }
                    return;
                }
            }


            //Tương tác với holdable
            if (holdable != null)
            {
                Debug.Log($"Player {senderClientId} interacted with holdable {holdable.ToString()}");
                if (holdable.IsPickedUp)
                {
                    // Nếu vật phẩm đang được cầm, thực hiện hành động thả
                    holdable.Server_OnDropped();
                    _playerAction.DropItem();
                    _isCarrying.Value = false;
                }
                else
                {
                    // Nếu vật phẩm chưa được cầm, thực hiện hành động nhặt
                    if (holdable.CanBePickedUp(senderClientId))
                    {
                        holdable.Server_OnPickedUp(_playerAction);
                        _playerAction.CarryItem(holdable);
                        _isCarrying.Value = true;
                    }
                }
            }

        }
        #endregion
    
        private void OnSkinChanged(Color previousColor, Color newColor)
        {
            _playerSkin.SetColor(newColor);
        }

        private void OnCarryStateChange(bool previousValue, bool newValue)
        {
            _playerAction.SetCarryingState(newValue);
        }
    }
}