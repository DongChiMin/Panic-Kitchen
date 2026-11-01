Shader "Overcooked_2/OC2_gloss_preview" {
	Properties {
		_BumpMap ("Normal Map", 2D) = "bump" {}
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		[MaterialToggle] _DiffusePreview ("Diffuse Preview", Float) = 0
		_MaskColor ("Mask Color", Vector) = (0.5019608,0.5019608,0.5019608,1)
		_DetailMap ("Detail Map", 2D) = "gray" {}
		_WorldUVMultipllier ("World UV Multipllier", Range(0, 10)) = 0
		_WorldUVRotator ("World UV Rotator", Range(0, 6.4)) = 0
		[MaterialToggle] _DetailPreview ("Detail Preview", Float) = 0
		_Roughness ("Roughness", Range(0, 1)) = 0.8
		[MaterialToggle] _UseRoughnessTexture ("Use Roughness Texture", Float) = 0
		_Metallic ("Metallic", Range(0, 1)) = 0.04
		[MaterialToggle] _UseMetallicTexture ("Use Metallic Texture", Float) = 0
		_SAORRoughnessGMetallicBAOAEmission ("SAO (R-Roughness G-Metallic B-AO A-Emission)", 2D) = "white" {}
		[MaterialToggle] _PreviewAO ("Preview AO", Float) = 0
		_EmissionColour ("Emission Colour", Vector) = (1,1,1,1)
		[MaterialToggle] _PreviewEmission ("Preview Emission", Float) = 0
		_Reflection_Cubemap ("Reflection_Cubemap", Cube) = "_Skybox" {}
		_ReflectionCubemap_Preivew ("Reflection Cubemap_Preivew", Range(0, 1)) = 0
		[MaterialToggle] _RimPreview ("Rim Preview", Float) = 0
		_RimPower ("Rim Power", Float) = 1
		_RimIntensity ("Rim Intensity", Float) = 1.3
		_Brightness ("Brightness", Range(0, 1)) = 0
		_highlight_colour ("highlight_colour", Vector) = (0.9117647,0.8719588,0.7843858,1)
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
		fixed4 _EmissionColour;
		half _RimPower;
		half _RimIntensity;
		half _Brightness;
		fixed4 _highlight_colour;

		struct Input {
			float2 uv_DiffuseMap;
			float2 uv_BumpMap;
			float3 worldPos;
			float3 viewDir;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 diff = tex2D(_DiffuseMap, IN.uv_DiffuseMap);

			fixed3 tint = _MaskColor.rgb * 2.0;
			fixed3 tinted = diff.rgb * tint;
			fixed3 baseCol = lerp(tinted, diff.rgb, diff.a);

			if (_WorldUVMultipllier > 0.001) {
				float2 detailUV = IN.worldPos.xz * _WorldUVMultipllier;
				fixed4 detail = tex2D(_DetailMap, detailUV);
				baseCol *= (detail.rgb * 2.0);
			}

			o.Albedo = baseCol;
			o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_BumpMap));
			o.Metallic = _Metallic;
			o.Smoothness = 1.0 - saturate(_Roughness);

			fixed3 highlight = _highlight_colour.rgb * _Brightness;
			float3 nV = normalize(IN.viewDir);
			half rim = 1.0 - saturate(dot(nV, o.Normal));
			fixed3 rimLight = pow(rim, max(0.01, _RimPower)) * _RimIntensity * fixed3(1, 1, 1) * 0.5;

			o.Emission = highlight + rimLight;
			o.Alpha = diff.a;
		}
		ENDCG
	}
	Fallback "Standard"
}