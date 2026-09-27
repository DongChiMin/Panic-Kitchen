using System.Collections;
using UnityEngine;

namespace PanicKitchen.UI
{
    public sealed class MenuCameraController : MonoBehaviour
    {
        public static MenuCameraController Instance { get; private set; }

        [SerializeField] private Camera targetCamera;
        [SerializeField, Min(0.1f)] private float distanceFromTarget = 5f;
        [SerializeField, Min(0f)] private float moveDuration = 0.75f;
        [SerializeField] private Vector3 viewDirectionFromTarget = new Vector3(-0.2f, 0.16f, 1f);

        private Coroutine moveRoutine;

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
                idlePosition = new Vector3(4.26f, 2.404f, -5.389f);
                idleRotation = ActiveCamera.transform.rotation;
                ActiveCamera.transform.SetPositionAndRotation(idlePosition, idleRotation);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ResetToDefault()
        {
            if (ActiveCamera == null) return;

            if (moveRoutine != null) StopCoroutine(moveRoutine);

            if (moveDuration <= 0f)
                ActiveCamera.transform.SetPositionAndRotation(idlePosition, idleRotation);
            else
                moveRoutine = StartCoroutine(MoveCamera(idlePosition, idleRotation));
        }

        public void FocusOnTarget(Transform target)
        {
            if (target == null || ActiveCamera == null) return;

            Vector3 destination = target.position + viewDirectionFromTarget * distanceFromTarget;
            Quaternion rotation = Quaternion.LookRotation(target.position - destination, Vector3.up);

            if (moveRoutine != null)
                StopCoroutine(moveRoutine);

            if (moveDuration <= 0f)
                ActiveCamera.transform.SetPositionAndRotation(destination, rotation);
            else
                moveRoutine = StartCoroutine(MoveCamera(destination, rotation));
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

        private IEnumerator MoveCamera(Vector3 destination, Quaternion rotation)
        {
            Transform cameraTransform = ActiveCamera.transform;
            Vector3 startPosition = cameraTransform.position;
            Quaternion startRotation = cameraTransform.rotation;
            float elapsed = 0f;

            while (elapsed < moveDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / moveDuration);
                cameraTransform.SetPositionAndRotation(
                    Vector3.LerpUnclamped(startPosition, destination, t),
                    Quaternion.SlerpUnclamped(startRotation, rotation, t));
                yield return null;
            }

            cameraTransform.SetPositionAndRotation(destination, rotation);
            moveRoutine = null;
        }
    }
}
