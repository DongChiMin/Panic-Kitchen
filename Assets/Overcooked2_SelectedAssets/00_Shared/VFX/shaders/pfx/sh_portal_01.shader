Shader "Overcooked_2/PFX/OC2_Portal_01" {
	Properties {
		_Color ("Color", Color) = (0.07843138,0.3921569,0.7843858,1)
		_MainTex ("MainTex", 2D) = "black" {}
		_RotatorMultiplier ("RotatorMultiplier", Range(0, 3)) = 2.353962
		_SpeedMultiplier ("SpeedMultiplier", Range(-3, 3)) = 1.33
		_Distorion_tex ("Distorion_tex", 2D) = "white" {}
		_DistortionPower ("DistortionPower", Range(0, 1)) = 0.293
		_node_5971 ("node_5971", Range(-1, 1)) = 0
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

		fixed4 _Color;
		sampler2D _MainTex;
		sampler2D _Distorion_tex;
		half _RotatorMultiplier;
		half _SpeedMultiplier;
		half _DistortionPower;

		struct Input {
			float2 uv_MainTex;
			float2 uv_Distorion_tex;
		};

		void surf (Input IN, inout SurfaceOutput o) {
			float2 dist = (tex2D(_Distorion_tex, IN.uv_Distorion_tex + float2(_Time.y * 0.2, _Time.y * 0.1)).rg - 0.5) * _DistortionPower;

			float2 center = float2(0.5, 0.5);
			float2 uv = IN.uv_MainTex - center + dist;
			float angle = _Time.y * _SpeedMultiplier * _RotatorMultiplier;
			float s = sin(angle);
			float c = cos(angle);
			float2 rotUV = float2(uv.x * c - uv.y * s, uv.x * s + uv.y * c) + center;

			fixed4 col = tex2D(_MainTex, rotUV) * _Color;
			o.Albedo = col.rgb * 2.0;
			o.Alpha = col.a;
		}
		ENDCG
	}
	Fallback "Diffuse"
}