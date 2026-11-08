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
        [SerializeField] private GameObject startHint; // chú thích dưới/trên nút Start: phải đợi mọi người ready
        [SerializeField] private Button btn_OutLobby;
        [SerializeField] private Button btn_SelectLevel;
        [SerializeField] private Button btn_FriendList;
        [SerializeField] private Button btn_CopyLobbyCode;

        [Header("Info Texts")]
        [SerializeField] private TMP_Text txt_LobbyCode;
        [SerializeField] private TMP_Text txt_ReadyCount;
        [SerializeField] private TMP_Text txt_LevelName;

        [Header("Level Selection Components")]
        [SerializeField] private GameObject lv_View;
        [SerializeField] private GameObject selectText;
        [SerializeField] private Image levelThumbnail;
        [SerializeField] private TMP_Text levelStars;
        [SerializeField] private TMP_Text levelTime;
        [SerializeField] private LevelCardView selectedLevelCardPrefab;

        private LevelCardView _selectedLevelCard;
        private bool _isHost = true;
        private Color? _selectLabelColor;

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
        public Button Btn_CopyLobbyCode => btn_CopyLobbyCode;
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

            if (btn_CopyLobbyCode == null)
            {
                var copyButton = transform.Find("View/LobbyInfoGroup/LobbyInfoGroup/LobbyID/Btn_Copy")
                                 ?? transform.Find("View/LobbyInfoGroup/LobbyID/Btn_Copy");
                if (copyButton != null) btn_CopyLobbyCode = copyButton.GetComponent<Button>();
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

            if (btn_SelectLevel != null)
            {
                // Ensure Select Level button has raycast target on its target graphic so clicks register
                var img = btn_SelectLevel.GetComponent<Image>();
                if (img != null)
                {
                    img.raycastTarget = true;
                }
            }

            EnsureSelectedLevelCard();
        }

        private void EnsureSelectedLevelCard()
        {
            if (_selectedLevelCard != null || lv_View == null || selectedLevelCardPrefab == null) return;

            // Replace the legacy hand-built preview with the same card used by level selection.
            for (int i = 0; i < lv_View.transform.childCount; i++)
                lv_View.transform.GetChild(i).gameObject.SetActive(false);

            _selectedLevelCard = Instantiate(selectedLevelCardPrefab, lv_View.transform);
            _selectedLevelCard.name = "SelectedLevelCard";
            RectTransform cardRect = _selectedLevelCard.transform as RectTransform;
            if (cardRect != null)
            {
                cardRect.anchorMin = new Vector2(0.5f, 0f);
                cardRect.anchorMax = new Vector2(0.5f, 0f);
                cardRect.pivot = new Vector2(0.5f, 1f);
                cardRect.anchoredPosition = new Vector2(0f, -8f);
                cardRect.sizeDelta = new Vector2(500f, 500f);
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
            string displayLevel = hasLevel ? (levelName.StartsWith("Level ") ? levelName : $"Level {levelName}") : "Level 1";

            if (lv_View != null) lv_View.SetActive(true);
            if (selectText != null) selectText.SetActive(true);

            // The button remains an action label; the selected level is shown by the card below it.
            var btnTmp = selectText != null ? selectText.GetComponentInChildren<TMP_Text>(true) : null;
            if (btnTmp == null && btn_SelectLevel != null)
            {
                foreach (var t in btn_SelectLevel.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (t != txt_LevelName)
                    {
                        btnTmp = t;
                        break;
                    }
                }
            }
            if (btnTmp != null && btnTmp != txt_LevelName)
            {
                btnTmp.text = _isHost ? "SELECT LEVEL" : "Host is choosing the level...";
            }

            // Display map level badge/text in the top corner of the thumbnail with visible dark color
            if (txt_LevelName != null)
            {
                txt_LevelName.text = displayLevel;
                txt_LevelName.color = new Color(0.12f, 0.12f, 0.12f, 1f); // Dark contrast on white thumbnail
                txt_LevelName.fontStyle = FontStyles.Bold;
                var rt = txt_LevelName.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 0f);
                rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(-190f, -15f);
                rt.sizeDelta = new Vector2(200f, 45f);
                txt_LevelName.alignment = TextAlignmentOptions.TopLeft;
            }
        }

        public void SetLevelInfo(PanicKitchen.Item.LevelSO level)
        {
            if (level == null)
            {
                return;
            }

            SetLevelName(string.IsNullOrWhiteSpace(level.levelName)
                ? $"Level {Mathf.Max(1, level.unlockOrder)}"
                : level.levelName);

            EnsureSelectedLevelCard();
            if (_selectedLevelCard != null)
            {
                _selectedLevelCard.BindPreview(level);
                return;
            }

            if (levelThumbnail == null && lv_View != null)
                levelThumbnail = FindImage(lv_View.transform, "Thumbnail", "LevelThumbnail", "MapThumbnail");
            if (levelStars == null && lv_View != null)
                levelStars = FindText(lv_View.transform, "Stars", "LevelStars", "Star");
            if (levelTime == null && lv_View != null)
                levelTime = FindText(lv_View.transform, "Time", "LevelTime", "Duration");

            if (lv_View != null)
            {
                foreach (var scoreText in FindTexts(lv_View.transform, "PointRequire", "Score", "Requirement"))
                {
                    scoreText.gameObject.SetActive(false);
                }
            }

            if (levelThumbnail != null && level.thumbnail != null)
            {
                levelThumbnail.sprite = level.thumbnail;
                levelThumbnail.enabled = true;
            }
            else if (levelThumbnail != null)
            {
                levelThumbnail.sprite = null;
                levelThumbnail.enabled = false;
            }
            if (levelStars != null)
                levelStars.text = "★ ★ ★";
            if (levelTime != null)
                levelTime.text = $"{Mathf.RoundToInt(level.levelDuration / 60f):00}:{Mathf.RoundToInt(level.levelDuration % 60f):00}";
        }

        private static Image FindImage(Transform root, params string[] names)
        {
            foreach (var image in root.GetComponentsInChildren<Image>(true))
                foreach (var name in names)
                    if (image.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0)
                        return image;
            return null;
        }

        private static TMP_Text FindText(Transform root, params string[] names)
        {
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                foreach (var name in names)
                    if (text.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0)
                        return text;
            return null;
        }

        private static List<TMP_Text> FindTexts(Transform root, params string[] names)
        {
            var result = new List<TMP_Text>();
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                foreach (var name in names)
                {
                    if (text.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        result.Add(text);
                        break;
                    }
                }
            }
            return result;
        }

        private readonly bool[] _slotOccupied = new bool[4];

        /// <summary>Đánh dấu <paramref name="count"/> slot trống đầu tiên là "đang chờ người chơi vào" (loading, chặn mời).</summary>
        public void SetPendingJoins(int count)
        {
            if (playerSlots == null) return;
            for (int i = 0; i < playerSlots.Length; i++)
            {
                var frame = playerSlots[i]?.frame;
                if (frame == null) continue;
                bool joining = !_slotOccupied[i] && count > 0;
                if (joining) count--;
                frame.SetJoining(joining);
                if (joining && playerSlots[i].btnInvite != null) playerSlots[i].btnInvite.gameObject.SetActive(false);
            }
        }

        public async void UpdateSlot(int index, string userId, string playerName, string avatarUrl, bool isOccupied, bool isReady, bool isHost, bool isLocalPlayer = false, bool isLocalHost = false)
        {
            if (playerSlots == null || index < 0 || index >= playerSlots.Length) return;
            var slot = playerSlots[index];
            if (slot == null) return;
            if (index < _slotOccupied.Length) _slotOccupied[index] = isOccupied;

            if (slot.frame != null)
                slot.frame.SetPlayer(userId, playerName, avatarUrl, isOccupied, isLocalPlayer, isLocalHost, isHost, isReady);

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

        public void UpdateButtons(bool isHost, bool canStart, bool isLocalReady, bool waitingForReady = false)
        {
            if (startHint != null) startHint.SetActive(isHost && waitingForReady);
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

            _isHost = isHost;
            if (btn_SelectLevel != null)
            {
                btn_SelectLevel.interactable = isHost;
                // Client: bỏ nền nút, chỉ còn dòng chữ giải thích host đang chọn level.
                var bg = btn_SelectLevel.GetComponent<Image>();
                if (bg != null) bg.enabled = isHost;
                var label = SelectLabel();
                if (label != null)
                {
                    if (_selectLabelColor == null) _selectLabelColor = label.color;
                    label.text = isHost ? "SELECT LEVEL" : "Host is choosing the level...";
                    label.color = isHost ? _selectLabelColor.Value : new Color(0.36f, 0.22f, 0.11f);
                }
            }
        }

        private TMP_Text SelectLabel()
        {
            if (selectText != null) return selectText.GetComponentInChildren<TMP_Text>(true);
            return null;
        }
    }
}
