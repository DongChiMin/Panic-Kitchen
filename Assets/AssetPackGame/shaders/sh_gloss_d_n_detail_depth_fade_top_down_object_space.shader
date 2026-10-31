Shader "Overcooked_2/OC2_gloss_d_n_detail_depth_blend_top_down_object_space" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_MaskColor ("Mask Color", Color) = (0.5019608,0.5019608,0.5019608,1)
		_Metallic ("Metallic", Float) = 0.04
		_Roughness ("Roughness", Float) = 0.5
		_BumpMap ("Normal Map", 2D) = "bump" {}
		_DetailMap ("Detail Map", 2D) = "gray" {}
		_WorldUVMultipllier ("World UV Multipllier", Range(0, 1000)) = 0
		_WorldUVRotator ("World UV Rotator", Range(0, 6.4)) = 0
		_BlendColour ("Blend Colour", Color) = (0.5,0.5,0.5,1)
		_BlendWidth ("Blend Width", Float) = 0.1
		_BlendHeight ("Blend Height", Float) = 0
		_world_UV_multiplier ("world_UV_multiplier", Float) = 0
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _DiffuseMap;
		sampler2D _BumpMap;
		sampler2D _DetailMap;
		fixed4 _MaskColor;
		half _Metallic;
		half _Roughness;
		half _WorldUVMultipllier;
		half _WorldUVRotator;
		fixed4 _BlendColour;
		half _BlendWidth;
		half _BlendHeight;
		half _world_UV_multiplier;

		struct Input {
			float2 uv_DiffuseMap;
			float2 uv_BumpMap;
			float3 worldPos;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 diff = tex2D(_DiffuseMap, IN.uv_DiffuseMap);

			fixed3 tinted = diff.rgb * (_MaskColor.rgb * 2.0);
			fixed mask = 1.0 - diff.a;
			fixed3 baseCol = lerp(diff.rgb, tinted, mask);

			float mult = _world_UV_multiplier > 0.001 ? _world_UV_multiplier : _WorldUVMultipllier;
			if (mult > 0.001) {
				float2 detailUV = IN.worldPos.xz * mult;
				fixed4 detail = tex2D(_DetailMap, detailUV);
				baseCol *= (detail.rgb * 2.0);
			}

			if (_BlendWidth > 0.0001) {
				float blendFactor = saturate((_BlendHeight - IN.worldPos.y) / _BlendWidth);
				baseCol = lerp(baseCol, _BlendColour.rgb, blendFactor);
			}

			o.Albedo = baseCol;
			o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_BumpMap));
			o.Metallic = _Metallic;
			o.Smoothness = 1.0 - saturate(_Roughness);
			o.Alpha = 1.0;
		}
		ENDCG
	}
	Fallback "Diffuse"
}