using PanicKitchen.Core;
using TMPro;
using UnityEngine;

namespace PanicKitchen.Player
{
    public class PlayerSkin : MonoBehaviour
    {
        [SerializeField] private Renderer _renderer;
        [Tooltip("Các model visual con của Player, thứ tự khớp CharacterDatabase (index = CharacterIndex)")]
        [SerializeField] private GameObject[] _characterVisuals;
        [SerializeField] private Material[] _characterMaterials;
        [SerializeField] private float _characterDisplayHeight = 2.2f;
        [SerializeField] private TMP_Text _playerNameLabel;
        [Tooltip("Tạm ẩn tên trên đầu nhân vật: tắt để ẩn.")]
        [SerializeField] private bool _showPlayerName = false;

        private const string HandPrefix = "Hand_";
        private const string OpenHandPrefix = "Hand_Open_";
        private const string GripHandPrefix = "Hand_Grip_";

        private GameObject _indicator;
        private bool _indicatorShown = true;
        private bool _indicatorEmphasized;
        private Color _indicatorColor = Color.white;
        private bool _visible = true;
        private GameObject _activeVisual;
        private Animator _activeAnimator;
        /// <summary>AudioTrigger nhúng trong clip chef ("Chop", "WashingSplash"…) — chạy ở mọi máy theo animation đang phát.</summary>
        public event System.Action<string> AudioTriggered;
        private Renderer[] _openHands = System.Array.Empty<Renderer>();
        private Renderer[] _gripHands = System.Array.Empty<Renderer>();

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsCarryingHash = Animator.StringToHash("IsCarrying");
        private static readonly int IsInteractingHash = Animator.StringToHash("IsInteracting");
        private static readonly int IdleStateHash = Animator.StringToHash("Idle");
        private static readonly int RunningStateHash = Animator.StringToHash("Running");
        private static readonly int CarryingIdleStateHash = Animator.StringToHash("Carrying Idle");
        private static readonly int CarryingRunStateHash = Animator.StringToHash("Carrying Run");
        // Tên mesh tool trong visual (xem Overcooked CHR_Chef_01): bật theo hành động tương ứng
        private static readonly string[] ChopToolNames = { "Knife" };
        // Mesh dụng cụ có sẵn trong visual nhưng không dùng: luôn ẩn (PrepareVisual bật mọi renderer nên phải tắt lại).
        private static readonly string[] UnusedToolNames = { "Cleaver", "Hatchet" };
        private static readonly string[] WashToolNames = { "m_Plate_wash" };
        private static readonly int ChoppingStateHash = Animator.StringToHash("Chopping");
        private static readonly int WashingStateHash = Animator.StringToHash("Washing");
        private static readonly int ThrowStateHash = Animator.StringToHash("Throw");
        private const float ThrowDuration = 0.42f;   // độ dài clip New_Chef@Throw
        private float _throwEndTime;
        [Header("Dash VFX")]
        [SerializeField] private ParticleSystem _dashParticles;
        [SerializeField] private int _dashBurstCount = 12;
        private float _movementSpeed;
        private bool _isDashing;
        private bool _isCarrying;
        private bool _isInteracting;
        private PlayerInteractionType _interactionType;
        private int _currentAnimationState;

        private void Update()
        {
            if (_currentAnimationState == ThrowStateHash && Time.time >= _throwEndTime)
            {
                _currentAnimationState = 0;
                ApplyAnimationState();
            }

            RepeatIdleIfFinished();
        }

        private void RepeatIdleIfFinished()
        {
            if (_activeAnimator == null || _activeAnimator.IsInTransition(0)) return;
            if (_currentAnimationState != IdleStateHash && _currentAnimationState != CarryingIdleStateHash) return;

            AnimatorStateInfo state = _activeAnimator.GetCurrentAnimatorStateInfo(0);
            if (state.normalizedTime >= 1f)
                _activeAnimator.Play(_currentAnimationState, 0, 0f);
        }

        private void Awake()
        {
            // Keep the player visible while waiting for the first network value.
            SetCharacter(0);
        }

        public void ShowPlayerName(string displayName, bool isLocal)
        {
            if (_playerNameLabel == null) return;
            if (!_showPlayerName) { HidePlayerName(); return; }

            _playerNameLabel.text = displayName;
            _playerNameLabel.color = isLocal ? new Color(0.8f, 0.3f, 0.08f) : new Color(0.36f, 0.22f, 0.11f);
            RectTransform card = (RectTransform)_playerNameLabel.transform.parent;
            float width = Mathf.Clamp(_playerNameLabel.GetPreferredValues(displayName).x + 36f, 100f, 320f);
            card.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            card.gameObject.SetActive(true);
        }

        public void HidePlayerName()
        {
            if (_playerNameLabel != null) _playerNameLabel.transform.parent.gameObject.SetActive(false);
        }

        public void SetColor(Color color)
        {
            // Player identity is shown by the indicator ring, not by tinting the character.
        }

        public void SetCharacter(int characterIndex)
        {
            if (_characterVisuals == null || _characterVisuals.Length == 0)
            {
                return;
            }

            int index = ((characterIndex % _characterVisuals.Length) + _characterVisuals.Length) % _characterVisuals.Length;

            for (int i = 0; i < _characterVisuals.Length; i++)
            {
                if (_characterVisuals[i] != null)
                {
                    _characterVisuals[i].SetActive(i == index);
                    if (i == index)
                    {
                        _activeVisual = _characterVisuals[i];
                        Material characterMaterial = _characterMaterials != null && index < _characterMaterials.Length
                            ? _characterMaterials[index]
                            : null;
                        PrepareVisual(_activeVisual, characterMaterial);
                        CacheHands(_activeVisual);
                        ApplyHandVisibility();
                        _activeAnimator = _activeVisual.GetComponentInChildren<Animator>(true);
                        if (_activeAnimator != null)
                        {
                            _activeAnimator.enabled = true;
                            _activeAnimator.Rebind();
                            _activeAnimator.Update(0f);
                            _currentAnimationState = 0;
                            EnsureEventReceiver(_activeAnimator);
                        }
                        _characterVisuals[i].transform.localPosition = Vector3.zero;
                        SetWorldHeight(_characterVisuals[i].transform, _characterDisplayHeight);
                        // Không căn chân theo bounds nữa: bounds gồm cả mesh dụng cụ ẩn (m_Plate_wash thấp -0.59) làm nhân vật bị nâng ~0.6.
                        // Chân model nằm sẵn ở gốc visual nên localPosition = 0 là chạm sàn.
                        ApplyAnimationState();
                    }
                }

            }

            // Ẩn mesh capsule placeholder khi đã kích hoạt visual model
            if (_renderer != null && _characterVisuals[index] != null)
            {
                _renderer.enabled = false;
            }
        }

        private readonly System.Collections.Generic.HashSet<PlayerAnimationEventReceiver> _hookedReceivers = new System.Collections.Generic.HashSet<PlayerAnimationEventReceiver>();

        // Animation event của clip cần receiver cùng GameObject với Animator (prefab thường đã gắn sẵn; thiếu thì thêm).
        // Mỗi receiver chỉ đăng ký một lần dù SetCharacter được gọi lại nhiều lần.
        private void EnsureEventReceiver(Animator animator)
        {
            if (!animator.TryGetComponent(out PlayerAnimationEventReceiver receiver))
                receiver = animator.gameObject.AddComponent<PlayerAnimationEventReceiver>();
            if (_hookedReceivers.Add(receiver))
                receiver.OnAudioTrigger += name => AudioTriggered?.Invoke(name);
        }

        public void SetVisible(bool visible)
        {
            if (_characterVisuals != null)
            {
                foreach (GameObject visual in _characterVisuals)
                {
                    if (visual != null)
                    {
                        visual.SetActive(visible && visual == _activeVisual);
                    }
                }
            }

            if (_renderer != null)
            {
                _renderer.enabled = false;
            }

            _visible = visible;
            if (_indicator != null)
            {
                _indicator.SetActive(visible && _indicatorShown);
            }

            if (visible && _activeAnimator != null)
            {
                _activeAnimator.enabled = true;
                _activeAnimator.Rebind();
                _activeAnimator.Update(0f);
                _currentAnimationState = 0;
                ApplyAnimationState();
            }
        }

        private void UpdateToolVisibility()
        {
            if (_activeVisual == null) return;

            bool showChopTools = _isInteracting && _interactionType == PlayerInteractionType.Chop;
            SetToolsActive(ChopToolNames, showChopTools);
            SetToolsActive(UnusedToolNames, false);
            // Khi rửa chỉ cần animation, không hiện mesh đĩa trên người chơi
            SetToolsActive(WashToolNames, false);
        }

        private void SetToolsActive(string[] toolNames, bool active)
        {
            foreach (SkinnedMeshRenderer toolRenderer in _activeVisual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (System.Array.IndexOf(toolNames, toolRenderer.gameObject.name) >= 0)
                {
                    toolRenderer.gameObject.SetActive(active);
                }
            }
        }

        private static void PrepareVisual(GameObject visual, Material characterMaterial)
        {
            visual.SetActive(true);
            foreach (Transform child in visual.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = 0;
            }

            foreach (Renderer visualRenderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                // Hand meshes (open/grip) are toggled by ApplyHandVisibility, not forced on here.
                bool isHand = visualRenderer.name.StartsWith(HandPrefix);
                visualRenderer.gameObject.SetActive(true);
                if (!isHand)
                {
                    visualRenderer.enabled = true;
                    if (characterMaterial != null)
                    {
                        visualRenderer.sharedMaterial = characterMaterial;
                    }
                }
                if (visualRenderer is SkinnedMeshRenderer skinnedRenderer)
                {
                    skinnedRenderer.updateWhenOffscreen = true;
                    skinnedRenderer.localBounds = new Bounds(Vector3.zero, Vector3.one * 10f);
                }
            }
        }

        public void SetMovementSpeed(float normalizedSpeed)
        {
            _movementSpeed = Mathf.Clamp01(normalizedSpeed);
            ApplyAnimationState();
        }

        public void SetCarrying(bool isCarrying)
        {
            _isCarrying = isCarrying;
            ApplyHandVisibility();
            ApplyAnimationState();
        }

        private void CacheHands(GameObject visual)
        {
            var open = new System.Collections.Generic.List<Renderer>();
            var grip = new System.Collections.Generic.List<Renderer>();
            foreach (Renderer handRenderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                if (handRenderer.name.StartsWith(OpenHandPrefix)) open.Add(handRenderer);
                else if (handRenderer.name.StartsWith(GripHandPrefix)) grip.Add(handRenderer);
            }

            _openHands = open.ToArray();
            _gripHands = grip.ToArray();
        }

        // Open hands while empty-handed, grip hands while carrying; never both at once.
        private void ApplyHandVisibility()
        {
            foreach (Renderer hand in _openHands)
            {
                if (hand != null) hand.enabled = !_isCarrying;
            }

            foreach (Renderer hand in _gripHands)
            {
                if (hand != null) hand.enabled = _isCarrying;
            }
        }

        // Controller chạy theo state (CrossFade) chứ không có transition, nên ném cũng phát state trực tiếp
        public void TriggerThrow()
        {
            if (_activeAnimator == null || !_activeAnimator.HasState(0, ThrowStateHash)) return;
            _activeAnimator.CrossFadeInFixedTime(ThrowStateHash, 0.05f, 0);
            _currentAnimationState = ThrowStateHash;
            _throwEndTime = Time.time + ThrowDuration;
        }

        // Dash chưa có clip anim nên chỉ có VFX bụi dưới chân
        public void SetDashing(bool isDashing)
        {
            if (_isDashing == isDashing) return;
            _isDashing = isDashing;

            if (_dashParticles == null) return;

            if (isDashing)
            {
                _dashParticles.Emit(_dashBurstCount);
                _dashParticles.Play();
            }
            else
            {
                _dashParticles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        public void SetInteracting(bool isInteracting, PlayerInteractionType interactionType)
        {
            _isInteracting = isInteracting;
            _interactionType = interactionType;
            ApplyAnimationState();
        }

        private void ApplyAnimationState()
        {
            UpdateToolVisibility();
            if (_activeAnimator == null) return;
            _activeAnimator.SetFloat(SpeedHash, _movementSpeed, 0.1f, Time.deltaTime);
            _activeAnimator.SetBool(IsCarryingHash, _isCarrying);
            _activeAnimator.SetBool(IsInteractingHash, _isInteracting);

            // Đang phát anim ném thì không cho state khác chen vào
            if (_currentAnimationState == ThrowStateHash) return;

            int targetState;
            if (_isInteracting)
            {
                targetState = _interactionType == PlayerInteractionType.Wash ? WashingStateHash : ChoppingStateHash;
            }
            else if (_isCarrying)
            {
                targetState = _movementSpeed > 0.1f ? CarryingRunStateHash : CarryingIdleStateHash;
            }
            else
            {
                targetState = _movementSpeed > 0.1f ? RunningStateHash : IdleStateHash;
            }

            if (_currentAnimationState != targetState && _activeAnimator.HasState(0, targetState))
            {
                _activeAnimator.CrossFadeInFixedTime(targetState, 0.1f, 0);
                _currentAnimationState = targetState;
            }
        }

        private void SetWorldHeight(Transform target, float worldHeight)
        {
            var renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            if (bounds.size.y > 0.001f)
            {
                target.localScale *= worldHeight / bounds.size.y;
            }
        }

        public void SetIndicatorColor(Color color)
        {
            if (_indicator == null) _indicator = DongChiMin.Shared.FootRing.Create(transform);
            _indicatorColor = color;
            ApplyIndicatorShape();
            _indicator.SetActive(_visible && _indicatorShown);
        }

        /// <summary>
        /// Bật/tắt vòng màu dưới chân. Người chơi điều khiển nhiều nhân vật (level cần nhiều người, chơi thiếu người)
        /// thì chỉ nhân vật đang được điều khiển hiện vòng.
        /// </summary>
        public void SetIndicatorShown(bool shown)
        {
            _indicatorShown = shown;
            if (_indicator != null) _indicator.SetActive(_visible && shown);
        }

        /// <summary>Vòng to, dày hơn để dễ thấy nhân vật đang điều khiển khi người chơi có nhiều nhân vật.</summary>
        public void SetIndicatorEmphasized(bool emphasized)
        {
            if (_indicatorEmphasized == emphasized) return;
            _indicatorEmphasized = emphasized;
            ApplyIndicatorShape();
        }

        // Vòng dày, nằm phẳng + đĩa mờ cùng màu (DongChiMin.Shared.FootRing, dùng chung với lobby).
        private void ApplyIndicatorShape()
        {
            if (_indicator == null) return;
            float radius = _indicatorEmphasized ? 0.72f : 0.6f;
            float width = _indicatorEmphasized ? 0.18f : 0.13f;
            DongChiMin.Shared.FootRing.Apply(_indicator, _indicatorColor, radius, width, _indicatorEmphasized ? 0.35f : 0.25f);
        }
    }
}
