Shader "Overcooked_2/OC2_gloss_d_r_m_ao_detail" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_MaskColor ("Mask Color", Color) = (0.5019608,0.5019608,0.5019608,1)
		_DetailMap ("Detail Map", 2D) = "gray" {}
		_WorldUVMultipllier ("World UV Multipllier", Range(0, 10)) = 0
		_WorldUVRotator ("World UV Rotator", Range(0, 6.4)) = 0
		_SAORRoughnessGMetallicBAOAEmission ("SAO (R-Roughness G-Metallic B-AO A-Emission)", 2D) = "white" {}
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
			o.Emission = baseCol * sao.a;
			o.Alpha = 1.0;
		}
		ENDCG
	}
	Fallback "Diffuse"
}