using System.Collections.Generic;
using PanicKitchen.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Player
{
    /// <summary>
    /// Trả về IInteractable đầu tiên được phát hiện trong danh sách các Interactable trong vùng
    /// </summary>
    public partial class InteractableZone : MonoBehaviour
    {
        public IInteractable CurrentInteractable => RefreshIInteractable();

        private IInteractable _currentInteractable; //Đối tượng IInteractable hiện tại đang được giữ, nếu không có thì là null
        private List<IInteractable> interactableItemsInZone = new List<IInteractable>();
        private bool isEnableHighlight = true;

        public IInteractable RefreshIInteractable()
        {
            IInteractable first = GetFirstInteractableInZone();
            if(first != null)
            {
                _currentInteractable = first;
            }
            else
            {
                _currentInteractable = null;
            }

            RefreshHighlight();
            return _currentInteractable;
        }

        public void ToggleHighlight(bool isEnable)
        {
            TryToggleHighlight(isEnable);
            isEnableHighlight = isEnable;
        }

        void OnTriggerEnter(Collider other)
        {
            //Nếu va chạm với đối tượng IInteractable, thêm vào danh sách
            if (other.TryGetComponent<IInteractable>(out IInteractable interactableItem))
            {
                // Kiểm tra tránh trùng lặp nếu item có nhiều collider con
                if (!interactableItemsInZone.Contains(interactableItem))
                {
                    interactableItemsInZone.Add(interactableItem);
                    RefreshHighlight();

                    #if UNITY_EDITOR
                    if (interactableItem.GetTransform() != null)
                    {
                        _debugInteractableObjectsInZone.Add(interactableItem.GetTransform().gameObject);
                    }
                    #endif
                }
            }
        }

        void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<IInteractable>(out IInteractable interactableItem))
            {
                if (interactableItemsInZone.Contains(interactableItem))
                {
                    interactableItemsInZone.Remove(interactableItem);
                    RefreshHighlight();

                    #if UNITY_EDITOR
                    if (interactableItem.GetTransform() != null)
                    {
                        _debugInteractableObjectsInZone.Remove(interactableItem.GetTransform().gameObject);
                    }
                    #endif
                }
            }
        }

        private void RefreshHighlight()
        {
            if (!isEnableHighlight)
            {
                return;
            }

            // Nếu có ít nhất một item trong vùng, chọn item đầu tiên và bật highlight
            if (interactableItemsInZone.Count > 0)
            {
                IInteractable firstInteractable = GetFirstInteractableInZone();
                if(firstInteractable == null)
                {
                    return;
                }

                //Nếu chưa có item nào đang được chọn trước đó -> chọn nó và thử bật highlight
                if (_currentInteractable == null)
                {
                    _currentInteractable = firstInteractable;
                    TryToggleHighlight(true);
                }
                //nếu có item khác đang được chọn trước đó rồi
                else
                {
                    //Nếu item mới khác item cũ --> bỏ highlight item cũ và highlight item mới
                    if (_currentInteractable != firstInteractable)
                    {
                        TryToggleHighlight(false);
                        _currentInteractable = firstInteractable;
                        TryToggleHighlight(true);
                    }
                }
            }
            // Nếu không còn item nào trong vùng, gỡ highlight của item hiện tại
            else
            {
                TryToggleHighlight(false);
                _currentInteractable = null;
            }
        }

        private IInteractable GetFirstInteractableInZone()
        {
            for (int i = 0; i < interactableItemsInZone.Count; i++)
            {
                if (interactableItemsInZone[i] != null && interactableItemsInZone[i].CanInteract(0)) // Kiểm tra CanInteract với clientId = 0 (hoặc có thể thay bằng clientId thực tế nếu cần)
                {
                    return interactableItemsInZone[i];
                }
            }
            return null;
        }

        /// <summary>
        /// Kiểm tra xem IInteractable có implement IHighlightable hay không, nếu có thì gọi OnHighlight()
        /// </summary>
        /// <param name="interactable"></param>
        private void TryToggleHighlight(bool isEnable)
        {
            if(_currentInteractable == null)
            {
                return;
            }

            if (_currentInteractable is IHighlightable highlightable)
            {
                if (isEnable) highlightable.OnHighlight();
                else highlightable.OnUnhighlight();
            }
            else
            {
                Debug.LogWarning($"CurrentInteractable {(_currentInteractable as MonoBehaviour)?.name} does not implement IHighlightable.");
            }
        }
    }
}
