using System.Collections;
using PanicKitchen.Core;
using PanicKitchen.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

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
        public NetworkVariable<int> _characterIndex = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<bool> _isCarrying = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<float> _movementSpeed = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> _isInteracting = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<PlayerInteractionType> _interactionType = new NetworkVariable<PlayerInteractionType>(PlayerInteractionType.None, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly NetworkVariable<bool> _isDashing = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        [Header("Throw Settings")]
        [SerializeField] private float _throwSpeed = 11f;
        [SerializeField] private float _throwUpFactor = 0.35f;
        [SerializeField] private float _throwReleaseDelay = 0.12f;
        private bool _isThrowing;

        private Vector3 currentMoveDirection;
        private IInteractable _currentInteractable;

        public int CharacterIndex => _characterIndex.Value;

        public void SetCharacterIndex(int characterIndex)
        {
            if (IsServer && IsSpawned) _characterIndex.Value = characterIndex;
        }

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
                inputHandler.OnDashPressed += HandleDashInput;
                inputHandler.OnThrowPressed += HandleThrowInput;
            }

            _isDashing.OnValueChanged += OnDashingChanged;
            _isCarrying.OnValueChanged += OnCarryStateChange;
            _movementSpeed.OnValueChanged += OnMovementSpeedChanged;
            _isInteracting.OnValueChanged += OnInteractingChanged;
            _interactionType.OnValueChanged += OnInteractionTypeChanged;

            _playerActionNetwork.SetNetworkId(NetworkObjectId); // Thiết lập NetworkId cho PlayerAction
            _playerActionNetwork.SetIsOwner(IsOwner); // Thiết lập trạng thái IsOwner cho PlayerAction

            // Gán skin và đồng bộ nhân vật
            _playerColor.OnValueChanged += OnSkinChanged;
            _playerSkin.SetIndicatorColor(GetPlayerIndicatorColor(OwnerClientId));

            _characterIndex.OnValueChanged += OnCharacterChanged;
            _playerSkin.SetCharacter(_characterIndex.Value);
            _playerSkin.SetCarrying(_isCarrying.Value);
            _playerSkin.SetMovementSpeed(_movementSpeed.Value);
            _playerSkin.SetInteracting(_isInteracting.Value, _interactionType.Value);

            // Lobby dùng LobbyCharacterVisualManager làm nơi xem trước nhân vật duy nhất.
            // Player gameplay chỉ được spawn khi scene Gameplay đã sẵn sàng, nên cả 2 cờ dưới đây
            // luôn bật; giữ lại để một object lỡ spawn ngoài Gameplay không hiện hình / không di chuyển.
            bool isGameplayScene = string.Equals(
                SceneManager.GetActiveScene().name,
                "Gameplay",
                System.StringComparison.OrdinalIgnoreCase);
            _playerSkin.SetVisible(isGameplayScene);
            playerMover.enabled = isGameplayScene;

            // Chỉ server chạy đoạn lệnh này
            if (IsServer)
            {
                var snapshot = DongChiMin.Shared.GameplaySessionData.Snapshot;
                if (snapshot != null && snapshot.TryGetPlayer(OwnerClientId, out var sessionPlayer))
                    _characterIndex.Value = sessionPlayer.CharacterIndex;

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

        private static Color GetPlayerIndicatorColor(ulong clientId)
        {
            switch (clientId % 4)
            {
                case 0: return new Color(0.1f, 0.35f, 1f);
                case 1: return Color.yellow;
                case 2: return Color.red;
                case 3: return new Color(0.15f, 0.8f, 0.2f);
                default: return Color.white;
            }
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();

            if (IsOwner)
            {
                inputHandler.OnInteractPressed -= HandleInteractInput;
                inputHandler.OnPickDropPressed -= HandlePickDropInput;
                inputHandler.OnDashPressed -= HandleDashInput;
                inputHandler.OnThrowPressed -= HandleThrowInput;
            }

            _isDashing.OnValueChanged -= OnDashingChanged;
            _playerColor.OnValueChanged -= OnSkinChanged;
            _characterIndex.OnValueChanged -= OnCharacterChanged;
            _isCarrying.OnValueChanged -= OnCarryStateChange;
            _movementSpeed.OnValueChanged -= OnMovementSpeedChanged;
            _isInteracting.OnValueChanged -= OnInteractingChanged;
            _interactionType.OnValueChanged -= OnInteractionTypeChanged;
        }

        private void Update()
        {
            // 1. Phía Owner Client: Bắn gói tin Input di chuyển lên Server
            if (IsOwner)
            {
                Vector2 moveInput = inputHandler.MovementInput;
                Vector3 moveDir = new Vector3(moveInput.x, 0f, moveInput.y).normalized;

                SubmitMovementServerRpc(moveDir);
                // Update the owning player's animation immediately; the NetworkVariable
                // continues to synchronize the same state to other clients.
                _playerSkin.SetMovementSpeed(moveInput.magnitude);
            }

            // 2. Phía Server: Gọi PlayerMover thực thi di chuyển
            if (IsServer)
            {
                playerMover.SetMoveDirection(currentMoveDirection);
                _movementSpeed.Value = Mathf.Clamp01(currentMoveDirection.magnitude);
                _isDashing.Value = playerMover.IsDashing;

                if (_currentInteractable != null && !_currentInteractable.IsInteracting)
                {
                    _currentInteractable = null;
                    _isInteracting.Value = false;
                }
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

        #region RPCs - Dash & Throw
        private void HandleDashInput()
        {
            RequestDashServerRpc();
        }

        private void HandleThrowInput()
        {
            RequestThrowServerRpc();
        }

        [ServerRpc]
        private void RequestDashServerRpc()
        {
            if (playerMover.TryStartDash())
            {
                Server_TryStopInteract();
            }
        }

        [ServerRpc]
        private void RequestThrowServerRpc()
        {
            IHoldable carryingItem = _playerActionNetwork.CarryingItem;
            if (carryingItem == null) return;

            // Chỉ Ingredient được ném (Plate/Pot không implement IThrowable)
            if (!carryingItem.GetTransform().TryGetComponent(out IThrowable throwable) || !throwable.CanThrow) return;

            if (_isThrowing) return;

            Server_TryStopInteract();

            // Phát anim ngay, đồ rời tay sau một nhịp để khớp khoảnh khắc tung tay
            PlayThrowClientRpc();
            StartCoroutine(ThrowReleaseRoutine(carryingItem, throwable));
        }

        private IEnumerator ThrowReleaseRoutine(IHoldable item, IThrowable throwable)
        {
            _isThrowing = true;
            yield return new WaitForSeconds(_throwReleaseDelay);
            _isThrowing = false;

            // Trong lúc chờ, đồ có thể đã bị thả/đổi bằng thao tác khác
            if (_playerActionNetwork.CarryingItem != item) yield break;

            // Thả đồ khỏi tay giống nhánh "thả đồ" của PickDrop
            item.Server_OnDropped();
            _playerActionNetwork.Server_DropItem();
            _isCarrying.Value = false;

            Vector3 direction = (transform.forward + Vector3.up * _throwUpFactor).normalized;
            throwable.Server_OnThrown(direction * _throwSpeed);
        }

        [ClientRpc]
        private void PlayThrowClientRpc()
        {
            _playerSkin.TriggerThrow();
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
            ObjectDetector objectDetector = _playerActionNetwork.ObjectDetector;
            IInteractable interactable = objectDetector.HighlightObject?.GetComponent<IInteractable>();

            if (interactable != null && interactable.CanInteract(senderClientId))
            {
                interactable.Server_StartInteract();
                _currentInteractable = interactable;
                _interactionType.Value = interactable.InteractionType;
                _isInteracting.Value = interactable.IsInteracting;
            }
        }

        [ServerRpc]
        private void RequestPickDropServerRpc(ServerRpcParams rpcParams = default)
        {
            Server_TryStopInteract();

            // Server nhận gói tin -> Yêu cầu PlayerAction xử lý Cầm/Thả
            ulong senderClientId = rpcParams.Receive.SenderClientId;

            //Xử lý logic
            ObjectDetector objectDetector = _playerActionNetwork.ObjectDetector;
            PlateNetworkAdapter carryingPlate = _playerActionNetwork.CarryingItem?.GetTransform().GetComponent<PlateNetworkAdapter>();               
            PotNetworkAdapter carryingPot = _playerActionNetwork.CarryingItem?.GetTransform().GetComponent<PotNetworkAdapter>();
            IHoldable holdable = objectDetector.HighlightObject?.GetComponent<IHoldable>();
            ICarrier carrier = objectDetector.HighlightObject?.GetComponent<ICarrier>();
            IDropper dropper = objectDetector.HighlightObject?.GetComponent<IDropper>();

            //Nếu đang đứng gần một carrier thì ưu tiên tương tác với carrier trước
            if (carrier != null)
            {
                //Nếu cầm đồ
                if (_playerActionNetwork.IsCarrying)
                {
                    //Nếu đang cầm plate và trên carrier có nguyên liệu ghép được --> ghép món
                    IHoldable itemOnCarrier = carrier.CarryingItem;
                    if(itemOnCarrier != null)
                    {
                        itemOnCarrier.GetTransform().TryGetComponent(out IngredientNetworkAdapter ingredientOnCarrier);
                        if (carryingPlate != null && ingredientOnCarrier != null && carryingPlate.CanCarry(itemOnCarrier) && dropper != null)
                        {
                            //carrier Thả item
                            dropper?.Server_DropItem();

                            //plate nhận item
                            carryingPlate.Server_CarryItem(itemOnCarrier);

                            return;
                        }
                    }

                    //Nếu đang cầm plate có món ăn và carrier là thùng rác -> xóa món, giữ lại plate
                    TrashCanNetworkAdapter trashCanAdapter = carrier.Transform.GetComponent<TrashCanNetworkAdapter>();
                    if(carryingPlate != null && trashCanAdapter != null)
                    {
                        //plate thả item
                        if(carryingPlate.IsCarrying) carryingPlate.Server_DropItem();
                        return;
                    }

                    //Nếu đang cầm plate trống và carrier là nồi -> thử lấy món từ nồi
                    PotNetworkAdapter carrierPot = carrier.Transform.GetComponent<PotNetworkAdapter>();
                    if(carryingPlate != null && carryingPlate.IsCarrying == false && carrierPot != null)
                    {
                        IHoldable holdablePot = carrierPot.GetComponent<IHoldable>();
                        if(carryingPlate.CanCarry(holdablePot))
                        {
                            //plate nhận item
                            carryingPlate.Server_CarryItem(holdablePot);

                            //Pot xóa món
                            carrierPot.Server_DropItem();

                            return;
                        }
                    }

                    //Nếu đang cầm plate trống và trên carrier có nồi -> thử lấy món từ nồi
                    PotNetworkAdapter potOnCarrier = itemOnCarrier?.GetTransform().GetComponent<PotNetworkAdapter>();
                    if(carryingPlate != null && carryingPlate.IsCarrying == false && potOnCarrier != null)
                    {
                        IHoldable holdablePot = potOnCarrier.GetComponent<IHoldable>();
                        if(carryingPlate.CanCarry(holdablePot))
                        {
                            //plate nhận item
                            carryingPlate.Server_CarryItem(holdablePot);

                            //Pot xóa món
                            potOnCarrier.Server_DropItem();

                            return;
                        }
                    }


                    //Nếu đang cầm pot và trên carrier có nguyên liệu nấu được -> ghép món
                    if(carryingPot != null && itemOnCarrier != null && carryingPot.CanCarry(itemOnCarrier) && dropper != null)
                    {
                        //carrier Thả item
                        dropper?.Server_DropItem();

                        //pot nhận item
                        carryingPot.Server_CarryItem(itemOnCarrier);

                        return;
                    }

                    //Nếu đang cầm Pot có nguyên liệu và carrier là thùng rác -> xóa nguyên liệu, giữ lại Pot
                    if(carryingPot != null && trashCanAdapter != null)
                    {
                        //pot thả item
                        if(carryingPot.IsCarrying) carryingPot.Server_DropItem();
                        return;
                    }

                    //Nếu đang cầm Pot có món ăn và carrier là đĩa -> thử trút món ra đĩa
                    carrier.Transform.TryGetComponent(out PlateNetworkAdapter carrierPlate);
                    if(carryingPot != null && carrierPlate != null && !carrierPlate.IsCarrying)
                    {
                        IHoldable holdablePot = carryingPot.GetComponent<IHoldable>();
                        if(carrierPlate.CanCarry(holdablePot))
                        {
                            //plate nhận item
                            carrierPlate.Server_CarryItem(holdablePot);

                            //Pot xóa món
                            carryingPot.Server_DropItem();

                            return;
                        }
                    }


                    //Nếu đang cầm Pot có món ăn và trên carrier có đĩa -> thử trút món ra đĩa
                    if(itemOnCarrier != null)
                    {
                        itemOnCarrier.GetTransform().TryGetComponent(out PlateNetworkAdapter plateOnCarrier);
                        if(carryingPot != null && plateOnCarrier != null && !plateOnCarrier.IsCarrying)
                        {
                            IHoldable holdablePot = carryingPot.GetComponent<IHoldable>();
                            if(plateOnCarrier.CanCarry(holdablePot))
                            {
                                //plate nhận item
                                plateOnCarrier.Server_CarryItem(holdablePot);

                                //Pot xóa món
                                carryingPot.Server_DropItem();

                                return;
                            }
                        }    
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
                //Nếu player không cầm đồ thì thử lấy đồ từ dropper (trừ Plate vì Plate ko cung cấp đồ)
                else
                {
                    if (carryingPlate == null && dropper != null && dropper.CanDropItem)
                    {
                        IHoldable itemToTake = dropper.ItemToDrop;
                        //carrier thả item
                        dropper.Server_DropItem();

                        //Thực hiện hành động lấy item từ carrier
                        itemToTake.Server_OnPickedUp(_playerActionNetwork);
                        _playerActionNetwork.Server_CarryItem(itemToTake);

                        _isCarrying.Value = true;
                        return;
                    }
                }
            }


            //Tương tác với holdable
            //Nếu đang cầm đĩa và trên mặt đất là nguyên liệu có thể ghép được -> ghép món
            if (carryingPlate != null && holdable != null && carryingPlate.CanCarry(holdable))
            {
                //plate nhận item
                carryingPlate.Server_CarryItem(holdable);
                return;
            }

            //Nếu đang cầm nồi và trên mặt đất là nguyên liệu có thể nấu được -> ghép món
            if (carryingPot != null && holdable != null && carryingPot.CanCarry(holdable))
            {
                //pot nhận item
                carryingPot.Server_CarryItem(holdable);
                return;
            }

            //Nếu đang cầm đồ --> thực hiện thả đồ
            if (_playerActionNetwork.CarryingItem != null)
            {
                _playerActionNetwork.CarryingItem.Server_OnDropped();
                _playerActionNetwork.Server_DropItem();
                _isCarrying.Value = false;

                return;
            }

            //Nếu không cầm đồ -> cầm đồ gần nhất trong tầm tương tác
            if (holdable != null)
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
                _isInteracting.Value = false;
            }
        }

        private void OnSkinChanged(Color previousColor, Color newColor)
        {
            // Player identity is represented by the indicator ring.
        }

        private void OnCharacterChanged(int previousIndex, int newIndex)
        {
            _playerSkin.SetCharacter(newIndex);
            if (!string.Equals(SceneManager.GetActiveScene().name, "Gameplay", System.StringComparison.OrdinalIgnoreCase))
                _playerSkin.SetVisible(false);
        }

        private void OnCarryStateChange(bool previousValue, bool newValue)
        {
            _playerActionNetwork.SetCarryingState(newValue);
            _playerSkin.SetCarrying(newValue);
        }

        private void OnDashingChanged(bool previousValue, bool newValue)
        {
            _playerSkin.SetDashing(newValue);
        }

        private void OnMovementSpeedChanged(float previousValue, float newValue)
        {
            _playerSkin.SetMovementSpeed(newValue);
        }

        private void OnInteractingChanged(bool previousValue, bool newValue)
        {
            _playerSkin.SetInteracting(newValue, _interactionType.Value);
        }

        private void OnInteractionTypeChanged(PlayerInteractionType previousValue, PlayerInteractionType newValue)
        {
            if (_isInteracting.Value) _playerSkin.SetInteracting(true, newValue);
        }
    }
}
