using PanicKitchen.Feel;
using PanicKitchen.Network.Gameplay;
using UnityEngine;

namespace PanicKitchen.Gameplay.Feel
{
    /// <summary>
    /// Nước quanh bồn rửa: tia nước bắn ra khi đang rửa và vũng nước trên sàn loang dần khi rửa, khô dần khi ngừng.
    /// Nghe <see cref="GameFeelEvents"/> của đúng bồn này (sourceId = InstanceID của <see cref="SinkNetworkAdapter"/>).
    /// Hạt, sprite vũng nước dựng sẵn trên prefab. Chỉ trình diễn, chạy cục bộ.
    /// </summary>
    public class SinkWaterFx : MonoBehaviour
    {
        [SerializeField] private SinkNetworkAdapter _sink;
        [SerializeField] private ParticleSystem _splash;
        [SerializeField] private SpriteRenderer _puddle;
        [SerializeField] private float _fillSeconds = 2.5f;
        [SerializeField] private float _dryingSeconds = 30f;
        [SerializeField, Range(0f, 1f)] private float _maxAlpha = 0.6f;
        [SerializeField] private Vector2 _scaleRange = new Vector2(0.55f, 1f);

        private float _wet;
        private bool _washing;
        private Vector3 _puddleBaseScale = Vector3.one;

        private void Awake()
        {
            if (_sink == null)
            {
                // Adapter nằm ở child "Sink" của station, nên tìm từ NetworkObject gốc xuống.
                var networkObject = GetComponentInParent<Unity.Netcode.NetworkObject>();
                Transform scope = networkObject != null ? networkObject.transform : transform.root;
                _sink = scope.GetComponentInChildren<SinkNetworkAdapter>(true);
            }
            if (_puddle != null) _puddleBaseScale = _puddle.transform.localScale;
            ApplyPuddle();
        }

        private void OnEnable() => GameFeelEvents.Raised += HandleRaised;

        private void OnDisable()
        {
            GameFeelEvents.Raised -= HandleRaised;
            _washing = false;
            _wet = 0f;
            if (_splash != null) _splash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ApplyPuddle();
        }

        private void HandleRaised(FeelEvent feelEvent, Vector3 position, int sourceId)
        {
            if (_sink == null || sourceId != _sink.GetInstanceID()) return;

            switch (feelEvent)
            {
                case FeelEvent.WashStart:
                    _washing = true;
                    if (_splash != null) _splash.Play();
                    break;
                case FeelEvent.WashStop:
                    _washing = false;
                    if (_splash != null) _splash.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    break;
                case FeelEvent.PlateWashed:
                    if (_splash != null) _splash.Emit(14);
                    _wet = Mathf.Min(1f, _wet + 0.2f);
                    break;
            }
        }

        private void Update()
        {
            float target = _washing ? 1f : 0f;
            float rate = _washing ? 1f / Mathf.Max(0.1f, _fillSeconds) : 1f / Mathf.Max(1f, _dryingSeconds);
            _wet = Mathf.MoveTowards(_wet, target, rate * Time.deltaTime);
            ApplyPuddle();
        }

        private void ApplyPuddle()
        {
            if (_puddle == null) return;
            Color c = _puddle.color;
            c.a = _wet * _maxAlpha;
            _puddle.color = c;
            _puddle.transform.localScale = _puddleBaseScale * Mathf.Lerp(_scaleRange.x, _scaleRange.y, _wet);
            _puddle.enabled = _wet > 0.01f;
        }
    }
}
