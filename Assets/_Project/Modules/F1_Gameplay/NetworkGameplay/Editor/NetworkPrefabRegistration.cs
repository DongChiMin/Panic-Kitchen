// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using System.Collections.Generic;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    /// <summary>
    /// Tra cứu/đăng ký prefab trong các NetworkPrefabsList của dự án.
    ///
    /// Dùng bởi tooling convert layout (LevelAnchorConverter) và validator. Runtime không dùng file này.
    /// </summary>
    public static class NetworkPrefabRegistration
    {
        /// <summary>Prefab nào được client resolve hash: đúng những cái có trong NetworkPrefabsList của NetworkManager.</summary>
        public static List<NetworkPrefabsList> FindAllLists()
        {
            List<NetworkPrefabsList> lists = new List<NetworkPrefabsList>();
            foreach (string guid in AssetDatabase.FindAssets("t:NetworkPrefabsList"))
            {
                NetworkPrefabsList list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(AssetDatabase.GUIDToAssetPath(guid));
                if (list != null) lists.Add(list);
            }

            return lists;
        }

        /// <summary>Các list (đường dẫn asset) đang chứa prefab này.</summary>
        public static List<string> FindListsContaining(GameObject prefab)
        {
            List<string> paths = new List<string>();
            if (prefab == null) return paths;

            foreach (NetworkPrefabsList list in FindAllLists())
            {
                if (list.Contains(prefab)) paths.Add(AssetDatabase.GetAssetPath(list));
            }

            return paths;
        }

        /// <summary>
        /// Đảm bảo prefab có trong ít nhất một NetworkPrefabsList. Trả về true nếu đã đăng ký (hoặc vừa đăng ký).
        /// </summary>
        public static bool EnsureRegistered(GameObject prefab, out string message)
        {
            if (prefab == null)
            {
                message = "prefab null";
                return false;
            }

            List<NetworkPrefabsList> lists = FindAllLists();
            if (lists.Count == 0)
            {
                message = "dự án không có asset NetworkPrefabsList nào";
                return false;
            }

            foreach (NetworkPrefabsList list in lists)
            {
                if (list.Contains(prefab))
                {
                    message = $"đã có trong {AssetDatabase.GetAssetPath(list)}";
                    return true;
                }
            }

            NetworkPrefabsList target = ResolveTargetList(lists);
            target.Add(new NetworkPrefab { Prefab = prefab });
            EditorUtility.SetDirty(target);
            AssetDatabase.SaveAssets();

            message = $"đã thêm vào {AssetDatabase.GetAssetPath(target)}";
            return true;
        }

        /// <summary>Ưu tiên list đang được Bootstrap dùng, fallback về list đầu tiên tìm được.</summary>
        private static NetworkPrefabsList ResolveTargetList(List<NetworkPrefabsList> lists)
        {
            const string preferredPath = "Assets/DefaultNetworkPrefabs.asset";
            foreach (NetworkPrefabsList list in lists)
            {
                if (AssetDatabase.GetAssetPath(list) == preferredPath) return list;
            }

            return lists[0];
        }
    }
}
