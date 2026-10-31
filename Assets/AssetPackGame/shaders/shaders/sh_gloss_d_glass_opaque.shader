Shader "Overcooked_2/OC2_gloss_d_glass_opaque" {
	Properties {
		_Metallic ("Metallic", Float) = 0.04
		_Roughness ("Roughness", Float) = 0.5
		_MaskColor ("Mask Color", Color) = (0.5019608,0.5019608,0.5019608,1)
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_DetailMap ("Detail Map", 2D) = "gray" {}
		_WorldUVMultipllier ("World UV Multipllier", Range(0, 10)) = 0
		_WorldUVRotator ("World UV Rotator", Range(0, 6.4)) = 0
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _DiffuseMap;
		sampler2D _DetailMap;
		fixed4 _MaskColor;
		half _Metallic;
		half _Roughness;
		half _WorldUVMultipllier;

		struct Input {
			float2 uv_DiffuseMap;
			float3 worldPos;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 diff = tex2D(_DiffuseMap, IN.uv_DiffuseMap);

			fixed3 tinted = diff.rgb * (_MaskColor.rgb * 2.0);
			fixed mask = 1.0 - diff.a;
			fixed3 col = lerp(diff.rgb, tinted, mask);

			if (_WorldUVMultipllier > 0.001) {
				fixed4 detail = tex2D(_DetailMap, IN.worldPos.xz * _WorldUVMultipllier);
				col *= detail.rgb * 2.0;
			}

			o.Albedo = col;
			o.Metallic = _Metallic;
			o.Smoothness = 0.85;
			o.Alpha = 1.0;
		}
		ENDCG
	}
	Fallback "Diffuse"
}