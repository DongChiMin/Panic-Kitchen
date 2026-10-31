Shader "Overcooked_2/OC2_sky_d_menu" {
	Properties {
		_DiffuseMap_1 ("Diffuse Map_1", 2D) = "white" {}
		_Color_1 ("Color_1", Color) = (0,0.5450981,0.909804,1)
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Background" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Unlit noforwardadd

		half4 LightingUnlit (SurfaceOutput s, half3 lightDir, half atten) {
			return half4(s.Albedo, 1.0);
		}

		sampler2D _DiffuseMap_1;
		fixed4 _Color_1;

		struct Input {
			float2 uv_DiffuseMap_1;
		};

		void surf (Input IN, inout SurfaceOutput o) {
			fixed4 sky = tex2D(_DiffuseMap_1, IN.uv_DiffuseMap_1);
			o.Albedo = sky.rgb * _Color_1.rgb;
		}
		ENDCG
	}
	Fallback "Diffuse"
}