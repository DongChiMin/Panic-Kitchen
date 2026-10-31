Shader "Overcooked_2/OC2_d_alpha" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_ColourMultiplier ("Colour Multiplier", Color) = (0.9333334,0.9529412,0.9568628,1)
		_Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows alphatest:_Cutoff
		#pragma target 3.0

		sampler2D _DiffuseMap;
		fixed4 _ColourMultiplier;

		struct Input {
			float2 uv_DiffuseMap;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 diff = tex2D(_DiffuseMap, IN.uv_DiffuseMap) * _ColourMultiplier;
			o.Albedo = diff.rgb;
			o.Metallic = 0.04;
			o.Smoothness = 0.5;
			o.Alpha = diff.a;
		}
		ENDCG
	}
	Fallback "Diffuse"
}