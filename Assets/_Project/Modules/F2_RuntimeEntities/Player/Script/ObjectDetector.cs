using System.Collections.Generic;
using PanicKitchen.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Player
{
    public partial class ObjectDetector : MonoBehaviour
    {
        public GameObject HighlightObject => _nearestObject;

        /// <summary>
        /// Bộ lọc đối tượng được phép tương tác (tutorial dùng để chỉ cho chạm vào đúng thứ đang được hướng dẫn).
        /// Null = không chặn gì. Đối tượng bị loại không được highlight và không nhận Space / E.
        /// </summary>
        public static System.Func<GameObject, bool> InteractionFilter;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInteractionFilter() => InteractionFilter = null;

        [SerializeField] private float _refreshInterval = 0.05f; // Thời gian giữa các lần refresh (tính bằng giây)
        [SerializeField] private float _radius = 1f; // Bán kính của vùng phát hiện
        [SerializeField] private LayerMask _interactableLayer; // Layer mask để lọc các đối tượng Holdable

        Collider[] _collidersBuffer = new Collider[15];
        GameObject _nearestObject = null;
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
            GameObject obj = GetNearestObject(hitCount);

            //Nếu trong vùng ko có đối tượng nào
            if(obj == null)
            {
                if(_nearestObject != null)
                {
                    // Gỡ highlight của đối tượng cũ
                    if (isEnableHighlight)
                    {
                        _nearestObject.TryGetComponent(out IHighlightable highlightable);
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
                        _nearestObject.TryGetComponent(out IHighlightable highlightable);
                            highlightable?.OnUnhighlight();
                        }
                    }
                }

                // Gắn highlight cho đối tượng mới
                _nearestObject = obj;
                
                if(isEnableHighlight)
                {
                    _nearestObject.TryGetComponent(out IHighlightable highlightable);
                    highlightable?.OnHighlight();
                }
            }
        }

        /// <returns></returns>
        private GameObject GetNearestObject(int hitCount)
        {
            GameObject nearestObject = null;
            float nearestDistance = float.MaxValue;

            // CHỈ duyệt từ 0 đến hitCount để tránh đọc phải dữ liệu rác của frame trước
            for (int i = 0; i < hitCount; i++)
            {
                var collider = _collidersBuffer[i];
                if (collider == null) continue;
                if (InteractionFilter != null && !InteractionFilter(collider.gameObject)) continue;

                float distance = Vector3.Distance(transform.position, collider.transform.position);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestObject = collider.gameObject;
                }
            }

            #if UNITY_EDITOR
            _debugCarrierObjectsInZone.Clear();
            for (int i = 0; i < hitCount; i++)
            {
                var collider = _collidersBuffer[i];
                if (collider == null) continue;

                _debugCarrierObjectsInZone.Add(collider.gameObject);
            }

            _nearestObjectDebug = nearestObject;
            #endif


            return nearestObject;
        }

        private bool IsValid(GameObject carrier)
        {
            if (carrier == null) return false;
            // Ép kiểu sang UnityEngine.Object để check xem component/GameObject có bị Destroy chưa
            if (carrier is UnityEngine.Object unityObj && unityObj == null) return false;
            return true;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _radius);
        }
    }
}
