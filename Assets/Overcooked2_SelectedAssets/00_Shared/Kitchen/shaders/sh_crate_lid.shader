Shader "Overcooked_2/OC2_crate_lid" {
	Properties {
		_MainTex ("MainTex", 2D) = "white" {}
		_Brightness ("Brightness", Range(0, 1)) = 0
		_highlight_colour ("highlight_colour", Vector) = (0.9117647,0.8719588,0.7843858,1)
		_Emission_slider ("Emission_slider", Range(0, 1)) = 0
		_diffuse_slider ("diffuse_slider", Range(0, 1)) = 0
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "RenderType"="Opaque" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _MainTex;
		half _Brightness;
		fixed4 _highlight_colour;
		half _Emission_slider;
		half _diffuse_slider;

		struct Input {
			float2 uv_MainTex;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 c = tex2D(_MainTex, IN.uv_MainTex);
			o.Albedo = c.rgb;
			o.Metallic = 0.0;
			o.Smoothness = 0.5;

			fixed3 highlight = _highlight_colour.rgb * _Brightness;
			fixed3 emission = c.rgb * _Emission_slider;
			o.Emission = highlight + emission;
			o.Alpha = c.a;
		}
		ENDCG
	}
	Fallback "Standard"
}