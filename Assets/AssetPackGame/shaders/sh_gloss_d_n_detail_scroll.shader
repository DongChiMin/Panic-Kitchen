Shader "Overcooked_2/OC2_gloss_d_n_detail_scroll" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_MaskColor ("Mask Color", Color) = (0.5019608,0.5019608,0.5019608,1)
		_Metallic ("Metallic", Float) = 0.04
		_Roughness ("Roughness", Float) = 0.5
		_BumpMap ("Normal Map", 2D) = "bump" {}
		_DetailMap ("Detail Map", 2D) = "gray" {}
		_WorldUVMultipllier ("World UV Multipllier", Range(0, 10)) = 0
		_ScrollSpeed ("Scroll Speed", Float) = 0.4
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _DiffuseMap;
		sampler2D _BumpMap;
		sampler2D _DetailMap;
		fixed4 _MaskColor;
		half _Metallic;
		half _Roughness;
		half _WorldUVMultipllier;
		half _ScrollSpeed;

		struct Input {
			float2 uv_DiffuseMap;
			float2 uv_BumpMap;
			float3 worldPos;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			float2 uv = IN.uv_DiffuseMap + float2(0, _Time.y * _ScrollSpeed);
			fixed4 diff = tex2D(_DiffuseMap, uv);

			fixed3 tinted = diff.rgb * (_MaskColor.rgb * 2.0);
			fixed mask = 1.0 - diff.a;
			fixed3 baseCol = lerp(diff.rgb, tinted, mask);

			if (_WorldUVMultipllier > 0.001) {
				float2 detailUV = IN.worldPos.xz * _WorldUVMultipllier;
				fixed4 detail = tex2D(_DetailMap, detailUV);
				baseCol *= (detail.rgb * 2.0);
			}

			o.Albedo = baseCol;
			float2 bumpUV = IN.uv_BumpMap + float2(0, _Time.y * _ScrollSpeed);
			o.Normal = UnpackNormal(tex2D(_BumpMap, bumpUV));
			o.Metallic = _Metallic;
			o.Smoothness = 1.0 - saturate(_Roughness);
			o.Alpha = 1.0;
		}
		ENDCG
	}
	Fallback "Diffuse"
}