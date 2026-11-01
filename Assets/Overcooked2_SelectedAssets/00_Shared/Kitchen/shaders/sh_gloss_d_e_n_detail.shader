Shader "Overcooked_2/OC2_gloss_d_e_n_detail" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_MaskColor ("Mask Color", Vector) = (0.5019608,0.5019608,0.5019608,1)
		_Metallic ("Metallic", Float) = 0.04
		_Roughness ("Roughness", Float) = 0.5
		_BumpMap ("Normal Map", 2D) = "bump" {}
		_DetailMap ("Detail Map", 2D) = "gray" {}
		_WorldUVMultipllier ("World UV Multipllier", Range(0, 10)) = 0
		_WorldUVRotator ("World UV Rotator", Range(0, 6.4)) = 0
		_EmissiveColour ("Emissive Colour", Vector) = (0.5,0.5,0.5,1)
	}
	SubShader {
		Tags { "RenderType"="Opaque" }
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
		fixed4 _EmissiveColour;

		struct Input {
			float2 uv_DiffuseMap;
			float2 uv_BumpMap;
			float3 worldPos;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 diff = tex2D(_DiffuseMap, IN.uv_DiffuseMap);

			fixed3 tint = _MaskColor.rgb * 2.0;
			fixed3 tinted = diff.rgb * tint;
			fixed3 baseCol = lerp(tinted, diff.rgb, diff.a);

			float mult = _WorldUVMultipllier > 0.001 ? _WorldUVMultipllier : 1.0;
			float2 detailUV = IN.worldPos.xz * mult;
			fixed4 detail = tex2D(_DetailMap, detailUV);
			baseCol *= (detail.rgb * 2.0);

			o.Albedo = baseCol;
			o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_BumpMap));
			o.Metallic = _Metallic;
			o.Smoothness = 1.0 - saturate(_Roughness);
			o.Emission = _EmissiveColour.rgb * 0.1;
			o.Alpha = diff.a;
		}
		ENDCG
	}
	Fallback "Standard"
}