using DG.Tweening;
using UnityEngine;

namespace DongChiMin.Shared
{
    public abstract class BasePanel<T> : BasePanel
    {
        public abstract void Setup(T data);
    }

    public abstract class BasePanel : MonoBehaviour
    {
        /// <summary>Mọi panel Show/Hide (để lớp âm thanh UI lắng nghe, không phụ thuộc ngược vào audio).</summary>
        public static event System.Action<BasePanel> AnyShown;
        public static event System.Action<BasePanel> AnyHidden;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() { AnyShown = null; AnyHidden = null; }

        /// <summary>false = panel tự hiện/ẩn theo luồng game (không do người chơi mở) → không phát âm mở/đóng panel.</summary>
        public virtual bool PlaysUiSound => true;

        [Header("Base Panel Events")]
        [SerializeField] private UIPanelEvent _onPanelRegister;
        [SerializeField] private UIPanelEvent _onPanelShow;
        [SerializeField] private UIPanelEvent _onPanelHide;

        [Header("[Optional] Base Panel Settings")]
        [SerializeField] private BaseUIEffect _contentEffect;
        [SerializeField] protected CanvasGroup _backgroundCanvas;

        protected virtual void Awake()
        {
            if (_contentEffect == null)
            {
                _contentEffect = GetComponentInChildren<BaseUIEffect>(true);
            }
        }

        protected virtual void OnEnable()
        {
            // Panels are serialized active so their event listeners can register.
            // Keep their visuals out of the raycast path until Show is called.
            if (_backgroundCanvas != null && _backgroundCanvas.gameObject != gameObject)
                _backgroundCanvas.gameObject.SetActive(false);
            if (_contentEffect != null && _contentEffect.gameObject != gameObject)
                _contentEffect.gameObject.SetActive(false);
        }

        public virtual void Show()
        {
            _onPanelShow?.Raise(this);
            AnyShown?.Invoke(this);

            if (_backgroundCanvas != null)
            {
                _backgroundCanvas.gameObject.SetActive(true);
                _backgroundCanvas.alpha = 0f;
                float duration = _contentEffect != null ? _contentEffect.Duration : 0f;
                DOTween.To(() => _backgroundCanvas.alpha, x => _backgroundCanvas.alpha = x, 1f, duration).SetUpdate(true).SetLink(gameObject);
            }

            if (_contentEffect != null)
            {
                _contentEffect.gameObject.SetActive(true);
                _contentEffect.Show();
            }
            else
            {
                for (int i = 0; i < transform.childCount; i++)
                {
                    var child = transform.GetChild(i);
                    if (child.name == "View" || child.name.Contains("Panel"))
                    {
                        child.gameObject.SetActive(true);
                    }
                }
            }
        }

        public virtual void Hide(System.Action onComplete = null)
        {
            _onPanelHide?.Raise(this);
            AnyHidden?.Invoke(this);

            if (_contentEffect == null)
            {
                if (_backgroundCanvas != null)
                    _backgroundCanvas.gameObject.SetActive(false);
                onComplete?.Invoke();
                return;
            }

            if (!_contentEffect.gameObject.activeSelf)
            {
                if (_backgroundCanvas != null)
                    _backgroundCanvas.gameObject.SetActive(false);
                onComplete?.Invoke();
                return;
            }

            if(_backgroundCanvas != null)
            {
                DOTween.To(() => _backgroundCanvas.alpha, x => _backgroundCanvas.alpha = x, 0f, _contentEffect.Duration).SetUpdate(true).SetLink(gameObject);
            }

            // Kêu Content ẩn đi, khi ẩn xong thì tắt GameObject cha
            _contentEffect.Hide(() =>
            {
                if(_backgroundCanvas != null)
                    _backgroundCanvas.gameObject.SetActive(false); // Tắt background
                _contentEffect.gameObject.SetActive(false); // Reset vị trí content
                onComplete?.Invoke();
            });
        }

        protected virtual void Start()
        {
            _onPanelRegister?.Raise(this);
        }
    }
}
