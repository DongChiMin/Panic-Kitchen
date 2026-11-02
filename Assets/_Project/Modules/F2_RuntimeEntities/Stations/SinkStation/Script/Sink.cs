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
            //Thực hiện rửa đĩa
            // if(washCoroutine != null)
            // {
            //     StopCoroutine(washCoroutine);
            // }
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
