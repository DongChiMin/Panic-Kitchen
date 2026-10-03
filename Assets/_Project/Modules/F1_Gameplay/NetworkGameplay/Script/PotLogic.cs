using System;
using System.Collections;
using System.Collections.Generic;
using PanicKitchen.Core;
using PanicKitchen.Item;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class PotLogic : MonoBehaviour
    {
        public event Action OnCookCompleted;

        [SerializeField] private GameObject _cookProgressUI;
        [SerializeField] private UnityEngine.UI.Slider _slider;

        [Header("Debug")]
        [SerializeField] private List<DishSO> _availableRecipes;

        private double _activeStartTime;
        private double _activeTotalTime;
        private float _activeProgress;
        Coroutine _cookingCoroutine;

        void Awake()
        {
            _cookProgressUI.SetActive(false);
        }

        public void Init(LevelSO levelData)
        {
            _availableRecipes = levelData.availableRecipes;
        }

        public double GetCookTime(List<IngredientRequirement> ingredients)
        {
            double totalCookTime = 0f;
            //Tìm món ăn khóp với danh sách nguyên liệu trong nồi
            foreach (var recipe in _availableRecipes)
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
                foreach(var recipe in _availableRecipes)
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

            //Cập nhật lại progress
            _slider.value = Mathf.Clamp01(progress);

            if(progress <= 0)
            {
                _cookProgressUI.SetActive(false);
            }
        }

        IEnumerator CookCoroutine()
        {
            _cookProgressUI.SetActive(true);

            while (true)
            {
                // Tính toán thời gian đã trôi qua dựa trên ServerTime đồng bộ
                float progress = SyncCookingProgress(_activeStartTime, _activeTotalTime, _activeProgress);

                if (progress >= 1f)
                {
                    OnCookCompleted?.Invoke();
                    _cookProgressUI.SetActive(false);
                    _slider.value = 0f;
                    break;
                }

                yield return null;
            }
        }

        private float SyncCookingProgress(
            double startTime,
            double totalTime,
            float baseProgress)
        {
            if (totalTime <= 0)
            {
                return 0f;
            }

            double currentServerTime =
                NetworkManager.Singleton != null
                    ? NetworkManager.Singleton.ServerTime.Time
                    : Time.time;

        float elapsedProgress =
            Mathf.Clamp01((float)((currentServerTime - startTime) / totalTime));

        float currentProgress =
            Mathf.Clamp01(baseProgress + elapsedProgress);

            _slider.value = currentProgress;
        return currentProgress;
        }
    }
}