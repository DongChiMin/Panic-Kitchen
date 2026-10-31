Shader "Overcooked_2/OC2_gloss_d_r_m_ao_hl_rim" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_MaskColor ("Mask Color", Color) = (0.5019608,0.5019608,0.5019608,1)
		_SAORRoughnessGMetallicBAO ("SAO (R-Roughness G-Metallic B-AO)", 2D) = "white" {}
		_RimPower ("Rim Power", Float) = 1
		_RimIntensity ("Rim Intensity", Float) = 1.3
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
		half _RimPower;
		half _RimIntensity;
		half _Brightness;
		fixed4 _highlight_colour;

		struct Input {
			float2 uv_DiffuseMap;
			float3 viewDir;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 diff = tex2D(_DiffuseMap, IN.uv_DiffuseMap);
			fixed4 sao = tex2D(_SAORRoughnessGMetallicBAO, IN.uv_DiffuseMap);

			fixed3 tinted = diff.rgb * (_MaskColor.rgb * 2.0);
			fixed mask = 1.0 - diff.a;
			o.Albedo = lerp(diff.rgb, tinted, mask);

			o.Metallic = sao.g;
			o.Smoothness = 1.0 - saturate(sao.r);
			o.Occlusion = sao.b;

			fixed3 highlight = _highlight_colour.rgb * _Brightness;
			float3 nV = normalize(IN.viewDir);
			half rim = 1.0 - saturate(dot(nV, o.Normal));
			fixed3 rimLight = pow(rim, max(0.01, _RimPower)) * _RimIntensity * 0.5;

			o.Emission = highlight + rimLight;
			o.Alpha = 1.0;
		}
		ENDCG
	}
	Fallback "Diffuse"
}