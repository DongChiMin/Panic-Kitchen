using UnityEngine;

namespace DongChiMin.Shared
{
    public class RaycastTouch : MonoBehaviour
    {
        [SerializeField] private LayerMask layerMask; // Layer mask để lọc các đối tượng có thể chạm vào

        private IInteractable currentInteractable; // Lưu giữ đối tượng đang tương tác hiện tại

        void Update()
        {
            // 1. Kiểm tra khi bắt đầu chạm màn hình hoặc bấm chuột trái
            if (IsInputBegan(out Vector2 inputPosition))
            {
                Ray ray = Camera.main.ScreenPointToRay(inputPosition);
                RaycastHit hit;

                if (Physics.Raycast(ray, out hit, Mathf.Infinity, layerMask))
                {
                    IInteractable interactable = hit.collider.GetComponent<IInteractable>();
                    if (interactable != null)
                    {
                        if (interactable.CanInteract)
                        {
                            currentInteractable = interactable;
                            currentInteractable.OnStartInteract();
                        }
                    }
                    else
                    {
                        Debug.LogWarning($"RaycastTouch: The object {hit.collider.name} does not implement IInteractable.");
                    }
                }
            }

            // 2. Kiểm tra khi nhả tay hoặc nhả chuột trái
            if (currentInteractable != null && IsInputEnded())
            {
                currentInteractable.OnEndInteract();
                currentInteractable = null; // Reset lại sau khi kết thúc
            }
        }

        // Hàm hỗ trợ kiểm tra bắt đầu bấm (cả Touch và Mouse)
        private bool IsInputBegan(out Vector2 position)
        {
            position = Vector2.zero;

            // Xử lý cho mobile touch
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began)
                {
                    position = touch.position;
                    return true;
                }
            }
            // Xử lý cho chuột trên Editor/PC
            else if (Input.GetMouseButtonDown(0))
            {
                position = Input.mousePosition;
                return true;
            }

            return false;
        }

        // Hàm hỗ trợ kiểm tra nhả bấm (cả Touch và Mouse)
        private bool IsInputEnded()
        {
            // Xử lý cho mobile touch
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    return true;
                }
            }
            // Xử lý cho chuột trên Editor/PC
            else if (Input.GetMouseButtonUp(0))
            {
                return true;
            }

            return false;
        }
    }
}