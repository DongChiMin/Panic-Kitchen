Shader "Overcooked_2/OC2_water_02" {
	Properties {
		_Diffuse_Distortion ("Diffuse_Distortion", Float) = 0
		_Diffuse_Speed ("Diffuse_Speed", Float) = 0
		_Diffuse_Map ("Diffuse_Map", 2D) = "white" {}
		_NormalMap1 ("Normal Map 1", 2D) = "bump" {}
		_scroll_speed_1 ("scroll_speed_1", Float) = 0
		_NormalMap2 ("Normal Map 2", 2D) = "bump" {}
		_scroll_speed_2 ("scroll_speed_2", Float) = 0
		_vertex_distortion ("vertex_distortion", Float) = 0.8
		_Refraction ("Refraction", Float) = 0.8
		_Colour_Mask ("Colour_Mask", Color) = (0.5,0.5,0.5,1)
		_SpecPower ("Spec Power", Float) = 0.3
		_SpecColour ("Spec Colour", Color) = (0.5,0.5,0.5,1)
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard alpha:fade
		#pragma target 3.0

		sampler2D _Diffuse_Map;
		sampler2D _NormalMap1;
		sampler2D _NormalMap2;
		half _Diffuse_Speed;
		half _scroll_speed_1;
		half _scroll_speed_2;
		fixed4 _Colour_Mask;

		struct Input {
			float2 uv_Diffuse_Map;
			float2 uv_NormalMap1;
			float2 uv_NormalMap2;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			float2 diffUV = IN.uv_Diffuse_Map + float2(_Time.y * _Diffuse_Speed * 0.1, 0);
			fixed4 diff = tex2D(_Diffuse_Map, diffUV) * _Colour_Mask;

			float2 n1UV = IN.uv_NormalMap1 + float2(0, _Time.y * _scroll_speed_1 * 0.1);
			float2 n2UV = IN.uv_NormalMap2 + float2(_Time.y * _scroll_speed_2 * 0.1, 0);
			half3 n1 = UnpackNormal(tex2D(_NormalMap1, n1UV));
			half3 n2 = UnpackNormal(tex2D(_NormalMap2, n2UV));

			o.Albedo = diff.rgb;
			o.Normal = normalize(n1 + n2);
			o.Metallic = 0.1;
			o.Smoothness = 0.9;
			o.Alpha = saturate(diff.a * 0.85 + 0.15);
		}
		ENDCG
	}
	Fallback "Diffuse"
}