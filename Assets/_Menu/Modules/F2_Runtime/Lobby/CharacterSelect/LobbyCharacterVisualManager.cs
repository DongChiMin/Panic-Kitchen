using System.Collections.Generic;
using UnityEngine;
using PanicKitchen.Menu.Core;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;

namespace PanicKitchen.Menu.Runtime
{
    public class LobbyCharacterVisualManager : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private CharacterDatabaseSO _characterDatabase;

        [Header("Spawn Points")]
        [SerializeField] private Transform[] _spawnPoints = new Transform[4];
        [SerializeField] private bool _displayCharactersInFrontOfCamera = false;

        [Header("Nameplate")]
        [SerializeField] private LobbyNameplate _nameplatePrefab;
        [SerializeField] private float _nameplateGap = 0.25f;          // khoảng cách cố định (world) từ đỉnh đầu đến bảng
        [SerializeField] private float _fallbackHeadHeight = 1.6f;     // chiều cao đầu (local của model) khi chưa đo được bounds
        [SerializeField] private float _nameplateScale = 0.003f;       // scale world của canvas (gốc 0.01 => quá to so với nhân vật)

        [Header("Entrance (Optional)")]
        [Tooltip("Chỗ chef đứng ở menu chính: chef của người chơi local đi từ đây về ô khi vừa vào lobby.")]
        [SerializeField] private Transform _menuChefSpot;
        [Tooltip("Điểm ngoài khung hình camera lobby: người vào phòng sau đi bộ từ đây về ô. Trống thì dùng Menu Chef Spot.")]
        [SerializeField] private Transform _joinWalkFrom;
        [Tooltip("Hướng các chef quay mặt về (góc camera lobby). Trống thì nhìn Camera.main.")]
        [SerializeField] private Transform _faceTarget;
        [SerializeField] private GameObject _appearPuffPrefab;
        [SerializeField] private float _puffScale = 2.2f;
        [SerializeField] private float _walkSpeed = 4.5f;

        [Header("View Link (Optional)")]
        [SerializeField] private LobbyView _lobbyView;

        [Header("Events (Optional)")]
        [SerializeField] private CharacterSelectEvent _characterSelectRequestedEvent;
        [SerializeField] private CharacterSelectEvent _characterSelectChangedEvent;

        // Mesh vật cầm (dao, thớt, chậu rửa) — ẩn ở lobby vì nhân vật đứng yên
        private static readonly string[] LobbyHeldItemNames = { "Cleaver", "Knife", "Hatchet", "m_Plate_wash" };

        // Cache 3D visual models for each slot to avoid runtime Instantiate/Destroy
        // Key: slotIndex, Value: dictionary mapping characterIndex -> GameObject instance
        private readonly Dictionary<int, Dictionary<int, GameObject>> _slotVisualCache = new Dictionary<int, Dictionary<int, GameObject>>();
        private readonly Dictionary<int, int> _activeCharacterPerSlot = new Dictionary<int, int>();
        private readonly Dictionary<int, GameObject> _slotIndicators = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, LobbyNameplate> _slotNameplates = new Dictionary<int, LobbyNameplate>();
        private GameObject _playersParent;
        private static readonly int IdleStateHash = Animator.StringToHash("Idle");
        private int _lastKnownLocalSlot;
        private bool _inLobby;
        private bool _localEntranceDone;
        private bool _populatedWithLocal;   // đã dựng lần đầu với danh sách có mình
        private bool _populatingInitial;    // đang dựng lần đầu đó: ai trong danh sách cũng coi là có sẵn
        // Chủ của từng ô (ClientId; chef của mình luôn là LocalOwnerKey, kể cả ô 0 tạm lúc chưa có danh sách).
        // Ô đổi chủ = người cũ rời ô (đổi ô hoặc rời phòng), không phải đổi nhân vật.
        private const ulong LocalOwnerKey = ulong.MaxValue;
        private readonly Dictionary<int, ulong> _slotOwner = new Dictionary<int, ulong>();
        private readonly Dictionary<ulong, Vector3> _detachedPositions = new Dictionary<ulong, Vector3>();
        private static Vector3 _lastLocalChefPosition;
        private static float _lastLocalChefTime = -999f;

        /// <summary>Vị trí chef local lúc lobby vừa đóng (dùng một lần, trong vài giây) — chef ở menu đi từ đây về bàn.</summary>
        public static bool TryConsumeReturnPosition(out Vector3 position, float maxAge = 5f)
        {
            position = _lastLocalChefPosition;
            bool fresh = Time.unscaledTime - _lastLocalChefTime <= maxAge;
            _lastLocalChefTime = -999f;
            return fresh;
        }

        private void Update()
        {
            foreach (var activeCharacter in _activeCharacterPerSlot)
            {
                if (!_slotVisualCache.TryGetValue(activeCharacter.Key, out var cache) ||
                    !cache.TryGetValue(activeCharacter.Value, out GameObject visual) ||
                    visual == null || !visual.activeInHierarchy)
                    continue;

                Animator animator = visual.GetComponentInChildren<Animator>(true);
                if (animator == null || !animator.enabled || animator.IsInTransition(0)) continue;
                AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
                if (state.shortNameHash == IdleStateHash && state.normalizedTime >= 1f)
                    animator.Play(IdleStateHash, 0, 0f);
            }
        }

        public void SetCharacterDatabase(CharacterDatabaseSO characterDatabase)
        {
            if (characterDatabase != null)
            {
                _characterDatabase = characterDatabase;
            }
        }

        private void EnsureDependencies()
        {
            if (_characterDatabase == null)
            {
#if UNITY_EDITOR
                _characterDatabase = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterDatabaseSO>(
                    "Assets/_Shared/Characters/Data/CharacterDatabase.asset");
#endif
            }

            if (_characterSelectRequestedEvent == null)
            {
#if UNITY_EDITOR
                _characterSelectRequestedEvent = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterSelectEvent>(
                    "Assets/_Shared/Characters/Data/CharacterSelectRequested.asset");
#endif
            }

            if (_characterSelectChangedEvent == null)
            {
#if UNITY_EDITOR
                _characterSelectChangedEvent = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterSelectEvent>(
                    "Assets/_Shared/Characters/Data/CharacterSelectChanged.asset");
#endif
            }
        }

        private void Awake()
        {
            EnsureDependencies();
            EnsureSpawnPoints();
            HideAllPlaceholderCapsules();
            // Bám theo sự kiện vào/ra lobby (component này có thể đã bật từ trước khi vào lobby).
            LobbyManager.EnteredLobby += HandleEnteredLobby;
            LobbyManager.ExitedLobby += HandleExitedLobby;
        }

        private void HandleEnteredLobby()
        {
            // Vừa vào lobby. Danh sách người chơi có thể đã dựng ô của mình trước sự kiện này,
            // nên nếu chef local đã đứng ở ô thì cho đi từ bàn menu tới ô ngay bây giờ.
            _inLobby = true;
            // Chỉ tin ô đã gán chủ là mình (không dùng GetLocalPlayerSlot: danh sách rỗng/cũ sẽ trả về 0 = ô của host).
            int localSlot = FindLocalOwnedSlot();
            if (localSlot >= 0 && _menuChefSpot != null &&
                _activeCharacterPerSlot.TryGetValue(localSlot, out int charIndex) &&
                _slotVisualCache.TryGetValue(localSlot, out var cache) &&
                cache.TryGetValue(charIndex, out var model) && model != null)
            {
                var walker = model.GetComponent<LobbyChefWalker>();
                if (walker == null) walker = model.AddComponent<LobbyChefWalker>();
                Quaternion finalRotation = model.transform.rotation;
                Debug.Log($"[LobbyCharacterVisualManager] Slot {localSlot}: chef local đi từ chỗ đứng ở menu {LocalWalkFrom()} về ô.");
                walker.Walk(LocalWalkFrom(), null, _walkSpeed, finalRotation);
                _localEntranceDone = true;
            }
            else _localEntranceDone = false;
        }

        private void HandleExitedLobby()
        {
            _inLobby = false;
            _populatedWithLocal = false; // lần vào lobby sau dựng lại "người có sẵn" từ đầu
            // Ghi lại chỗ chef local đang đứng để chef ở menu đi bộ từ đây về bàn (không hiện đột ngột).
            int localSlot = _lastKnownLocalSlot;
            if (_activeCharacterPerSlot.TryGetValue(localSlot, out int localChar) &&
                _slotVisualCache.TryGetValue(localSlot, out var localCache) &&
                localCache.TryGetValue(localChar, out var localModel) && localModel != null && localModel.activeInHierarchy)
            {
                _lastLocalChefPosition = localModel.transform.position;
                _lastLocalChefTime = Time.unscaledTime;
            }
            ResetSlots();
        }

        // Rời phòng: xoá trạng thái các ô (không khói) để lần vào phòng sau dựng lại từ đầu — nếu giữ lại,
        // model host còn ở ô 0 sẽ bị coi là chef của mình, còn chef mình bị coi là "có sẵn".
        private void ResetSlots()
        {
            foreach (var slot in _slotVisualCache)
                foreach (var model in slot.Value.Values)
                {
                    if (model == null) continue;
                    var walker = model.GetComponent<LobbyChefWalker>();
                    if (walker != null) walker.Stop();
                    model.SetActive(false);
                }
            foreach (var plate in _slotNameplates.Values)
                if (plate != null) plate.gameObject.SetActive(false);
            foreach (var indicator in _slotIndicators.Values)
                if (indicator != null) indicator.SetActive(false);
            _activeCharacterPerSlot.Clear();
            _slotOwner.Clear();
            _detachedPositions.Clear();
            _localEntranceDone = false;
        }

        // Chef local bắt đầu đi từ đúng chỗ chef ở menu vừa đứng (có thể chưa về tới bàn); không có thì từ Menu Chef Spot.
        private Vector3 LocalWalkFrom()
        {
            if (MenuChefShowcase.TryGetLastHiddenPosition(out Vector3 position)) return position;
            return _menuChefSpot != null ? _menuChefSpot.position : transform.position;
        }

        private int FindLocalOwnedSlot()
        {
            foreach (var kvp in _slotOwner)
                if (kvp.Value == LocalOwnerKey && _activeCharacterPerSlot.ContainsKey(kvp.Key)) return kvp.Key;
            return -1;
        }

        public void SetLobbyView(LobbyView lobbyView)
        {
            _lobbyView = lobbyView;
            if (_lobbyView != null && (_spawnPoints == null || _spawnPoints.Length == 0 || _spawnPoints[0] == null))
            {
                _spawnPoints = _lobbyView.SpawnPoints;
            }
            HideAllPlaceholderCapsules();
        }

        public void SetSpawnPoints(Transform[] spawnPoints)
        {
            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                _spawnPoints = spawnPoints;
            }
            HideAllPlaceholderCapsules();
        }

        private void OnEnable()
        {
            if (_characterSelectRequestedEvent != null)
            {
                _characterSelectRequestedEvent.Register(HandleLocalCharacterSelected);
            }

            if (_characterSelectChangedEvent != null)
            {
                _characterSelectChangedEvent.Register(HandleLocalCharacterSelected);
            }

            if (LobbyNetworkManager.Instance != null)
            {
                LobbyNetworkManager.Instance.OnPlayerListChanged += HandlePlayerListChanged;
            }

            EnsureSpawnPoints();
            HideAllPlaceholderCapsules();
            UpdateVisualsFromList(LobbyNetworkManager.Instance != null ? LobbyNetworkManager.Instance.LobbyPlayers : null);

            // Lần bật đầu tiên có thể đến sau EnteredLobby (object đang tắt lúc load scene nên Awake chưa đăng ký kịp).
            if (!_inLobby && LobbyManager.HasActiveLobbySession()) HandleEnteredLobby();
        }

        private void Start()
        {
            EnsureSpawnPoints();
            HideAllPlaceholderCapsules();
            UpdateVisualsFromList(LobbyNetworkManager.Instance != null ? LobbyNetworkManager.Instance.LobbyPlayers : null);
        }

        private void OnDestroy()
        {
            LobbyManager.EnteredLobby -= HandleEnteredLobby;
            LobbyManager.ExitedLobby -= HandleExitedLobby;
            foreach (var plate in _slotNameplates.Values)
                if (plate != null) Destroy(plate.gameObject);
        }

        private void OnDisable()
        {
            foreach (var plate in _slotNameplates.Values)
                if (plate != null) plate.gameObject.SetActive(false);
            // "Players" nằm ngoài Canvas (để vị trí 3D không phụ thuộc độ phân giải) nên phải tự ẩn cùng lobby.
            if (_playersParent != null) _playersParent.SetActive(false);

            if (_characterSelectRequestedEvent != null)
            {
                _characterSelectRequestedEvent.Unregister(HandleLocalCharacterSelected);
            }

            if (_characterSelectChangedEvent != null)
            {
                _characterSelectChangedEvent.Unregister(HandleLocalCharacterSelected);
            }

            if (LobbyNetworkManager.Instance != null)
            {
                LobbyNetworkManager.Instance.OnPlayerListChanged -= HandlePlayerListChanged;
            }
        }

        private void HandleLocalCharacterSelected(int characterIndex)
        {
            if (_characterDatabase != null)
            {
                characterIndex = _characterDatabase.ClampIndex(characterIndex);
            }
            // Client chưa có mặt trong danh sách từ host: chưa biết ô của mình, đợi danh sách (tránh hiện chef mình ở ô 0 của host).
            var nm = Unity.Netcode.NetworkManager.Singleton;
            var players = LobbyNetworkManager.Instance != null ? LobbyNetworkManager.Instance.LobbyPlayers : null;
            if (nm != null && nm.IsListening && !nm.IsServer && !ContainsLocalPlayer(players)) return;
            ShowCharacterAtSlot(GetLocalPlayerSlot(), characterIndex);
        }

        private static int GetLocalPlayerSlot()
        {
            var networkManager = Unity.Netcode.NetworkManager.Singleton;
            var players = LobbyNetworkManager.Instance != null ? LobbyNetworkManager.Instance.LobbyPlayers : null;
            if (networkManager == null || players == null) return 0;

            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].ClientId == networkManager.LocalClientId) return i;
            }
            return 0;
        }

        private void HandlePlayerListChanged(List<PlayerLobbyState> players)
        {
            UpdateVisualsFromList(players);
        }

        public void UpdateVisualsFromList(IReadOnlyList<PlayerLobbyState> players)
        {
            if (_characterDatabase == null || _characterDatabase.CharacterCount == 0)
            {
                Debug.LogError("[LobbyCharacterVisualManager] CharacterDatabase is missing or empty; cannot show lobby character models.");
                return;
            }

            EnsureSpawnPoints();
            HideAllPlaceholderCapsules();
            // Nhớ ô của người chơi local khi còn danh sách (lúc rời lobby danh sách có thể đã bị xoá).
            if (players != null && players.Count > 0) _lastKnownLocalSlot = GetLocalPlayerSlot();
            // Lần đầu danh sách có mình: mọi người trong đó là người có sẵn (đứng ở ô), chỉ ai vào sau mới đi vào.
            _populatingInitial = !_populatedWithLocal && ContainsLocalPlayer(players);

            // Ô 0 tạm cho chef của mình khi chưa có danh sách — trừ khi đang là client đã kết nối (chờ danh sách từ host,
            // nếu không client sẽ thấy chef mình ở ô 0 rồi bị host "chiếm" mất).
            var netManager = Unity.Netcode.NetworkManager.Singleton;
            bool waitingForHostList = netManager != null && netManager.IsListening && !netManager.IsServer;
            var desiredOwners = new ulong?[4];
            for (int i = 0; i < 4; i++)
            {
                if (players != null && i < players.Count)
                    desiredOwners[i] = netManager != null && players[i].ClientId == netManager.LocalClientId ? LocalOwnerKey : players[i].ClientId;
                else if (i == 0 && !waitingForHostList)
                    desiredOwners[i] = LocalOwnerKey;
            }

            // Ô đổi chủ: cất model người cũ (nhớ chỗ đang đứng/đi) để họ đi tiếp từ đó sang ô mới; ai không còn trong danh sách thì có khói.
            _detachedPositions.Clear();
            for (int i = 0; i < 4; i++)
            {
                if (!_slotOwner.TryGetValue(i, out ulong oldOwner) || desiredOwners[i] == oldOwner) continue;
                if (_activeCharacterPerSlot.TryGetValue(i, out int oldChar) &&
                    _slotVisualCache.TryGetValue(i, out var oldCache) &&
                    oldCache.TryGetValue(oldChar, out var oldModel) && oldModel != null && oldModel.activeInHierarchy)
                {
                    var oldWalker = oldModel.GetComponent<LobbyChefWalker>();
                    _detachedPositions[oldOwner] = oldWalker != null && oldWalker.IsWalking ? oldWalker.CurrentPosition : oldModel.transform.position;
                    if (oldWalker != null) oldWalker.Stop();
                    oldModel.SetActive(false);
                }
                if (_slotNameplates.TryGetValue(i, out var oldPlate) && oldPlate != null) oldPlate.gameObject.SetActive(false);
                _activeCharacterPerSlot.Remove(i);
                _slotOwner.Remove(i);
            }

            for (int slotIndex = 0; slotIndex < 4; slotIndex++)
            {
                if (desiredOwners[slotIndex].HasValue) _slotOwner[slotIndex] = desiredOwners[slotIndex].Value;
                else _slotOwner.Remove(slotIndex);

                if (players != null && slotIndex < players.Count)
                {
                    var player = players[slotIndex];
                    var nm = netManager;
                    bool isLocalPlayer = nm != null && player.ClientId == nm.LocalClientId;
                    // Chef của chính mình lấy lựa chọn trên máy (danh sách từ host có thể còn chỉ số cũ trong chốc lát).
                    int charIndex = _characterDatabase.ClampIndex(isLocalPlayer
                        ? DongChiMin.Shared.CharacterSessionData.LocalCharacterIndex
                        : player.CharacterIndex);
                    ShowCharacterAtSlot(slotIndex, charIndex);
                    UpdateNameplate(slotIndex, player);
                }
                else if (slotIndex == 0 && desiredOwners[0].HasValue)
                {
                    // Slot 0 is always the local player
                    int localCharIndex = _characterDatabase.ClampIndex(DongChiMin.Shared.CharacterSessionData.LocalCharacterIndex);
                    ShowCharacterAtSlot(0, localCharIndex);
                }
                else
                {
                    HideSlotVisual(slotIndex);
                }
            }

            // Người đã cất mà không xuất hiện ở ô nào nữa => đã rời phòng: biến mất trong làn khói tại chỗ họ đứng.
            foreach (var detached in _detachedPositions)
                if (!_slotOwner.ContainsValue(detached.Key)) SpawnPuff(detached.Value);
            _detachedPositions.Clear();

            if (_populatingInitial) _populatedWithLocal = true;
            _populatingInitial = false;
        }

        private static bool ContainsLocalPlayer(IReadOnlyList<PlayerLobbyState> players)
        {
            var nm = Unity.Netcode.NetworkManager.Singleton;
            if (players == null || nm == null) return false;
            for (int i = 0; i < players.Count; i++)
                if (players[i].ClientId == nm.LocalClientId) return true;
            return false;
        }

        public void ShowCharacterAtSlot(int slotIndex, int characterIndex)
        {
            EnsureDependencies();
            EnsureSpawnPoints();
            HideAllPlaceholderCapsules();

            if (_spawnPoints == null || slotIndex < 0 || slotIndex >= _spawnPoints.Length)
            {
                Debug.LogError($"[LobbyCharacterVisualManager] Missing spawn point for slot {slotIndex}. Configured points: {_spawnPoints?.Length ?? 0}.");
                return;
            }

            Transform spawnPoint = _spawnPoints[slotIndex];
            if (spawnPoint == null)
            {
                Debug.LogError($"[LobbyCharacterVisualManager] Spawn point at slot {slotIndex} is null.");
                return;
            }

            Vector3 spawnLocalPosition = spawnPoint.localPosition;
            spawnPoint.localPosition = new Vector3(spawnLocalPosition.x, 0f, spawnLocalPosition.z);
            spawnPoint.gameObject.SetActive(true);

            // Hide capsule placeholder renderer on the spawn point so it does not overlap the character
            foreach (var r in spawnPoint.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!IsSpawnedVisual(r.gameObject))
                {
                    string n = r.gameObject.name;
                    if (n == "Player" || (n.StartsWith("Player (") && n.EndsWith(")")))
                    {
                        r.enabled = false;
                    }
                }
            }

            if (!_slotVisualCache.TryGetValue(slotIndex, out var characterCache))
            {
                characterCache = new Dictionary<int, GameObject>();
                _slotVisualCache[slotIndex] = characterCache;
            }

            // Hide previous active character for this slot
            bool isNewInSlot = !_activeCharacterPerSlot.TryGetValue(slotIndex, out int currentActiveIndex);
            bool swapped = false;
            // Model cũ đang đi bộ vào ô mà bị thay (vd. người mới vào: host thêm với nhân vật 0, client gửi lựa chọn thật ngay sau)
            // => model mới đi tiếp từ chỗ đó, không hiện thẳng ở ô.
            Vector3? continueWalkFrom = null;
            Quaternion continueRotation = Quaternion.identity, continueFacing = Quaternion.identity;
            if (isNewInSlot)
            {
                // Ô mới (hoặc lobby vừa mở lại): tắt mọi model cũ còn sót trong cache của ô.
                foreach (var kvp in characterCache)
                    if (kvp.Key != characterIndex && kvp.Value != null) kvp.Value.SetActive(false);
            }
            else if (currentActiveIndex != characterIndex)
            {
                if (characterCache.TryGetValue(currentActiveIndex, out var prevObj) && prevObj != null)
                {
                    var prevWalker = prevObj.GetComponent<LobbyChefWalker>();
                    if (prevWalker != null && prevWalker.IsWalking)
                    {
                        continueWalkFrom = prevWalker.CurrentPosition;
                        continueRotation = prevWalker.FinalRotation;
                        continueFacing = prevObj.transform.rotation;
                        prevWalker.Stop();
                    }
                    prevObj.SetActive(false);
                }
                swapped = true;
            }

            // Get or instantiate target character visual
            var characterData = _characterDatabase != null ? _characterDatabase.GetCharacter(characterIndex) : null;
            if (characterData == null || characterData.ModelPrefab == null)
            {
                Debug.LogError($"[LobbyCharacterVisualManager] Character data/model is missing for index {characterIndex}.");
                return;
            }

            if (!characterCache.TryGetValue(characterIndex, out var targetObj) || targetObj == null)
            {
                targetObj = Instantiate(characterData.ModelPrefab, spawnPoint);
                characterCache[characterIndex] = targetObj;
            }

            if (targetObj != null)
            {
                // Model đã đứng sẵn ở ô, cùng nhân vật (danh sách đổi vì người khác): không reset animation/hướng —
                // nếu không, ai đổi nhân vật cũng làm mọi chef khác giật về đầu clip Idle.
                bool alreadyShown = !isNewInSlot && !swapped && targetObj.activeSelf;
                var cam = Camera.main;
                if (_displayCharactersInFrontOfCamera && cam != null)
                {
                    targetObj.transform.SetParent(null, true);
                    Vector3 forward = cam.transform.forward;
                    forward.y = 0f;
                    if (forward.sqrMagnitude < 0.001f)
                    {
                        forward = Vector3.forward;
                    }

                    targetObj.transform.position = cam.transform.position + forward.normalized * 4f;
                }
                else
                {
                    targetObj.transform.SetParent(spawnPoint, false);
                    // Đang đi bộ vào ô (danh sách cập nhật giữa chừng): giữ chỗ hiện tại, không giật về ô.
                    var midWalk = targetObj.GetComponent<LobbyChefWalker>();
                    if (midWalk == null || !midWalk.IsWalking) targetObj.transform.localPosition = Vector3.zero;
                }

                // Giữ scale của prefab (1), không co giãn theo chiều cao
                targetObj.transform.localScale = Vector3.one;

                // Face the camera in the kitchen (góc camera lobby nếu có, vì lúc này camera có thể còn đang lướt từ menu sang)
                var walkingNow = targetObj.GetComponent<LobbyChefWalker>();
                if ((walkingNow != null && walkingNow.IsWalking) || alreadyShown)
                {
                    // Đang đi: hướng do LobbyChefWalker điều khiển; đang đứng sẵn: giữ nguyên.
                }
                else if (_faceTarget != null || cam != null)
                {
                    Vector3 facePosition = _faceTarget != null ? _faceTarget.position : cam.transform.position;
                    Vector3 lookDir = facePosition - targetObj.transform.position;
                    lookDir.y = 0f;
                    if (lookDir.sqrMagnitude > 0.001f)
                    {
                        targetObj.transform.rotation = Quaternion.LookRotation(lookDir.normalized);
                    }
                }
                else
                {
                    targetObj.transform.localRotation = Quaternion.identity;
                }

                targetObj.SetActive(true);

                // Set layer to Default (0) on targetObj and children
                int defaultLayer = LayerMask.NameToLayer("Default");
                if (defaultLayer >= 0)
                {
                    foreach (var t in targetObj.GetComponentsInChildren<Transform>(true))
                    {
                        t.gameObject.layer = defaultLayer;
                    }
                }

                // Ensure all visual renderers are visible and assigned the correct material
                Material targetMat = characterData.CharacterMaterial;
                var renderers = targetObj.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0)
                {
                    Debug.LogError($"[LobbyCharacterVisualManager] Model prefab '{characterData.ModelPrefab.name}' has no Renderer components.");
                }
                foreach (var r in renderers)
                {
                    // Lobby characters stand idle: show the open hands only (no held items), and keep each hand's own skin material.
                    bool isHand = r.name.StartsWith("Hand_");
                    bool isHeldItem = r.name.StartsWith("Hand_Grip_") || System.Array.IndexOf(LobbyHeldItemNames, r.name) >= 0;
                    r.gameObject.SetActive(true);
                    r.enabled = !isHeldItem;
                    if (r is SkinnedMeshRenderer smr)
                    {
                        smr.updateWhenOffscreen = true; // bounds thật theo pose, không ép 10x10x10 (làm lệch căn chân)
                    }
                    if (targetMat != null && !isHand)
                    {
                        r.sharedMaterial = targetMat;
                    }
                }

                CreateOrUpdateIndicator(spawnPoint, slotIndex, renderers);

                // Ensure animator is active
                var animator = targetObj.GetComponentInChildren<Animator>(true);
                if (animator != null && !alreadyShown)
                {
                    animator.enabled = true;
                    animator.SetFloat("Speed", 0f);
                    animator.SetBool("IsCarrying", false);
                    animator.SetBool("IsInteracting", false);
                    // Đang đi bộ vào ô thì giữ animation chạy (danh sách người chơi cập nhật liên tục sẽ gọi lại hàm này).
                    var walking = targetObj.GetComponent<LobbyChefWalker>();
                    if (animator.HasState(0, IdleStateHash) && (walking == null || !walking.IsWalking))
                        animator.Play(IdleStateHash, 0, 0f);
                }

                AlignFeetToSpawnPoint(targetObj, spawnPoint, renderers);
                if (continueWalkFrom.HasValue)
                {
                    var walker = targetObj.GetComponent<LobbyChefWalker>();
                    if (walker == null) walker = targetObj.AddComponent<LobbyChefWalker>();
                    targetObj.transform.rotation = continueFacing;
                    walker.Walk(continueWalkFrom.Value, null, _walkSpeed, continueRotation);
                }
                else PlayEntrance(targetObj, slotIndex, isNewInSlot, swapped);
                _activeCharacterPerSlot[slotIndex] = characterIndex;
                if (_slotNameplates.TryGetValue(slotIndex, out var slotPlate) && slotPlate != null)
                    AttachNameplate(slotPlate, targetObj); // đổi nhân vật => bảng đi theo model mới
                Debug.Log($"[LobbyCharacterVisualManager] Showing {characterData.CharacterName} at slot {slotIndex}, world position {targetObj.transform.position}, renderers: {renderers.Length}.");
            }
        }

        private void AlignFeetToSpawnPoint(GameObject targetObj, Transform spawnPoint, Renderer[] renderers, bool retry = true)
        {
            if (renderers == null || renderers.Length == 0)
            {
                return;
            }

            // Chỉ tính renderer đang hiện: món cầm tay bị ẩn nằm thấp hơn chân sẽ làm nhân vật bị nâng lên.
            bool found = false;
            Bounds bounds = default;
            foreach (var r in renderers)
            {
                if (!r.enabled) continue;
                if (!found) { bounds = r.bounds; found = true; }
                else bounds.Encapsulate(r.bounds);
            }
            if (!found) return;

            float correction = spawnPoint.position.y - bounds.min.y;
            Vector3 position = targetObj.transform.position;
            // Bounds của SkinnedMeshRenderer chưa render lần nào có thể sai hàng chục đơn vị => nhân vật chìm xuống đất (biến mất).
            // Bỏ qua correction bất thường, đặt tạm tại spawn point rồi thử lại ở frame sau khi bounds đã cập nhật.
            bool sane = Mathf.Abs(correction) < 3f;
            // Đang đi bộ vào ô: chỉ căn chiều cao, giữ x/z cho LobbyChefWalker.
            var walker = targetObj.GetComponent<LobbyChefWalker>();
            bool walking = walker != null && walker.IsWalking;
            targetObj.transform.position = new Vector3(
                walking ? position.x : spawnPoint.position.x,
                sane ? position.y + correction : spawnPoint.position.y,
                walking ? position.z : spawnPoint.position.z);
            if (!sane && retry && isActiveAndEnabled)
                StartCoroutine(RealignNextFrame(targetObj, spawnPoint, renderers));
        }

        // Ô vừa có người: chef local đi từ chỗ đứng ở menu về ô; người vào sau đi từ ngoài khung hình (_joinWalkFrom) vào ô.
        // Người có sẵn trong phòng lúc mình vừa vào thì đứng sẵn. Đổi nhân vật trong cùng ô: thay model ngay.
        private void PlayEntrance(GameObject model, int slotIndex, bool isNewInSlot, bool swapped)
        {
            var walker = model.GetComponent<LobbyChefWalker>();
            if (walker == null) walker = model.AddComponent<LobbyChefWalker>();

            // Đổi nhân vật trong cùng ô: thay model ngay, không hiệu ứng.
            if (swapped) { walker.Stop(); return; }
            if (!isNewInSlot) return;
            // Chưa vào lobby (danh sách đổi trước sự kiện EnteredLobby): chỉ đặt vào ô, HandleEnteredLobby sẽ cho đi.
            if (!_inLobby) { walker.Stop(); return; }

            // Người vừa rời ô khác (đổi ô khi có người rời phòng, hoặc chef mình từ ô 0 tạm sang ô thật): đi tiếp từ chỗ cũ.
            if (_slotOwner.TryGetValue(slotIndex, out ulong owner) && _detachedPositions.TryGetValue(owner, out Vector3 movedFrom))
            {
                if (owner == LocalOwnerKey) _localEntranceDone = true;
                walker.Walk(movedFrom, null, _walkSpeed, model.transform.rotation);
                return;
            }

            // "Có sẵn" = có trong danh sách đầu tiên chứa mình (client thấy host đứng sẵn ở ô 1 dù mạng chậm).
            bool initial = _populatingInitial;
            bool isLocal = _slotOwner.TryGetValue(slotIndex, out ulong slotOwner) && slotOwner == LocalOwnerKey;
            Quaternion finalRotation = model.transform.rotation;
            Transform walkFrom = _joinWalkFrom != null ? _joinWalkFrom : _menuChefSpot;
            if (isLocal && _menuChefSpot != null && !_localEntranceDone)
            {
                _localEntranceDone = true;
                Debug.Log($"[LobbyCharacterVisualManager] Slot {slotIndex}: chef local đi từ chỗ đứng ở menu {LocalWalkFrom()} về ô.");
                walker.Walk(LocalWalkFrom(), null, _walkSpeed, finalRotation);
            }
            else if (!initial && !isLocal && walkFrom != null)
            {
                // Người vào sau: xuất hiện ngoài mép màn hình (phía bếp) rồi đi bộ vào ô.
                Debug.Log($"[LobbyCharacterVisualManager] Slot {slotIndex}: người mới vào đi từ {walkFrom.position} về ô.");
                walker.Walk(walkFrom.position, null, _walkSpeed, finalRotation);
            }
            else
            {
                walker.Stop();
            }
        }

        private void SpawnPuff(Vector3 position)
        {
            if (_appearPuffPrefab == null) return;
            var puff = Instantiate(_appearPuffPrefab, position, Quaternion.identity);
            puff.transform.localScale = Vector3.one * _puffScale;
            foreach (var ps in puff.GetComponentsInChildren<ParticleSystem>())
            {
                var main = ps.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy; // khói to theo cỡ chef
                main.startDelay = 0f; // prefab gốc trễ 0.1s → khói bung sau khi model đã đổi
                ps.Clear(); ps.Play();
            }
            Destroy(puff, 3f);
        }

        private System.Collections.IEnumerator RealignNextFrame(GameObject targetObj, Transform spawnPoint, Renderer[] renderers)
        {
            yield return null;
            if (targetObj != null && targetObj.activeInHierarchy)
                AlignFeetToSpawnPoint(targetObj, spawnPoint, renderers, false);
        }

        private void CreateOrUpdateIndicator(Transform spawnPoint, int slotIndex, Renderer[] characterRenderers)
        {
            // Vòng chân hiện cho mọi nhân vật đang hiển thị, màu theo slot (khớp viền PlayerFrame).
            if (!_slotIndicators.TryGetValue(slotIndex, out var indicatorObject) || indicatorObject == null)
            {
                indicatorObject = DongChiMin.Shared.FootRing.Create(spawnPoint);
                _slotIndicators[slotIndex] = indicatorObject;
            }

            indicatorObject.transform.SetParent(spawnPoint, false);
            // Vòng dày nằm phẳng + đĩa mờ cùng màu (dùng chung với vòng chân trong gameplay).
            DongChiMin.Shared.FootRing.Apply(indicatorObject, DongChiMin.Shared.LobbySlotColors.Get(slotIndex), 0.5f, 0.11f, 0.22f);
            indicatorObject.SetActive(true);
        }

        private void UpdateNameplate(int slotIndex, PlayerLobbyState player)
        {
            if (_nameplatePrefab == null) return;
            if (!_slotVisualCache.TryGetValue(slotIndex, out var cache) ||
                !_activeCharacterPerSlot.TryGetValue(slotIndex, out int characterIndex) ||
                !cache.TryGetValue(characterIndex, out var model) || model == null) return;

            if (!_slotNameplates.TryGetValue(slotIndex, out var plate) || plate == null)
            {
                plate = Instantiate(_nameplatePrefab);
                _slotNameplates[slotIndex] = plate;
            }
            AttachNameplate(plate, model);

            var networkManager = Unity.Netcode.NetworkManager.Singleton;
            bool isLocal = networkManager != null && player.ClientId == networkManager.LocalClientId;
            string playerName = !string.IsNullOrEmpty(player.PlayerName) ? player.PlayerName : $"Player {player.ClientId}";
            plate.Set(playerName, isLocal);
            plate.gameObject.SetActive(true);
        }

        // Bảng là con của model: đi theo nhân vật, cách đỉnh đầu một khoảng cố định, kích thước world không đổi dù model scale thế nào.
        private void AttachNameplate(LobbyNameplate plate, GameObject model)
        {
            var t = plate.transform;
            t.SetParent(model.transform, false);

            float worldScale = Mathf.Max(0.0001f, model.transform.lossyScale.y);
            float headTop = _fallbackHeadHeight;
            bool found = false;
            Bounds bounds = default;
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                if (!found) { bounds = r.bounds; found = true; }
                else bounds.Encapsulate(r.bounds);
            }
            if (found)
            {
                float measured = model.transform.InverseTransformPoint(new Vector3(model.transform.position.x, bounds.max.y, model.transform.position.z)).y;
                if (measured > 0.3f && measured < 4f) headTop = measured; // bounds chưa render có thể sai => dùng chiều cao mặc định
            }

            t.localPosition = new Vector3(0f, headTop + _nameplateGap / worldScale, 0f);
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one * (_nameplateScale / worldScale);
        }

        public void HideSlotVisual(int slotIndex)
        {
            if (_slotNameplates.TryGetValue(slotIndex, out var plate) && plate != null)
                plate.gameObject.SetActive(false);
            if (_slotVisualCache.TryGetValue(slotIndex, out var characterCache))
            {
                foreach (var kvp in characterCache)
                {
                    if (kvp.Value != null)
                    {
                        // Người rời phòng: biến mất trong một làn khói.
                        if (kvp.Value.activeInHierarchy && _activeCharacterPerSlot.ContainsKey(slotIndex))
                            SpawnPuff(kvp.Value.transform.position);
                        kvp.Value.SetActive(false);
                    }
                }
            }
            if (_slotIndicators.TryGetValue(slotIndex, out var indicator) && indicator != null)
            {
                indicator.SetActive(false);
            }
            _activeCharacterPerSlot.Remove(slotIndex);
        }

        public void HideAllPlaceholderCapsules()
        {
            if (_spawnPoints != null)
            {
                for (int i = 0; i < _spawnPoints.Length; i++)
                {
                    if (_spawnPoints[i] != null)
                    {
                        // Only the placeholder capsule belongs to this cleanup. The slot's
                        // PlayerIndicatorRing is also a child, and must stay visible.
                        foreach (var r in _spawnPoints[i].GetComponents<Renderer>())
                            r.enabled = false;
                    }
                }
            }

            // Find all capsule placeholder MeshRenderers on Player (X) spawn points and disable them.
            // NEVER disable renderers on character skins (Player_SkinChef, Player_SkinElf) or SkinnedMeshRenderers!
            var allMeshRenderers = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            foreach (var mr in allMeshRenderers)
            {
                if (mr != null && !IsSpawnedVisual(mr.gameObject))
                {
                    string n = mr.gameObject.name;
                    // Only target the placeholder capsule game objects ("Player", "Player (1)", "Player (2)", "Player (3)")
                    if (n == "Player" || (n.StartsWith("Player (") && n.EndsWith(")")))
                    {
                        mr.enabled = false;
                    }
                }
            }
        }

        private bool IsSpawnedVisual(GameObject obj)
        {
            if (obj == null) return false;
            foreach (var cache in _slotVisualCache.Values)
            {
                foreach (var v in cache.Values)
                {
                    if (v != null && (obj == v || obj.transform.IsChildOf(v.transform)))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private void EnsureSpawnPoints()
        {
            if (_lobbyView == null)
            {
                _lobbyView = GetComponent<LobbyView>();
                if (_lobbyView == null)
                {
                    _lobbyView = FindAnyObjectByType<LobbyView>(FindObjectsInactive.Include);
                }
            }

            var playersParent = GameObject.Find("Players");
            if (playersParent == null)
            {
                var allTransforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var candidate in allTransforms)
                {
                    if (candidate != null && candidate.name == "Players")
                    {
                        playersParent = candidate.gameObject;
                        break;
                    }
                }
            }

            if (playersParent != null)
            {
                // Spawn points live below this object. Activating an individual point is not
                // enough when its parent is disabled in the scene.
                _playersParent = playersParent;
                playersParent.SetActive(true);
                var namedPoints = new Transform[4];
                namedPoints[0] = playersParent.transform.Find("Player");
                namedPoints[1] = playersParent.transform.Find("Player (1)");
                namedPoints[2] = playersParent.transform.Find("Player (2)");
                namedPoints[3] = playersParent.transform.Find("Player (3)");

                int namedCount = 0;
                for (int i = 0; i < namedPoints.Length; i++)
                {
                    if (namedPoints[i] != null)
                    {
                        namedCount++;
                    }
                }

                if (namedCount == namedPoints.Length)
                {
                    _spawnPoints = namedPoints;
                    return;
                }
            }

            if (_lobbyView != null && _lobbyView.SpawnPoints != null && _lobbyView.SpawnPoints.Length >= 4)
            {
                _spawnPoints = new Transform[4];
                for (int i = 0; i < _spawnPoints.Length; i++)
                {
                    _spawnPoints[i] = _lobbyView.SpawnPoints[i];
                }
                return;
            }

            if (_spawnPoints != null && _spawnPoints.Length > 0 && _spawnPoints[0] != null)
            {
                return;
            }

            if (playersParent != null)
            {
                int count = Mathf.Min(4, playersParent.transform.childCount);
                _spawnPoints = new Transform[count];
                for (int i = 0; i < count; i++)
                {
                    _spawnPoints[i] = playersParent.transform.GetChild(i);
                }
            }
        }
    }
}
