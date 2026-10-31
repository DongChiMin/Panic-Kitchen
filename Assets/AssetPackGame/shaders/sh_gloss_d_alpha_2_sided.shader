Shader "Overcooked_2/OC2_gloss_d_alpha_2_sided" {
	Properties {
		_MainTex ("MainTex", 2D) = "white" {}
		_Metallic ("Metallic", Range(0, 1)) = 0.04
		_Roughness ("Roughness", Range(0, 1)) = 0.5
		_Brightness ("Brightness", Range(0, 1)) = 0
		_highlight_colour ("highlight_colour", Color) = (0.9117647,0.8719588,0.7843858,1)
		_Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
		LOD 200
		Cull Off

		CGPROGRAM
		#pragma surface surf Standard alphatest:_Cutoff fullforwardshadows
		#pragma target 3.0

		sampler2D _MainTex;
		half _Metallic;
		half _Roughness;
		half _Brightness;
		fixed4 _highlight_colour;

		struct Input {
			float2 uv_MainTex;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 c = tex2D(_MainTex, IN.uv_MainTex);
			o.Albedo = c.rgb;
			o.Metallic = saturate(_Metallic);
			o.Smoothness = 1.0 - saturate(_Roughness);
			o.Emission = _highlight_colour.rgb * _Brightness;
			o.Alpha = c.a;
		}
		ENDCG
	}
	FallBack "Transparent/Cutout/Diffuse"
	CustomEditor "ShaderForgeMaterialInspector"
}