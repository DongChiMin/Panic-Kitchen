using PanicKitchen.Item;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    /// <summary>
    /// Load layout map của level đang chọn khi vào scene Gameplay.
    /// Chỉ server instantiate levelPrefab và spawn từng NetworkObject bên trong;
    /// client nhận spawn từ server, không tự instantiate (tránh 2 bên lệch layout).
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class LevelLoader : NetworkBehaviour
    {
        [Tooltip("Level dùng khi không có session (debug flow NetworkRolePanel).")]
        [SerializeField] private LevelSO _fallbackLevel;

        private GameObject _spawnedLayout;

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;

            LevelSO level = GameplayLevelSelection.Resolve(_fallbackLevel);
            if (level == null)
            {
                Debug.LogError("[LevelLoader] Không tìm thấy LevelSO để load (fallback cũng null).");
                return;
            }

            if (level.levelPrefab == null)
            {
                Debug.LogWarning($"[LevelLoader] Level '{level.levelName}' chưa gán levelPrefab — map sẽ trống.");
                return;
            }

            _spawnedLayout = Instantiate(level.levelPrefab);

            // Spawn từng NetworkObject con để client nhận được; root prefab không cần NetworkObject.
            NetworkObject[] networkObjects = _spawnedLayout.GetComponentsInChildren<NetworkObject>(true);
            foreach (NetworkObject netObj in networkObjects)
            {
                if (netObj.IsSpawned) continue;
                // Log prefab nguồn để đối chiếu nếu client báo "NetworkPrefab could not be found".
                Debug.Log($"[LevelLoader] Spawn '{netObj.name}' (NetworkObjectId sẽ cấp khi spawn)");
                netObj.Spawn(true);
            }
        }

        public override void OnNetworkDespawn()
        {
            if (!IsServer || _spawnedLayout == null) return;
            Destroy(_spawnedLayout);
            _spawnedLayout = null;
        }
    }
}
