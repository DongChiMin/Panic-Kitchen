using DongChiMin.Shared;
using UnityEngine;
using UnityEngine.UI;
using PanicKitchen.Menu.Data;
using System.Collections.Generic;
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

        [Header("Buttons")]
        [SerializeField] private Button      backBtn;

        public Button BackBtn => backBtn;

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
                Destroy(child.gameObject);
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
