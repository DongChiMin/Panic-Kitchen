using UnityEngine;

namespace DongChiMin.Shared
{
    /// <summary>
    /// Vòng màu dưới chân nhân vật (lobby + gameplay): vòng nằm phẳng trên sàn (không xoay theo camera nên dày đều)
    /// + đĩa cùng màu mờ bên trong để nhìn từ xa vẫn nhận ra. Bán kính/độ dày tính trong không gian local của cha.
    /// </summary>
    public static class FootRing
    {
        private const int Segments = 48;
        private static Material _material;
        private static Mesh _disc;

        public static GameObject Create(Transform parent, string name = "PlayerIndicatorRing")
        {
            var ring = new GameObject(name);
            ring.transform.SetParent(parent, false);
            ring.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // mặt XY của vòng nằm xuống sàn

            var line = ring.AddComponent<LineRenderer>();
            line.loop = true;
            line.useWorldSpace = false;
            line.alignment = LineAlignment.TransformZ;
            line.positionCount = Segments;
            line.sharedMaterial = Material;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;

            var fill = new GameObject("Fill");
            fill.transform.SetParent(ring.transform, false);
            fill.AddComponent<MeshFilter>().sharedMesh = Disc;
            var mr = fill.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return ring;
        }

        /// <param name="radius">bán kính (đơn vị local của cha)</param>
        /// <param name="width">độ dày vòng (đơn vị local của cha)</param>
        /// <param name="fillAlpha">độ đậm của đĩa bên trong (0 = tắt)</param>
        public static void Apply(GameObject ring, Color color, float radius, float width, float fillAlpha = 0.25f)
        {
            if (ring == null) return;
            ring.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var line = ring.GetComponent<LineRenderer>();
            if (line != null)
            {
                line.positionCount = Segments;
                line.alignment = LineAlignment.TransformZ;
                line.widthMultiplier = width; // useWorldSpace = false: độ dày đã tự nhân theo scale của cha
                for (int i = 0; i < Segments; i++)
                {
                    float a = i * Mathf.PI * 2f / Segments;
                    line.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f));
                }
                line.startColor = color;
                line.endColor = color;
                line.enabled = true;
            }

            var fill = ring.transform.Find("Fill");
            if (fill != null)
            {
                fill.localScale = new Vector3(radius, radius, 1f);
                fill.localPosition = new Vector3(0f, 0f, 0.002f); // ngay dưới vòng, tránh z-fight
                var mr = fill.GetComponent<MeshRenderer>();
                var block = new MaterialPropertyBlock();
                block.SetColor("_Color", new Color(color.r, color.g, color.b, fillAlpha));
                mr.SetPropertyBlock(block);
                mr.enabled = fillAlpha > 0.001f;
            }
        }

        private static Material Material
        {
            get
            {
                if (_material == null)
                    _material = new Material(Shader.Find("Sprites/Default")) { name = "FootRing (Runtime)" };
                return _material;
            }
        }

        // Đĩa bán kính 1 trong mặt XY (cha xoay 90° nên nằm xuống sàn).
        private static Mesh Disc
        {
            get
            {
                if (_disc != null) return _disc;
                var verts = new Vector3[Segments + 1];
                var tris = new int[Segments * 3];
                verts[0] = Vector3.zero;
                for (int i = 0; i < Segments; i++)
                {
                    float a = i * Mathf.PI * 2f / Segments;
                    verts[i + 1] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    tris[i * 3] = 0;
                    tris[i * 3 + 1] = i + 1;
                    tris[i * 3 + 2] = i == Segments - 1 ? 1 : i + 2;
                }
                _disc = new Mesh { name = "FootRingDisc", vertices = verts, triangles = tris };
                _disc.RecalculateBounds();
                return _disc;
            }
        }
    }
}
