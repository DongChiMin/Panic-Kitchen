using System;
using System.Collections.Generic;
using UnityEngine;

namespace DongChiMin.Shared.Cheats
{
    public enum CheatEntryKind { Button, Toggle, Label }

    /// <summary>Một dòng trong tab cheat: nút bấm, công tắc bật/tắt hoặc dòng chữ thông tin.</summary>
    public sealed class CheatEntry
    {
        public CheatEntryKind Kind;
        public string Label;
        /// <summary>Chữ động (Label) — null thì dùng <see cref="Label"/>.</summary>
        public Func<string> DynamicLabel;
        public Action OnClick;
        public Func<bool> GetState;
        public Action<bool> SetState;
        /// <summary>Trả false thì nút bị làm mờ, không bấm được (vd cheat gameplay khi không phải host). Null = luôn bật.</summary>
        public Func<bool> IsEnabled;
    }

    /// <summary>Một tab của cheat panel. Thêm cheat mới = gọi <c>AddButton/AddToggle/AddLabel</c>.</summary>
    public sealed class CheatTab
    {
        public string Name { get; }
        public int Order { get; }
        public List<CheatEntry> Entries { get; } = new List<CheatEntry>();

        internal CheatTab(string name, int order) { Name = name; Order = order; }

        public CheatTab AddButton(string label, Action onClick, Func<bool> isEnabled = null)
        {
            Entries.Add(new CheatEntry { Kind = CheatEntryKind.Button, Label = label, OnClick = onClick, IsEnabled = isEnabled });
            CheatRegistry.NotifyChanged();
            return this;
        }

        public CheatTab AddToggle(string label, Func<bool> getState, Action<bool> setState, Func<bool> isEnabled = null)
        {
            Entries.Add(new CheatEntry { Kind = CheatEntryKind.Toggle, Label = label, GetState = getState, SetState = setState, IsEnabled = isEnabled });
            CheatRegistry.NotifyChanged();
            return this;
        }

        public CheatTab AddLabel(Func<string> text)
        {
            Entries.Add(new CheatEntry { Kind = CheatEntryKind.Label, DynamicLabel = text });
            CheatRegistry.NotifyChanged();
            return this;
        }
    }

    /// <summary>
    /// Nơi đăng ký tab/nút cheat. Module nào cũng đăng ký được (khu _Menu, _Project…) mà không phụ thuộc UI:
    /// <code>CheatRegistry.GetOrCreateTab("System", 20).AddButton("Làm gì đó", () => ...);</code>
    /// Panel (assembly PanicKitchen.Cheats) tự dựng UI từ đây. Nên bọc phần đăng ký bằng
    /// <c>#if UNITY_EDITOR || DEVELOPMENT_BUILD</c> để release build không chứa cheat.
    /// </summary>
    public static class CheatRegistry
    {
        private static readonly List<CheatTab> _tabs = new List<CheatTab>();
        public static event Action Changed;

        /// <summary>Tăng mỗi lần có thay đổi — panel so sánh để biết cần dựng lại.</summary>
        public static int Version { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _tabs.Clear();
            Changed = null;
            Version = 0;
        }

        /// <summary>Danh sách tab đã sắp theo Order (nhỏ trước).</summary>
        public static IReadOnlyList<CheatTab> Tabs => _tabs;

        public static CheatTab GetOrCreateTab(string name, int order = 0)
        {
            foreach (var tab in _tabs)
                if (tab.Name == name) return tab;

            var created = new CheatTab(name, order);
            int index = _tabs.FindIndex(t => t.Order > order);
            if (index < 0) _tabs.Add(created); else _tabs.Insert(index, created);
            NotifyChanged();
            return created;
        }

        internal static void NotifyChanged()
        {
            Version++;
            Changed?.Invoke();
        }
    }
}
