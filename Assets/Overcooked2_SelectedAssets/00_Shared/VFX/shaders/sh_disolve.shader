Shader "Overcooked_2/OC2_disolve" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_ColourMultiplier ("Colour Multiplier", Color) = (0.9333334,0.9529412,0.9568628,1)
		_Alpha_Test ("Alpha_Test (Noise)", 2D) = "white" {}
		_Alpha_Threshold ("Alpha_Threshold", Range(0, 1)) = 0
		_alpha_multiplier ("alpha_multiplier", Float) = 0
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows alphatest:_Cutoff
		#pragma target 3.0

		sampler2D _DiffuseMap;
		sampler2D _Alpha_Test;
		fixed4 _ColourMultiplier;
		half _Alpha_Threshold;

		struct Input {
			float2 uv_DiffuseMap;
			float2 uv_Alpha_Test;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 noise = tex2D(_Alpha_Test, IN.uv_Alpha_Test);
			clip(noise.r - _Alpha_Threshold);

			fixed4 diff = tex2D(_DiffuseMap, IN.uv_DiffuseMap) * _ColourMultiplier;
			o.Albedo = diff.rgb;
			o.Metallic = 0.04;
			o.Smoothness = 0.5;

			// Glow edge on dissolve threshold
			float edge = 1.0 - saturate((noise.r - _Alpha_Threshold) / 0.1);
			o.Emission = edge * fixed3(1.0, 0.5, 0.1) * 2.0;

			o.Alpha = diff.a;
		}
		ENDCG
	}
	Fallback "Diffuse"
}