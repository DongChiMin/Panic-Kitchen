using DongChiMin.Shared;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using PanicKitchen.Menu.Data;

namespace PanicKitchen.Menu.Presentation
{
    [Serializable]
    public class PlayerSlotUI
    {
        [Tooltip("PlayerInfo")]
        public GameObject playerInfo;

        [Tooltip("PlayerName")]
        public TMP_Text txtPlayerName;

        [Tooltip("Image avatar  PlayerInfo")]
        public Image imgAvatar;

        [Tooltip("Btn_InvitePlayer")]
        public Button btnInvite;

        [NonSerialized] public PlayerFrameItemView frame;
    }

    public class LobbyView : BasePanel
    {
        [Header("Main Buttons")]
        [SerializeField] private Button btn_Ready;
        [SerializeField] private Button btn_Start;
        [SerializeField] private Button btn_OutLobby;
        [SerializeField] private Button btn_SelectLevel;
        [SerializeField] private Button btn_FriendList;

        [Header("Info Texts")]
        [SerializeField] private TMP_Text txt_LobbyCode;
        [SerializeField] private TMP_Text txt_ReadyCount;
        [SerializeField] private TMP_Text txt_LevelName;

        [Header("Level Selection Components")]
        [SerializeField] private GameObject lv_View;
        [SerializeField] private GameObject selectText;

        [Header("3D Character Spawn Points")]
        [SerializeField] private Transform[] spawnPoints = new Transform[4];

        [Header("Player Slots")]
        [SerializeField] private PlayerSlotUI[] playerSlots = new PlayerSlotUI[4];

        private readonly Dictionary<string, Sprite> _avatarCache = new Dictionary<string, Sprite>();

        public Button Btn_Ready => btn_Ready;
        public Button Btn_Start => btn_Start;
        public Button Btn_OutLobby => btn_OutLobby;
        public Button Btn_SelectLevel => btn_SelectLevel;
        public Button Btn_FriendList => btn_FriendList;
        public GameObject Lv_View => lv_View;
        public GameObject SelectText => selectText;
        public PlayerSlotUI[] PlayerSlots => playerSlots;
        public Transform[] SpawnPoints => spawnPoints;

        private void Awake()
        {
            ValidateSlots();

            if (spawnPoints == null || spawnPoints.Length == 0 || spawnPoints[0] == null)
            {
                var playersParent = GameObject.Find("Players");
                if (playersParent != null)
                {
                    int count = Mathf.Min(4, playersParent.transform.childCount);
                    spawnPoints = new Transform[count];
                    for (int i = 0; i < count; i++)
                    {
                        spawnPoints[i] = playersParent.transform.GetChild(i);
                    }
                }
            }

            if (btn_Ready == null)
            {
                var r = transform.Find("View/ButtonGroup/Btn_Ready");
                if (r != null) btn_Ready = r.GetComponent<Button>();
            }

            if (btn_Start == null)
            {
                var s = transform.Find("View/ButtonGroup/Btn_Start");
                if (s != null) btn_Start = s.GetComponent<Button>();
            }

            if (lv_View == null && btn_SelectLevel != null)
            {
                var t = btn_SelectLevel.transform.Find("Lv_View");
                if (t != null) lv_View = t.gameObject;
            }

            if (selectText == null && btn_SelectLevel != null)
            {
                var t = btn_SelectLevel.transform.Find("SelectText");
                if (t != null) selectText = t.gameObject;
            }
        }

        private void ValidateSlots()
        {
            if (playerSlots == null || playerSlots.Length < 4)
                playerSlots = new PlayerSlotUI[4];

            var frameGroup = transform.Find("View/LobbyInfoGroup/PlayerFrameGroup");
            if (frameGroup == null)
            {
                frameGroup = transform.Find("LobbyInfoGroup/PlayerFrameGroup");
            }

            if (frameGroup != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (i >= frameGroup.childCount) break;
                    var item = frameGroup.GetChild(i);
                    if (playerSlots[i] == null) playerSlots[i] = new PlayerSlotUI();

                    var slot = playerSlots[i];
                    slot.frame = item.GetComponent<PlayerFrameItemView>();
                    var info = item.Find("PlayerInfo");
                    if (info != null)
                    {
                        slot.playerInfo = info.gameObject;
                        slot.txtPlayerName = info.GetComponentInChildren<TMP_Text>(true);
                        slot.imgAvatar = info.GetComponent<Image>();
                    }

                    var btn = item.Find("Btn_InvitePlayer");
                    if (btn != null)
                    {
                        slot.btnInvite = btn.GetComponent<Button>();
                    }
                }
            }
        }

        public void SetLobbyCode(string code)
        {
            if (txt_LobbyCode != null)
                txt_LobbyCode.text = string.IsNullOrEmpty(code) ? "LobbyID: " : $"LobbyID: {code}";
        }

        public void SetReadyCount(int readyCount, int totalCount)
        {
            if (txt_ReadyCount != null)
                txt_ReadyCount.text = $"Ready Count: {readyCount}/{totalCount}";
        }

        public void SetLevelName(string levelName)
        {
            bool hasLevel = !string.IsNullOrEmpty(levelName);
            if (lv_View != null) lv_View.SetActive(hasLevel);
            if (selectText != null) selectText.SetActive(!hasLevel);
            if (hasLevel && txt_LevelName != null)
            {
                txt_LevelName.text = levelName.StartsWith("Level ") ? levelName : $"Level {levelName}";
            }
        }

        public async void UpdateSlot(int index, string userId, string playerName, string avatarUrl, bool isOccupied, bool isReady, bool isHost, bool isLocalPlayer = false, bool isLocalHost = false)
        {
            if (playerSlots == null || index < 0 || index >= playerSlots.Length) return;
            var slot = playerSlots[index];
            if (slot == null) return;

            if (slot.frame != null)
                slot.frame.SetPlayer(userId, playerName, avatarUrl, isOccupied, isLocalPlayer, isLocalHost, isHost);

            if (slot.playerInfo == null)
            {
                ValidateSlots();
                slot = playerSlots[index];
                if (slot == null) return;
            }

            if (slot.txtPlayerName == null && slot.playerInfo != null)
                slot.txtPlayerName = slot.playerInfo.GetComponentInChildren<TMP_Text>(true);
            if (slot.imgAvatar == null && slot.playerInfo != null)
                slot.imgAvatar = slot.playerInfo.GetComponent<Image>();

            if (isOccupied)
            {
                if (slot.playerInfo != null) slot.playerInfo.SetActive(true);
                if (slot.btnInvite != null) slot.btnInvite.gameObject.SetActive(false);

                if (slot.txtPlayerName != null)
                {
                    slot.txtPlayerName.text = playerName;
                    slot.txtPlayerName.color = isLocalPlayer ? Color.red : Color.black;
                }

                if (slot.imgAvatar != null)
                {
                    if (!string.IsNullOrEmpty(avatarUrl))
                    {
                        if (_avatarCache.TryGetValue(avatarUrl, out var cachedSprite))
                        {
                            slot.imgAvatar.sprite = cachedSprite;
                            slot.imgAvatar.color = Color.white;
                            slot.imgAvatar.enabled = true;
                        }
                        else
                        {
                            Texture2D tex = await ProfileClient.DownloadAvatarAsync(avatarUrl);
                            if (tex != null && slot.imgAvatar != null)
                            {
                                var spr = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                                _avatarCache[avatarUrl] = spr;
                                slot.imgAvatar.sprite = spr;
                                slot.imgAvatar.color = Color.white;
                                slot.imgAvatar.enabled = true;
                            }
                        }
                    }
                }
            }
            else
            {
                if (slot.playerInfo != null) slot.playerInfo.SetActive(false);
                if (slot.btnInvite != null) slot.btnInvite.gameObject.SetActive(true);
            }
        }

        public void UpdateButtons(bool isHost, bool canStart, bool isLocalReady)
        {
            if (btn_Start != null)
            {
                btn_Start.gameObject.SetActive(isHost);
                if (isHost)
                {
                    btn_Start.interactable = canStart;
                }
            }

            if (btn_Ready != null)
            {
                btn_Ready.gameObject.SetActive(!isHost);
                if (!isHost)
                {
                    TMP_Text txt = btn_Ready.GetComponentInChildren<TMP_Text>();
                    if (txt != null)
                    {
                        txt.text = isLocalReady ? "Unready" : "Ready";
                    }
                    btn_Ready.interactable = true;
                }
            }

            if (btn_SelectLevel != null)
            {
                btn_SelectLevel.interactable = isHost;
            }
        }
    }
}
