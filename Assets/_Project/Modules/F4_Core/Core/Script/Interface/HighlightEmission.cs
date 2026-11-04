using System.Collections.Generic;
using UnityEngine;

namespace PanicKitchen.Core
{
    // Phát sáng vật thể bằng _EmissionColor qua MaterialPropertyBlock.
    // Material của renderer cần bật Emission (keyword _EMISSION) — mặc định _EmissionColor đen nên không ảnh hưởng hình khi không highlight.
    public class HighlightEmission : MonoBehaviour, IHighlightable
    {
        // Vẽ thêm một submesh bằng material khác khi highlight, dùng cho shader không có _EmissionColor.
        // Material gốc của submesh không bị đổi, nên hình gốc giữ nguyên khi không highlight.
        [System.Serializable]
        public struct SubmeshOverlay
        {
            public MeshRenderer Source;
            public int Submesh;
            public Material Material;
        }

        [SerializeField] private Color _highlightColor = Color.yellow;

        // Để trống = tự gom mọi Renderer trong object và con (bỏ qua UI).
        [SerializeField] private Renderer[] _targets;

        [SerializeField] private SubmeshOverlay[] _overlays;

        private static readonly int EmissionColorID = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock _propBlock;
        private bool _overlayOn;
        // Renderer đã bị ghi _EmissionColor (khi gỡ chỉ trả _EmissionColor về giá trị của material, không Clear để không xoá property do script khác ghi, vd màu súp của Pot).
        private readonly HashSet<Renderer> _applied = new HashSet<Renderer>();

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
        }

        public void OnHighlight()
        {
            Apply(_highlightColor);
            _overlayOn = true;
        }

        // Chỉ gỡ override mà chính mình đã ghi (giữ nguyên emission gốc của material, và các property do script khác ghi, vd màu súp của Pot).
        public void OnUnhighlight()
        {
            _overlayOn = false;
            RestoreApplied();
        }

        // Object bị tắt/trả về pool khi đang highlight thì OnUnhighlight không bao giờ tới → MaterialPropertyBlock còn nguyên,
        // lần spawn lại từ pool sẽ sáng sẵn dù không ai đứng gần.
        private void OnDisable()
        {
            if (_propBlock == null) return;
            OnUnhighlight();
        }

        private void RestoreApplied()
        {
            if (_propBlock == null) _propBlock = new MaterialPropertyBlock();

            foreach (Renderer renderer in _applied)
            {
                if (renderer == null) continue;

                renderer.GetPropertyBlock(_propBlock);
                Material material = renderer.sharedMaterial;
                _propBlock.SetColor(EmissionColorID, material != null && material.HasProperty(EmissionColorID) ? material.GetColor(EmissionColorID) : Color.black);
                renderer.SetPropertyBlock(_propBlock);
            }
            _applied.Clear();
        }

        // Gom renderer lúc highlight thay vì lúc Awake: visual của Player được PlayerSkin tạo sau.
        private void Apply(Color emissionColor)
        {
            Renderer[] renderers = GetRenderers();

            foreach (Renderer renderer in renderers)
            {
                if (renderer == null) continue;

                renderer.GetPropertyBlock(_propBlock);
                _applied.Add(renderer);
                _propBlock.SetColor(EmissionColorID, emissionColor);
                renderer.SetPropertyBlock(_propBlock);
            }
        }

        private void LateUpdate()
        {
            if (!_overlayOn || _overlays == null) return;

            foreach (SubmeshOverlay overlay in _overlays)
            {
                if (overlay.Source == null || overlay.Material == null || !overlay.Source.enabled || !overlay.Source.gameObject.activeInHierarchy) continue;

                MeshFilter meshFilter = overlay.Source.GetComponent<MeshFilter>();
                if (meshFilter == null || meshFilter.sharedMesh == null) continue;

                var renderParams = new RenderParams(overlay.Material) { layer = overlay.Source.gameObject.layer };
                Graphics.RenderMesh(renderParams, meshFilter.sharedMesh, overlay.Submesh, overlay.Source.localToWorldMatrix);
            }
        }

        private Renderer[] GetRenderers()
        {
            return _targets != null && _targets.Length > 0 ? _targets : CollectRenderers();
        }

        private Renderer[] CollectRenderers()
        {
            Renderer[] all = GetComponentsInChildren<Renderer>(true);
            var result = new List<Renderer>(all.Length);

            foreach (Renderer renderer in all)
            {
                // Particle không dùng _EmissionColor theo kiểu material thường nên bỏ qua.
                if (renderer is ParticleSystemRenderer) continue;

                if (renderer.GetComponentInParent<Canvas>(true) == null)
                {
                    result.Add(renderer);
                }
            }

            return result.ToArray();
        }
    }
}
