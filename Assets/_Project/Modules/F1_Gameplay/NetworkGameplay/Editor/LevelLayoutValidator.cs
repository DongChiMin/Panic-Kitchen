// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using System.Collections.Generic;
using System.Text;
using PanicKitchen.Item;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    /// <summary>
    /// Kiểm tra layout prefab đã đúng kiến trúc anchor chưa, và các station prefab/anchor có đủ điều kiện
    /// để client spawn được không.
    ///
    /// Tiêu chí (mỗi điều vi phạm đều dẫn tới lỗi client "NetworkPrefab could not be found"):
    /// 1. Layout prefab KHÔNG được chứa NetworkObject nào (layout không phải network prefab).
    /// 2. Mọi slot station phải là LevelAnchor có gán stationPrefab.
    /// 3. stationPrefab phải có NetworkObject ở root (NGO không cho network prefab lồng nhau).
    /// 4. GlobalObjectIdHash phải khác 0 (asset sửa ngoài Editor thường mất hash này).
    /// 5. stationPrefab phải nằm trong một NetworkPrefabsList mà NetworkManager dùng.
    /// </summary>
    public static class LevelLayoutValidator
    {
        public sealed class Issue
        {
            public string Target;
            public string Message;
            public bool IsError;
            public Object Context;
        }

        public sealed class LayoutResult
        {
            public string LayoutPath = string.Empty;
            public int AnchorCount;
            public int LegacyNetworkObjectCount;
            public readonly List<Issue> Issues = new List<Issue>();

            public bool HasErrors
            {
                get
                {
                    foreach (Issue issue in Issues)
                    {
                        if (issue.IsError) return true;
                    }

                    return false;
                }
            }
        }

        public sealed class Report
        {
            public readonly List<LayoutResult> Layouts = new List<LayoutResult>();
            public readonly List<Issue> GlobalIssues = new List<Issue>();

            public bool HasErrors
            {
                get
                {
                    foreach (Issue issue in GlobalIssues)
                    {
                        if (issue.IsError) return true;
                    }

                    foreach (LayoutResult layout in Layouts)
                    {
                        if (layout.HasErrors) return true;
                    }

                    return false;
                }
            }

            public string ToText()
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine($"[LevelLayoutValidator] {Layouts.Count} layout · {(HasErrors ? "CÓ LỖI" : "OK")}");

                foreach (Issue issue in GlobalIssues)
                {
                    sb.AppendLine($"  [{(issue.IsError ? "ERROR" : "WARN")}] {issue.Message}");
                }

                foreach (LayoutResult layout in Layouts)
                {
                    sb.AppendLine($"  {(layout.HasErrors ? "✗" : "✓")} {layout.LayoutPath}");
                    sb.AppendLine($"      anchor: {layout.AnchorCount} · NetworkObject còn sót: {layout.LegacyNetworkObjectCount}");

                    foreach (Issue issue in layout.Issues)
                    {
                        string prefix = issue.IsError ? "ERROR" : "WARN";
                        sb.AppendLine($"      [{prefix}] {issue.Target}: {issue.Message}");
                    }
                }

                return sb.ToString();
            }
        }

        public static Report Validate(GameObject layoutPrefab)
        {
            Report report = new Report();
            if (layoutPrefab == null)
            {
                report.GlobalIssues.Add(new Issue { Message = "Chưa chọn layout prefab.", IsError = true });
                return report;
            }

            string path = AssetDatabase.GetAssetPath(layoutPrefab);
            if (string.IsNullOrEmpty(path) || !path.EndsWith(".prefab"))
            {
                report.GlobalIssues.Add(new Issue
                {
                    Message = $"'{layoutPrefab.name}' không phải prefab asset trên disk.",
                    IsError = true,
                });
                return report;
            }

            report.Layouts.Add(ValidateLayout(path));
            return report;
        }

        /// <summary>Kiểm tra mọi layout prefab đang được LevelSO tham chiếu.</summary>
        public static Report ValidateAll()
        {
            Report report = new Report();

            foreach (string guid in AssetDatabase.FindAssets("t:LevelSO"))
            {
                string levelPath = AssetDatabase.GUIDToAssetPath(guid);
                LevelSO level = AssetDatabase.LoadAssetAtPath<LevelSO>(levelPath);
                if (level == null)
                {
                    report.GlobalIssues.Add(new Issue
                    {
                        Message = $"Không load được LevelSO tại {levelPath}.",
                        IsError = true,
                    });
                    continue;
                }

                if (level.levelPrefab == null)
                {
                    report.GlobalIssues.Add(new Issue
                    {
                        Message = $"Level '{level.name}' chưa gán levelPrefab.",
                        IsError = true,
                        Context = level,
                    });
                    continue;
                }

                string path = AssetDatabase.GetAssetPath(level.levelPrefab);
                if (!path.EndsWith(".prefab"))
                {
                    report.GlobalIssues.Add(new Issue
                    {
                        Message = $"Level '{level.name}': levelPrefab '{level.levelPrefab.name}' không phải prefab asset.",
                        IsError = true,
                        Context = level,
                    });
                    continue;
                }

                report.Layouts.Add(ValidateLayout(path));
            }

            if (report.Layouts.Count == 0 && report.GlobalIssues.Count == 0)
            {
                report.GlobalIssues.Add(new Issue { Message = "Không tìm thấy LevelSO nào trong dự án." });
            }

            return report;
        }

        private static LayoutResult ValidateLayout(string layoutPath)
        {
            LayoutResult result = new LayoutResult { LayoutPath = layoutPath };
            GameObject root = PrefabUtility.LoadPrefabContents(layoutPath);

            try
            {
                NetworkObject[] networkObjects = root.GetComponentsInChildren<NetworkObject>(true);
                result.LegacyNetworkObjectCount = networkObjects.Length;
                foreach (NetworkObject networkObject in networkObjects)
                {
                    result.Issues.Add(new Issue
                    {
                        Target = networkObject.name,
                        IsError = true,
                        Context = networkObject,
                        Message = "còn NetworkObject đặt sẵn trong layout — layout không được là network prefab. " +
                                  "Chạy PanicKitchen/Level Layout/Convert để chuyển thành LevelAnchor.",
                    });
                }

                LevelAnchor[] anchors = root.GetComponentsInChildren<LevelAnchor>(true);
                result.AnchorCount = anchors.Length;
                if (anchors.Length == 0)
                {
                    result.Issues.Add(new Issue
                    {
                        Target = root.name,
                        IsError = true,
                        Context = root,
                        Message = "không có LevelAnchor nào — level này sẽ spawn ra map trống.",
                    });
                }

                HashSet<uint> seenHashes = new HashSet<uint>();
                foreach (LevelAnchor anchor in anchors)
                {
                    ValidateAnchor(anchor, result);
                    if (anchor.StationPrefab != null)
                    {
                        uint hash = anchor.StationPrefab.PrefabIdHash;
                        if (!seenHashes.Add(hash))
                        {
                            result.Issues.Add(new Issue
                            {
                                Target = anchor.name,
                                Context = anchor,
                                Message = $"dùng chung prefab hash {hash} với anchor khác (chỉ là ghi chú, không phải lỗi).",
                            });
                        }
                    }
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            return result;
        }

        private static void ValidateAnchor(LevelAnchor anchor, LayoutResult result)
        {
            if (!anchor.IsConfigured)
            {
                result.Issues.Add(new Issue
                {
                    Target = anchor.name,
                    IsError = true,
                    Context = anchor,
                    Message = "chưa gán stationPrefab — LevelLoader sẽ bỏ qua anchor này và log lỗi.",
                });
                return;
            }

            NetworkObject prefab = anchor.StationPrefab;
            if (prefab.GetComponent<NetworkObject>() == null || prefab.transform != prefab.transform.root)
            {
                result.Issues.Add(new Issue
                {
                    Target = anchor.name,
                    IsError = true,
                    Context = anchor,
                    Message = $"stationPrefab '{prefab.name}' không phải root của prefab (NetworkObject nằm ở object con là không hợp lệ).",
                });
                return;
            }

            if (prefab.GetComponentsInChildren<NetworkObject>(true).Length > 1)
            {
                result.Issues.Add(new Issue
                {
                    Target = anchor.name,
                    IsError = true,
                    Context = anchor,
                    Message = $"stationPrefab '{prefab.name}' chứa nhiều NetworkObject — NGO không cho network prefab lồng nhau.",
                });
            }

            if (prefab.PrefabIdHash == 0)
            {
                result.Issues.Add(new Issue
                {
                    Target = anchor.name,
                    IsError = true,
                    Context = anchor,
                    Message = $"'{prefab.name}' có GlobalObjectIdHash = 0 — mở prefab rồi lưu lại để Unity sinh hash.",
                });
            }

            List<string> lists = NetworkPrefabRegistration.FindListsContaining(prefab.gameObject);
            if (lists.Count == 0)
            {
                result.Issues.Add(new Issue
                {
                    Target = anchor.name,
                    IsError = true,
                    Context = anchor,
                    Message = $"'{prefab.name}' chưa nằm trong NetworkPrefabsList nào → client sẽ báo " +
                              "'NetworkPrefab could not be found' khi spawn.",
                });
            }
        }
    }
}
