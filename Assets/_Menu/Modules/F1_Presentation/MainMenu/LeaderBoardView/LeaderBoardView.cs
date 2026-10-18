using DongChiMin.Shared;
using UnityEngine;
using UnityEngine.UI;
using PanicKitchen.Menu.Data;
using System.Collections.Generic;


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

        [Header("Buttons")]
        [SerializeField] private Button      backBtn;

        public Button BackBtn => backBtn;

        public List<TopItemView> RefreshLeaderBoard(List<TopPlayerDTO> entries)
        {
            var items = new List<TopItemView>();
            if (entryParent == null || entryPrefab == null) return items;
            foreach (Transform child in entryParent)
                Destroy(child.gameObject);

            foreach (var entry in entries)
            {
                GameObject go = Instantiate(entryPrefab, entryParent);
                var item = go.GetComponent<TopItemView>();
                if (item == null) item = go.AddComponent<TopItemView>();
                item.Bind(entry);
                items.Add(item);
            }
            return items;
        }
    }

}
