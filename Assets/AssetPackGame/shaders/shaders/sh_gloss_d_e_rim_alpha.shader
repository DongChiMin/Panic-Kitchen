Shader "Overcooked_2/OC2_gloss_d_e_rim_alpha" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_MaskColor ("Mask Color", Color) = (0.5019608,0.5019608,0.5019608,1)
		_RimPower ("Rim Power", Float) = 1
		_RimIntensity ("Rim Intensity", Float) = 1.3
		_Metallic ("Metallic", Float) = 0.04
		_Roughness ("Roughness", Float) = 0.5
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows alphatest:_Cutoff
		#pragma target 3.0

		sampler2D _DiffuseMap;
		fixed4 _MaskColor;
		half _RimPower;
		half _RimIntensity;
		half _Metallic;
		half _Roughness;

		struct Input {
			float2 uv_DiffuseMap;
			float3 viewDir;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 diff = tex2D(_DiffuseMap, IN.uv_DiffuseMap);

			fixed3 tinted = diff.rgb * (_MaskColor.rgb * 2.0);
			fixed mask = 1.0 - diff.a;
			o.Albedo = lerp(diff.rgb, tinted, mask);

			o.Metallic = _Metallic;
			o.Smoothness = 1.0 - saturate(_Roughness);

			float3 nV = normalize(IN.viewDir);
			half rim = 1.0 - saturate(dot(nV, o.Normal));
			o.Emission = pow(rim, max(0.01, _RimPower)) * _RimIntensity * 0.5;
			o.Alpha = diff.a;
		}
		ENDCG
	}
	Fallback "Diffuse"
}