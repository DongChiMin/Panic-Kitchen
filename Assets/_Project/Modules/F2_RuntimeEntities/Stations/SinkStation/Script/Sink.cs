using System;
using System.Collections;
using PanicKitchen.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Stations
{
    [RequireComponent(typeof(HighlightEmission))]
    public class Sink : MonoBehaviour, IHighlightable
    {
        [SerializeField] private GameObject WashProgressCanvas;
        [SerializeField] private Slider slider;
        [SerializeField] private float _washTime = 3f;

        private Coroutine washCoroutine;
        private float _currentWashProgress = 0f;

        public void StopWashPlate()
        {
            if(washCoroutine != null)
            {
                StopCoroutine(washCoroutine);
                washCoroutine = null;
            }
        }

        public void WashPlate(Action onWashCompleted)
        {
            //Đang rửa dở thì không chạy thêm coroutine thứ hai, vì chúng dùng chung _currentWashProgress
            if(washCoroutine != null) return;

            washCoroutine = StartCoroutine(WashCoroutine(onWashCompleted));
        }

        private IEnumerator WashCoroutine(Action onWashCompleted)
        {
            Debug.Log("Start washing plate");
            WashProgressCanvas.SetActive(true);

            while (_currentWashProgress < _washTime)
            {
                _currentWashProgress += Time.deltaTime;
                slider.value = _currentWashProgress / _washTime;
                yield return null;
            }

            // Reset thanh tiến trình và ẩn canvas
            _currentWashProgress = 0f;
            slider.value = 0f;
            WashProgressCanvas.SetActive(false);

            // Callback có thể bắt đầu lượt rửa kế tiếp ngay nên phải giải phóng coroutine trước
            washCoroutine = null;

            // Khi hoàn thành, gọi callback
            onWashCompleted?.Invoke();
        }

        #region IHighlightable Implementation
        private HighlightEmission _highlight;

        private void Awake()
        {
            _highlight = GetComponent<HighlightEmission>();
        }

        public void OnHighlight() => _highlight.OnHighlight();
        public void OnUnhighlight() => _highlight.OnUnhighlight();
        #endregion
    }
}
