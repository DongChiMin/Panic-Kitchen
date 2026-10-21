using UnityEngine;

namespace PanicKitchen.Player
{
    public class PlayerSkin : MonoBehaviour
    {
        [SerializeField] private Renderer _renderer;
        [Tooltip("Các model visual con của Player (ví dụ: [0] Chef_Visual, [1] Elf_Visual)")]
        [SerializeField] private GameObject[] _characterVisuals;
        [SerializeField] private float _characterDisplayHeight = 2.2f;

        private GameObject _indicator;
        private GameObject _activeVisual;

        public void SetColor(Color color)
        {
            // Player identity is shown by the indicator ring, not by tinting the character.
        }

        public void SetCharacter(int characterIndex)
        {
            if (_characterVisuals == null || _characterVisuals.Length == 0)
            {
                return;
            }

            int index = ((characterIndex % _characterVisuals.Length) + _characterVisuals.Length) % _characterVisuals.Length;

            for (int i = 0; i < _characterVisuals.Length; i++)
            {
                if (_characterVisuals[i] != null)
                {
                    _characterVisuals[i].SetActive(i == index);
                    if (i == index)
                    {
                        _activeVisual = _characterVisuals[i];
                        _characterVisuals[i].transform.localPosition = Vector3.zero;
                        SetWorldHeight(_characterVisuals[i].transform, _characterDisplayHeight);
                    }
                }

            }

            // Ẩn mesh capsule placeholder khi đã kích hoạt visual model
            if (_renderer != null && _characterVisuals[index] != null)
            {
                _renderer.enabled = false;
                AlignVisualFeet(_characterVisuals[index]);
            }
        }

        private void AlignVisualFeet(GameObject visual)
        {
            var renderers = visual.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            float correction = transform.position.y - bounds.min.y;
            Vector3 position = visual.transform.position;
            visual.transform.position = new Vector3(
                transform.position.x,
                position.y + correction,
                transform.position.z);
        }

        private void SetWorldHeight(Transform target, float worldHeight)
        {
            var renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            if (bounds.size.y > 0.001f)
            {
                target.localScale *= worldHeight / bounds.size.y;
            }
        }

        public void SetIndicatorColor(Color color)
        {
            if (_indicator == null)
            {
                _indicator = new GameObject();
                _indicator.name = "PlayerIndicatorRing";
                _indicator.transform.SetParent(transform, false);
                var createdLine = _indicator.AddComponent<LineRenderer>();
                createdLine.loop = true;
                createdLine.useWorldSpace = false;
                createdLine.positionCount = 32;
                createdLine.widthMultiplier = 0.025f;
                createdLine.material = new Material(Shader.Find("Sprites/Default"));
            }

            _indicator.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            _indicator.transform.localRotation = Quaternion.identity;
            var line = _indicator.GetComponent<LineRenderer>();
            if (line == null)
            {
                return;
            }

            line.positionCount = 32;
            const float radius = 0.42f;
            for (int i = 0; i < line.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2f / line.positionCount;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
            }
            line.startColor = color;
            line.endColor = color;
            line.enabled = true;
            _indicator.SetActive(true);
        }
    }
}
