using System.Collections.Generic;
using PanicKitchen.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LobbyView : MonoBehaviour
{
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
