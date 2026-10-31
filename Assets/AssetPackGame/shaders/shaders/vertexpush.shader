Shader "Custom/VertexPush" {
	Properties {
		_MainTex ("Base (RGB)", 2D) = "white" {}
		_Color ("Main Color", Color) = (1,1,1,1)
		_Pivot ("Pivot Vector", Vector) = (0,0,0,0)
		_PushVector ("Push Vector", Vector) = (0,0,0,0)
		_WobbleAmount ("Wobble Amount", Float) = 0
		_RandomTiming ("Random Timing", Float) = 0
		_Glossiness ("Smoothness", Range(0, 1)) = 0.5
		_Metallic ("Metallic", Range(0, 1)) = 0
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard vertex:vert fullforwardshadows
		#pragma target 3.0

		sampler2D _MainTex;
		fixed4 _Color;
		float4 _Pivot;
		float4 _PushVector;
		half _WobbleAmount;
		half _RandomTiming;
		half _Glossiness;
		half _Metallic;

		struct Input {
			float2 uv_MainTex;
		};

		void vert (inout appdata_full v) {
			float wobble = sin(_Time.y * 2.0 + _RandomTiming) * _WobbleAmount;
			v.vertex.xyz += _PushVector.xyz * wobble * saturate(v.vertex.y - _Pivot.y);
		}

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
			o.Albedo = c.rgb;
			o.Metallic = _Metallic;
			o.Smoothness = _Glossiness;
			o.Alpha = c.a;
		}
		ENDCG
	}
	Fallback "Diffuse"
}