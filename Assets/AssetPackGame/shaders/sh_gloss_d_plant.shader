Shader "Overcooked_2/OC2_gloss_d_plant" {
	Properties {
		_Metallic ("Metallic", Float) = 0.04
		_Roughness ("Roughness", Float) = 0.5
		_BlendWidth ("Blend Width", Float) = 0.1
		_BlendHeight ("Blend Height", Float) = 0
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_MaskColour ("Mask Colour", Color) = (0.5019608,0.5019608,0.5019608,1)
		_BlendColour ("Blend Colour", Color) = (0.5,0.5,0.5,1)
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _DiffuseMap;
		fixed4 _MaskColour;
		fixed4 _BlendColour;
		half _Metallic;
		half _Roughness;
		half _BlendWidth;
		half _BlendHeight;

		struct Input {
			float2 uv_DiffuseMap;
			float3 worldPos;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 diff = tex2D(_DiffuseMap, IN.uv_DiffuseMap);

			fixed3 tinted = diff.rgb * (_MaskColour.rgb * 2.0);
			fixed mask = 1.0 - diff.a;
			fixed3 baseCol = lerp(diff.rgb, tinted, mask);

			if (_BlendWidth > 0.0001) {
				float blendFactor = saturate((_BlendHeight - IN.worldPos.y) / _BlendWidth);
				baseCol = lerp(baseCol, _BlendColour.rgb, blendFactor);
			}

			o.Albedo = baseCol;
			o.Metallic = _Metallic;
			o.Smoothness = 1.0 - saturate(_Roughness);
			o.Alpha = 1.0;
		}
		ENDCG
	}
	Fallback "Diffuse"
}