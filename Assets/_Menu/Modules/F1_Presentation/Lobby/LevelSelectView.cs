using PanicKitchen.Data;
using PanicKitchen.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public sealed class LevelSelectView : MonoBehaviour
{
    private LevelSelectionSession _session;
    private TMP_Text _progress, _title, _details, _hint;
    private Button _play;
    private Button[] _nodes;
    private TMP_Text[] _labels;
    private Sprite _disc;
    private Texture2D _discTexture;
    private static readonly Color Ink = new Color(0.08f, 0.17f, 0.16f);
    private static readonly Color Gold = new Color(1f, 0.79f, 0.31f);

    private void Start()
    {
        _session = LevelSelectionSession.Instance;
        Build();
        if (_session != null) _session.Changed += Refresh;
        Refresh();
    }

    private void Build()
    {
        // A small procedural disc keeps the map independent of imported art packages.
        _discTexture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
        {
            float alpha = Mathf.Clamp01(32 - Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(32, 32)));
            _discTexture.SetPixel(x, y, new Color(1, 1, 1, alpha));
        }
        _discTexture.Apply();
        _disc = Sprite.Create(_discTexture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f));

        var canvasObject = new GameObject("World Map Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var root = Box(canvasObject.transform, "Background", Vector2.zero, new Vector2(4000, 2400), Ink).transform;
        // Fixed reference layout is centered and scales as a unit on narrow screens.
        var frame = Box(root, "Frame", Vector2.zero, new Vector2(1600, 900), new Color(.09f, .22f, .23f)).transform;
        var map = Box(frame, "Forest", new Vector2(-235, -20), new Vector2(1020, 710), new Color(.30f, .48f, .30f)).transform;
        Box(map, "Island", Vector2.zero, new Vector2(965, 655), new Color(.49f, .66f, .35f), true);

        var catalog = LevelCatalog.Current;
        int count = catalog != null && catalog.levels != null ? catalog.levels.Length : 0;
        var random = new System.Random(41);
        for (int i = 0; i < 100; i++)
        {
            var point = new Vector2(random.Next(-445, 446), random.Next(-285, 286));
            bool onPath = false;
            for (int n = 0; n < count; n++)
            {
                Vector2 a = catalog.levels[n].mapPosition;
                Vector2 b = n + 1 < count ? catalog.levels[n + 1].mapPosition : a;
                float t = (b - a).sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(point - a, b - a) / (b - a).sqrMagnitude) : 0;
                if (Vector2.Distance(point, Vector2.Lerp(a, b, t)) < 65) onPath = true;
            }
            if (onPath) continue;
            float size = random.Next(25, 48);
            Box(map, "Tree shadow", point + new Vector2(7, -8), new Vector2(size, size * .6f), new Color(.20f, .36f, .24f), true);
            Box(map, "Trunk", point + new Vector2(0, -14), new Vector2(7, 24), new Color(.38f, .29f, .17f));
            var crown = Box(map, "Pine", point, new Vector2(size * .7f, size), new Color(.12f, .37f + (float)random.NextDouble() * .12f, .24f));
            crown.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            Box(map, "Pine top", point + new Vector2(-3, 7), new Vector2(size * .52f, size * .7f), new Color(.28f, .56f, .29f)).rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        }
        for (int i = 1; i < count; i++)
        {
            Vector2 a = catalog.levels[i - 1].mapPosition, b = catalog.levels[i].mapPosition;
            var line = Box(map, "Trail", (a + b) / 2, new Vector2(Vector2.Distance(a, b), 20), new Color(.83f, .75f, .48f));
            line.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
        }
        _nodes = new Button[count];
        _labels = new TMP_Text[count];
        for (int i = 0; i < count; i++)
        {
            int index = i;
            Vector2 position = catalog.levels[i].mapPosition;
            Box(map, "Milestone shadow", position + new Vector2(0, -7), new Vector2(78, 78), Ink, true);
            _nodes[i] = Button(map, "", position, new Vector2(72, 72), () => _session?.SelectLevel(index), true);
            _labels[i] = _nodes[i].GetComponentInChildren<TMP_Text>();
        }

        Label(frame, "PANIC KITCHEN  /  WORLD 01", new Vector2(-385, 390), new Vector2(720, 40), 30, Gold);
        _progress = Label(frame, "", new Vector2(-385, 350), new Vector2(720, 36), 20, Color.white);
        var panel = Box(frame, "Level Details", new Vector2(530, -20), new Vector2(420, 710), new Color(.96f, .94f, .84f)).transform;
        Label(panel, "THE FOREST TRAIL", new Vector2(0, 295), new Vector2(360, 40), 20, new Color(.3f, .44f, .31f));
        _title = Label(panel, "Choose a level", new Vector2(0, 220), new Vector2(360, 100), 34, Ink);
        _details = Label(panel, "", new Vector2(0, 35), new Vector2(350, 250), 27, Ink);
        _play = Button(panel, "PLAY", new Vector2(0, -185), new Vector2(350, 66), () => _session?.PlaySelected());
        _hint = Label(panel, "", new Vector2(0, -275), new Vector2(350, 90), 19, Ink);
        Label(frame, "Follow the trail. Cook together.", new Vector2(-370, -415), new Vector2(740, 40), 20, Color.white);
        Button(frame, "LEAVE ROOM", new Vector2(530, -415), new Vector2(280, 44), () => _session?.Leave());
        if (EventSystem.current == null)
        {
            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
        }
    }

    private void Refresh()
    {
        if (_session == null)
        {
            _progress.text = "Enter this map from the lobby.";
            _play.interactable = false;
            foreach (var node in _nodes) node.interactable = false;
            return;
        }
        _progress.text = $"{_session.HostName}'s journey   /   {_session.UnlockedCount:00} of {_nodes.Length:00} levels unlocked";
        for (int i = 0; i < _nodes.Length; i++)
        {
            bool unlocked = i < _session.UnlockedCount;
            _nodes[i].interactable = unlocked && _session.IsHost && !_session.IsLoading;
            _nodes[i].image.color = i == _session.SelectedIndex ? Gold : unlocked ? new Color(.96f, .94f, .84f) : new Color(.33f, .40f, .34f);
            // Keep remote clients' unlocked nodes visibly bright even though only the host controls them.
            var colors = _nodes[i].colors;
            colors.disabledColor = Color.white;
            _nodes[i].colors = colors;
            _labels[i].text = unlocked ? $"{i + 1:00}" : $"<size=23>{i + 1:00}</size>\n<size=10>LOCKED</size>";
        }
        int index = _session.SelectedIndex;
        if (index >= 0 && index < _nodes.Length)
        {
            var level = LevelCatalog.Current.levels[index];
            _title.text = $"{index + 1:00}  /  {level.title}";
            _details.text = $"SCORE TARGETS\n\n1 STAR     {level.oneStar:N0}\n\n2 STARS   {level.twoStars:N0}\n\n3 STARS   {level.threeStars:N0}";
        }
        else
        {
            _title.text = "Choose a level";
            _details.text = "Select an unlocked stop\nto see its score targets.";
        }
        _play.interactable = _session.CanPlay;
        _hint.text = _session.IsLoading ? "Loading for everyone..." : _session.IsHost
            ? "Your unlocked levels are shared with the room." : "The host is choosing a level.\nYou will travel together.";
    }

    private Image Box(Transform parent, string name, Vector2 position, Vector2 size, Color color, bool round = false)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.rectTransform.anchoredPosition = position;
        image.rectTransform.sizeDelta = size;
        image.color = color;
        image.raycastTarget = false;
        if (round) image.sprite = _disc;
        return image;
    }

    private TMP_Text Label(Transform parent, string text, Vector2 position, Vector2 size, float fontSize, Color color)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var label = go.GetComponent<TextMeshProUGUI>();
        label.rectTransform.anchoredPosition = position;
        label.rectTransform.sizeDelta = size;
        label.text = text;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.richText = false;
        return label;
    }

    private Button Button(Transform parent, string text, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action, bool round = false)
    {
        var image = Box(parent, text.Length > 0 ? text : "Level", position, size, Gold, round);
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        var label = Label(image.transform, text, Vector2.zero, size, 26, Ink);
        label.richText = true;
        return button;
    }

    private void OnDestroy()
    {
        if (_session != null) _session.Changed -= Refresh;
        if (_disc != null) Destroy(_disc);
        if (_discTexture != null) Destroy(_discTexture);
    }
}
