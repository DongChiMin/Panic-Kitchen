using DongChiMin.Shared;
using UnityEngine;
using UnityEngine.UI;
using PanicKitchen.Menu.Data;
using System.Collections.Generic;
using TMPro;
using PanicKitchen.Menu.Runtime;


namespace PanicKitchen.Menu.Presentation
{
    public class LeaderBoardView : BasePanel
    {
        [SerializeField] private Image backgroundImage;
        [SerializeField] private GameObject exitButton;

        public override void Show()
        {
            if (backgroundImage != null) backgroundImage.enabled = true;
            if (exitButton != null) exitButton.SetActive(true);
            base.Show();
        }

        public override void Hide(System.Action onComplete = null)
        {
            base.Hide(() =>
            {
                if (exitButton != null) exitButton.SetActive(false);
                if (backgroundImage != null) backgroundImage.enabled = false;
                onComplete?.Invoke();
            });
        }
        [Header("List")]
        [SerializeField] private Transform   entryParent;
        [SerializeField] private GameObject  entryPrefab;
        [SerializeField] private Transform myRankItem;
        [SerializeField] private Transform topGroup;
        private TMP_Text loadStatus;

        [Header("Buttons")]
        [SerializeField] private Button      backBtn;

        public Button BackBtn => backBtn;

        public void SetLoadStatus(string message)
        {
            if (loadStatus == null && !string.IsNullOrEmpty(message) && entryParent != null)
            {
                var status = new GameObject("LoadStatus", typeof(RectTransform), typeof(LayoutElement));
                status.transform.SetParent(entryParent, false);
                status.transform.SetAsFirstSibling();
                status.GetComponent<LayoutElement>().preferredHeight = 64f;
                loadStatus = status.AddComponent<TextMeshProUGUI>();
                var sample = backBtn != null ? backBtn.GetComponentInChildren<TMP_Text>(true) : null;
                if (sample != null) loadStatus.font = sample.font;
                loadStatus.fontSize = 28f;
                loadStatus.color = new Color(0.36f, 0.22f, 0.11f);
                loadStatus.alignment = TextAlignmentOptions.Center;
                loadStatus.raycastTarget = false;
            }

            if (loadStatus == null) return;
            loadStatus.text = message;
            loadStatus.gameObject.SetActive(!string.IsNullOrEmpty(message));
        }

        public Button GetPodiumButton(int rank)
        {
            if (topGroup == null) return null;
            var slot = topGroup.Find($"TOP{rank}View");
            return slot != null ? slot.GetComponent<Button>() : null;
        }

        public List<TopItemView> RefreshLeaderBoard(List<TopPlayerDTO> entries, TopPlayerDTO myRank)
        {
            var items = new List<TopItemView>();
            if (entryParent == null || entryPrefab == null) return items;
            foreach (Transform child in entryParent)
                if (loadStatus == null || child != loadStatus.transform) Destroy(child.gameObject);
            if (myRankItem != null)
                foreach (Transform child in myRankItem)
                    Destroy(child.gameObject);

            foreach (var entry in entries)
            {
                GameObject go = Instantiate(entryPrefab, entryParent);
                var item = go.GetComponent<TopItemView>();
                if (item == null) item = go.AddComponent<TopItemView>();
                var controller = go.GetComponent<TopItemController>();
                if (controller != null) controller.Setup(entry);
                else item.Bind(entry);
                items.Add(item);
            }
            if (myRankItem != null && myRank != null)
            {
                var go = Instantiate(entryPrefab, myRankItem);
                var item = go.GetComponent<TopItemView>();
                if (item == null) item = go.AddComponent<TopItemView>();
                var controller = go.GetComponent<TopItemController>();
                if (controller != null) controller.Setup(myRank);
                else item.Bind(myRank);
                items.Add(item);
            }
            return items;
        }
    }

}
