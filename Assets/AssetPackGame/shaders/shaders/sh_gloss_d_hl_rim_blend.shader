Shader "Overcooked_2/OC2_gloss_d_hl_rim_blend" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_MaskColor ("Mask Color", Vector) = (0.5019608,0.5019608,0.5019608,1)
		_Metallic ("Metallic", Float) = 0.04
		_Roughness ("Roughness", Float) = 0.5
		_Brightness ("Brightness", Range(0, 1)) = 0
		_highlight_colour ("highlight_colour", Vector) = (0.9117647,0.8719588,0.7843858,1)
		_RimPower ("Rim Power", Float) = 1
		_RimIntensity ("Rim Intensity", Float) = 1.3
		_DiffuseMap2 ("Diffuse Map 2", 2D) = "white" {}
		_BlendFactor ("Blend Factor", Range(0, 1)) = 0
	}
	SubShader {
		Tags { "RenderType"="Opaque" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _DiffuseMap;
		sampler2D _DiffuseMap2;
		fixed4 _MaskColor;
		half _Metallic;
		half _Roughness;
		half _Brightness;
		fixed4 _highlight_colour;
		half _RimPower;
		half _RimIntensity;
		half _BlendFactor;

		struct Input {
			float2 uv_DiffuseMap;
			float2 uv_DiffuseMap2;
			float3 viewDir;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 col1 = tex2D(_DiffuseMap, IN.uv_DiffuseMap);
			fixed4 col2 = tex2D(_DiffuseMap2, IN.uv_DiffuseMap);
			fixed4 c = lerp(col1, col2, saturate(_BlendFactor));

			fixed3 tint = _MaskColor.rgb * 2.0;
			fixed3 tinted = c.rgb * tint;
			o.Albedo = lerp(tinted, c.rgb, c.a);

			o.Metallic = _Metallic;
			o.Smoothness = 1.0 - saturate(_Roughness);

			fixed3 highlight = _highlight_colour.rgb * _Brightness;
			float3 nV = normalize(IN.viewDir);
			half rim = 1.0 - saturate(dot(nV, o.Normal));
			fixed3 rimLight = pow(rim, max(0.01, _RimPower)) * _RimIntensity * fixed3(1, 1, 1) * 0.5;

			o.Emission = highlight + rimLight;
			o.Alpha = c.a;
		}
		ENDCG
	}
	Fallback "Standard"
}