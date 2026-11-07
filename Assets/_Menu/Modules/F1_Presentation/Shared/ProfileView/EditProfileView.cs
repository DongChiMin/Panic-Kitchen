using DongChiMin.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Presentation
{
    /// <summary>Panel sửa profile (mở chồng lên Profile): avatar, tên, mô tả + Save/Cancel.</summary>
    public sealed class EditProfileView : BasePanel
    {
        public const int NameMinLength = 2;
        public const int NameMaxLength = 20;
        public const int DescMaxLength = 80;

        [Header("Fields")]
        [SerializeField] private Image img_avatar;
        [SerializeField] private TMP_InputField if_name;
        [SerializeField] private TMP_InputField if_desc;
        [SerializeField] private TMP_Text txt_nameCount;
        [SerializeField] private TMP_Text txt_descCount;

        [Header("Buttons")]
        [SerializeField] private Button btn_changeAvatar;
        [SerializeField] private Button btn_save;
        [SerializeField] private Button btn_cancel;
        [SerializeField] private Button btn_exit;
        [SerializeField] private TMP_Text txt_save;

        public Image IMG_Avatar => img_avatar;
        public TMP_InputField IF_Name => if_name;
        public TMP_InputField IF_Desc => if_desc;
        public Button BTN_ChangeAvatar => btn_changeAvatar;
        public Button BTN_Save => btn_save;
        public Button BTN_Cancel => btn_cancel;
        public Button BTN_Exit => btn_exit;

        protected override void Awake()
        {
            base.Awake();
            if_name.characterLimit = NameMaxLength;
            if_desc.characterLimit = DescMaxLength;
            if_name.onValueChanged.AddListener(_ => RefreshCounters());
            if_desc.onValueChanged.AddListener(_ => RefreshCounters());
        }

        private void RefreshCounters()
        {
            if (txt_nameCount != null) txt_nameCount.text = $"{if_name.text.Length}/{NameMaxLength}";
            if (txt_descCount != null) txt_descCount.text = $"{if_desc.text.Length}/{DescMaxLength}";
        }

        public void SetData(string playerName, string desc, Sprite avatar)
        {
            if_name.text = playerName ?? string.Empty;
            if_desc.text = desc ?? string.Empty;
            SetAvatar(avatar);
            SetSaving(false);
            RefreshCounters();
        }

        public void SetAvatar(Sprite sprite)
        {
            if (img_avatar == null || sprite == null) return;
            img_avatar.sprite = sprite;
            img_avatar.enabled = true;
        }

        public void SetSaving(bool saving)
        {
            btn_save.interactable = !saving;
            btn_cancel.interactable = !saving;
            btn_changeAvatar.interactable = !saving;
            if (txt_save != null) txt_save.text = saving ? "SAVING..." : "SAVE";
        }

        public bool IsDirty(string originalName, string originalDesc) =>
            if_name.text.Trim() != (originalName ?? string.Empty) || if_desc.text.Trim() != (originalDesc ?? string.Empty);
    }
}
