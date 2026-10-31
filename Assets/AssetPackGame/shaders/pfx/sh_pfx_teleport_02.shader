Shader "Overcooked_2/sh_pfx_Teleport_02" {
	Properties {
		_node_7737 ("node_7737", 2D) = "white" {}
		_scroll_speed_02 ("scroll_speed_02", Float) = -0.5
		_scroll_speed_03 ("scroll_speed_03", Float) = -1.5
		_colour ("colour", Color) = (0.9,0.12,0.12,1)
		_scroll_speed_01 ("scroll_speed_01", Float) = -2
	}
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" }
		LOD 200
		Blend SrcAlpha One
		ZWrite Off
		Cull Off

		CGPROGRAM
		#pragma surface surf Unlit alpha:fade

		half4 LightingUnlit (SurfaceOutput s, half3 lightDir, half atten) {
			return half4(s.Albedo, s.Alpha);
		}

		sampler2D _node_7737;
		fixed4 _colour;
		half _scroll_speed_01;

		struct Input {
			float2 uv_node_7737;
		};

		void surf (Input IN, inout SurfaceOutput o) {
			float2 uv = IN.uv_node_7737 + float2(0, _Time.y * _scroll_speed_01 * 0.5);
			fixed4 tex = tex2D(_node_7737, uv);
			o.Albedo = tex.rgb * _colour.rgb * 2.0;
			o.Alpha = tex.a * _colour.a;
		}
		ENDCG
	}
	Fallback "Diffuse"
}