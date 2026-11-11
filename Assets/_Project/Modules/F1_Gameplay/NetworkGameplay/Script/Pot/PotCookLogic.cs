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
        private Coroutine _cookingCoroutine;

        public float BurnThresholdSeconds => _safeSeconds + _warningSeconds;

        void Awake()
        {
            _cookProgressUI.SetActive(false);
            SetWarning(false);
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
                        SetWarning(true);
                        AnimateWarning((over - _safeSeconds) / _warningSeconds);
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

        private void SetWarning(bool active)
        {
            if (_isWarning == active) return;
            _isWarning = active;
            _warningPhase = 0f;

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
            // 0.15s đầu: pop-in từ 0 lên để icon không "giật" xuất hiện
            float popIn = Mathf.Clamp01(_warningPhase / (Mathf.PI * 0.6f));
            float scale = Mathf.Lerp(0.95f, 1.2f + 0.15f * t, pulse) * Mathf.SmoothStep(0f, 1f, popIn);
            _burnWarningIcon.localScale = new Vector3(scale, scale, 1f);
            _burnWarningIcon.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_warningPhase * 0.5f) * 8f * t);
        }
    }
}
