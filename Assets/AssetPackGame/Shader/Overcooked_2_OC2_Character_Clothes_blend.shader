Shader "Overcooked_2/OC2_Character_Clothes_blend" {
	Properties {
		_BumpMap ("Normal Map", 2D) = "bump" {}
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_Roughness ("Roughness", Range(0, 1)) = 0.25
		_Metallic ("Metallic", Range(0, 1)) = 0.04
		_Brightness_Power ("Brightness_Power", Float) = 1
		_Brightness_Intensity ("Brightness_Intensity", Float) = 0.6
		_RimPower ("Rim Power", Float) = 1
		_RimIntensity ("Rim Intensity", Float) = 1
		_MaskColor ("Mask Color", Color) = (0.5019608,0.5019608,0.5019608,1)
		_Color ("Color", Color) = (0.5,0.5,0.5,1)
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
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
		fixed4 _Color;
		half _Metallic;
		half _Roughness;
		half _RimPower;
		half _RimIntensity;

		struct Input {
			float2 uv_DiffuseMap;
			float2 uv_BumpMap;
			float3 viewDir;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 diff = tex2D(_DiffuseMap, IN.uv_DiffuseMap) * _Color;

			fixed3 tinted = diff.rgb * (_MaskColor.rgb * 2.0);
			fixed mask = 1.0 - diff.a;
			o.Albedo = lerp(diff.rgb, tinted, mask);

			o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_BumpMap));

			o.Metallic = saturate(_Metallic);
			o.Smoothness = 1.0 - saturate(_Roughness);

			half rim = 1.0 - saturate(dot(normalize(IN.viewDir), o.Normal));
			half rimTerm = pow(rim, max(_RimPower, 0.1)) * _RimIntensity;
			o.Emission = rimTerm * 0.2;
			o.Alpha = 1.0;
		}
		ENDCG
	}
	FallBack "Overcooked_2/OC2_gloss_d"
	CustomEditor "ShaderForgeMaterialInspector"
}