using UnityEngine;

namespace PanicKitchen.Core
{
    public class FaceCamera : MonoBehaviour
    {
        [Header("Settings")]
        [Tooltip("Nếu bật, UI sẽ luôn quay thẳng mặt về phía camera.")]
        [SerializeField] private bool lookAtCamera = true;

        [Tooltip("Nếu bật, UI sẽ đảo ngược hướng (dùng nếu mặt UI bị ngược so với camera).")]
        [SerializeField] private bool invertForward = false;

        private Camera mainCamera;

        void Start()
        {
            // Tự động tìm Main Camera trong scene nếu chưa gán
            if (mainCamera == null)
            {
                if (Camera.main != null)
                {
                    mainCamera = Camera.main;
                }
            }
        }

        // Sử dụng LateUpdate để tránh hiện tượng giật hình (jitter) khi camera di chuyển
        void LateUpdate()
        {
            if (mainCamera == null) return;

            if (lookAtCamera)
            {
                // Cách 1: Xoay trục Z của UI nhìn thẳng vào camera
                if (invertForward)
                {
                    transform.LookAt(transform.position + mainCamera.transform.rotation * Vector3.back,
                                     mainCamera.transform.rotation * Vector3.down);
                }
                else
                {
                    transform.LookAt(transform.position + mainCamera.transform.rotation * Vector3.forward,
                                     mainCamera.transform.rotation * Vector3.up);
                }
            }
            else
            {
                // Cách 2: Sao chép góc xoay (Rotation) của camera
                Vector3 targetRotation = mainCamera.transform.rotation.eulerAngles;
                if (invertForward)
                {
                    targetRotation += new Vector3(0, 180, 0);
                }
                transform.rotation = Quaternion.Euler(targetRotation);
            }
        }
    }
}
