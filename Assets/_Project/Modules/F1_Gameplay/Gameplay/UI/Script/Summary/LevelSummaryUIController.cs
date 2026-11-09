using System;
using System.Collections.Generic;
using DG.Tweening;
using PanicKitchen.Data;
using PanicKitchen.Item;
using PanicKitchen.Network.Gameplay;
using TMPro;
using UnityEngine;

namespace PanicKitchen.Gameplay.UI
{
    /// <summary>
    /// Panel tổng kết cuối level:
    /// TimesUp ("Time's up!" nền đen mờ, 2-3s) → Summary hiện từng dòng lần lượt
    /// → burst Total → burst từng sao theo kết quả.
    /// Toàn bộ tween dùng SetUpdate(true) vì game đang pause (timeScale = 0).
    /// </summary>
    public class LevelSummaryUIController : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private LevelSO _levelData;
        [SerializeField] private LevelTimerEvent _onLevelTimeOut;
        [SerializeField] private LevelSummaryEvent _onSummaryReady;

        [Header("References")]
        [SerializeField] private LevelSummaryUIView _view;

        [Header("Timing")]
        [Tooltip("Thời gian giữ màn Time's up trước khi chuyển sang panel tổng kết.")]
        [SerializeField] private float _timesUpDuration = 2.5f;

        private Tween _delayTween;

        void OnEnable()
        {
            _onLevelTimeOut.Register(HandleLevelTimeOut);
            _onSummaryReady.Register(HandleSummaryReady);
        }

        void OnDisable()
        {
            _onLevelTimeOut.Unregister(HandleLevelTimeOut);
            _onSummaryReady.Unregister(HandleSummaryReady);
            _delayTween?.Kill();
        }

        private void HandleLevelTimeOut()
        {
            // Hết giờ → hiện ngay màn "Time's up!". Kết quả sẽ đến riêng qua _onSummaryReady.
            _view.ShowTimesUp();
        }

        private void HandleSummaryReady(LevelSummaryResult result)
        {
            // Host tính xong broadcast tới mọi máy — mỗi máy tự chạy trình tự hiệu ứng.
            var level = GameplayLevelSelection.Resolve(_levelData); // level đang chơi, không phải LevelSO mặc định của scene
            _view.SetSummaryData(result);
            if (level != null)
                _view.SetStarScoreThresholds(new[]
                {
                    level.oneStarScore,
                    level.twoStarScore,
                    level.threeStarScore,
                });

            // Giữ màn TimesUp thêm một khoảng rồi mới sang summary.
            _delayTween?.Kill();
            _delayTween = DOVirtual.DelayedCall(_timesUpDuration, () =>
            {
                _view.HideTimesUp();
                _view.ShowSummary(result.StarCount);
            }).SetUpdate(true);
        }

#if UNITY_EDITOR
        [Header("Debug")]
        [Tooltip("Bấm F9 trong Play mode (editor) để mô phỏng kết quả với tổng điểm này.")]
        [SerializeField] private int _debugTotalScore = 250;

        private void Update()
        {
            // Project dùng Input System package nên phải đọc qua Keyboard.current
            // (UnityEngine.Input legacy sẽ throw InvalidOperationException).
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard[UnityEngine.InputSystem.Key.F9].wasPressedThisFrame)
            {
                var fake = new LevelSummaryResult
                {
                    DeliveredCount = 5,
                    DeliveredScore = _debugTotalScore + 40,
                    MissedCount = 2,
                    MissedScore = -40, // xem trước dòng giá trị âm

                    Tips = 0,
                    Total = _debugTotalScore,
                };
                fake.StarCount = CountStarsDebug(fake.Total);
                HandleSummaryReady(fake);
            }
        }

        private int CountStarsDebug(int total)
        {
            if (_levelData == null) return 0;
            if (total >= _levelData.threeStarScore) return 3;
            if (total >= _levelData.twoStarScore) return 2;
            if (total >= _levelData.oneStarScore) return 1;
            return 0;
        }
#endif
    }
}
