using PanicKitchen.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Gameplay.Editor
{
    /// <summary>
    /// Dựng Resources/GameplayLoadingScreen.prefab theo đúng format phase "Loading" của intro (Bootstrap_Scene):
    /// nền đen, "Loading" + spinner cam góc dưới phải, disclaimer góc dưới trái.
    /// </summary>
    public static class GameplayLoadingPrefabBuilder
    {
        private const string OutputPath = "Assets/Resources/GameplayLoadingScreen.prefab";
        private const string FontPath = "Assets/Resources/UI/FarmUI_Lilita SDF.asset";
        private const string SpinnerPath = "Assets/_Menu/Art/UI/Spinner_Ring.png";

        [MenuItem("PanicKitchen/UI/Build Gameplay Loading Prefab")]
        public static void Build()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var spinnerSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpinnerPath);

            var root = new GameObject("GameplayLoadingScreen", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(CanvasGroup), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32760;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var screen = root.AddComponent<GameplayLoadingScreen>();

            var bg = Rect("Background", root.transform);
            Stretch(bg);
            bg.gameObject.AddComponent<Image>().color = Color.black;

            // Góc dưới trái: disclaimer.
            var disclaimer = Text("Disclaimer", root.transform, font, 26,
                "Academic / research project. Not for commercial use.\nThird-party assets used in this game remain the property of their respective owners.",
                new Color(1f, 1f, 1f, 0.55f), TextAlignmentOptions.BottomLeft);
            var dr = disclaimer.rectTransform;
            dr.anchorMin = new Vector2(0f, 0f);
            dr.anchorMax = new Vector2(1f, 0f);
            dr.pivot = new Vector2(0f, 0f);
            dr.anchoredPosition = new Vector2(60f, 50f);
            dr.sizeDelta = new Vector2(-660f, 110f);

            // Góc dưới phải: Loading + spinner (HorizontalLayoutGroup như intro).
            var indicator = Rect("LoadingIndicator", root.transform);
            indicator.anchorMin = indicator.anchorMax = indicator.pivot = new Vector2(1f, 0f);
            indicator.anchoredPosition = new Vector2(-60f, 50f);
            var layout = indicator.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 18;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var fitter = indicator.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var label = Text("Label", indicator, font, 30, "Loading", new Color(1f, 1f, 1f, 0.85f), TextAlignmentOptions.MidlineRight);
            var spinner = Rect("Spinner", indicator);
            var spinnerImage = spinner.gameObject.AddComponent<Image>();
            spinnerImage.sprite = spinnerSprite;
            spinnerImage.color = new Color(1f, 0.72f, 0.36f, 1f);
            spinnerImage.raycastTarget = false;
            var element = spinner.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = element.preferredHeight = 56;

            // Nút thoát khi load quá lâu (giữa màn hình, tắt sẵn).
            var recovery = Rect("Recovery", root.transform);
            recovery.sizeDelta = new Vector2(320f, 70f);
            recovery.anchoredPosition = new Vector2(0f, -40f);
            var recoveryImage = recovery.gameObject.AddComponent<Image>();
            recoveryImage.color = new Color(0.22f, 0.26f, 0.34f);
            var button = recovery.gameObject.AddComponent<Button>();
            button.targetGraphic = recoveryImage;
            var recoveryLabel = Text("Label", recovery, font, 28, "Leave Game", Color.white, TextAlignmentOptions.Center);
            Stretch(recoveryLabel.rectTransform);
            recovery.gameObject.SetActive(false);

            var so = new SerializedObject(screen);
            so.FindProperty("_spinner").objectReferenceValue = spinner;
            so.FindProperty("_indicator").objectReferenceValue = spinner.gameObject; // ẩn spinner khi timeout, giữ label báo lỗi
            so.FindProperty("_label").objectReferenceValue = label;
            so.FindProperty("_recoveryLabel").objectReferenceValue = recoveryLabel;
            so.FindProperty("_recovery").objectReferenceValue = button;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, OutputPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[Loading] Đã dựng " + OutputPath);
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static TextMeshProUGUI Text(string name, Transform parent, TMP_FontAsset font, float size, string text, Color color, TextAlignmentOptions align)
        {
            var tmp = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
