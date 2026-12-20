using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Cheats.Editor
{
    /// <summary>
    /// Dựng prefab Resources/CheatPanel.prefab (menu PanicKitchen/Cheats/Build Panel Prefab).
    /// Bố cục hoàn toàn bằng Layout Group — chỉnh giao diện thì sửa prefab trực tiếp, chỉ chạy lại menu khi muốn dựng từ đầu.
    /// </summary>
    public static class CheatPanelPrefabBuilder
    {
        private const string PrefabAssetPath = "Assets/Resources/CheatPanel.prefab";
        private const string FontPath = "Assets/Resources/UI/FarmUI_Lilita SDF.asset";

        private static TMP_FontAsset _font;

        [MenuItem("PanicKitchen/Cheats/Build Panel Prefab")]
        public static void Build()
        {
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

            var root = NewUi("CheatPanel", null);
            var view = root.AddComponent<CheatPanelView>();

            // Panel (kéo thả được): nền đen alpha thấp, tâm màn hình.
            var panel = NewUi("Panel", root.transform);
            var panelRect = (RectTransform)panel.transform;
            panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(620, 620);
            panel.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.8f);
            var panelLayout = panel.AddComponent<VerticalLayoutGroup>();
            panelLayout.padding = new RectOffset(8, 8, 8, 8);
            panelLayout.spacing = 6;
            panelLayout.childControlWidth = panelLayout.childControlHeight = true;
            panelLayout.childForceExpandWidth = true;
            panelLayout.childForceExpandHeight = false;

            // Title bar (vùng kéo).
            var titleBar = NewUi("TitleBar", panel.transform);
            titleBar.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
            Layout(titleBar, preferredHeight: 44);
            var drag = titleBar.AddComponent<CheatPanelDrag>();
            var titleLayout = titleBar.AddComponent<HorizontalLayoutGroup>();
            titleLayout.padding = new RectOffset(12, 6, 4, 4);
            titleLayout.childControlWidth = titleLayout.childControlHeight = true;
            titleLayout.childForceExpandWidth = false;
            titleLayout.childForceExpandHeight = true;
            var title = NewText("Title", titleBar.transform, "CHEAT PANEL  ( ` để đóng/mở, kéo thanh này để di chuyển )", 20, TextAlignmentOptions.MidlineLeft);
            Layout(title.gameObject, flexibleWidth: 1);
            var close = NewButton("CloseButton", titleBar.transform, "X", new Color(0.85f, 0.25f, 0.25f, 1f), 20);
            Layout(close.gameObject, preferredWidth: 44);

            // Tab bar.
            var tabBar = NewUi("TabBar", panel.transform);
            Layout(tabBar, preferredHeight: 44);
            var tabLayout = tabBar.AddComponent<HorizontalLayoutGroup>();
            tabLayout.spacing = 6;
            tabLayout.childControlWidth = tabLayout.childControlHeight = true;
            tabLayout.childForceExpandWidth = true;
            tabLayout.childForceExpandHeight = true;

            // Scroll nội dung.
            var scroll = NewUi("Scroll", panel.transform);
            Layout(scroll, flexibleHeight: 1);
            var scrollRect = scroll.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.scrollSensitivity = 30;
            var viewport = NewUi("Viewport", scroll.transform);
            var viewportRect = (RectTransform)viewport.transform;
            Stretch(viewportRect);
            viewport.AddComponent<RectMask2D>();
            viewport.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.03f);
            var content = NewUi("Content", viewport.transform);
            var contentRect = (RectTransform)content.transform;
            contentRect.anchorMin = new Vector2(0, 1);
            contentRect.anchorMax = new Vector2(1, 1);
            contentRect.pivot = new Vector2(0.5f, 1);
            contentRect.offsetMin = contentRect.offsetMax = Vector2.zero;
            var contentLayout = content.AddComponent<VerticalLayoutGroup>();
            contentLayout.padding = new RectOffset(6, 6, 6, 6);
            contentLayout.spacing = 6;
            contentLayout.childControlWidth = contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.viewport = viewportRect;
            scrollRect.content = contentRect;

            // Templates (tắt sẵn, view nhân bản lúc chạy).
            var templates = NewUi("Templates", root.transform);
            templates.SetActive(false);
            var tabTemplate = NewButton("TabTemplate", templates.transform, "Tab", new Color(1f, 1f, 1f, 0.15f), 20);
            var buttonTemplate = NewButton("ButtonTemplate", templates.transform, "Cheat", new Color(1f, 1f, 1f, 0.2f), 20);
            Layout(buttonTemplate.gameObject, preferredHeight: 44);
            var labelTemplate = NewText("LabelTemplate", templates.transform, "Label", 18, TextAlignmentOptions.MidlineLeft);
            labelTemplate.color = new Color(1f, 1f, 1f, 0.7f);
            Layout(labelTemplate.gameObject, preferredHeight: 32);

            // Gắn tham chiếu.
            Set(view, "panel", panelRect);
            Set(view, "closeButton", close);
            Set(view, "tabContainer", (RectTransform)tabBar.transform);
            Set(view, "contentContainer", contentRect);
            Set(view, "scrollRect", scrollRect);
            Set(view, "tabTemplate", tabTemplate);
            Set(view, "buttonTemplate", buttonTemplate);
            Set(view, "labelTemplate", labelTemplate);
            Set(drag, "panel", panelRect);

            System.IO.Directory.CreateDirectory("Assets/Resources");
            PrefabUtility.SaveAsPrefabAsset(root, PrefabAssetPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Cheats] Đã dựng {PrefabAssetPath}");
        }

        private static GameObject NewUi(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            else Stretch((RectTransform)go.transform);
            return go;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Layout(GameObject go, float preferredHeight = -1, float preferredWidth = -1,
            float flexibleWidth = -1, float flexibleHeight = -1)
        {
            var element = go.AddComponent<LayoutElement>();
            element.preferredHeight = preferredHeight;
            element.preferredWidth = preferredWidth;
            element.flexibleWidth = flexibleWidth;
            element.flexibleHeight = flexibleHeight;
        }

        private static TextMeshProUGUI NewText(string name, Transform parent, string text, float size, TextAlignmentOptions align)
        {
            var go = NewUi(name, parent);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (_font != null) tmp.font = _font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = Color.white;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button NewButton(string name, Transform parent, string label, Color color, float size)
        {
            var go = NewUi(name, parent);
            var image = go.AddComponent<Image>();
            image.color = color;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            var text = NewText("Text", go.transform, label, size, TextAlignmentOptions.Center);
            Stretch((RectTransform)text.transform);
            return button;
        }

        private static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
