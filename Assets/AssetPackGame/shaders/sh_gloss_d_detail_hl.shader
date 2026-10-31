Shader "Overcooked_2/OC2_gloss_d_detail_hl" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_MaskColour ("Mask Colour", Color) = (0.5019608,0.5019608,0.5019608,1)
		_Metallic ("Metallic", Float) = 0.04
		_Roughness ("Roughness", Float) = 0.5
		_DetailMap ("Detail Map", 2D) = "gray" {}
		_WorldUVMultiplier ("World UV Multiplier", Range(0, 10)) = 0
		_WorldUVRotator ("World UV Rotator", Range(0, 6.4)) = 0
		_Brightness ("Brightness", Range(0, 1)) = 0
		_highlight_colour ("highlight_colour", Color) = (0.9117647,0.8719588,0.7843858,1)
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _DiffuseMap;
		sampler2D _DetailMap;
		fixed4 _MaskColour;
		half _Metallic;
		half _Roughness;
		half _WorldUVMultiplier;
		half _WorldUVRotator;
		half _Brightness;
		fixed4 _highlight_colour;

		struct Input {
			float2 uv_DiffuseMap;
			float3 worldPos;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 diff = tex2D(_DiffuseMap, IN.uv_DiffuseMap);

			fixed3 tinted = diff.rgb * (_MaskColour.rgb * 2.0);
			fixed mask = 1.0 - diff.a;
			fixed3 baseCol = lerp(diff.rgb, tinted, mask);

			if (_WorldUVMultiplier > 0.001) {
				float2 detailUV = IN.worldPos.xz * _WorldUVMultiplier;
				fixed4 detail = tex2D(_DetailMap, detailUV);
				baseCol *= (detail.rgb * 2.0);
			}

			o.Albedo = baseCol;
			o.Metallic = _Metallic;
			o.Smoothness = 1.0 - saturate(_Roughness);
			o.Emission = _highlight_colour.rgb * _Brightness;
			o.Alpha = 1.0;
		}
		ENDCG
	}
	Fallback "Diffuse"
}