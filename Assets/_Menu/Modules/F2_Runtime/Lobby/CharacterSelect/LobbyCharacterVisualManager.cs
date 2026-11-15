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
        [Tooltip("Điểm ngoài cửa sau: người vào phòng sau sẽ hiện ra ở đây rồi đi bộ vào ô.")]
        [SerializeField] private Transform _entrancePoint;
        [Tooltip("Điểm ngay trong cửa, đi qua trước khi rẽ về ô (tránh đi xuyên tường).")]
        [SerializeField] private Transform _entranceInside;
        [Tooltip("Chỗ chef đứng ở menu chính: chef của người chơi local đi từ đây về ô khi vừa vào lobby.")]
        [SerializeField] private Transform _menuChefSpot;
        [Tooltip("Hướng các chef quay mặt về (góc camera lobby). Trống thì nhìn Camera.main.")]
        [SerializeField] private Transform _faceTarget;
        [SerializeField] private GameObject _appearPuffPrefab;
        [SerializeField] private float _puffScale = 2.2f;
        [SerializeField] private float _walkSpeed = 4.5f;
        [Tooltip("Trong khoảng này sau khi lobby bật, người có sẵn trong phòng đứng sẵn ở ô (không đi từ cửa vào).")]
        [SerializeField] private float _initialPopulateWindow = 2.5f;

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
        private static Material _indicatorMaterial;
        private static readonly int IdleStateHash = Animator.StringToHash("Idle");
        private float _enabledTime = -999f; // thời điểm vừa vào lobby (EnteredLobby)
        private int _lastKnownLocalSlot;
        private bool _inLobby;
        private bool _localEntranceDone;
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
            _enabledTime = Time.time;
            int localSlot = GetLocalPlayerSlot();
            if (_menuChefSpot != null &&
                _activeCharacterPerSlot.TryGetValue(localSlot, out int charIndex) &&
                _slotVisualCache.TryGetValue(localSlot, out var cache) &&
                cache.TryGetValue(charIndex, out var model) && model != null)
            {
                var walker = model.GetComponent<LobbyChefWalker>();
                if (walker == null) walker = model.AddComponent<LobbyChefWalker>();
                Quaternion finalRotation = model.transform.rotation;
                Debug.Log($"[LobbyCharacterVisualManager] Slot {localSlot}: chef local đi từ bàn menu {_menuChefSpot.position} về ô.");
                walker.Walk(_menuChefSpot.position, null, _walkSpeed, finalRotation);
                _localEntranceDone = true;
            }
            else _localEntranceDone = false;
        }

        private void HandleExitedLobby()
        {
            _inLobby = false;
            // Ghi lại chỗ chef local đang đứng để chef ở menu đi bộ từ đây về bàn (không hiện đột ngột).
            int localSlot = _lastKnownLocalSlot;
            if (_activeCharacterPerSlot.TryGetValue(localSlot, out int localChar) &&
                _slotVisualCache.TryGetValue(localSlot, out var localCache) &&
                localCache.TryGetValue(localChar, out var localModel) && localModel != null && localModel.activeInHierarchy)
            {
                _lastLocalChefPosition = localModel.transform.position;
                _lastLocalChefTime = Time.unscaledTime;
            }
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

            for (int slotIndex = 0; slotIndex < 4; slotIndex++)
            {
                if (players != null && slotIndex < players.Count)
                {
                    var player = players[slotIndex];
                    var nm = Unity.Netcode.NetworkManager.Singleton;
                    bool isLocalPlayer = nm != null && player.ClientId == nm.LocalClientId;
                    // Chef của chính mình lấy lựa chọn trên máy (danh sách từ host có thể còn chỉ số cũ trong chốc lát).
                    int charIndex = _characterDatabase.ClampIndex(isLocalPlayer
                        ? DongChiMin.Shared.CharacterSessionData.LocalCharacterIndex
                        : player.CharacterIndex);
                    ShowCharacterAtSlot(slotIndex, charIndex);
                    UpdateNameplate(slotIndex, player);
                }
                else if (slotIndex == 0)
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
                    targetObj.transform.localPosition = Vector3.zero;
                }

                targetObj.transform.localRotation = Quaternion.identity;
                // Giữ scale của prefab (1), không co giãn theo chiều cao
                targetObj.transform.localScale = Vector3.one;

                // Face the camera in the kitchen (góc camera lobby nếu có, vì lúc này camera có thể còn đang lướt từ menu sang)
                if (_faceTarget != null || cam != null)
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
                if (animator != null)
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
                PlayEntrance(targetObj, slotIndex, isNewInSlot, swapped);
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

        // Ô vừa có người: chef local đi từ chỗ đứng ở menu về ô; người vào sau hiện ra ở cửa sau rồi đi vào.
        // Người có sẵn trong phòng lúc lobby vừa mở thì đứng sẵn. Đổi nhân vật trong cùng ô: một làn khói che lúc thay model.
        private void PlayEntrance(GameObject model, int slotIndex, bool isNewInSlot, bool swapped)
        {
            var walker = model.GetComponent<LobbyChefWalker>();
            if (walker == null) walker = model.AddComponent<LobbyChefWalker>();

            if (swapped)
            {
                walker.Stop();
                SpawnPuff(model.transform.position);
                return;
            }
            if (!isNewInSlot) return;
            // Chưa vào lobby (danh sách đổi trước sự kiện EnteredLobby): chỉ đặt vào ô, HandleEnteredLobby sẽ cho đi.
            if (!_inLobby) { walker.Stop(); return; }

            bool initial = Time.time - _enabledTime < _initialPopulateWindow;
            bool isLocal = slotIndex == GetLocalPlayerSlot();
            Quaternion finalRotation = model.transform.rotation;
            if (initial && isLocal && _menuChefSpot != null && !_localEntranceDone)
            {
                _localEntranceDone = true;
                Debug.Log($"[LobbyCharacterVisualManager] Slot {slotIndex}: chef local đi từ bàn menu {_menuChefSpot.position} về ô.");
                walker.Walk(_menuChefSpot.position, null, _walkSpeed, finalRotation);
            }
            else if ((!initial || isLocal) && _entrancePoint != null)
            {
                Debug.Log($"[LobbyCharacterVisualManager] Slot {slotIndex}: chef vào từ cửa sau (initial={initial}, local={isLocal}).");
                SpawnPuff(_entrancePoint.position);
                walker.Walk(_entrancePoint.position, _entranceInside != null ? _entranceInside.position : (Vector3?)null, _walkSpeed, finalRotation);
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
                indicatorObject = new GameObject();
                indicatorObject.name = "PlayerIndicatorRing";
                _slotIndicators[slotIndex] = indicatorObject;
                var line = indicatorObject.AddComponent<LineRenderer>();
                line.loop = true;
                line.useWorldSpace = false;
                line.positionCount = 32;
                line.widthMultiplier = 0.05f;
                line.sharedMaterial = GetIndicatorMaterial();
            }

            indicatorObject.transform.SetParent(spawnPoint, false);
            indicatorObject.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            indicatorObject.transform.localRotation = Quaternion.identity;
            const float radius = 0.42f;

            var ring = indicatorObject.GetComponent<LineRenderer>();
            ring.enabled = true;
            ring.positionCount = 32;
            ring.widthMultiplier = 0.05f;
            for (int i = 0; i < ring.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2f / ring.positionCount;
                ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0.02f, Mathf.Sin(angle) * radius));
            }
            indicatorObject.SetActive(true);

            ring.startColor = DongChiMin.Shared.LobbySlotColors.Get(slotIndex);
            ring.endColor = DongChiMin.Shared.LobbySlotColors.Get(slotIndex);
        }

        private static Material GetIndicatorMaterial()
        {
            if (_indicatorMaterial == null)
            {
                _indicatorMaterial = new Material(Shader.Find("Sprites/Default"))
                {
                    name = "Lobby Player Indicator (Runtime)"
                };
            }
            return _indicatorMaterial;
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
