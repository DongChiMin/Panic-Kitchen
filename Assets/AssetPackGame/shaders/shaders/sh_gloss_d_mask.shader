Shader "Overcooked_2/OC2_gloss_d_mask" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_MaskColor ("Mask Color", Color) = (0.5019608,0.5019608,0.5019608,1)
		_Metallic ("Metallic", Range(0, 1)) = 0.04
		_Roughness ("Roughness", Range(0, 1)) = 0.5
		_Metallic2 ("Metallic 2", Range(0, 1)) = 0.5
		_Roughness2 ("Roughness 2", Range(0, 1)) = 1
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _DiffuseMap;
		fixed4 _MaskColor;
		half _Metallic;
		half _Roughness;
		half _Metallic2;
		half _Roughness2;

		struct Input {
			float2 uv_DiffuseMap;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 diff = tex2D(_DiffuseMap, IN.uv_DiffuseMap);

			fixed3 tinted = diff.rgb * (_MaskColor.rgb * 2.0);
			fixed mask = 1.0 - diff.a;
			o.Albedo = lerp(diff.rgb, tinted, mask);

			o.Metallic = lerp(saturate(_Metallic), saturate(_Metallic2), mask);
			o.Smoothness = 1.0 - lerp(saturate(_Roughness), saturate(_Roughness2), mask);
			o.Alpha = 1.0;
		}
		ENDCG
	}
	FallBack "Overcooked_2/OC2_gloss_d"
	CustomEditor "ShaderForgeMaterialInspector"
}