using System.Collections.Generic;
using PanicKitchen.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Player
{
    /// <summary>
    /// Trả về IHoldable đầu tiên được phát hiện trong danh sách các Holdable trong vùng
    /// </summary>
    public partial class HoldableZone2 : MonoBehaviour
    {
        public IHoldable CurrentHoldable => _nearestObject;
        
        [SerializeField] private float _refreshInterval = 0.05f; // Thời gian giữa các lần refresh (tính bằng giây)
        [SerializeField] private float _radius = 1f; // Bán kính của vùng phát hiện
        [SerializeField] private LayerMask _interactableLayer; // Layer mask để lọc các đối tượng Holdable

        Collider[] _collidersBuffer = new Collider[15];
        IHoldable _nearestObject = null;
        private bool isEnableHighlight = false;


        public void ToggleHighlight(bool isEnable)
        {
            isEnableHighlight = isEnable;
        }

        void Start()
        {
            InvokeRepeating(nameof(RefreshIHoldables), 0f, _refreshInterval);
        }

        private void RefreshIHoldables()
        {
            //Lấy các holdable trong vùng bằng cách sử dụng OverlapSphere
            int hitCount = Physics.OverlapSphereNonAlloc(transform.position, _radius, _collidersBuffer, _interactableLayer);
            RefreshHighlight(hitCount);
        }

        private void RefreshHighlight(int hitCount)
        {
            IHoldable obj = GetNearestObject(hitCount);

            //Nếu trong vùng ko có đối tượng nào
            if(obj == null)
            {
                if(_nearestObject != null)
                {
                    // Gỡ highlight của đối tượng cũ
                    if (isEnableHighlight)
                    {
                        _nearestObject.GetTransform().TryGetComponent(out IHighlightable highlightable);
                        highlightable?.OnUnhighlight();
                    }
                    _nearestObject = null;
                }
                return;
            }

            // Nếu đối tượng gần nhất thay đổi
            else if(obj != _nearestObject)
            {
                if(_nearestObject != null)
                {
                    // Gỡ highlight của đối tượng cũ
                    if (isEnableHighlight)
                    {
                        if (IsValid(_nearestObject))
                        {
                        _nearestObject.GetTransform().TryGetComponent(out IHighlightable highlightable);
                            highlightable?.OnUnhighlight();
                        }
                    }
                }

                // Gắn highlight cho đối tượng mới
                _nearestObject = obj;
                
                if(isEnableHighlight)
                {
                    _nearestObject.GetTransform().TryGetComponent(out IHighlightable highlightable);
                    highlightable?.OnHighlight();
                }
            }
        }

        /// <summary>
        /// Trả về GameObject gần tâm nhất
        /// </summary>
        /// <returns></returns>
        private IHoldable GetNearestObject(int hitCount)
        {
            IHoldable nearestObject = null;
            float nearestDistance = float.MaxValue;

            // CHỈ duyệt từ 0 đến hitCount để tránh đọc phải dữ liệu rác của frame trước
            for (int i = 0; i < hitCount; i++)
            {
                var collider = _collidersBuffer[i];
                if (collider == null) continue;

                // Đảm bảo đối tượng có chứa component IHoldable
                if (!collider.TryGetComponent(out IHoldable holdable)) continue;

                float distance = Vector3.Distance(transform.position, collider.transform.position);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestObject = holdable;
                }
            }

            #if UNITY_EDITOR
            _debugHoldableObjectsInZone.Clear();
            for (int i = 0; i < hitCount; i++)
            {
                var collider = _collidersBuffer[i];
                if (collider == null) continue;

                // Đảm bảo đối tượng có chứa component IHoldable
                if (!collider.TryGetComponent(out IHoldable holdable)) continue;

                _debugHoldableObjectsInZone.Add(collider.gameObject);
            }

            _nearestObjectDebug = nearestObject?.GetTransform().gameObject;
            #endif


            return nearestObject;
        }

        private bool IsValid(IHoldable holdable)
        {
            if (holdable == null) return false;
            // Ép kiểu sang UnityEngine.Object để check xem component/GameObject có bị Destroy chưa
            if (holdable is UnityEngine.Object unityObj && unityObj == null) return false;
            return true;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _radius);
        }
    }
}
