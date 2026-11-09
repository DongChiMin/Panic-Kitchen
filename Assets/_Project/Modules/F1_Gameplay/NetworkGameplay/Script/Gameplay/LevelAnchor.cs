// Thuộc Assembly: PanicKitchen.Network.Gameplay
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    /// <summary>
    /// Điểm đặt station trong layout của level.
    ///
    /// LÝ DO TỒN TẠI: NGO không cho phép một network prefab chứa network prefab con (nested
    /// NetworkObject) — xem NetworkObject.cs:185 và Documentation~/basics/object-spawning.md:13.
    /// Vì vậy nếu để prefab station nằm trực tiếp trong prefab layout thì mỗi station bị coi là
    /// object spawn động riêng lẻ, buộc client phải tự resolve globalObjectIdHash của nó — đúng
    /// nguồn gốc lỗi "NetworkPrefab could not be found. Is the prefab registered with Bootstrap?".
    ///
    /// Anchor thay vào đó chỉ giữ dữ liệu authoring: station prefab nào, đặt ở đâu, xoay bao nhiêu.
    /// Khi level load, server instantiate ĐÚNG prefab gốc đã đăng ký trong
    /// DefaultNetworkPrefabs.asset tại vị trí anchor, nên hash gửi cho client luôn là hash của
    /// prefab gốc → không thể lệch khỏi prefab list.
    ///
    /// Anchor KHÔNG có NetworkObject — nó là dữ liệu của layout, không sync qua mạng.
    /// Tắt (disable) anchor = slot đó không dùng ở level này.
    /// </summary>
    [DisallowMultipleComponent]
    public class LevelAnchor : MonoBehaviour
    {
        [Tooltip("Prefab station GỐC (không phải instance đặt sẵn trong scene). Bắt buộc có trong DefaultNetworkPrefabs.asset.")]
        [SerializeField] private NetworkObject _stationPrefab;

        [Tooltip("Xoay thêm so với anchor (độ). Dùng khi hệ trục của prefab gốc khác với layout.")]
        [SerializeField] private Vector3 _rotationOffset;

        [Tooltip("Tên gợi nhớ cho anchor, dùng cho log/debug. Để trống thì lấy theo tên GameObject.")]
        [SerializeField] private string _anchorId;

        [Tooltip("Vật phẩm đặt sẵn lên station ngay khi level bắt đầu (ví dụ Pot trên StoveStation). Để trống = không đặt gì.")]
        [SerializeField] private GameObject _initialItemPrefab;

        /// <summary>Prefab station gốc sẽ được spawn tại anchor này.</summary>
        public NetworkObject StationPrefab => _stationPrefab;

        /// <summary>Góc xoay cộng thêm so với anchor (độ).</summary>
        public Vector3 RotationOffset => _rotationOffset;

        /// <summary>Định danh anchor, dùng cho log (và cho tooling convert ở Phase 2).</summary>
        public string AnchorId => string.IsNullOrWhiteSpace(_anchorId) ? name : _anchorId;

        /// <summary>Anchor đã được gán station prefab chưa.</summary>
        public bool IsConfigured => _stationPrefab != null;

        /// <summary>Vị trí world mà station sẽ được spawn tới.</summary>
        public Vector3 SpawnPosition => transform.position;

        /// <summary>Góc xoay world mà station sẽ được spawn tới (đã áp rotation offset).</summary>
        public Quaternion SpawnRotation => transform.rotation * Quaternion.Euler(_rotationOffset);

        /// <summary>
        /// Chỉ server gọi. Instantiate prefab gốc rồi spawn tại vị trí/xoay của anchor.
        ///
        /// Dùng InstantiateAndSpawn để hưởng 2 lớp bảo vệ có sẵn của NGO: kiểm tra prefab đã đăng ký
        /// (NetworkSpawnManager.cs:767) và set position/rotation TRƯỚC khi Spawn (dòng 802-811) nên
        /// client nhận đúng transform ngay lúc spawn — station tĩnh không cần NetworkTransform.
        /// </summary>
        public NetworkObject SpawnStation(NetworkManager networkManager)
        {
            if (networkManager == null || !networkManager.IsServer) return null;

            if (_stationPrefab == null)
            {
                Debug.LogError($"[LevelAnchor] '{AnchorId}' chưa gán stationPrefab — bỏ qua anchor này.", this);
                return null;
            }

            NetworkObject spawned = networkManager.SpawnManager.InstantiateAndSpawn(
                _stationPrefab,
                destroyWithScene: true,
                position: SpawnPosition,
                rotation: SpawnRotation);

            if (spawned == null)
            {
                Debug.LogError($"[LevelAnchor] '{AnchorId}': không spawn được '{_stationPrefab.name}'. " +
                               "Kiểm tra prefab đã có trong DefaultNetworkPrefabs.asset chưa.", this);
                return null;
            }

            Debug.Log($"[LevelAnchor] '{AnchorId}' → spawn '{_stationPrefab.name}' " +
                      $"(prefabHash {_stationPrefab.PrefabIdHash}, NetworkObjectId {spawned.NetworkObjectId}).");

            if (_initialItemPrefab != null)
            {
                StoveStationNetworkAdapter stove = spawned.GetComponent<StoveStationNetworkAdapter>();
                if (stove == null)
                {
                    Debug.LogError($"[LevelAnchor] '{AnchorId}': '{_stationPrefab.name}' không hỗ trợ đặt vật phẩm sẵn — bỏ qua '{_initialItemPrefab.name}'.", this);
                }
                else
                {
                    stove.Server_SpawnInitialItem(_initialItemPrefab);
                }
            }

            return spawned;
        }

        /// <summary>
        /// Dùng bởi tooling (Phase 2: convert layout prefab sang anchor). Không gọi lúc runtime.
        /// Truyền anchorId = null để xoá định danh đã đặt.
        /// </summary>
        public void Configure(NetworkObject stationPrefab, Vector3 rotationOffset = default, string anchorId = null)
        {
            _stationPrefab = stationPrefab;
            _rotationOffset = rotationOffset;
            _anchorId = anchorId;
        }

#if UNITY_EDITOR
        // Preview bố cục trong Scene view / Prefab Mode: vẽ mesh station tại pose spawn. Không sinh object nào.
        // shortcut: vẽ pose bind của SkinnedMesh (không animation), bỏ qua particle/sprite.
        private void OnDrawGizmos()
        {
            if (Application.isPlaying || _stationPrefab == null) return;

            Matrix4x4 toWorld = Matrix4x4.TRS(SpawnPosition, SpawnRotation, Vector3.one) * _stationPrefab.transform.worldToLocalMatrix;

            foreach (Renderer r in _stationPrefab.GetComponentsInChildren<Renderer>())
            {
                Mesh mesh = r is SkinnedMeshRenderer sm ? sm.sharedMesh
                    : r.TryGetComponent(out MeshFilter mf) ? mf.sharedMesh : null;
                if (mesh == null) continue;

                Matrix4x4 m = toWorld * r.transform.localToWorldMatrix;
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mesh.subMeshCount && i < mats.Length; i++)
                {
                    if (mats[i] == null || !mats[i].SetPass(0)) continue;
                    Graphics.DrawMeshNow(mesh, m, i);
                }
            }

            UnityEditor.Handles.Label(SpawnPosition + Vector3.up * 1.5f, _stationPrefab.name);
        }

        private void OnValidate()
        {
            if (_stationPrefab == null) return;

            // NetworkObject phải nằm ở root prefab thì NGO mới coi prefab đó là network prefab hợp lệ.
            if (_stationPrefab.transform.parent != null)
            {
                Debug.LogWarning($"[LevelAnchor] '{AnchorId}': NetworkObject của '{_stationPrefab.name}' không nằm ở root prefab — " +
                                 "NGO yêu cầu NetworkObject đặt ở root của network prefab.", this);
            }

            // Nested NetworkObject sẽ làm client không spawn được con (NetworkSpawnManager.cs:1075).
            if (_stationPrefab.GetComponentsInChildren<NetworkObject>(true).Length > 1)
            {
                Debug.LogWarning($"[LevelAnchor] '{AnchorId}': prefab '{_stationPrefab.name}' có nhiều hơn 1 NetworkObject — " +
                                 "NGO không cho phép network prefab lồng network prefab.", this);
            }
        }
#endif
    }
}
