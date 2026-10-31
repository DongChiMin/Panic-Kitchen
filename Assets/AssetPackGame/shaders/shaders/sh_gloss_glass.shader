Shader "Overcooked_2/OC2_gloss_glass" {
	Properties {
		_MaskColor ("Mask Color", Color) = (0.5019608,0.5019608,0.5019608,1)
		_DetailMap ("Detail Map", 2D) = "gray" {}
		_WorldUVMultipllier ("World UV Multipllier", Range(0, 10)) = 0
		_WorldUVRotator ("World UV Rotator", Range(0, 6.4)) = 0
	}
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard alpha:fade
		#pragma target 3.0

		fixed4 _MaskColor;
		sampler2D _DetailMap;
		half _WorldUVMultipllier;

		struct Input {
			float3 worldPos;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed3 col = _MaskColor.rgb;
			if (_WorldUVMultipllier > 0.001) {
				fixed4 detail = tex2D(_DetailMap, IN.worldPos.xz * _WorldUVMultipllier);
				col *= detail.rgb * 2.0;
			}
			o.Albedo = col;
			o.Metallic = 0.1;
			o.Smoothness = 0.9;
			o.Alpha = _MaskColor.a * 0.4;
		}
		ENDCG
	}
	Fallback "Diffuse"
}