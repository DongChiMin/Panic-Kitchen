using System.Collections;
using UnityEngine;

namespace PanicKitchen.Menu.Core
{
    /// <summary>
    /// Camera của MainMenu_Scene: đứng ở <see cref="menuAnchor"/> khi ở menu, lướt sang <see cref="lobbyAnchor"/>
    /// (khu cửa sau bếp, nơi các chef xếp hàng) khi vào lobby và quay về khi rời lobby. Khi đứng yên camera trôi rất nhẹ.
    /// Điểm neo đặt trên scene; nếu không gán thì dùng vị trí ban đầu của camera làm góc menu.
    /// </summary>
    public sealed class MenuCameraController : MonoBehaviour
    {
        public static MenuCameraController Instance { get; private set; }

        [SerializeField] private Camera targetCamera;
        [SerializeField, Min(0.1f)] private float distanceFromTarget = 5f;
        [SerializeField, Min(0f)] private float moveDuration = 0.75f;
        [SerializeField] private Vector3 viewDirectionFromTarget = new Vector3(-0.2f, 0.16f, 1f);

        [Header("Menu ↔ Lobby")]
        [SerializeField] private Transform menuAnchor;
        [SerializeField] private Transform lobbyAnchor;
        [SerializeField, Min(0f)] private float anchorMoveDuration = 2.2f;
        [Tooltip("Độ nhấc lên ở giữa đường bay (đường cong Bezier).")]
        [SerializeField] private float arcHeight = 3f;
        [Tooltip("Độ lùi ra sau ở giữa đường bay, để thấy toàn cảnh khi đang xoay.")]
        [SerializeField] private float arcPullBack = 5f;
        [Tooltip("Khoảng cách từ camera tới điểm nhìn của mỗi neo (dùng để nội suy hướng nhìn).")]
        [SerializeField] private float focusDistance = 12f;

        [Header("Idle sway")]
        [SerializeField] private float swayAngle = 0.6f;   // độ
        [SerializeField] private float swayPosition = 0.05f;
        [SerializeField] private float swaySpeed = 0.25f;

        private Coroutine moveRoutine;
        private Vector3 basePosition;
        private Quaternion baseRotation;
        private float swayWeight = 1f;

        private Camera ActiveCamera => targetCamera != null ? targetCamera : Camera.main;

        private Vector3 idlePosition;
        private Quaternion idleRotation;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            if (targetCamera == null)
                targetCamera = GetComponent<Camera>();
            if (targetCamera == null)
                targetCamera = Camera.main;

            viewDirectionFromTarget = GetSafeDirection(viewDirectionFromTarget);

            if (ActiveCamera != null)
            {
                if (menuAnchor != null)
                    ActiveCamera.transform.SetPositionAndRotation(menuAnchor.position, menuAnchor.rotation);
                idlePosition = ActiveCamera.transform.position;
                idleRotation = ActiveCamera.transform.rotation;
                basePosition = idlePosition;
                baseRotation = idleRotation;
            }
        }

        private void OnEnable()
        {
            LobbyManager.EnteredLobby += HandleEnteredLobby;
            LobbyManager.ExitedLobby += HandleExitedLobby;
        }

        private void OnDisable()
        {
            LobbyManager.EnteredLobby -= HandleEnteredLobby;
            LobbyManager.ExitedLobby -= HandleExitedLobby;
        }

        private void Start()
        {
            // Quay về từ màn chơi khi phòng vẫn mở: đứng sẵn ở góc lobby.
            if (lobbyAnchor != null && LobbyManager.HasActiveLobbySession())
            {
                basePosition = lobbyAnchor.position;
                baseRotation = lobbyAnchor.rotation;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void HandleEnteredLobby()
        {
            if (lobbyAnchor != null) FlyTo(lobbyAnchor.position, lobbyAnchor.rotation);
        }

        private void HandleExitedLobby()
        {
            if (lobbyAnchor != null) FlyTo(idlePosition, idleRotation);
        }

        // Bay theo đường cong (nhấc lên + lùi ra ở giữa) và quay theo điểm nhìn trượt dần từ neo cũ sang neo mới,
        // thay vì nội suy thẳng vị trí/góc.
        private void FlyTo(Vector3 destination, Quaternion rotation)
        {
            if (ActiveCamera == null) return;
            if (moveRoutine != null) StopCoroutine(moveRoutine);
            moveRoutine = null;
            if (anchorMoveDuration <= 0f || !isActiveAndEnabled)
            {
                basePosition = destination;
                baseRotation = rotation;
                return;
            }
            moveRoutine = StartCoroutine(FlyCamera(destination, rotation, anchorMoveDuration));
        }

        private IEnumerator FlyCamera(Vector3 destination, Quaternion rotation, float duration)
        {
            Vector3 p0 = basePosition;
            Quaternion r0 = baseRotation;
            Vector3 focus0 = p0 + r0 * Vector3.forward * focusDistance;
            Vector3 focus1 = destination + rotation * Vector3.forward * focusDistance;

            Vector3 back = -((r0 * Vector3.forward) + (rotation * Vector3.forward));
            back.y = 0f;
            back = back.sqrMagnitude > 0.0001f ? back.normalized : Vector3.zero;
            Vector3 control = (p0 + destination) * 0.5f + Vector3.up * arcHeight + back * arcPullBack;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                float u = 1f - t;
                Vector3 pos = u * u * p0 + 2f * u * t * control + t * t * destination;
                // Hướng nhìn đi trước vị trí một chút => cảm giác camera "liếc" sang chỗ mới rồi mới bay tới.
                float lookT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / (duration * 0.8f)));
                Vector3 focus = Vector3.Lerp(focus0, focus1, lookT);
                basePosition = pos;
                Vector3 dir = focus - pos;
                if (dir.sqrMagnitude > 0.0001f) baseRotation = Quaternion.LookRotation(dir, Vector3.up);
                yield return null;
            }

            basePosition = destination;
            baseRotation = rotation;
            moveRoutine = null;
        }

        private void LateUpdate()
        {
            if (ActiveCamera == null) return;
            // Trôi nhẹ quanh tư thế gốc; tắt dần khi đang lướt để không giật.
            swayWeight = Mathf.MoveTowards(swayWeight, moveRoutine == null ? 1f : 0f, Time.unscaledDeltaTime * 2f);
            float t = Time.unscaledTime * swaySpeed * Mathf.PI * 2f;
            Quaternion sway = Quaternion.Euler(Mathf.Sin(t * 0.7f) * swayAngle * swayWeight, Mathf.Sin(t) * swayAngle * swayWeight, 0f);
            Vector3 offset = baseRotation * new Vector3(Mathf.Sin(t * 0.5f), Mathf.Sin(t * 0.8f) * 0.5f, 0f) * (swayPosition * swayWeight);
            ActiveCamera.transform.SetPositionAndRotation(basePosition + offset, baseRotation * sway);
        }

        public void ResetToDefault()
        {
            MoveTo(idlePosition, idleRotation, moveDuration);
        }

        public void FocusOnTarget(Transform target)
        {
            if (target == null || ActiveCamera == null) return;

            Vector3 destination = target.position + viewDirectionFromTarget * distanceFromTarget;
            Quaternion rotation = Quaternion.LookRotation(target.position - destination, Vector3.up);
            MoveTo(destination, rotation, moveDuration);
        }

        public void SetViewDirection(Vector3 directionFromTarget)
        {
            if (directionFromTarget.sqrMagnitude > 0.001f)
                viewDirectionFromTarget = directionFromTarget.normalized;
        }

        private static Vector3 GetSafeDirection(Vector3 direction)
        {
            return direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.forward;
        }

        public void FocusOnPosition(Vector3 targetPosition)
        {
            GameObject temporaryTarget = new GameObject("CameraTarget_Temporary");
            temporaryTarget.transform.position = targetPosition;
            FocusOnTarget(temporaryTarget.transform);
            Destroy(temporaryTarget);
        }

        private void MoveTo(Vector3 destination, Quaternion rotation, float duration)
        {
            if (ActiveCamera == null) return;
            if (moveRoutine != null) StopCoroutine(moveRoutine);
            moveRoutine = null;

            if (duration <= 0f || !isActiveAndEnabled)
            {
                basePosition = destination;
                baseRotation = rotation;
                return;
            }
            moveRoutine = StartCoroutine(MoveCamera(destination, rotation, duration));
        }

        private IEnumerator MoveCamera(Vector3 destination, Quaternion rotation, float duration)
        {
            Vector3 startPosition = basePosition;
            Quaternion startRotation = baseRotation;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                basePosition = Vector3.LerpUnclamped(startPosition, destination, t);
                baseRotation = Quaternion.SlerpUnclamped(startRotation, rotation, t);
                yield return null;
            }

            basePosition = destination;
            baseRotation = rotation;
            moveRoutine = null;
        }
    }
}
