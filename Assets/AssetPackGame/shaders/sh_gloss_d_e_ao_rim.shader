Shader "Overcooked_2/OC2_gloss_d_e_ao_rim" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_MaskColor ("Mask Color", Vector) = (0.5019608,0.5019608,0.5019608,1)
		_SAORRoughnessGMetallicBAO ("SAO (R-Roughness G-Metallic B-AO)", 2D) = "white" {}
		_RimPower ("Rim Power", Float) = 1
		_RimIntensity ("Rim Intensity", Float) = 1.3
		_Metallic ("Metallic", Float) = 0.04
		_Roughness ("Roughness", Float) = 0.5
	}
	SubShader {
		Tags { "RenderType"="Opaque" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _DiffuseMap;
		sampler2D _SAORRoughnessGMetallicBAO;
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
			fixed4 sao = tex2D(_SAORRoughnessGMetallicBAO, IN.uv_DiffuseMap);

			fixed3 tint = _MaskColor.rgb * 2.0;
			fixed3 tinted = diff.rgb * tint;
			o.Albedo = lerp(tinted, diff.rgb, diff.a);

			o.Metallic = _Metallic * sao.g;
			o.Smoothness = (1.0 - saturate(_Roughness)) * (1.0 - sao.r);
			o.Occlusion = sao.b;

			float3 nV = normalize(IN.viewDir);
			half rim = 1.0 - saturate(dot(nV, o.Normal));
			fixed3 rimLight = pow(rim, max(0.01, _RimPower)) * _RimIntensity * fixed3(1, 1, 1) * 0.5;

			o.Emission = rimLight;
			o.Alpha = diff.a;
		}
		ENDCG
	}
	Fallback "Standard"
}