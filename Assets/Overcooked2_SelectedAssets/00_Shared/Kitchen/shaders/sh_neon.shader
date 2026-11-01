Shader "Overcooked_2/OC2_neon" {
	Properties {
		_MaskColor ("Mask Color", Color) = (1,0,0,1)
		_Metallic ("Metallic", Float) = 0.04
		_Roughness ("Roughness", Float) = 0.5
		_node_5400 ("Emission Multiplier", Float) = 2
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		fixed4 _MaskColor;
		half _Metallic;
		half _Roughness;
		half _node_5400;

		struct Input {
			float3 worldPos;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			o.Albedo = _MaskColor.rgb * 0.2;
			o.Metallic = _Metallic;
			o.Smoothness = 1.0 - saturate(_Roughness);
			o.Emission = _MaskColor.rgb * max(1.0, _node_5400);
			o.Alpha = 1.0;
		}
		ENDCG
	}
	Fallback "Diffuse"
}