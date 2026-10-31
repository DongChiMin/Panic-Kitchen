Shader "Overcooked_2/OC2_gloss_d_d_lerp_water" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_Metallic ("Metallic", Float) = 0.04
		_Roughness ("Roughness", Float) = 0.5
		_Blend ("Blend", Range(0, 1)) = 1
		_DiffuseMap2 ("Diffuse Map 2", 2D) = "white" {}
		_DetailMap ("Detail Map", 2D) = "gray" {}
		_WorldUVMultipllier ("World UV Multipllier", Range(0, 10)) = 0
		_colourmultiplier ("colour multiplier", Color) = (1,1,1,1)
		_distortion ("distortion", 2D) = "white" {}
		_DistortionIntensity ("Distortion Intensity", Float) = 0
		_DistortionScale ("Distortion Scale", Float) = 0
		_scroll_speed ("scroll_speed", Float) = -0.5
		_DetailMap_2 ("Detail Map_2", 2D) = "gray" {}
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
		fixed4 _colourmultiplier;
		half _scroll_speed;

		struct Input {
			float2 uv_DiffuseMap;
			float2 uv_DiffuseMap2;
			float3 worldPos;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			float2 uvScroll = float2(0, _Time.y * _scroll_speed * 0.2);
			fixed4 d1 = tex2D(_DiffuseMap, IN.uv_DiffuseMap + uvScroll);
			fixed4 d2 = tex2D(_DiffuseMap2, IN.uv_DiffuseMap2 + uvScroll);
			fixed4 col = lerp(d1, d2, saturate(_Blend)) * _colourmultiplier;

			if (_WorldUVMultipllier > 0.001) {
				float2 detailUV = IN.worldPos.xz * _WorldUVMultipllier;
				fixed4 detail = tex2D(_DetailMap, detailUV);
				col.rgb *= (detail.rgb * 2.0);
			}

			o.Albedo = col.rgb;
			o.Metallic = _Metallic;
			o.Smoothness = 1.0 - saturate(_Roughness);
			o.Alpha = 1.0;
		}
		ENDCG
	}
	Fallback "Diffuse"
}