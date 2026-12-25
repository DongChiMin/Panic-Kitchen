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

        private static bool _pickDropBlocked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTutorialBlocks() => _pickDropBlocked = false;

        /// <summary>
        /// Tutorial: chỉ cho tương tác với vật thể mà <paramref name="filter"/> trả true (null = bỏ chặn).
        /// <paramref name="blockPickDrop"/> = true thì phím cầm/thả (Space) bị khóa hẳn, chỉ còn phím tương tác (E).
        /// </summary>
        public static void SetInteractionFilter(System.Func<GameObject, bool> filter, bool blockPickDrop = false)
        {
            ObjectDetector.InteractionFilter = filter;
            _pickDropBlocked = filter != null && blockPickDrop;
        }
        [SerializeField] private PlayerActionNetworkAdapter _playerActionNetwork;
        [SerializeField] private PlayerSkin _playerSkin;

        public NetworkVariable<Color> _playerColor = new NetworkVariable<Color>(Color.white, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> _characterIndex = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<bool> _isCarrying = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<float> _movementSpeed = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> _isInteracting = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<PlayerInteractionType> _interactionType = new NetworkVariable<PlayerInteractionType>(PlayerInteractionType.None, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly NetworkVariable<bool> _isDashing = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        // Owner ghi: nhân vật này có đang được điều khiển không (một người chơi có thể sở hữu nhiều nhân vật, xem
        // LocalCharacterSwitcher). Mặc định true = trường hợp thường, mỗi người một nhân vật.
        private readonly NetworkVariable<bool> _isControlled = new NetworkVariable<bool>(true, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        /// <summary>Nhân vật đang nhận input của chủ sở hữu (luôn true nếu người đó chỉ có một nhân vật).</summary>
        public bool IsControlled => _isControlled.Value;

        [Header("Throw Settings")]
        [SerializeField] private float _throwSpeed = 18f;
        [SerializeField] private float _throwUpFactor = 0.06f;
        [SerializeField] private float _throwReleaseDelay = 0.12f;
        private bool _isThrowing;

        private Vector3 currentMoveDirection;
        private Vector3 _lastSentMoveDir;
        private IInteractable _currentInteractable;

        public int CharacterIndex => _characterIndex.Value;
        private bool IsLevelLoading => ConnectionController.Instance != null && !ConnectionController.Instance.IsPresentationReady;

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

            PanicKitchen.Feel.GameFeelEvents.Raise(PanicKitchen.Feel.FeelEvent.PlayerSpawn, transform.position, GetInstanceID());

            _playerSkin.AudioTriggered += HandleSkinAudioTrigger;
            _isDashing.OnValueChanged += OnDashingChanged;
            _isCarrying.OnValueChanged += OnCarryStateChange;
            _movementSpeed.OnValueChanged += OnMovementSpeedChanged;
            _isInteracting.OnValueChanged += OnInteractingChanged;
            _interactionType.OnValueChanged += OnInteractionTypeChanged;

            _playerActionNetwork.SetNetworkId(NetworkObjectId); // Thiết lập NetworkId cho PlayerAction
            _playerActionNetwork.SetIsOwner(IsOwner && _isControlled.Value); // Highlight vật gần nhất chỉ cho nhân vật đang điều khiển

            // Gán skin và đồng bộ nhân vật
            _playerColor.OnValueChanged += OnSkinChanged;
            _playerSkin.SetIndicatorColor(GetPlayerIndicatorColor(OwnerClientId));
            _isControlled.OnValueChanged += OnControlledChanged;
            _playerSkin.SetIndicatorShown(_isControlled.Value);
            if (IsOwner) LocalCharacterSwitcher.Register(this);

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
            if (isGameplayScene)
            {
                var snapshot = DongChiMin.Shared.GameplaySessionData.Snapshot;
                string displayName = snapshot != null && snapshot.TryGetPlayer(OwnerClientId, out var player)
                    && !string.IsNullOrWhiteSpace(player.PlayerName)
                    ? player.PlayerName
                    : $"Player {OwnerClientId + 1}";
                _playerSkin.ShowPlayerName(displayName, IsOwner);
            }
            // Owner-authority: chỉ máy sở hữu mô phỏng di chuyển (không chờ server); các bản sao chỉ nhận vị trí qua NetworkTransform.
            playerMover.enabled = isGameplayScene && IsOwner;
            if (TryGetComponent(out Rigidbody body)) body.isKinematic = !IsOwner;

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

        // Cùng bảng màu theo slot như vòng chân ở lobby. Slot = vị trí trong snapshot (thứ tự lobby), không phải clientId.
        private static Color GetPlayerIndicatorColor(ulong clientId)
        {
            var players = DongChiMin.Shared.GameplaySessionData.Snapshot?.Players;
            if (players != null)
                for (int slot = 0; slot < players.Length; slot++)
                    if (players[slot].ClientId == clientId) return DongChiMin.Shared.LobbySlotColors.Get(slot);
            return DongChiMin.Shared.LobbySlotColors.Get((int)(clientId % 4));
        }

        // AudioTrigger nhúng trong clip chef → âm đúng khung hình (dao chạm thớt, tay chạm nước) ở mọi máy
        private void HandleSkinAudioTrigger(string audioName)
        {
            switch (audioName)
            {
                case "Chop":
                    PanicKitchen.Feel.GameFeelEvents.Raise(PanicKitchen.Feel.FeelEvent.ChopHit, transform.position, GetInstanceID());
                    break;
                case "WashingSplash":
                    PanicKitchen.Feel.GameFeelEvents.Raise(PanicKitchen.Feel.FeelEvent.WashSplash, transform.position, GetInstanceID());
                    break;
            }
        }

        // Server: nhân vật biến mất giữa trận (rớt mạng / rời phòng) → nhả trạm đang thao tác và đặt đồ đang cầm xuống,
        // nếu không vật đó vẫn trỏ tới người đã thoát (collider tắt) và không ai nhặt được nữa.
        private void Server_ReleaseHeldThings()
        {
            // Đóng phiên hoặc đổi scene: mọi thứ đều bị hủy, không được đụng vào parent/NetworkVariable.
            if (!IsServer || NetworkManager == null || NetworkManager.ShutdownInProgress || !gameObject.scene.isLoaded) return;

            try
            {
                if (_currentInteractable is Object station && station != null) _currentInteractable.Server_StopInteract();
                _currentInteractable = null;

                IHoldable item = _playerActionNetwork.CarryingItem;
                if (!(item is NetworkBehaviour itemBehaviour) || itemBehaviour == null || !itemBehaviour.IsSpawned) return;

                item.Server_OnDropped();
                _playerActionNetwork.Server_DropItem();
            }
            catch (System.Exception exception)
            {
                // Không được chặn phần dọn dẹp ngắt kết nối phía sau.
                Debug.LogException(exception, this);
            }
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            Server_ReleaseHeldThings();
            if (_playerSkin != null) _playerSkin.AudioTriggered -= HandleSkinAudioTrigger;

            if (IsOwner)
            {
                inputHandler.OnInteractPressed -= HandleInteractInput;
                inputHandler.OnPickDropPressed -= HandlePickDropInput;
                inputHandler.OnDashPressed -= HandleDashInput;
                inputHandler.OnThrowPressed -= HandleThrowInput;
            }

            LocalCharacterSwitcher.Unregister(this);
            _playerSkin.HidePlayerName();
            _isControlled.OnValueChanged -= OnControlledChanged;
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
                LocalCharacterSwitcher.Tick(inputHandler.SwitchCharacterPressedThisFrame);
            }

            // Nhân vật không được điều khiển (đang dùng nhân vật khác) thì đứng yên, bỏ qua input.
            if (IsOwner && IsControlled)
            {
                Vector2 moveInput = IsLevelLoading ? Vector2.zero : inputHandler.MovementInput;
                Vector3 moveDir = new Vector3(moveInput.x, 0f, moveInput.y).normalized;

                playerMover.SetMoveDirection(moveDir); // owner tự di chuyển ngay, không chờ server
                // Server chỉ cần biết khi hướng đổi (dừng interact, đồng bộ animation cho máy khác).
                if ((moveDir - _lastSentMoveDir).sqrMagnitude > 0.0001f)
                {
                    _lastSentMoveDir = moveDir;
                    SubmitMovementServerRpc(moveDir);
                }
                // Update the owning player's animation immediately; the NetworkVariable
                // continues to synchronize the same state to other clients.
                _playerSkin.SetMovementSpeed(moveInput.magnitude);
            }

            // 2. Phía Server: không mô phỏng di chuyển nữa, chỉ phát lại trạng thái cho animation
            if (IsServer)
            {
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
            if (!IsControlled || IsLevelLoading) return;
            // Owner dash tại chỗ; cooldown/hướng do PlayerMover local quyết định.
            if (playerMover.TryStartDash()) RequestDashServerRpc();
        }

        private void HandleThrowInput()
        {
            if (!IsControlled || IsLevelLoading) return;
            if (ObjectDetector.InteractionFilter != null) return; // đang bị chặn tương tác (tutorial): không ném đồ lung tung
            RequestThrowServerRpc();
        }

        /// <summary>Owner: bật/tắt điều khiển nhân vật này (gọi bởi <see cref="LocalCharacterSwitcher"/>).</summary>
        internal void SetControlledLocal(bool controlled)
        {
            if (!IsOwner) return;
            if (_isControlled.Value != controlled) _isControlled.Value = controlled;

            _playerActionNetwork.SetIsOwner(controlled);
            _playerSkin.SetIndicatorShown(controlled);
            _playerSkin.SetIndicatorEmphasized(LocalCharacterSwitcher.OwnedCount > 1);
            if (controlled) return;

            // Nhả nhân vật: dừng lại tại chỗ (đang băm/rửa thì vẫn tiếp tục vì hướng = 0 không ngắt tương tác).
            playerMover.SetMoveDirection(Vector3.zero);
            _playerSkin.SetMovementSpeed(0f);
            if (_lastSentMoveDir != Vector3.zero)
            {
                _lastSentMoveDir = Vector3.zero;
                SubmitMovementServerRpc(Vector3.zero);
            }
        }

        private void OnControlledChanged(bool previousValue, bool newValue)
        {
            _playerSkin.SetIndicatorShown(newValue);
            if (IsOwner) _playerActionNetwork.SetIsOwner(newValue);
        }

        [ServerRpc]
        private void RequestDashServerRpc()
        {
            if (IsLevelLoading) return;
            // Host-owner đã tự bắt đầu dash ở HandleDashInput; bản sao của client khác chỉ ghi trạng thái để phát _isDashing.
            if (!IsOwner) playerMover.TryStartDash();
            Server_TryStopInteract();
        }

        /// <summary>Server đặt lại vị trí player. Owner-authority nên phải báo cho owner tự dịch chuyển.</summary>
        public void Server_Teleport(Vector3 position, Quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
            if (IsOwner) TeleportLocal(position, rotation);
            else TeleportOwnerClientRpc(position, rotation, new ClientRpcParams
            {
                Send = new ClientRpcSendParams { TargetClientIds = new[] { OwnerClientId } }
            });
        }

        [ClientRpc]
        private void TeleportOwnerClientRpc(Vector3 position, Quaternion rotation, ClientRpcParams rpcParams = default)
        {
            if (IsOwner) TeleportLocal(position, rotation);
        }

        private void TeleportLocal(Vector3 position, Quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
            if (TryGetComponent(out Rigidbody body))
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            if (TryGetComponent(out Unity.Netcode.Components.NetworkTransform networkTransform))
                networkTransform.Teleport(position, rotation, transform.localScale);
        }

        [ServerRpc]
        private void RequestThrowServerRpc()
        {
            if (IsLevelLoading) return;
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
            ThrowReleasedClientRpc();
        }

        // Đồ vừa rời tay → mọi máy phát âm ném
        [ClientRpc]
        private void ThrowReleasedClientRpc()
        {
            PanicKitchen.Feel.GameFeelEvents.Raise(PanicKitchen.Feel.FeelEvent.Throw, transform.position, GetInstanceID());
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
            if (!IsControlled || IsLevelLoading) return;
            RequestInteractServerRpc();
        }

        private void HandlePickDropInput()
        {
            if (!IsControlled || IsLevelLoading || _pickDropBlocked) return;
            RequestPickDropServerRpc();
        }

        [ServerRpc]
        private void RequestInteractServerRpc(ServerRpcParams rpcParams = default)
        {
            if (IsLevelLoading) return;
            Server_TryStopInteract();
            // Server nhận gói tin -> Yêu cầu PlayerAction xử lý
            ulong senderClientId = rpcParams.Receive.SenderClientId;

            //Xử lý logic
            ObjectDetector objectDetector = _playerActionNetwork.ObjectDetector;
            IInteractable interactable = objectDetector.HighlightObject?.GetComponent<IInteractable>();

            // Đang cầm đồ trên tay thì không được chặt (tay bận), phải đặt đồ xuống trước.
            if (interactable != null && interactable.InteractionType == PlayerInteractionType.Chop && _playerActionNetwork.IsCarrying)
                return;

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
            if (IsLevelLoading) return;
            Server_TryStopInteract();

            // Server nhận gói tin -> Yêu cầu PlayerAction xử lý Cầm/Thả
            ulong senderClientId = rpcParams.Receive.SenderClientId;

            //Xử lý logic
            ObjectDetector objectDetector = _playerActionNetwork.ObjectDetector;
            PlateNetworkAdapter carryingPlate = _playerActionNetwork.CarryingItem?.GetTransform().GetComponent<PlateNetworkAdapter>();               
            PotNetworkAdapter carryingPot = _playerActionNetwork.CarryingItem?.GetTransform().GetComponent<PotNetworkAdapter>();
            IHoldable holdable = objectDetector.HighlightObject?.GetComponent<IHoldable>();
            // HighlightObject là kết quả quét của frame trước: nếu 2 yêu cầu đến cùng tick, vật có thể vừa bị người khác nhặt
            if (holdable != null && holdable.IsPickedUp) holdable = null;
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
                        if(carryingPlate.IsCarrying)
                        {
                            carryingPlate.Server_DropItem();
                            trashCanAdapter.Server_NotifyContentsTrashed();
                        }
                        return;
                    }

                    //Nếu đang cầm plate trống và carrier là nồi -> thử lấy món từ nồi
                    PotNetworkAdapter carrierPot = carrier.Transform.GetComponent<PotNetworkAdapter>();
                    if(carryingPlate != null && carrierPot != null)
                    {
                        IHoldable holdablePot = carrierPot.GetComponent<IHoldable>();
                        if(carryingPlate.CanCarry(holdablePot))
                        {
                            //plate nhận item
                            carryingPlate.Server_CarryItem(holdablePot);

                            return;
                        }
                    }

                    //Nếu đang cầm plate trống và trên carrier có nồi -> thử lấy món từ nồi
                    PotNetworkAdapter potOnCarrier = itemOnCarrier?.GetTransform().GetComponent<PotNetworkAdapter>();
                    if(carryingPlate != null && potOnCarrier != null)
                    {
                        IHoldable holdablePot = potOnCarrier.GetComponent<IHoldable>();
                        if(carryingPlate.CanCarry(holdablePot))
                        {
                            //plate nhận item
                            carryingPlate.Server_CarryItem(holdablePot);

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
                        if(carryingPot.IsCarrying)
                        {
                            carryingPot.Server_DropItem();
                            trashCanAdapter.Server_NotifyContentsTrashed();
                        }
                        return;
                    }

                    //Nếu đang cầm Pot có món ăn và carrier là đĩa -> thử trút món ra đĩa
                    carrier.Transform.TryGetComponent(out PlateNetworkAdapter carrierPlate);
                    if(carryingPot != null && carrierPlate != null)
                    {
                        IHoldable holdablePot = carryingPot.GetComponent<IHoldable>();
                        if(carrierPlate.CanCarry(holdablePot))
                        {
                            //plate nhận item
                            carrierPlate.Server_CarryItem(holdablePot);

                            return;
                        }
                    }


                    //Nếu đang cầm Pot có món ăn và trên carrier có đĩa -> thử trút món ra đĩa
                    if(itemOnCarrier != null)
                    {
                        itemOnCarrier.GetTransform().TryGetComponent(out PlateNetworkAdapter plateOnCarrier);
                        if(carryingPot != null && plateOnCarrier != null)
                        {
                            IHoldable holdablePot = carryingPot.GetComponent<IHoldable>();
                            if(plateOnCarrier.CanCarry(holdablePot))
                            {
                                //plate nhận item
                                plateOnCarrier.Server_CarryItem(holdablePot);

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
                        if (itemToTake == null) return;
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
            if (newValue) PanicKitchen.Feel.GameFeelEvents.Raise(PanicKitchen.Feel.FeelEvent.Dash, transform.position, GetInstanceID());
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
