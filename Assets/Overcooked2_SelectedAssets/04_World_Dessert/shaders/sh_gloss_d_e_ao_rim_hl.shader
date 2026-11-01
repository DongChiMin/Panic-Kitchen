Shader "Overcooked_2/OC2_gloss_d_e_ao_rim_hl" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_MaskColor ("Mask Color", Color) = (0.5019608,0.5019608,0.5019608,1)
		_SAORRoughnessGMetallicBAO ("SAO (R-Roughness G-Metallic B-AO)", 2D) = "white" {}
		_RimPower ("Rim Power", Float) = 1
		_RimIntensity ("Rim Intensity", Float) = 1.3
		_Metallic ("Metallic", Range(0, 1)) = 0.04
		_Roughness ("Roughness", Range(0, 1)) = 0.5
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
		sampler2D _SAORRoughnessGMetallicBAO;
		fixed4 _MaskColor;
		half _Metallic;
		half _Roughness;
		half _Brightness;
		fixed4 _highlight_colour;
		half _RimPower;
		half _RimIntensity;

		struct Input {
			float2 uv_DiffuseMap;
			float2 uv_SAORRoughnessGMetallicBAO;
			float3 viewDir;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 diff = tex2D(_DiffuseMap, IN.uv_DiffuseMap);

			fixed3 tinted = diff.rgb * (_MaskColor.rgb * 2.0);
			fixed mask = 1.0 - diff.a;
			o.Albedo = lerp(diff.rgb, tinted, mask);

			fixed4 sao = tex2D(_SAORRoughnessGMetallicBAO, IN.uv_SAORRoughnessGMetallicBAO);
			half roughness = (sao.r < 0.99 || sao.g > 0.01) ? sao.r : _Roughness;
			half metallic = (sao.r < 0.99 || sao.g > 0.01) ? sao.g : _Metallic;
			half ao = sao.b;

			o.Metallic = saturate(metallic);
			o.Smoothness = 1.0 - saturate(roughness);
			o.Occlusion = ao;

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