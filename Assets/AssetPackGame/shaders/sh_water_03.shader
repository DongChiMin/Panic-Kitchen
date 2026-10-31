Shader "Overcooked_2/OC2_water_03" {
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
		_Colour_Mask ("Colour_Mask", Vector) = (0.5,0.5,0.5,1)
		_SpecPower ("Spec Power", Float) = 0.3
		_SpecColour ("Spec Colour", Vector) = (0.5,0.5,0.5,1)
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "Queue"="Transparent-50" "RenderType"="Transparent" }
		LOD 200
		Blend SrcAlpha OneMinusSrcAlpha

		CGPROGRAM
		#pragma surface surf Standard alpha:fade vertex:vert
		#pragma target 3.0

		half _Diffuse_Distortion;
		half _Diffuse_Speed;
		sampler2D _Diffuse_Map;
		sampler2D _NormalMap1;
		half _scroll_speed_1;
		sampler2D _NormalMap2;
		half _scroll_speed_2;
		half _vertex_distortion;
		fixed4 _Colour_Mask;
		half _SpecPower;
		fixed4 _SpecColour;

		struct Input {
			float2 uv_Diffuse_Map;
			float2 uv_NormalMap1;
			float2 uv_NormalMap2;
		};

		void vert (inout appdata_full v) {
			if (_vertex_distortion > 0) {
				v.vertex.y += sin(_Time.y * 2.0 + v.vertex.x * 2.0) * (_vertex_distortion * 0.05);
			}
		}

		void surf (Input IN, inout SurfaceOutputStandard o) {
			half3 n1 = UnpackNormal(tex2D(_NormalMap1, IN.uv_NormalMap1 + float2(_Time.y * _scroll_speed_1 * 0.05, 0)));
			half3 n2 = UnpackNormal(tex2D(_NormalMap2, IN.uv_NormalMap2 + float2(0, _Time.y * _scroll_speed_2 * 0.05)));
			half3 n = normalize(n1 + n2);

			float2 diffUV = IN.uv_Diffuse_Map + n.xy * _Diffuse_Distortion + float2(_Time.y * _Diffuse_Speed * 0.05, 0);
			fixed4 diff = tex2D(_Diffuse_Map, diffUV) * _Colour_Mask;

			o.Albedo = diff.rgb;
			o.Normal = n;
			o.Smoothness = _SpecPower;
			o.Alpha = saturate(diff.a);
		}
		ENDCG
	}
	FallBack "Diffuse"
}
