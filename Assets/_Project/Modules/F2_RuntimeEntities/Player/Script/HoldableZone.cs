using System.Collections.Generic;
using PanicKitchen.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Player
{
    /// <summary>
    /// Trả về IHoldable đầu tiên được phát hiện trong danh sách các Holdable trong vùng
    /// </summary>
    public partial class HoldableZone : MonoBehaviour
    {
        public IHoldable CurrentHoldable => RefreshIHoldable();

        private IHoldable _currentHoldable; //Đối tượng IHoldable hiện tại đang được giữ, nếu không có thì là null
        private List<IHoldable> holdableItemsInZone = new List<IHoldable>();
        private bool isEnableHighlight = true;

        public IHoldable RefreshIHoldable()
        {
            IHoldable first = GetFirstHoldableInZone();
            if(first != null)
            {
                _currentHoldable = first;
            }
            else
            {
                _currentHoldable = null;
            }

            RefreshHighlight();
            return _currentHoldable;
        }

        public void ToggleHighlight(bool isEnable)
        {
            TryToggleHighlight(isEnable);
            isEnableHighlight = isEnable;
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

                    holdableItem.OnDespawn += OnHoldableDespawned;

                    #if UNITY_EDITOR
                    if (holdableItem.GetTransform() != null)
                    {
                        _debugHoldableObjectsInZone.Add(holdableItem.GetTransform().gameObject);
                    }
                    #endif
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

                    holdableItem.OnDespawn -= OnHoldableDespawned;

                    #if UNITY_EDITOR
                    if (holdableItem.GetTransform() != null)
                    {
                        _debugHoldableObjectsInZone.Remove(holdableItem.GetTransform().gameObject);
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
            if (holdableItemsInZone.Count > 0)
            {
                IHoldable firstHoldable = GetFirstHoldableInZone();
                if(firstHoldable == null)
                {
                    return;
                }

                //Nếu chưa có item nào đang được chọn trước đó -> chọn nó và thử bật highlight
                if (_currentHoldable == null)
                {
                    _currentHoldable = firstHoldable;
                    TryToggleHighlight(true);
                }
                //nếu có item khác đang được chọn trước đó rồi
                else
                {
                    //Nếu item mới khác item cũ --> bỏ highlight item cũ và highlight item mới
                    if (_currentHoldable != firstHoldable)
                    {
                        TryToggleHighlight(false);
                        _currentHoldable = firstHoldable;
                        TryToggleHighlight(true);
                    }
                }
            }
            // Nếu không còn item nào trong vùng, gỡ highlight của item hiện tại
            else
            {
                TryToggleHighlight(false);
                _currentHoldable = null;
            }
        }

        private IHoldable GetFirstHoldableInZone()
        {
            for (int i = 0; i < holdableItemsInZone.Count; i++)
            {
                if (holdableItemsInZone[i] != null && holdableItemsInZone[i].CanBePickedUp(0)) // Thay 0 bằng clientId nếu cần
                {
                    return holdableItemsInZone[i];
                }
            }
            return null;
        }

        /// <summary>
        /// Kiểm tra xem IHoldable có implement IHighlightable hay không, nếu có thì gọi OnHighlight()
        /// </summary>
        /// <param name="holdable"></param>
        private void TryToggleHighlight(bool isEnable)
        {
            if(_currentHoldable == null)
            {
                return;
            }
            Debug.Log($"Check null for currentHoldable: {_currentHoldable == null}");
            Debug.Log($"Get transform for currentHoldable: {_currentHoldable.GetTransform()?.name}");

            _currentHoldable.GetTransform().TryGetComponent(out IHighlightable highlightable);
            if(highlightable != null)
            {
                if (isEnable) highlightable.OnHighlight();
                else highlightable.OnUnhighlight();
            }
            else
            {
                Debug.LogWarning($"CurrentHoldable {(_currentHoldable as MonoBehaviour)?.name} does not implement IHighlightable.");
            }
        }

        private void OnHoldableDespawned(IHoldable holdable)
        {
            holdable.OnDespawn -= OnHoldableDespawned;

            if(_currentHoldable == holdable)
            {
                _currentHoldable = null;
            }
            if (holdableItemsInZone.Contains(holdable))
            {
                holdableItemsInZone.Remove(holdable);

                #if UNITY_EDITOR
                if (holdable.GetTransform() != null)
                {
                    _debugHoldableObjectsInZone.Remove(holdable.GetTransform().gameObject);
                }
                #endif

                RefreshHighlight();
            }
        }
    }
}
