using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DongChiMin.Shared
{
    public class InputReader : MonoBehaviour
    {
        public static Action<Vector2> OnGlobalClick;
        public static Action<Vector2> OnPointerDown;
        public static Action<Vector2> OnPointerUp;
        public static Action OnBackRequested;
        public static Action<Vector2> OnTap;
        public static Action<Vector2> OnDrag;

        [Header("Raycast Settings")]
        [SerializeField] private LayerMask interactableLayer;
        [SerializeField] private float maxRayDistance = 100f;
        [SerializeField] private float dragThreshold = 10f;

        private Vector2 startPosition;

        private bool isPointerDown;
        private bool hasDragged;
        private bool pointerStartedOverUI;

        private IInteractable currentInteractable;

        private void Update()
        {
            HandleBackInput();
            HandlePointerInput();
        }

        private void HandlePointerInput()
        {
            if (TryGetPointerDown(out Vector2 downPosition))
            {
                HandlePointerDown(downPosition);
            }

            if (isPointerDown && TryGetPointerPosition(out Vector2 currentPosition))
            {
                HandlePointerHeld(currentPosition);
            }

            if (isPointerDown && IsPointerUp())
            {
                Vector2 upPosition = GetPointerPosition();
                HandlePointerUp(upPosition);
            }
        }

        #region Pointer

        private void HandlePointerDown(Vector2 position)
        {
            isPointerDown = true;
            hasDragged = false;
            startPosition = position;

            // Lưu trạng thái UI ngay tại thời điểm bắt đầu click/touch.
            pointerStartedOverUI = IsPointerOverUI();

            OnPointerDown?.Invoke(position);

            // Không bắt đầu interaction với World nếu bắt đầu trên UI.
            if (pointerStartedOverUI)
                return;

            StartWorldInteraction(position);
        }

        private void HandlePointerHeld(Vector2 position)
        {
            float distance = Vector2.Distance(startPosition, position);

            if (!hasDragged && distance > dragThreshold)
            {
                hasDragged = true;
            }

            if (hasDragged)
            {
                OnDrag?.Invoke(position);
            }
        }

        private void HandlePointerUp(Vector2 position)
        {
            if (!isPointerDown)
                return;

            isPointerDown = false;

            OnPointerUp?.Invoke(position);

            float distance = Vector2.Distance(startPosition, position);

            if (!hasDragged && distance <= dragThreshold)
            {
                OnTap?.Invoke(position);
                HandleClick(position);
            }

            EndWorldInteraction();
        }

        #endregion

        #region World Interaction

        private void StartWorldInteraction(Vector2 screenPosition)
        {
            Camera mainCamera = Camera.main;

            if (mainCamera == null)
                return;

            Ray ray = mainCamera.ScreenPointToRay(screenPosition);

            if (!Physics.Raycast(
                    ray,
                    out RaycastHit hit,
                    maxRayDistance,
                    interactableLayer))
            {
                return;
            }

            IInteractable interactable =
                hit.collider.GetComponent<IInteractable>();

            if (interactable == null)
            {
                Debug.LogWarning(
                    $"InputReader: The object {hit.collider.name} does not implement IInteractable."
                );

                return;
            }

            if (!interactable.CanInteract)
                return;

            currentInteractable = interactable;
            currentInteractable.OnStartInteract();
        }

        private void EndWorldInteraction()
        {
            if (currentInteractable == null)
                return;

            currentInteractable.OnEndInteract();
            currentInteractable = null;
        }

        private void HandleClick(Vector2 screenPosition)
        {
            // Global click vẫn được gọi kể cả khi click UI.
            OnGlobalClick?.Invoke(screenPosition);

            // Nếu pointer bắt đầu trên UI thì không xử lý World.
            if (pointerStartedOverUI)
                return;

            // Interaction với World đã được xử lý ở PointerDown.
            // Không raycast lại ở đây.
        }

        #endregion

        #region Input Detection

        private bool TryGetPointerDown(out Vector2 position)
        {
            position = Vector2.zero;

            // Mobile
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);

                if (touch.phase == TouchPhase.Began)
                {
                    position = touch.position;
                    return true;
                }
            }

            // PC / Editor
            if (Input.GetMouseButtonDown(0))
            {
                position = Input.mousePosition;
                return true;
            }

            return false;
        }

        private bool TryGetPointerPosition(out Vector2 position)
        {
            position = Vector2.zero;

            // Mobile
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);

                if (touch.phase == TouchPhase.Moved ||
                    touch.phase == TouchPhase.Stationary)
                {
                    position = touch.position;
                    return true;
                }
            }

            // PC / Editor
            if (Input.GetMouseButton(0))
            {
                position = Input.mousePosition;
                return true;
            }

            return false;
        }

        private bool IsPointerUp()
        {
            // Mobile
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);

                if (touch.phase == TouchPhase.Ended ||
                    touch.phase == TouchPhase.Canceled)
                {
                    return true;
                }
            }

            // PC / Editor
            return Input.GetMouseButtonUp(0);
        }

        private Vector2 GetPointerPosition()
        {
            // Mobile
            if (Input.touchCount > 0)
            {
                return Input.GetTouch(0).position;
            }

            // PC / Editor
            return Input.mousePosition;
        }

        #endregion

        #region UI

        private bool IsPointerOverUI()
        {
            EventSystem eventSystem = EventSystem.current;

            if (eventSystem == null)
                return false;

            // Touch
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);

                return eventSystem.IsPointerOverGameObject(touch.fingerId);
            }

            // Mouse
            return eventSystem.IsPointerOverGameObject();
        }

        #endregion

        #region Back

        private void HandleBackInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                OnBackRequested?.Invoke();
            }
        }

        #endregion

        private void OnDisable()
        {
            EndWorldInteraction();

            isPointerDown = false;
            hasDragged = false;
            pointerStartedOverUI = false;
        }
    }
}