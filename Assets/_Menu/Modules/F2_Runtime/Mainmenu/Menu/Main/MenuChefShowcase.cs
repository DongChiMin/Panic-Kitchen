using System.Collections;
using System.Collections.Generic;
using PanicKitchen.Feel;
using PanicKitchen.Menu.Data;
using UnityEngine;

namespace PanicKitchen.Menu.Runtime
{
    /// <summary>
    /// Chef đứng sau đảo bếp ở menu chính: hiện nhân vật người chơi đã chọn, đứng idle và thỉnh thoảng chặt
    /// (hoặc chặt/rửa/ném nếu tắt <see cref="chopOnly"/>). Script đặt dưới View của menu nên ẩn/hiện theo menu,
    /// còn model đứng ở <see cref="spot"/> — object ở gốc scene (KHÔNG nằm dưới canvas Overlay, vì vị trí world của canvas
    /// đổi theo độ phân giải). Vừa rời lobby thì chef đi bộ từ ô lobby về chỗ này.
    /// </summary>
    public sealed class MenuChefShowcase : MonoBehaviour
    {
        [SerializeField] private CharacterDatabaseSO characterDatabase;
        [SerializeField] private Transform spot;
        [SerializeField] private float modelScale = 1f;
        [SerializeField] private Vector2 actionInterval = new Vector2(5f, 9f);
        [SerializeField] private float actionDuration = 1.6f;
        [Tooltip("Chỉ thỉnh thoảng chặt (đứng sau thớt ở đảo bếp); tắt thì chọn ngẫu nhiên chặt/rửa/ném.")]
        [SerializeField] private bool chopOnly = true;
        [SerializeField] private float returnWalkSpeed = 6f;
        [Tooltip("Chef hiện khi một trong các object này đang bật (nội dung menu chính, panel Join...). Trống thì hiện theo chính object chứa script.")]
        [SerializeField] private GameObject[] showWhileActive;

        [Header("Chặt trúng thớt")]
        [Tooltip("Thớt: đồ vật trên bàn (ChopReactiveProp) nảy theo khoảng cách tới điểm này.")]
        [SerializeField] private Transform chopTarget;
        [Tooltip("Mốc dao chạm thớt trong một vòng animation Chopping (0..1).")]
        [SerializeField, Range(0f, 1f)] private float chopHitFraction = 0.5f;
        [SerializeField] private GameObject chopVfxPrefab;
        [SerializeField] private float chopVfxScale = 1.2f;
        [Tooltip("Hệ số âm lượng tiếng dao ở menu (nhân với volume của cue Chop trong GameFeelConfig).")]
        [SerializeField, Range(0f, 1f)] private float chopSoundScale = 0.12f;
        private int _lastChopCycle = -1;

        private static readonly int IdleHash = Animator.StringToHash("Idle");
        private static readonly int ChopHash = Animator.StringToHash("Chopping");
        private static readonly int WashHash = Animator.StringToHash("Washing");
        private static readonly int ThrowHash = Animator.StringToHash("Throw");

        private readonly Dictionary<int, GameObject> _models = new Dictionary<int, GameObject>();
        private GameObject _model;
        private Animator _animator;
        private int _shownIndex = -1;
        private float _nextActionTime;
        private Coroutine _actionRoutine;

        private Transform Root => spot != null ? spot : transform;

        private bool _shown;

        private bool ShouldShow()
        {
            if (showWhileActive == null || showWhileActive.Length == 0) return true;
            foreach (var go in showWhileActive)
                if (go != null && go.activeInHierarchy) return true;
            return false;
        }

        private void OnEnable()
        {
            if (ShouldShow()) ShowChef();
        }

        private void OnDisable()
        {
            if (_shown) HideChef();
        }

        private void ShowChef()
        {
            _shown = true;
            if (spot != null) spot.gameObject.SetActive(true);
            _shownIndex = -1;
            RefreshModel();
            ScheduleNextAction();
            // Vừa rời lobby: đi bộ từ chỗ đứng trong lobby về bàn thay vì hiện ra đột ngột.
            if (_model != null && LobbyCharacterVisualManager.TryConsumeReturnPosition(out Vector3 from))
            {
                var walker = _model.GetComponent<LobbyChefWalker>();
                if (walker == null) walker = _model.AddComponent<LobbyChefWalker>();
                walker.Walk(from, null, returnWalkSpeed, Root.rotation);
                Debug.Log($"[MenuChefShowcase] Chef đi từ lobby {from} về bàn {Root.position}.");
            }
        }

        private bool IsWalking
        {
            get
            {
                var walker = _model != null ? _model.GetComponent<LobbyChefWalker>() : null;
                return walker != null && walker.IsWalking;
            }
        }

        private static Vector3? _lastHiddenPosition;

        /// <summary>Chỗ chef ở menu đứng lúc vừa ẩn (vd. đang đi về bàn dở) — chef trong lobby bắt đầu đi từ đây để không nhảy vị trí.</summary>
        public static bool TryGetLastHiddenPosition(out Vector3 position)
        {
            position = _lastHiddenPosition ?? Vector3.zero;
            return _lastHiddenPosition.HasValue;
        }

        private void HideChef()
        {
            _shown = false;
            if (_model != null && _model.activeInHierarchy) _lastHiddenPosition = _model.transform.position;
            var hidingWalker = _model != null ? _model.GetComponent<LobbyChefWalker>() : null;
            if (hidingWalker != null) hidingWalker.Stop(); // lần hiện sau đứng lại ở bàn
            if (_actionRoutine != null) StopCoroutine(_actionRoutine);
            _actionRoutine = null;
            if (_model != null) _model.transform.localPosition = Vector3.zero;
            if (spot != null) spot.gameObject.SetActive(false);
        }

        private void Update()
        {
            // Script nằm ngoài các panel: tự hiện/ẩn chef theo panel đang mở (menu chính, Join...).
            bool show = ShouldShow();
            if (show != _shown) { if (show) ShowChef(); else HideChef(); }
            if (!_shown) return;
            // Đăng nhập/đổi nhân vật trong lúc menu đang mở thì đổi model theo.
            if (DongChiMin.Shared.CharacterSessionData.LocalCharacterIndex != _shownIndex) RefreshModel();
            if (_model == null) return;
            if (IsWalking) { ScheduleNextAction(); return; }

            KeepIdleLooping();
            TrackChopHits();

            if (Time.time >= _nextActionTime && _actionRoutine == null)
            {
                int pick = chopOnly ? 0 : Random.Range(0, 3);
                int state = pick == 0 ? ChopHash : pick == 1 ? WashHash : ThrowHash;
                _actionRoutine = StartCoroutine(PlayAction(state, state == ThrowHash ? 0.6f : actionDuration));
                ScheduleNextAction();
            }
        }

        private IEnumerator PlayAction(int stateHash, float duration)
        {
            if (_animator != null && _animator.HasState(0, stateHash))
            {
                SetHeldItems(stateHash);
                _animator.CrossFadeInFixedTime(stateHash, 0.15f, 0);
                yield return new WaitForSeconds(duration);
                SetHeldItems(IdleHash);
                _animator.CrossFadeInFixedTime(IdleHash, 0.2f, 0);
            }
            _actionRoutine = null;
        }

        // Idle: tay mở, không cầm gì. Chặt: dao + tay nắm; rửa: đĩa + tay nắm; ném: tay mở.
        private void SetHeldItems(int stateHash)
        {
            bool grip = stateHash == ChopHash || stateHash == WashHash;
            foreach (var r in _model.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name;
                if (n.StartsWith("Hand_Grip_")) r.gameObject.SetActive(grip);
                else if (n.StartsWith("Hand_Open_")) r.gameObject.SetActive(!grip);
                else if (n == "Cleaver") r.gameObject.SetActive(stateHash == ChopHash);
                else if (n == "m_Plate_wash") r.gameObject.SetActive(stateHash == WashHash);
                else if (n == "Knife" || n == "Hatchet") r.gameObject.SetActive(false);
            }
        }

        // Mỗi vòng animation Chopping đi qua mốc dao chạm thớt → báo một lần (không gắn Animation Event vì clip dùng chung với gameplay).
        private void TrackChopHits()
        {
            if (_animator == null || chopTarget == null) return;
            AnimatorStateInfo state = _animator.GetCurrentAnimatorStateInfo(0);
            if (state.shortNameHash != ChopHash || _animator.IsInTransition(0)) { _lastChopCycle = -1; return; }
            int cycle = Mathf.FloorToInt(state.normalizedTime - chopHitFraction);
            if (cycle <= _lastChopCycle) return;
            _lastChopCycle = cycle;
            if (cycle < 0) return;

            PanicKitchen.Menu.Presentation.ChopImpactEvents.Raise(chopTarget.position);
            PlayChopSound();
            if (chopVfxPrefab != null)
            {
                var vfx = Instantiate(chopVfxPrefab, chopTarget.position + Vector3.up * 0.25f, Quaternion.identity);
                vfx.transform.localScale = Vector3.one * chopVfxScale;
                foreach (var ps in vfx.GetComponentsInChildren<ParticleSystem>())
                {
                    var main = ps.main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    main.startDelay = 0f;
                }
                Destroy(vfx, 2f);
            }
        }

        // Tiếng dao: dùng đúng cue Chop (ChopHit) của GameFeelConfig như trong gameplay. Phát cùng lúc với rung đồ vật/VFX
        // ở mốc chopHitFraction (dao chạm thớt). GameFeelDirector chỉ chạy ở scene Gameplay nên menu tự phát bằng AudioSource riêng.
        private GameFeelConfigSO _feelConfig;
        private FeelCue _chopCue;
        private bool _chopCueLoaded;
        private AudioSource _sfx;

        private void PlayChopSound()
        {
            if (!_chopCueLoaded)
            {
                _chopCueLoaded = true;
                _feelConfig = Resources.Load<GameFeelConfigSO>("GameFeelConfig");
                if (_feelConfig != null)
                    _chopCue = _feelConfig.cues.Find(c => c.trigger == FeelEvent.ChopHit && c.clips != null && c.clips.Length > 0);
            }
            if (_chopCue == null) return;

            if (_sfx == null)
            {
                _sfx = gameObject.AddComponent<AudioSource>();
                _sfx.playOnAwake = false;
                _sfx.spatialBlend = 0f;
                _sfx.outputAudioMixerGroup = _feelConfig.sfxGroup;
            }

            AudioClip clip = _chopCue.clips[Random.Range(0, _chopCue.clips.Length)];
            float master = GameFeelEvents.SfxVolumeProvider != null ? GameFeelEvents.SfxVolumeProvider() : 1f;
            _sfx.pitch = Random.Range(_chopCue.pitchRange.x, _chopCue.pitchRange.y);
            _sfx.PlayOneShot(clip, Mathf.Clamp01(_chopCue.volume * chopSoundScale * master));
        }

        private void KeepIdleLooping()
        {
            if (_animator == null || _actionRoutine != null || _animator.IsInTransition(0)) return;
            AnimatorStateInfo state = _animator.GetCurrentAnimatorStateInfo(0);
            if (state.shortNameHash == IdleHash && state.normalizedTime >= 1f) _animator.Play(IdleHash, 0, 0f);
        }

        private void ScheduleNextAction()
        {
            _nextActionTime = Time.time + Random.Range(actionInterval.x, actionInterval.y);
        }

        private void RefreshModel()
        {
            int index = DongChiMin.Shared.CharacterSessionData.LocalCharacterIndex;
            _shownIndex = index;
            if (characterDatabase == null || characterDatabase.CharacterCount == 0) return;
            index = characterDatabase.ClampIndex(index);

            PlayerData data = characterDatabase.GetCharacter(index);
            if (data == null || data.ModelPrefab == null) return;

            if (_actionRoutine != null) { StopCoroutine(_actionRoutine); _actionRoutine = null; }
            if (_model != null) _model.SetActive(false);

            if (!_models.TryGetValue(index, out GameObject model) || model == null)
            {
                model = Instantiate(data.ModelPrefab, Root);
                model.name = data.ModelPrefab.name;
                foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
                    if (data.CharacterMaterial != null && !r.name.StartsWith("Hand_")) r.sharedMaterial = data.CharacterMaterial;
                }
                _models[index] = model;
            }

            _model = model;
            _model.transform.localPosition = Vector3.zero;
            _model.transform.localRotation = Quaternion.identity;
            _model.transform.localScale = Vector3.one * modelScale;
            _model.SetActive(true);

            _animator = _model.GetComponentInChildren<Animator>(true);
            SetHeldItems(IdleHash);
            if (_animator != null)
            {
                _animator.enabled = true;
                _animator.SetFloat("Speed", 0f);
                _animator.SetBool("IsCarrying", false);
                _animator.SetBool("IsInteracting", false);
                if (_animator.HasState(0, IdleHash)) _animator.Play(IdleHash, 0, 0f);
            }
        }
    }
}
