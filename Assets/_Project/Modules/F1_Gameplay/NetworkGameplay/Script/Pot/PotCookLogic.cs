using System;
using System.Collections;
using System.Collections.Generic;
using PanicKitchen.Feel;
using PanicKitchen.Item;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    /// <summary>
    /// Đồng hồ nấu chạy cục bộ trên mọi máy (theo ServerTime nên khớp nhau). Dòng thời gian của 1 nồi đang trên bếp:
    ///   progress 0 → 1          : đang nấu (thanh tiến độ)
    ///   chín + _safeSeconds      : vùng an toàn (không có gì)
    ///   + _warningSeconds        : dấu "!" nhấp nháy ngày càng nhanh, món sẫm dần
    ///   hết warning              : CHÁY → phải đổ thùng rác
    /// Progress được phép vượt 1 (phần dư × TotalTime = số giây đã để quá lửa). Chỉ server xử lý OnCookCompleted / OnBurnt.
    /// </summary>
    public class PotCookLogic : MonoBehaviour
    {
        public event Action OnCookCompleted;
        public event Action OnBurnt;
        /// <summary>(độ chín 0..1, độ cháy 0..1) — để PotVisual đổi màu mượt theo thời gian.</summary>
        public event Action<float, float> OnHeatChanged;

        [SerializeField] private PotDishDetector _potDishDetector;
        [SerializeField] private GameObject _cookProgressUI;
        [SerializeField] private UnityEngine.UI.Slider _slider;

        [Header("Xong")]
        [Tooltip("Icon dấu tick khi món đã chín (cùng chỗ với dấu !). Mặc định tắt.")]
        [SerializeField] private RectTransform _doneIcon;

        [Header("Cháy")]
        [Tooltip("Icon dấu chấm than cảnh báo sắp cháy (con của Canvas trên nồi). Mặc định tắt.")]
        [SerializeField] private RectTransform _burnWarningIcon;
        [Tooltip("Số giây món chín vẫn an toàn trên bếp trước khi bắt đầu cảnh báo.")]
        [SerializeField, Min(0f)] private float _safeSeconds = 4f;
        [Tooltip("Số giây cảnh báo (dấu ! nhấp nháy) trước khi món cháy.")]
        [SerializeField, Min(0.5f)] private float _warningSeconds = 5f;

        private double _activeStartTime;
        private double _activeTotalTime;
        private float _activeProgress;
        private bool _completedFired;
        private bool _burntFired;
        private bool _isWarning;
        private float _warningPhase;
        private int _warningBeat = -1;
        private bool _isDone;
        private float _donePop = 1f;
        private Coroutine _cookingCoroutine;

        public float BurnThresholdSeconds => _safeSeconds + _warningSeconds;

        /// <summary>Progress này (có thể > 1) đã vượt ngưỡng cháy chưa.</summary>
        public bool IsBurntAt(float progress, double totalTime) =>
            progress >= 1f && (progress - 1f) * (float)totalTime >= BurnThresholdSeconds;

        void Awake()
        {
            _cookProgressUI.SetActive(false);
            SetWarning(false);
            if (_doneIcon != null) _doneIcon.gameObject.SetActive(false);
        }

        void Update()
        {
            // Dấu tick "nảy" lên khi vừa xuất hiện (ease-out-back ~0.3s)
            if (!_isDone || _doneIcon == null || _donePop >= 1f) return;

            _donePop = Mathf.Min(1f, _donePop + Time.deltaTime / 0.3f);
            const float overshoot = 2.2f;
            float t = _donePop - 1f;
            float scale = 1f + (overshoot + 1f) * t * t * t + overshoot * t * t;
            _doneIcon.localScale = new Vector3(scale, scale, 1f);
        }

        void OnDisable()
        {
            SetWarning(false);
        }

        public double GetCookTime(List<IngredientRequirement> ingredients)
        {
            double totalCookTime = 0f;
            //Tìm món ăn khóp với danh sách nguyên liệu trong nồi
            foreach (var recipe in _potDishDetector.Recipes)
            {
                if (recipe.IsContainAny(ingredients))
                {
                    totalCookTime = recipe.CookTime;
                    break;
                }
            }

            // Nếu không tìm thấy món ăn khớp, lấy thời gian nấu lâu nhất trong danh sách món ăn
            if (totalCookTime <= 0f)
            {
                foreach(var recipe in _potDishDetector.Recipes)
                {
                    if (recipe.CookTime > totalCookTime)
                    {
                        totalCookTime = recipe.CookTime;
                    }
                }
            }

            return totalCookTime;
        }

        public void StartCooking(List<IngredientRequirement> ingredients, double startTime, double totalTime, float progress)
        {
            _activeStartTime = startTime;
            _activeTotalTime = totalTime;
            _activeProgress = progress;

            // Progress bị reset/giảm (thêm nguyên liệu, đổ bỏ) → cho phép bắn lại sự kiện chín/cháy
            if (progress < 1f) _completedFired = false;
            if (OverSeconds(progress) < BurnThresholdSeconds) _burntFired = false;

            if (_cookingCoroutine != null) StopCoroutine(_cookingCoroutine);
            _cookingCoroutine = StartCoroutine(CookCoroutine());
        }

        public void StopCooking(double startTime, float progress)
        {
            if (_cookingCoroutine != null)
            {
                StopCoroutine(_cookingCoroutine);
                _cookingCoroutine = null;
            }

            _activeStartTime = startTime;
            _activeProgress = progress;

            if (progress <= 0f)
            {
                _completedFired = false;
                _burntFired = false;
            }

            // Nhấc nồi khỏi bếp → hết nguy hiểm, tắt cảnh báo; thanh tiến độ chỉ hiện khi đang nấu dở
            SetWarning(false);
            // Nhấc nồi đã chín khỏi bếp: vẫn giữ dấu tick (không nảy lại)
            SetDone(progress >= 1f && OverSeconds(progress) < BurnThresholdSeconds, pop: false);
            _slider.value = Mathf.Clamp01(progress);
            _cookProgressUI.SetActive(progress > 0f && progress < 1f);
            RaiseHeat(progress);
        }

        IEnumerator CookCoroutine()
        {
            while (true)
            {
                float progress = CurrentProgress();
                RaiseHeat(progress);

                if (progress < 1f)
                {
                    SetDone(false);
                    _cookProgressUI.SetActive(true);
                    _slider.value = progress;
                }
                else
                {
                    if (!_completedFired)
                    {
                        _completedFired = true;
                        _cookProgressUI.SetActive(false);
                        _slider.value = 0f;
                        OnCookCompleted?.Invoke();
                    }

                    float over = OverSeconds(progress);
                    if (over >= BurnThresholdSeconds)
                    {
                        SetDone(false);
                        SetWarning(false);
                        if (!_burntFired)
                        {
                            _burntFired = true;
                            GameFeelEvents.Raise(FeelEvent.CookBurnt, transform.position, GetInstanceID());
                            OnBurnt?.Invoke();
                        }
                        _cookingCoroutine = null;
                        yield break;
                    }

                    if (over >= _safeSeconds)
                    {
                        SetDone(false);
                        SetWarning(true);
                        AnimateWarning((over - _safeSeconds) / _warningSeconds);
                    }
                    else
                    {
                        SetDone(true);
                    }
                }

                yield return null;
            }
        }

        // Số giây đã để trên lửa sau khi chín
        private float OverSeconds(float progress)
        {
            return Mathf.Max(0f, progress - 1f) * (float)_activeTotalTime;
        }

        private float CurrentProgress()
        {
            if (_activeTotalTime <= 0) return _activeProgress;

            double now = NetworkManager.Singleton != null ? NetworkManager.Singleton.ServerTime.Time : Time.time;
            float elapsed = Mathf.Max(0f, (float)((now - _activeStartTime) / _activeTotalTime));
            return _activeProgress + elapsed;
        }

        private void RaiseHeat(float progress)
        {
            float cook = Mathf.Clamp01(progress);
            float burn = _activeTotalTime > 0 ? Mathf.Clamp01((OverSeconds(progress) - _safeSeconds) / _warningSeconds) : 0f;
            OnHeatChanged?.Invoke(cook, burn);
        }

        private void SetDone(bool active, bool pop = true)
        {
            if (_isDone == active) return;
            _isDone = active;
            if (_doneIcon == null) return;

            _doneIcon.gameObject.SetActive(active);
            _donePop = active && pop ? 0f : 1f;
            _doneIcon.localScale = active && pop ? Vector3.zero : Vector3.one;
        }

        private void SetWarning(bool active)
        {
            if (_isWarning == active) return;
            _isWarning = active;
            _warningPhase = 0f;
            _warningBeat = -1;

            if (_burnWarningIcon != null)
            {
                _burnWarningIcon.gameObject.SetActive(active);
                _burnWarningIcon.localScale = Vector3.one;
            }

            GameFeelEvents.Raise(active ? FeelEvent.CookWarning : FeelEvent.CookWarningStop, transform.position, GetInstanceID());
        }

        // Nhịp đập nhanh dần (1.5 → 6 lần/giây) + phồng to dần: càng gần cháy càng gấp gáp
        private void AnimateWarning(float t)
        {
            if (_burnWarningIcon == null) return;

            t = Mathf.Clamp01(t);
            _warningPhase += Time.deltaTime * Mathf.Lerp(1.5f, 6f, t * t) * Mathf.PI * 2f;
            float pulse = 0.5f + 0.5f * Mathf.Sin(_warningPhase);

            // Âm bíp đồng bộ icon: mỗi lần pulse chạm đỉnh (phase = π/2 + k·2π) bắn một nhịp
            int beat = Mathf.FloorToInt((_warningPhase - Mathf.PI * 0.5f) / (Mathf.PI * 2f));
            if (beat > _warningBeat)
            {
                _warningBeat = beat;
                GameFeelEvents.Raise(FeelEvent.CookWarningBeat, transform.position, GetInstanceID());
            }
            // 0.15s đầu: pop-in từ 0 lên để icon không "giật" xuất hiện
            float popIn = Mathf.Clamp01(_warningPhase / (Mathf.PI * 0.6f));
            float scale = Mathf.Lerp(0.95f, 1.2f + 0.15f * t, pulse) * Mathf.SmoothStep(0f, 1f, popIn);
            _burnWarningIcon.localScale = new Vector3(scale, scale, 1f);
            _burnWarningIcon.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_warningPhase * 0.5f) * 8f * t);
        }
    }
}
