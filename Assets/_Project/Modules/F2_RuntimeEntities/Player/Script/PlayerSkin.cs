using UnityEngine;

namespace PanicKitchen.Player
{
    public class PlayerSkin : MonoBehaviour
    {
        [SerializeField] private Renderer _renderer;

        public void SetColor(Color color)
        {
            _renderer.material.color = color;
        }
    }
}
