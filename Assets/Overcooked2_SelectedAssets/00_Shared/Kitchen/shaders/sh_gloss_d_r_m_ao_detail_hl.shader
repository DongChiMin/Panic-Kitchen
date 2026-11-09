Shader "Overcooked_2/OC2_gloss_d_n_r_m_ao_detail_hl" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_MaskColor ("Mask Color", Color) = (0.5019608,0.5019608,0.5019608,1)
		_DetailMap ("Detail Map", 2D) = "gray" {}
		_WorldUVMultipllier ("World UV Multipllier", Range(0, 10)) = 0
		_WorldUVRotator ("World UV Rotator", Range(0, 6.4)) = 0
		_SAORRoughnessGMetallicBAOAEmission ("SAO (R-Roughness G-Metallic B-AO A-Emission)", 2D) = "white" {}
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
		sampler2D _DetailMap;
		sampler2D _SAORRoughnessGMetallicBAOAEmission;
		fixed4 _MaskColor;
		half _WorldUVMultipllier;
		half _WorldUVRotator;
		half _Brightness;
		fixed4 _highlight_colour;

		struct Input {
			float2 uv_DiffuseMap;
			float3 worldPos;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 diff = tex2D(_DiffuseMap, IN.uv_DiffuseMap);
			fixed4 sao = tex2D(_SAORRoughnessGMetallicBAOAEmission, IN.uv_DiffuseMap);

			fixed3 tinted = diff.rgb * (_MaskColor.rgb * 2.0);
			fixed mask = 1.0 - diff.a;
			fixed3 baseCol = lerp(diff.rgb, tinted, mask);

			if (_WorldUVMultipllier > 0.001) {
				float2 detailUV = IN.worldPos.xz * _WorldUVMultipllier;
				fixed4 detail = tex2D(_DetailMap, detailUV);
				baseCol *= (detail.rgb * 2.0);
			}

			o.Albedo = baseCol;
			o.Metallic = sao.g;
			o.Smoothness = 1.0 - saturate(sao.r);
			o.Occlusion = sao.b;

			fixed3 highlight = _highlight_colour.rgb * _Brightness;
			fixed3 emission = baseCol * sao.a;
			o.Emission = highlight + emission;
			o.Alpha = 1.0;
		}
		ENDCG
	}
	Fallback "Diffuse"
}