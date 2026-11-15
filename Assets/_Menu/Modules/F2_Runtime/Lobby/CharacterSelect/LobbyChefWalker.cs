using System.Collections.Generic;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    /// <summary>
    /// Cho model chef ở lobby đi bộ qua các điểm (world) tới vị trí ô của nó (localPosition x/z = 0 trong spawn point),
    /// rồi quay mặt về camera và đứng idle. Chỉ ghi x/z mỗi frame nên không đụng phần căn chân (y) của visual manager.
    /// </summary>
    public sealed class LobbyChefWalker : MonoBehaviour
    {
        private static readonly int IdleHash = Animator.StringToHash("Idle");
        private static readonly int RunHash = Animator.StringToHash("Running");

        private readonly List<Vector3> _path = new List<Vector3>();
        private int _segment;
        private float _speed;
        private Animator _animator;
        private Quaternion _finalRotation;
        private Vector3 _current;

        public bool IsWalking => enabled && _path.Count > 0;
        /// <summary>Vị trí (x/z) đang đi tới đâu — dùng để model thay thế đi tiếp từ đây.</summary>
        public Vector3 CurrentPosition => _current;
        public Quaternion FinalRotation => _finalRotation;

        /// <summary>Đi từ <paramref name="from"/> qua <paramref name="via"/> (có thể null) tới chỗ đứng (cha = spawn point).</summary>
        public void Walk(Vector3 from, Vector3? via, float speed, Quaternion finalRotation)
        {
            _path.Clear();
            _path.Add(Flat(from));
            if (via.HasValue) _path.Add(Flat(via.Value));
            Transform parent = transform.parent;
            _path.Add(Flat(parent != null ? parent.position : transform.position));
            _segment = 0;
            _speed = Mathf.Max(0.1f, speed);
            _finalRotation = finalRotation;
            _animator = GetComponentInChildren<Animator>(true);
            if (_animator != null && _animator.HasState(0, RunHash)) _animator.Play(RunHash, 0, 0f);
            SetXZ(_path[0]);
            enabled = true;
        }

        public void Stop()
        {
            _path.Clear();
            enabled = false;
        }

        private void Update()
        {
            if (_path.Count < 2) { enabled = false; return; }

            // Tự giữ vị trí hiện tại (không đọc lại transform) vì visual manager có thể căn chân lại ở frame sau.
            Vector3 pos = _current;
            Vector3 target = _path[_segment + 1];
            // Đích cuối luôn bám theo spawn point (cha) phòng khi nó bị dời.
            if (_segment + 1 == _path.Count - 1 && transform.parent != null) target = Flat(transform.parent.position);

            Vector3 next = Vector3.MoveTowards(pos, target, _speed * Time.deltaTime);
            Vector3 dir = target - pos;
            if (dir.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized), Time.deltaTime * 12f);
            SetXZ(next);

            if ((next - target).sqrMagnitude < 0.0004f)
            {
                _segment++;
                if (_segment >= _path.Count - 1) Arrive();
            }
        }

        private void Arrive()
        {
            Stop();
            if (transform.parent != null)
            {
                Vector3 local = transform.localPosition;
                transform.localPosition = new Vector3(0f, local.y, 0f);
            }
            transform.rotation = _finalRotation;
            if (_animator != null && _animator.HasState(0, IdleHash)) _animator.CrossFadeInFixedTime(IdleHash, 0.15f, 0);
        }

        private void SetXZ(Vector3 world)
        {
            _current = Flat(world);
            Vector3 p = transform.position;
            transform.position = new Vector3(world.x, p.y, world.z);
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
