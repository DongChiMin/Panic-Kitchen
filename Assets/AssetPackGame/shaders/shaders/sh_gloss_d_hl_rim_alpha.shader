Shader "Overcooked_2/OC2_gloss_d_hl_rim_alpha" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_MaskColor ("Mask Color", Color) = (0.5019608,0.5019608,0.5019608,1)
		_Metallic ("Metallic", Range(0, 1)) = 0.04
		_Roughness ("Roughness", Range(0, 1)) = 0.5
		_Brightness ("Brightness", Range(0, 1)) = 0
		_highlight_colour ("highlight_colour", Color) = (0.9117647,0.8719588,0.7843858,1)
		_RimPower ("Rim Power", Float) = 1
		_RimIntensity ("Rim Intensity", Float) = 1.3
		_Alpha ("Alpha", Range(0, 1)) = 1
		_Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "RenderType"="Transparent" "Queue"="Transparent" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard alpha:fade fullforwardshadows
		#pragma target 3.0

		sampler2D _DiffuseMap;
		fixed4 _MaskColor;
		half _Metallic;
		half _Roughness;
		half _Brightness;
		fixed4 _highlight_colour;
		half _RimPower;
		half _RimIntensity;
		half _Alpha;

		struct Input {
			float2 uv_DiffuseMap;
			float3 viewDir;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 diff = tex2D(_DiffuseMap, IN.uv_DiffuseMap);

			fixed3 tinted = diff.rgb * (_MaskColor.rgb * 2.0);
			o.Albedo = tinted;

			o.Metallic = saturate(_Metallic);
			o.Smoothness = 1.0 - saturate(_Roughness);

			half rim = 1.0 - saturate(dot(normalize(IN.viewDir), o.Normal));
			half rimTerm = pow(rim, max(_RimPower, 0.1)) * _RimIntensity;
			half3 rimColor = _highlight_colour.rgb * rimTerm * 0.4;

			o.Emission = _highlight_colour.rgb * _Brightness + rimColor;
			o.Alpha = diff.a * _Alpha;
		}
		ENDCG
	}
	FallBack "Transparent/Cutout/Diffuse"
	CustomEditor "ShaderForgeMaterialInspector"
}