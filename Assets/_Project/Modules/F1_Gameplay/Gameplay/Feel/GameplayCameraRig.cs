using PanicKitchen.Network.Gameplay;
using UnityEngine;

namespace PanicKitchen.Gameplay.Feel
{
    /// <summary>
    /// Rig camera gameplay: góc nhìn cao + chuyển động "idle" tự nhiên (lắc nhẹ như đang thở) và hơi
    /// nghiêng theo trọng tâm người chơi. Rig là CHA của camera; camera con giữ local = 0 nên các hiệu ứng
    /// rung (GameFeelDirector.ShakeCamera) trên camera không đụng với chuyển động của rig.
    /// Chỉ trình diễn — dùng thời gian scaled nên idle (và bám theo người chơi) đứng yên khi pause (timeScale = 0).
    /// </summary>
    public class GameplayCameraRig : MonoBehaviour
    {
        [Header("Góc nhìn")]
        [SerializeField] private Vector3 _basePosition = new Vector3(0f, 15.5f, -9.2f);
        [SerializeField] private Vector3 _baseEuler = new Vector3(58f, 0f, 0f);
        [SerializeField] private float _fieldOfView = 45f;

        [Header("Idle")]
        [Tooltip("Biên độ trôi vị trí (đơn vị).")]
        [SerializeField] private Vector3 _swayPosition = new Vector3(0.12f, 0.06f, 0.08f);
        [Tooltip("Biên độ nghiêng (độ) quanh các trục pitch/yaw/roll.")]
        [SerializeField] private Vector3 _swayRotation = new Vector3(0.12f, 0.18f, 0.08f);
        [SerializeField] private float _swaySpeed = 0.15f;

        [Header("Theo người chơi")]
        [Tooltip("0 = đứng yên, 1 = bám sát trọng tâm. Giữ nhỏ để map vẫn nằm trọn trong khung.")]
        [SerializeField, Range(0f, 0.5f)] private float _followStrength = 0.08f;
        [SerializeField] private float _followSmoothTime = 0.6f;
        [SerializeField] private float _maxFollowOffset = 1.6f;

        private Camera _camera;
        private Vector3 _followOffset;
        private Vector3 _followVelocity;
        private float _seed;
        private float _phase;
        private float _refreshTimer;
        private PlayerInputNetworkAdapter[] _players = new PlayerInputNetworkAdapter[0];

        private void Awake()
        {
            _camera = GetComponentInChildren<Camera>();
            _seed = Random.value * 100f;
            ApplyBase();
        }

        private void ApplyBase()
        {
            transform.SetPositionAndRotation(_basePosition, Quaternion.Euler(_baseEuler));
            if (_camera != null)
            {
                _camera.fieldOfView = _fieldOfView;
                _camera.transform.localPosition = Vector3.zero;
                _camera.transform.localRotation = Quaternion.identity;
            }
        }

        private void LateUpdate()
        {
            // Pha tích luỹ theo deltaTime: timeScale = 0 (pause) thì đứng yên đúng tại chỗ, resume không bị nhảy.
            _phase += Time.deltaTime * _swaySpeed;
            float t = _phase + _seed;

            Vector3 sway = new Vector3(
                (Mathf.PerlinNoise(t, 0.0f) - 0.5f) * 2f * _swayPosition.x,
                (Mathf.PerlinNoise(0.0f, t) - 0.5f) * 2f * _swayPosition.y,
                (Mathf.PerlinNoise(t, t) - 0.5f) * 2f * _swayPosition.z);

            Vector3 swayEuler = new Vector3(
                (Mathf.PerlinNoise(t + 11.3f, 3.1f) - 0.5f) * 2f * _swayRotation.x,
                (Mathf.PerlinNoise(5.7f, t + 7.9f) - 0.5f) * 2f * _swayRotation.y,
                (Mathf.PerlinNoise(t + 2.2f, t + 9.4f) - 0.5f) * 2f * _swayRotation.z);

            Vector3 followTarget = ComputeFollowTarget();
            _followOffset = Vector3.SmoothDamp(_followOffset, followTarget, ref _followVelocity, _followSmoothTime, Mathf.Infinity, Time.deltaTime);

            transform.SetPositionAndRotation(
                _basePosition + sway + _followOffset,
                Quaternion.Euler(_baseEuler + swayEuler));
        }

        private Vector3 ComputeFollowTarget()
        {
            if (_followStrength <= 0f) return Vector3.zero;

            _refreshTimer -= Time.deltaTime;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = 1f;
                _players = FindObjectsByType<PlayerInputNetworkAdapter>(FindObjectsSortMode.None);
            }

            Vector3 sum = Vector3.zero;
            int count = 0;
            foreach (PlayerInputNetworkAdapter player in _players)
            {
                if (player == null || !player.IsSpawned) continue;
                sum += player.transform.position;
                count++;
            }
            if (count == 0) return Vector3.zero;

            Vector3 centroid = sum / count;
            Vector3 offset = new Vector3(centroid.x, 0f, centroid.z - 0.5f) * _followStrength;
            return Vector3.ClampMagnitude(offset, _maxFollowOffset);
        }
    }
}
