using TMPro;
using UnityEngine;
using UnityEngine.UI;
using PanicKitchen.Menu.Data;
using System;

namespace PanicKitchen.Menu.Presentation
{
    public class RequestItemView : MonoBehaviour
    {
        [Header("Info")]
        [SerializeField] private TMP_Text txt_playerName;
        [SerializeField] private TMP_Text txt_status;
        [SerializeField] private TMP_Text txt_requestStatus;

        [Header("Button")]
        [SerializeField] private Button btn_avatar;
        [SerializeField] private Button btn_accept;
        [SerializeField] private Button btn_reject;

        [Header("Groups")]
        [SerializeField] private GameObject buttonGroup;
        [SerializeField] private GameObject statusGroup;

        public FriendRequestDto Data { get; private set; }

        public Button Btn_Avatar => btn_avatar;
        public Button Btn_Accept => btn_accept;
        public Button Btn_Reject => btn_reject;
        public TMP_Text TXT_RequestStatus => txt_requestStatus;

        public void Bind(FriendRequestDto data)
        {
            Data = data;

            if (txt_playerName != null)
                txt_playerName.text = data.FullName;

            if (txt_status != null)
            {
                txt_status.text = data.Status;
                switch (data.Status)
                {
                    case "Online":
                        txt_status.color = new Color(0.22f, 0.58f, 0.14f); break;
                    case "Offline":
                        txt_status.color = new Color(0.55f, 0.5f, 0.45f); break;
                    case "In Lobby":
                        txt_status.color = new Color(0.9f, 0.55f, 0.1f); break;
                    case "Playing":
                        txt_status.color = new Color(0.2f, 0.4f, 0.85f); break;
                    default:
                        txt_status.color = new Color(0.36f, 0.22f, 0.11f); break;
                }
            }

            UpdateRequestStatusUI(data.RequestStatus);
        }

        public void SetRequestStatus(string requestStatus)
        {
            if (Data != null)
            {
                Data.RequestStatus = requestStatus;
            }
            UpdateRequestStatusUI(requestStatus);
        }

        private void UpdateRequestStatusUI(string requestStatus)
        {
            bool isPending = string.Equals(requestStatus, "Pending", StringComparison.OrdinalIgnoreCase);

            if (buttonGroup != null)
            {
                buttonGroup.SetActive(isPending);
            }
            else
            {
                if (btn_accept != null) btn_accept.gameObject.SetActive(isPending);
                if (btn_reject != null) btn_reject.gameObject.SetActive(isPending);
            }

            if (statusGroup != null)
            {
                statusGroup.SetActive(!isPending);
            }
            else if (txt_requestStatus != null)
            {
                txt_requestStatus.gameObject.SetActive(!isPending);
            }

            if (txt_requestStatus != null)
            {
                txt_requestStatus.text = requestStatus;
                if (string.Equals(requestStatus, "Accepted", StringComparison.OrdinalIgnoreCase))
                {
                    txt_requestStatus.color = new Color(0.22f, 0.58f, 0.14f);
                }
                else if (string.Equals(requestStatus, "Rejected", StringComparison.OrdinalIgnoreCase))
                {
                    txt_requestStatus.color = new Color(0.78f, 0.2f, 0.15f);
                }
                else
                {
                    txt_requestStatus.color = new Color(0.36f, 0.22f, 0.11f);
                }
            }
        }
    }
}
