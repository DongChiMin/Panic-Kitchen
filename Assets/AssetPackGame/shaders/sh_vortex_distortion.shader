Shader "Overcooked_2/OC2_vortex_distortion" {
	Properties {
		_Refraction ("Refraction", Float) = 1
		_Diffuse_Distortion ("Diffuse_Distortion", Float) = 1
		_Diffuse_Map ("Diffuse_Map", 2D) = "white" {}
		_opacity ("opacity", Float) = 1
		_Rotation_speed ("Rotation_speed", Float) = 1
		_time ("time", Float) = 1
		_Diffuse_Alpha ("Diffuse_Alpha", 2D) = "white" {}
		_Normal ("Normal", 2D) = "bump" {}
		_NormalMap1 ("Normal Map 1", 2D) = "bump" {}
		_scroll_speed_1 ("scroll_speed_1", Float) = 0
		_NormalMap2 ("Normal Map 2", 2D) = "bump" {}
		_scroll_speed_2 ("scroll_speed_2", Float) = 0
		_warp_whril ("warp_whril", Float) = 0.3
		_alpha_flatten ("alpha_flatten", Float) = 0
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" }
		LOD 200
		Blend SrcAlpha OneMinusSrcAlpha
		ZWrite Off
		Cull Off

		CGPROGRAM
		#pragma surface surf Standard alpha:fade
		#pragma target 3.0

		sampler2D _Diffuse_Map;
		sampler2D _Diffuse_Alpha;
		sampler2D _Normal;
		half _Rotation_speed;
		half _opacity;

		struct Input {
			float2 uv_Diffuse_Map;
			float2 uv_Diffuse_Alpha;
			float2 uv_Normal;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			float2 center = float2(0.5, 0.5);
			float2 uv = IN.uv_Diffuse_Map - center;
			float angle = _Time.y * _Rotation_speed;
			float s = sin(angle);
			float c = cos(angle);
			float2 rotUV = float2(uv.x * c - uv.y * s, uv.x * s + uv.y * c) + center;

			fixed4 diff = tex2D(_Diffuse_Map, rotUV);
			fixed4 alphaTex = tex2D(_Diffuse_Alpha, rotUV);

			o.Albedo = diff.rgb;
			o.Normal = UnpackNormal(tex2D(_Normal, IN.uv_Normal));
			o.Metallic = 0.1;
			o.Smoothness = 0.8;
			o.Alpha = diff.a * alphaTex.r * saturate(_opacity);
		}
		ENDCG
	}
	Fallback "Diffuse"
}