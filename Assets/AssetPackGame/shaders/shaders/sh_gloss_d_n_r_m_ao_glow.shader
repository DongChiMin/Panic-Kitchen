Shader "Overcooked_2/OC2_gloss_d_n_r_m_ao_glow" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_MaskColor ("Mask Color", Color) = (0.5019608,0.5019608,0.5019608,1)
		_BumpMap ("Normal Map", 2D) = "bump" {}
		_SAORRoughnessGMetallicBAO ("SAO (R-Roughness G-Metallic B-AO)", 2D) = "white" {}
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _DiffuseMap;
		sampler2D _BumpMap;
		sampler2D _SAORRoughnessGMetallicBAO;
		fixed4 _MaskColor;

		struct Input {
			float2 uv_DiffuseMap;
			float2 uv_BumpMap;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 diff = tex2D(_DiffuseMap, IN.uv_DiffuseMap);
			fixed4 sao = tex2D(_SAORRoughnessGMetallicBAO, IN.uv_DiffuseMap);

			fixed3 tinted = diff.rgb * (_MaskColor.rgb * 2.0);
			fixed mask = 1.0 - diff.a;
			o.Albedo = lerp(diff.rgb, tinted, mask);

			o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_BumpMap));
			o.Metallic = sao.g;
			o.Smoothness = 1.0 - saturate(sao.r);
			o.Occlusion = sao.b;
			o.Emission = diff.rgb * (1.0 - diff.a) * 1.5;
			o.Alpha = 1.0;
		}
		ENDCG
	}
	Fallback "Diffuse"
}