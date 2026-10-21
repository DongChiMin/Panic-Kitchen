using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Gameplay
{
    public class LevelTimerUIView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _textTimer;
        [SerializeField] private Slider _slider;

        public void UpdateTimerUI(float progress, float timeRemaining)
        {
            _slider.value = progress;
            _textTimer.text = $"{timeRemaining:0.00}";
        }
    }
}
