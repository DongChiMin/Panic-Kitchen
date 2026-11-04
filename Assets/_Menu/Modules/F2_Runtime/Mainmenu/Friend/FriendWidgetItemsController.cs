using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using PanicKitchen.Menu.Data;
using PanicKitchen.Menu.Presentation;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    public abstract class FriendWidgetItemsController : MonoBehaviour
    {
        [SerializeField] protected FriendWidgetView view;
        [SerializeField] protected GameObject itemPrefab;

        private readonly List<GameObject> items = new();
        protected IReadOnlyList<GameObject> Items => items;
        private string query = "";
        private string ownerUserId;
        private int version;
        private bool loaded;
        private bool loading;
        private bool visible;
        private bool isEmpty;
        private string emptyMessage;

        public string Query => query;

        protected virtual void Awake()
        {
            if (view == null) view = GetComponent<FriendWidgetView>();
        }

        protected virtual void OnValidate()
        {
            if (view == null) view = GetComponent<FriendWidgetView>();
        }

        protected virtual void OnEnable()
        {
            if (visible) Show();
        }

        protected virtual void OnDisable()
        {
            version++;
            loading = false;
            loaded = false;
        }

        public virtual void Show()
        {
            if (ownerUserId != UserSession.UserId)
            {
                Clear();
                ownerUserId = UserSession.UserId;
            }

            visible = true;
            foreach (var item in items)
                if (item != null) item.SetActive(true);
            view?.SetEmpty(loaded && isEmpty, emptyMessage);
            if (!loaded && !loading && isActiveAndEnabled) Load();
        }

        public void Hide()
        {
            visible = false;
            view?.SetEmpty(false);
            foreach (var item in items)
                if (item != null) item.SetActive(false);
        }

        public void Search(string value)
        {
            value = (value ?? "").Trim();
            if (query == value && (loaded || loading)) return;
            query = value;
            if (isActiveAndEnabled) Load();
        }

        public void Refresh()
        {
            version++;
            loaded = false;
            loading = false;
            if (visible && isActiveAndEnabled) Load();
        }

        /// <summary>Controller con gọi sau khi render để hiện/ẩn dòng "trống" ở giữa danh sách.</summary>
        protected void ReportEmpty(bool empty, string message)
        {
            isEmpty = empty;
            emptyMessage = message;
            if (visible) view?.SetEmpty(empty, message);
        }

        protected bool IsCurrent(int requestVersion) =>
            requestVersion == version && isActiveAndEnabled;

        protected void ReplaceItems()
        {
            foreach (var item in items)
            {
                if (item == null) continue;
                item.SetActive(false);
                Destroy(item);
            }
            items.Clear();
        }

        protected GameObject CreateItem()
        {
            if (view == null || view.Content == null || itemPrefab == null) return null;
            var item = Instantiate(itemPrefab, view.Content);
            items.Add(item);
            item.SetActive(visible);
            return item;
        }

        private void Clear()
        {
            version++;
            ReplaceItems();
            query = "";
            loaded = false;
            loading = false;
        }

        private async void Load()
        {
            int requestVersion = ++version;
            loading = true;
            try
            {
                await LoadAndRenderAsync(query, requestVersion);
                if (!IsCurrent(requestVersion)) return;
                loaded = true;
                loading = false;
            }
            catch (Exception exception)
            {
                if (!IsCurrent(requestVersion)) return;
                loading = false;
                Debug.LogError($"[{GetType().Name}] Failed to load items: {exception}", this);
            }
        }

        protected abstract Task LoadAndRenderAsync(string searchQuery, int requestVersion);
    }
}
