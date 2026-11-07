using TMPro;
using UnityEngine;

namespace PanicKitchen.Menu.Presentation
{
    /// <summary>Bảng tên world-space trên đầu nhân vật lobby: tên người chơi, hoặc "You" nếu là nhân vật của mình.</summary>
    public sealed class LobbyNameplate : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private Color nameColor = new Color(0.36f, 0.22f, 0.11f);
        [SerializeField] private Color localColor = new Color(0.80f, 0.30f, 0.08f);

        [Header("Co giãn theo độ dài tên")]
        [SerializeField] private float horizontalPadding = 40f;
        [SerializeField] private float minWidth = 90f;
        [SerializeField] private float maxWidth = 320f; // vượt quá thì tên bị cắt bằng "…"

        public void Set(string playerName, bool isLocal)
        {
            nameText.text = isLocal ? "You" : playerName;
            nameText.color = isLocal ? localColor : nameColor;

            var rect = (RectTransform)transform;
            float width = Mathf.Clamp(nameText.GetPreferredValues(nameText.text).x + horizontalPadding, minWidth, maxWidth);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        }

        // Luôn quay mặt về camera để dễ đọc.
        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation;
        }
    }
}
