using System.Collections.Generic;
using PanicKitchen.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LobbyView : MonoBehaviour
{
    public event System.Action<int> CharacterStepRequested;
    private Button _previousCharacter;
    private Button _nextCharacter;
    private TMP_Text _characterLabel;

    public void UpdateCharacterSelection(int index, bool canSelect)
    {
        if (_characterLabel == null) CreateCharacterSelector();
        _characterLabel.text = GameFlowManager.Instance != null
            ? GameFlowManager.Instance.GetCharacterName(index) : $"Chef {index + 1}";
        _previousCharacter.interactable = _nextCharacter.interactable = canSelect
            && GameFlowManager.CharacterCount > 1;
    }

    private void CreateCharacterSelector()
    {
        var panel = new GameObject("Character Selection", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(transform, false);
        var rect = (RectTransform)panel.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0, -330);
        rect.sizeDelta = new Vector2(460, 80);
        panel.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.16f, 0.95f);
        _characterLabel = CreateSelectorLabel(panel.transform, "Character", Vector2.zero, new Vector2(280, 70));
        _previousCharacter = CreateSelectorButton(panel.transform, "<", -185, -1);
        _nextCharacter = CreateSelectorButton(panel.transform, ">", 185, 1);
    }

    private TMP_Text CreateSelectorLabel(Transform parent, string text, Vector2 position, Vector2 size)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var label = go.GetComponent<TextMeshProUGUI>();
        if (readyBtn != null)
        {
            var source = readyBtn.GetComponentInChildren<TMP_Text>();
            if (source != null) label.font = source.font;
        }
        label.text = text;
        label.fontSize = 28;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.rectTransform.anchoredPosition = position;
        label.rectTransform.sizeDelta = size;
        return label;
    }

    private Button CreateSelectorButton(Transform parent, string text, float x, int direction)
    {
        var go = new GameObject(direction < 0 ? "Previous" : "Next", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchoredPosition = new Vector2(x, 0);
        rect.sizeDelta = new Vector2(70, 64);
        var button = go.GetComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        button.targetGraphic.color = new Color(0.25f, 0.35f, 0.5f);
        CreateSelectorLabel(go.transform, text, Vector2.zero, rect.sizeDelta);
        button.onClick.AddListener(() => CharacterStepRequested?.Invoke(direction));
        return button;
    }

    [Header("3D Character Spawn Points")]
    [Tooltip("4 vị trí world-space để spawn model nhân vật trong lobby")]
    [SerializeField] private Transform[] spawnPoints = new Transform[4];

    [Header("Player Name Anchors")]
    [Tooltip("Kéo các Transform (có TMP_Text) vào đây — tên người chơi sẽ hiện tại vị trí tương ứng")]
    [SerializeField] private Transform[] playerNameAnchors = new Transform[4];

    [Header("Player Slots (UI)")]
    [Tooltip("Parent UI cho slot card Ready/Not Ready của mỗi vị trí")]
    [SerializeField] private Transform[]    playerListParent;
    [SerializeField] private GameObject     playerSlotPrefab;

    [Header("Buttons")]
    [SerializeField] private Button         readyBtn;
    [SerializeField] private Button         outBtn;

    [Header("Info")]
    [SerializeField] private TMP_Text       lobbyCodeText;
    [SerializeField] private TMP_Text       readyCountText;

    public Button ReadyBtn => readyBtn;
    public Button OutBtn   => outBtn;

    public Transform GetSpawnPoint(int index)
    {
        if (spawnPoints == null || spawnPoints.Length == 0) return null;
        return spawnPoints[Mathf.Clamp(index, 0, spawnPoints.Length - 1)];
    }

    /// <summary>
    /// Cập nhật tên hiển thị tại các playerNameAnchors.
    /// Mỗi anchor cần có (hoặc chứa) một TMP_Text để nhận text.
    /// </summary>
    public void UpdatePlayerNames(List<string> names)
    {
        if (playerNameAnchors == null) return;
        for (int i = 0; i < playerNameAnchors.Length; i++)
        {
            if (playerNameAnchors[i] == null) continue;
            TMP_Text label = playerNameAnchors[i].GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.text = i < names.Count ? names[i] : string.Empty;
        }
    }

    public void RefreshPlayerList(List<(string name, bool isReady)> players)
    {
        if (playerListParent != null)
        {
            foreach (Transform t in playerListParent)
            {
                if (t != null)
                {
                    foreach (Transform child in t)
                        Destroy(child.gameObject);
                }
            }
        }

        if (playerSlotPrefab == null) return;

        for (int i = 0; i < playerListParent.Length; i++)
        {
            if (playerListParent[i] == null) continue;

            GameObject slot  = Instantiate(playerSlotPrefab, playerListParent[i]);
            TMP_Text   label = slot.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                label.text = i < players.Count
                    ? $"{players[i].name}\n{(players[i].isReady ? "<color=green>Ready</color>" : "<color=red>Not Ready</color>")}"
                    : "";
            }
        }
    }

    public void SetLobbyCode(string code)
    {
        if (lobbyCodeText != null)
            lobbyCodeText.text = $"LobbyID: {code}";
    }

    public void UpdateReadyCount(int readyCount, int totalCount)
    {
        if (readyCountText != null)
            readyCountText.text = $"Ready {readyCount}/{totalCount}";
    }

    public void UpdateReadyButtonState(bool isHost, bool allReady, bool isLocalReady)
    {
        if (readyBtn == null) return;
        TMP_Text btnText = readyBtn.GetComponentInChildren<TMP_Text>();
        if (btnText == null) return;

        btnText.text = (isHost && allReady) ? "Start" : (isLocalReady ? "Unready" : "Ready");
    }
}
