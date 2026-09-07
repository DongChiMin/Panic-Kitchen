using System.Collections.Generic;
using PanicKitchen.Core;
using UnityEngine;

namespace PanicKitchen.Player
{
    /// <summary>
    /// Trả về IHoldable đầu tiên được phát hiện trong danh sách các Holdable trong vùng
    /// </summary>
    public class InteractZone : MonoBehaviour
    {
        public IHoldable CurrentHoldable => holdableItemsInZone.Count > 0 ? holdableItemsInZone[0] : null;

        private IHighlightable _currentHighlightedItem;     //Đối tượng IHighlightable hiện tại đang được highlight, nếu không có thì là null
        private List<IHoldable> holdableItemsInZone = new List<IHoldable>();

        private bool isEnableHighlight = true;

        public void ToggleHighlight(bool isEnable)
        {
            isEnableHighlight = isEnable;
            if (isEnable)
            {
                if (CurrentHoldable is IHighlightable highlightable)
                {
                    highlightable.OnHighlight();
                    _currentHighlightedItem = highlightable;
                }
            }
            else
            {
                if (_currentHighlightedItem != null)
                {
                    _currentHighlightedItem.OnUnhighlight();
                    _currentHighlightedItem = null;
                }
            }
        }

        void OnTriggerEnter(Collider other)
        {
            //Nếu va chạm với đối tượng IHoldable, thêm vào danh sách
            if (other.TryGetComponent<IHoldable>(out IHoldable holdableItem))
            {
                // Kiểm tra tránh trùng lặp nếu item có nhiều collider con
                if (!holdableItemsInZone.Contains(holdableItem))
                {
                    holdableItemsInZone.Add(holdableItem);
                    RefreshHighlight();
                }
            }
        }

        void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<IHoldable>(out IHoldable holdableItem))
            {
                if (holdableItemsInZone.Contains(holdableItem))
                {
                    holdableItemsInZone.Remove(holdableItem);
                    RefreshHighlight();
                }
            }
        }

        private void RefreshHighlight()
        {
            if(holdableItemsInZone.Count > 0)
            {
                IHoldable firstHoldable = holdableItemsInZone[0];
                if(firstHoldable is IHighlightable highlightable)
                {
                    // Nếu có item đang được highlight, gỡ highlight trước
                    if (_currentHighlightedItem != null && _currentHighlightedItem != highlightable)
                    {
                        if(isEnableHighlight) _currentHighlightedItem.OnUnhighlight();
                    }

                    if(isEnableHighlight) highlightable.OnHighlight();
                    _currentHighlightedItem = highlightable;
                }
                else
                {
                    Debug.LogError($"Holdable item {firstHoldable} does not implement IHighlightable.");
                }
            }
            else
            {
                // Nếu không còn item nào trong vùng, gỡ highlight của item hiện tại
                if (_currentHighlightedItem != null)
                {
                    if(isEnableHighlight) _currentHighlightedItem.OnUnhighlight();
                    _currentHighlightedItem = null;
                }
            }
        }
    }
}
