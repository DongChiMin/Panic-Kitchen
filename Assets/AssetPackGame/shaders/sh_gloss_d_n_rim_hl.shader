Shader "Overcooked_2/OC2_gloss_d_n_rim_hl" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_MaskColor ("Mask Color", Color) = (0.5019608,0.5019608,0.5019608,1)
		_Metallic ("Metallic", Range(0, 1)) = 0.04
		_Roughness ("Roughness", Range(0, 1)) = 0.5
		_RimPower ("Rim Power", Float) = 1
		_RimIntensity ("Rim Intensity", Float) = 1.3
		_BumpMap ("Normal Map", 2D) = "bump" {}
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
		sampler2D _BumpMap;
		fixed4 _MaskColor;
		half _Metallic;
		half _Roughness;
		half _Brightness;
		fixed4 _highlight_colour;
		half _RimPower;
		half _RimIntensity;

		struct Input {
			float2 uv_DiffuseMap;
			float2 uv_BumpMap;
			float3 viewDir;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 diff = tex2D(_DiffuseMap, IN.uv_DiffuseMap);

			fixed3 tinted = diff.rgb * (_MaskColor.rgb * 2.0);
			fixed mask = 1.0 - diff.a;
			o.Albedo = lerp(diff.rgb, tinted, mask);

			o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_BumpMap));

			o.Metallic = saturate(_Metallic);
			o.Smoothness = 1.0 - saturate(_Roughness);

			half rim = 1.0 - saturate(dot(normalize(IN.viewDir), o.Normal));
			half rimTerm = pow(rim, max(_RimPower, 0.1)) * _RimIntensity;
			half3 rimColor = _highlight_colour.rgb * rimTerm * 0.4;

			o.Emission = _highlight_colour.rgb * _Brightness + rimColor;
			o.Alpha = 1.0;
		}
		ENDCG
	}
	FallBack "Overcooked_2/OC2_gloss_d"
	CustomEditor "ShaderForgeMaterialInspector"
}