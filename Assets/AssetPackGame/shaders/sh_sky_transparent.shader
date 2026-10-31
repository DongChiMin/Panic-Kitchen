Shader "Overcooked_2/OC2_sky_Transparent" {
	Properties {
		_DiffuseMap_2 ("Diffuse Map_2", 2D) = "white" {}
		_DiffuseMap_1 ("Diffuse Map_1", 2D) = "white" {}
		_Storm_Slider ("Storm_Slider", Range(0, 1)) = 0
		_ground_d ("ground_d", 2D) = "white" {}
		_sky_colour ("sky_colour", Color) = (0,0.549024,0.9117647,0)
		_ground_speed ("ground_speed", Float) = 1
		_Opacity ("Opacity", Float) = 0
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "Queue"="Transparent-20" "RenderType"="Transparent" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Unlit alpha:fade

		half4 LightingUnlit (SurfaceOutput s, half3 lightDir, half atten) {
			return half4(s.Albedo, s.Alpha);
		}

		sampler2D _DiffuseMap_1;
		sampler2D _DiffuseMap_2;
		fixed4 _sky_colour;
		half _Storm_Slider;
		half _Opacity;

		struct Input {
			float2 uv_DiffuseMap_1;
			float2 uv_DiffuseMap_2;
		};

		void surf (Input IN, inout SurfaceOutput o) {
			fixed4 sky1 = tex2D(_DiffuseMap_1, IN.uv_DiffuseMap_1);
			fixed4 sky2 = tex2D(_DiffuseMap_2, IN.uv_DiffuseMap_2);
			fixed4 sky = lerp(sky1, sky2, saturate(_Storm_Slider));
			o.Albedo = sky.rgb * _sky_colour.rgb * 1.5;
			o.Alpha = saturate(sky.a + _Opacity);
		}
		ENDCG
	}
	Fallback "Diffuse"
}