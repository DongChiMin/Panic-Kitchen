Shader "Overcooked_2/OC2_gue_edge" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_scroll_speed ("scroll_speed", Float) = 0
		_Height ("Height", Float) = 0
		_node_418 ("node_418", 2D) = "white" {}
		_DistortionScale ("Distortion Scale", Float) = 0
		_DistortionIntensity ("Distortion Intensity", Float) = 0
		_node_3256 ("node_3256", Float) = 0
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _DiffuseMap;
		sampler2D _node_418;
		half _scroll_speed;

		struct Input {
			float2 uv_DiffuseMap;
			float2 uv_node_418;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			float2 uv = IN.uv_DiffuseMap + float2(0, _Time.y * _scroll_speed * 0.1);
			fixed4 diff = tex2D(_DiffuseMap, uv);
			o.Albedo = diff.rgb;
			o.Metallic = 0.04;
			o.Smoothness = 0.5;
			o.Alpha = 1.0;
		}
		ENDCG
	}
	Fallback "Diffuse"
}