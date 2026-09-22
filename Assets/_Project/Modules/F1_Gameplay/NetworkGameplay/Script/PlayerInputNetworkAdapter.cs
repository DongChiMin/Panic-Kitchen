using PanicKitchen.Core;
using PanicKitchen.Player;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    [RequireComponent(typeof(PlayerInputHandler))]
    [RequireComponent(typeof(PlayerMover))]
    public class PlayerInputNetworkAdapter : NetworkBehaviour
    {
        [SerializeField] private PlayerInputHandler inputHandler;
        [SerializeField] private PlayerMover playerMover;
        [SerializeField] private PlayerActionNetworkAdapter _playerActionNetwork;
        [SerializeField] private PlayerSkin _playerSkin;

        public NetworkVariable<Color> _playerColor = new NetworkVariable<Color>(Color.white, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<bool> _isCarrying = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private Vector3 currentMoveDirection;
        private IInteractable _currentInteractable;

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

            _playerActionNetwork.SetNetworkId(NetworkObjectId); // Thiết lập NetworkId cho PlayerAction
            _playerActionNetwork.SetIsOwner(IsOwner); // Thiết lập trạng thái IsOwner cho PlayerAction

            //TODO: chạy phần gán skin vào đây
            _playerColor.OnValueChanged += OnSkinChanged;
            _playerSkin.SetColor(_playerColor.Value);
            //Chỉ server chạy đoạn lệnh này: gán cho chủ phòng màu đỏ và còn lại màu xanh
            if (IsServer)
            {
                if (IsOwner)
                {
                    _playerColor.Value = new Color(0.8f, 0.2f, 0.2f); // Red
                }
                else
                {
                    _playerColor.Value = new Color(0.2f, 0.2f, 0.8f); // Blue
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

            if (moveDirection.sqrMagnitude > 0.001f)
            {
                Server_TryStopInteract();
            }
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
            Server_TryStopInteract();
            // Server nhận gói tin -> Yêu cầu PlayerAction xử lý
            ulong senderClientId = rpcParams.Receive.SenderClientId;

            //Xử lý logic
            InteractableZone interactableZone = _playerActionNetwork.InteractableZone;
            IInteractable interactable = interactableZone.CurrentInteractable;

            if (interactable != null && interactable.CanInteract(senderClientId))
            {
                interactable.Server_Interact();
                _currentInteractable = interactable;
            }
        }

        [ServerRpc]
        private void RequestPickDropServerRpc(ServerRpcParams rpcParams = default)
        {
            Server_TryStopInteract();

            // Server nhận gói tin -> Yêu cầu PlayerAction xử lý Cầm/Thả
            ulong senderClientId = rpcParams.Receive.SenderClientId;

            //Xử lý logic
            HoldableZone2 holdableZone = _playerActionNetwork.HoldableZone;
            CarrierZone2 carrierZone = _playerActionNetwork.CarrierZone;
            PlateNetworkAdapter plateNetworkAdapter = _playerActionNetwork.CarryingItem?.GetTransform().GetComponent<PlateNetworkAdapter>();               
            IHoldable holdable = holdableZone.CurrentHoldable;
            ICarrier carrier = carrierZone.CurrentCarrier;

            //Nếu đang đứng gần một carrier thì ưu tiên tương tác với carrier trước
            Debug.Log("carrier: " + carrier);
            if (carrier != null)
            {
                //Nếu cầm đồ
                if (_playerActionNetwork.IsCarrying)
                {
                    //Nếu đang cầm plate và trên carrier có nguyên liệu ghép được --> ghép món
                    IHoldable itemOnCarrier = carrier.CarryingItem;
                    if (plateNetworkAdapter != null && itemOnCarrier != null && plateNetworkAdapter.CanCarry(itemOnCarrier))
                    {
                        //carrier Thả item
                        carrier.Server_DropItem();

                        //plate nhận item
                        plateNetworkAdapter.Server_CarryItem(itemOnCarrier);

                        return;
                    }

                    //Nếu đang cầm plate có món ăn và carrier là thùng rác -> xóa món, giữ lại plate
                    TrashCanNetworkAdapter trashCanAdapter = carrier.Transform.GetComponent<TrashCanNetworkAdapter>();
                    if(plateNetworkAdapter != null && trashCanAdapter != null)
                    {
                        //plate thả item
                        if(plateNetworkAdapter.IsCarrying) plateNetworkAdapter.Server_DropItem();
                        return;
                    }

                    //Nếu đang cầm đồ khác -> thử đặt đồ lên
                    IHoldable itemToGive = _playerActionNetwork.CarryingItem;
                    if (carrier.CanCarry(itemToGive))
                    {
                        //thả item ra khỏi tay
                        itemToGive.Server_OnDropped();
                        _playerActionNetwork.Server_DropItem();

                        //carrier nhận item
                        carrier.Server_CarryItem(itemToGive);
                        itemToGive.Server_OnPickedUp(carrier);

                        _isCarrying.Value = false;
                        return;
                    }
                    else
                    {
                        return;     //Nếu không thể đặt đồ lên carrier thì không làm gì cả
                        //TODO: có thể thêm thông báo tại đây
                    }
                    
                }
                //Nếu player không cầm đồ thì thử lấy đồ từ carrier
                else
                {
                    if (carrier.CanGiveItem)
                    {
                        IHoldable itemToTake = carrier.ItemToGive;
                        if (itemToTake.CanBePickedUp(senderClientId))
                        {
                            //carrier thả item
                            carrier.Server_DropItem();

                            //Thực hiện hành động lấy item từ carrier
                            itemToTake.Server_OnPickedUp(_playerActionNetwork);
                            _playerActionNetwork.Server_CarryItem(itemToTake);



                            _isCarrying.Value = true;
                        }
                        return;
                    }
                }
            }


            //Tương tác với holdable
            //Nếu đang cầm đĩa và trên mặt đất là nguyên liệu có thể ghép được -> ghép món
            Debug.Log("plateNetworkAdapter: " + plateNetworkAdapter + ", holdable: " + holdable);
            Debug.Log($"Check conditions: plateNetworkAdapter != null: {plateNetworkAdapter != null}, holdable != null: {holdable != null}, holdable.CanBePickedUp(senderClientId): {holdable?.CanBePickedUp(senderClientId)}, plateNetworkAdapter.CanCarry(holdable): {plateNetworkAdapter?.CanCarry(holdable)}");
            if (plateNetworkAdapter != null && holdable != null && holdable.CanBePickedUp(senderClientId) && plateNetworkAdapter.CanCarry(holdable))
            {
                //plate nhận item
                plateNetworkAdapter.Server_CarryItem(holdable);
                return;
            }


            Debug.Log("holdable: " + holdable);
            //Nếu đang cầm đồ --> thực hiện thả đồ
            if (_playerActionNetwork.CarryingItem != null)
            {
                _playerActionNetwork.CarryingItem.Server_OnDropped();
                _playerActionNetwork.Server_DropItem();
                _isCarrying.Value = false;

                return;
            }

            Debug.Log("holdable: " + holdable);
            //Nếu không cầm đồ -> cầm đồ gần nhất trong tầm tương tác
            if (holdable != null && holdable.CanBePickedUp(senderClientId))
            {
                holdable.Server_OnPickedUp(_playerActionNetwork);
                _playerActionNetwork.Server_CarryItem(holdable);
                _isCarrying.Value = true;

                return;
            }

        }
        #endregion

        private void Server_TryStopInteract()
        {
            if (_currentInteractable != null)
            {
                _currentInteractable.Server_StopInteract();
                _currentInteractable = null;
            }
        }

        private void OnSkinChanged(Color previousColor, Color newColor)
        {
            _playerSkin.SetColor(newColor);
        }

        private void OnCarryStateChange(bool previousValue, bool newValue)
        {
            _playerActionNetwork.SetCarryingState(newValue);
        }
    }
}