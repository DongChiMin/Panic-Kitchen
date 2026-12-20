using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace PanicKitchen.Menu.Runtime
{
    /// <summary>
    /// Intro khi mở game, trên nền đen:
    /// Phase 1 — logo + "Made by ..." hiện dần rồi mờ dần.
    /// Phase 2 — "Loading" + spinner + chú thích đồ án hiện dần (crossfade với phase 1) trong lúc load menu;
    /// giữ tối thiểu <see cref="minLoadingSeconds"/> để không giật, chỉ lộ menu khi scene đã load + AutoLoginController báo sẵn sàng.
    /// Click / phím bất kỳ (kể cả Esc) để bỏ qua phase đang chạy. Bố cục/chữ setup trên Bootstrap_Scene.
    ///
    /// Chống giật: phase 2 được bật sẵn (alpha 0) từ đầu để TMP/layout dựng xong khi còn màn đen; scene menu chỉ bắt đầu
    /// load SAU KHI phase 2 đã hiện đủ và load bất đồng bộ nên spinner vẫn xoay.
    /// </summary>
    public sealed class IntroController : MonoBehaviour
    {
        private enum Phase { Idle, One, Two, Revealing }

        private static IntroController _active;

        [Tooltip("Nền đen phủ toàn màn (CanvasGroup gốc của intro).")]
        [SerializeField] private CanvasGroup blackout;
        [Tooltip("Phase 1: logo + credit.")]
        [SerializeField] private CanvasGroup phase1;
        [Tooltip("Phase 2: Loading + spinner + chú thích (con của blackout nên mờ cùng nền đen).")]
        [SerializeField] private CanvasGroup phase2;
        [SerializeField] private RectTransform spinner;
        [SerializeField] private float spinnerSpeed = 270f;
        [SerializeField] private float startDelay = 0.6f;
        [SerializeField] private float fadeIn = 1.6f;
        [SerializeField] private float hold = 3.5f;
        [SerializeField] private float fadeOut = 1.4f;
        [Tooltip("Phase 2 bắt đầu hiện khi phase 1 đã mờ được tỉ lệ này (0..1) → crossfade, không có khoảng đen chết.")]
        [Range(0f, 1f)] [SerializeField] private float crossfadeAt = 0.45f;
        [SerializeField] private float phase2Fade = 0.9f;
        [Tooltip("Thời gian tối thiểu giữ phase 2 (tính từ lúc nó bắt đầu hiện) để loading không chớp nhoáng.")]
        [SerializeField] private float minLoadingSeconds = 2.5f;
        [SerializeField] private float revealMenu = 1.2f;
        [Tooltip("Chữ Loading + spinner mờ trước khi màn đen bắt đầu mờ.")]
        [SerializeField] private float contentFadeOut = 0.45f;
        [Tooltip("Tối đa chờ menu sẵn sàng; hết thời gian vẫn lộ menu.")]
        [SerializeField] private float revealTimeout = 20f;

        private const Ease FadeEase = Ease.InOutSine;

        private Action _onFinished;
        private Tween _tween;
        private Phase _phase;
        private bool _sceneLoaded;
        private bool _menuReady;
        private bool _minElapsed;

        /// <summary>Gọi khi menu/login panel đã mở xong lệnh hiển thị; no-op nếu không có intro.</summary>
        public static void NotifyMenuReady()
        {
            if (_active == null) return;
            _active._menuReady = true;
            _active.TryReveal();
        }

        private void Awake()
        {
            _active = this;
            // Bật sẵn ở alpha 0: dựng TMP/layout lúc còn màn đen, tránh khựng khi phase 2 hiện.
            if (phase2 != null)
            {
                phase2.alpha = 0f;
                // Share the artwork and contrast gradient without copying the gameplay canvas.
                var loading = Resources.Load<GameObject>("GameplayLoadingScreen");
                if (loading != null)
                {
                    foreach (string layer in new[] { "BottomShade", "Background" })
                    {
                        var source = loading.transform.Find(layer);
                        if (source != null && phase2.transform.Find(layer) == null)
                            Instantiate(source, phase2.transform, false).SetAsFirstSibling();
                    }
                }
                phase2.blocksRaycasts = false;
                phase2.interactable = false;
            }
        }

        public void Play(Action onFinished)
        {
            _onFinished = onFinished;
            gameObject.SetActive(true);

            if (blackout == null || phase1 == null)
            {
                EnterPhase2(false);
                return;
            }

            _phase = Phase.One;
            blackout.alpha = 1f;
            blackout.blocksRaycasts = true;
            phase1.alpha = 0f;

            float phase1End = startDelay + fadeIn + hold;
            _tween = DOTween.Sequence()
                .AppendInterval(startDelay)
                .Append(phase1.DOFade(1f, fadeIn).SetEase(FadeEase))
                .AppendInterval(hold)
                .Append(phase1.DOFade(0f, fadeOut).SetEase(FadeEase))
                .InsertCallback(phase1End + fadeOut * crossfadeAt, () => EnterPhase2(false))
                .SetUpdate(true)
                .SetLink(gameObject);
        }

        private void Update()
        {
            // Vẫn xoay trong lúc Revealing: dừng xoay ở đây là nguyên nhân hình loading "khựng 1 nhịp" trước khi mờ.
            if ((_phase == Phase.Two || _phase == Phase.Revealing) && spinner != null)
                spinner.Rotate(0f, 0f, -spinnerSpeed * Time.unscaledDeltaTime);

            if (_phase != Phase.One && _phase != Phase.Two) return;

            bool pressed = (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                           || (Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame))
                           || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame);
            if (!pressed) return;

            if (_phase == Phase.One)
            {
                EnterPhase2(true);
            }
            else if (!_minElapsed)
            {
                _minElapsed = true; // skip luôn thời gian tối thiểu của loading
                TryReveal();
            }
        }

        private void EnterPhase2(bool skipped)
        {
            if (_phase == Phase.Two || _phase == Phase.Revealing) return;
            _phase = Phase.Two;

            if (skipped)
            {
                // Dừng sequence, mờ nốt phase 1 thật nhanh thay vì cắt cụt.
                _tween?.Kill();
                if (phase1 != null)
                    phase1.DOFade(0f, 0.3f).SetEase(FadeEase).SetUpdate(true).SetLink(phase1.gameObject);
            }

            // Màn đen phải sống qua lần load scene để fade ra trên menu.
            DontDestroyOnLoad(transform.root.gameObject);
            SceneManager.sceneLoaded += HandleSceneLoaded;
            DOVirtual.DelayedCall(minLoadingSeconds, MarkMinElapsed).SetUpdate(true).SetLink(gameObject);
            DOVirtual.DelayedCall(revealTimeout, RevealMenu).SetUpdate(true).SetLink(gameObject);

            if (phase2 == null)
            {
                KickLoad();
                return;
            }

            phase2.DOFade(1f, phase2Fade)
                .SetEase(FadeEase)
                .SetUpdate(true)
                .SetLink(phase2.gameObject)
                .OnComplete(KickLoad);
        }

        // Chỉ bắt đầu load menu khi phase 2 đã hiện đủ: vòng xoay đang chạy mượt khi frame hitch (nếu có) xảy ra.
        private void KickLoad()
        {
            var callback = _onFinished;
            _onFinished = null;
            callback?.Invoke();
        }

        private void MarkMinElapsed()
        {
            _minElapsed = true;
            TryReveal();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            _sceneLoaded = true;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            TryReveal();
        }

        private void TryReveal()
        {
            if (_phase == Phase.Two && _sceneLoaded && _menuReady && _minElapsed)
                DOVirtual.DelayedCall(0.15f, RevealMenu).SetUpdate(true).SetLink(gameObject);
        }

        private void RevealMenu()
        {
            if (_phase == Phase.Revealing) return;
            _phase = Phase.Revealing;
            SceneManager.sceneLoaded -= HandleSceneLoaded;

            if (blackout == null)
            {
                Destroy(transform.root.gameObject);
                return;
            }

            blackout.blocksRaycasts = false;
            // Chữ Loading + spinner (vẫn xoay) mờ trước, màn đen mờ chồng lên cuối đoạn đó → không bị cắt cụt/khựng.
            var reveal = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            if (phase2 != null)
            {
                reveal.Append(phase2.DOFade(0f, contentFadeOut).SetEase(FadeEase));
                reveal.Insert(contentFadeOut * 0.6f, blackout.DOFade(0f, revealMenu).SetEase(FadeEase));
            }
            else
            {
                reveal.Append(blackout.DOFade(0f, revealMenu).SetEase(FadeEase));
            }
            reveal.OnComplete(() => Destroy(transform.root.gameObject));
        }

        private void OnDestroy()
        {
            if (_active == this) _active = null;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }
    }
}
