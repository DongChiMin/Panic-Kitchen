using System.Collections.Generic;
using PanicKitchen.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Player
{
    /// <summary>
    /// Trả về IHoldable đầu tiên được phát hiện trong danh sách các Holdable trong vùng
    /// </summary>
    public partial class CarrierZone : MonoBehaviour
    {
        [SerializeField] private LayerMask _carrierLayerMask; // LayerMask để xác định các đối tượng ICarrier

        public ICarrier CurrentCarrier => RefreshICarrier();

        private ICarrier _currentCarrier; //Đối tượng ICarrier hiện tại đang được giữ, nếu không có thì là null
        private List<ICarrier> carrierItemsInZone = new List<ICarrier>();
        private bool isEnableHighlight = true;

        public ICarrier RefreshICarrier()
        {
            ICarrier first = GetFirstCarrierInZone();
            if(first != null)
            {
                _currentCarrier = first;
            }
            else
            {
                _currentCarrier = null;
            }

            RefreshHighlight();
            return _currentCarrier;
        }

        public void ToggleHighlight(bool isEnable)
        {
            TryToggleHighlight(isEnable);
            isEnableHighlight = isEnable;
        }

        void OnTriggerEnter(Collider other)
        {
            //Nếu va chạm với đối tượng ICarrier, thêm vào danh sách
            if (other.TryGetComponent<ICarrier>(out ICarrier carrierItem) && ((1 << other.gameObject.layer) & _carrierLayerMask) != 0)
            {
                // Kiểm tra tránh trùng lặp nếu item có nhiều collider con
                if (!carrierItemsInZone.Contains(carrierItem))
                {
                    carrierItemsInZone.Add(carrierItem);
                    RefreshHighlight();

                    #if UNITY_EDITOR
                    if (carrierItem.Transform != null)
                    {
                        _debugCarrierObjectsInZone.Add(carrierItem.Transform.gameObject);
                    }
                    #endif
                }
            }
        }

        void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<ICarrier>(out ICarrier carrierItem) && ((1 << other.gameObject.layer) & _carrierLayerMask) != 0)
            {
                if (carrierItemsInZone.Contains(carrierItem))
                {
                    carrierItemsInZone.Remove(carrierItem);
                    RefreshHighlight();

                    #if UNITY_EDITOR
                    if (carrierItem.Transform != null)
                    {
                        _debugCarrierObjectsInZone.Remove(carrierItem.Transform.gameObject);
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

            ICarrier firstCarrier = GetFirstCarrierInZone();

            // Nếu có ít nhất một item trong vùng, chọn item đầu tiên và bật highlight
            if (carrierItemsInZone.Count > 0 && firstCarrier != null)
            {
                //Nếu chưa có item nào đang được chọn trước đó -> chọn nó và thử bật highlight
                if (_currentCarrier == null)
                {
                    _currentCarrier = firstCarrier;
                    TryToggleHighlight(true);
                }
                //nếu có item khác đang được chọn trước đó rồi
                else
                {
                    //Nếu item mới khác item cũ --> bỏ highlight item cũ và highlight item mới
                    if (_currentCarrier != firstCarrier)
                    {
                        TryToggleHighlight(false);
                        _currentCarrier = firstCarrier;
                        TryToggleHighlight(true);
                    }
                }
            }
            // Nếu không còn item nào trong vùng, gỡ highlight của item hiện tại
            else
            {
                TryToggleHighlight(false);
                _currentCarrier = null;
            }
        }

        private ICarrier GetFirstCarrierInZone()
        {
            if(carrierItemsInZone.Count > 0)
            {
                for(int i = 0; i < carrierItemsInZone.Count; i++)
                {
                    // if(carrierItemsInZone[i] != null && !carrierItemsInZone[i].IsBeingDisable)
                    if(carrierItemsInZone[i] != null)
                    {
                        return carrierItemsInZone[i];
                    }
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
            if(_currentCarrier == null)
            {
                return;
            }

            _currentCarrier.Transform.TryGetComponent(out IHighlightable highlightable);
            if(highlightable != null)
            {
                if (isEnable) highlightable.OnHighlight();
                else highlightable.OnUnhighlight();
            }
            else
            {
                Debug.LogWarning($"CurrentCarrier {(_currentCarrier as MonoBehaviour)?.name} does not implement IHighlightable.");
            }
        }
    }
}
