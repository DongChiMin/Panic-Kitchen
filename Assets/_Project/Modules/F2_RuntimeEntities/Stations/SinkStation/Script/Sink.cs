using System;
using System.Collections;
using PanicKitchen.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Stations
{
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
        [Header("Highlight")]
        [SerializeField] private Renderer _renderer;
        [SerializeField] private Color _highlightColor = Color.yellow;
        private MaterialPropertyBlock _propBlock;
        private static readonly int EmissionColorID = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
        }

        public void OnHighlight()
        {            
            _renderer.GetPropertyBlock(_propBlock);

            Color emissionColor = _highlightColor;
            _propBlock.SetColor(EmissionColorID, emissionColor);

            _renderer.SetPropertyBlock(_propBlock);
        }

        public void OnUnhighlight()
        {
            _renderer.GetPropertyBlock(_propBlock);

            Color emissionColor = Color.black;
            _propBlock.SetColor(EmissionColorID, emissionColor);

            _renderer.SetPropertyBlock(_propBlock);
        }
        #endregion
    }
}
