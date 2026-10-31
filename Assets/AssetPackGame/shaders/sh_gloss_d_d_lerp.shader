Shader "Overcooked_2/OC2_gloss_d_d_lerp" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_Metallic ("Metallic", Float) = 0.04
		_Roughness ("Roughness", Float) = 0.5
		_Blend ("Blend", Range(0, 1)) = 1
		_DiffuseMap2 ("Diffuse Map 2", 2D) = "white" {}
		_DetailMap ("Detail Map", 2D) = "gray" {}
		_WorldUVMultipllier ("World UV Multipllier", Range(0, 10)) = 0
		_WorldUVRotator ("World UV Rotator", Range(0, 6.4)) = 0
		_colourmultiplier ("colour multiplier", Color) = (1,1,1,1)
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _DiffuseMap;
		sampler2D _DiffuseMap2;
		sampler2D _DetailMap;
		half _Metallic;
		half _Roughness;
		half _Blend;
		half _WorldUVMultipllier;
		half _WorldUVRotator;
		fixed4 _colourmultiplier;

		struct Input {
			float2 uv_DiffuseMap;
			float2 uv_DiffuseMap2;
			float3 worldPos;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 d1 = tex2D(_DiffuseMap, IN.uv_DiffuseMap);
			fixed4 d2 = tex2D(_DiffuseMap2, IN.uv_DiffuseMap);
			fixed4 col = lerp(d1, d2, saturate(_Blend)) * _colourmultiplier;

			if (_WorldUVMultipllier > 0.001) {
				float2 detailUV = IN.worldPos.xz * _WorldUVMultipllier;
				fixed4 detail = tex2D(_DetailMap, detailUV);
				col.rgb *= (detail.rgb * 2.0);
			}

			o.Albedo = col.rgb;
			o.Metallic = _Metallic;
			o.Smoothness = 1.0 - saturate(_Roughness);
			o.Alpha = col.a;
		}
		ENDCG
	}
	Fallback "Diffuse"
}