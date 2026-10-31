Shader "Overcooked_2/UI/OC2_ui_scroll" {
	Properties {
		_ScrollTex_01 ("ScrollTex_01", 2D) = "white" {}
		_Color ("Color", Color) = (1,1,1,1)
		_scroll_speed ("scroll_speed", Vector) = (0.0005,0.03,-0.0007,0.0531)
		_MainTex ("MainTex", 2D) = "white" {}
		_ScrollTex_02 ("ScrollTex_02", 2D) = "white" {}
		_ColorMask ("ColorMask", Vector) = (1,1,1,1)
		_Stencil ("Stencil ID", Float) = 0
		_StencilReadMask ("Stencil Read Mask", Float) = 255
		_StencilWriteMask ("Stencil Write Mask", Float) = 255
		_StencilComp ("Stencil Comparison", Float) = 8
		_StencilOp ("Stencil Operation", Float) = 0
		_StencilOpFail ("Stencil Fail Operation", Float) = 0
		_StencilOpZFail ("Stencil Z-Fail Operation", Float) = 0
	}
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" }
		LOD 200
		Blend SrcAlpha OneMinusSrcAlpha
		ZWrite Off
		Cull Off

		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			struct appdata {
				float4 vertex : POSITION;
				float2 uv : TEXCOORD0;
				float4 color : COLOR;
			};

			struct v2f {
				float2 uv : TEXCOORD0;
				float4 vertex : SV_POSITION;
				float4 color : COLOR;
			};

			sampler2D _MainTex;
			sampler2D _ScrollTex_01;
			sampler2D _ScrollTex_02;
			float4 _MainTex_ST;
			fixed4 _Color;
			float4 _scroll_speed;

			v2f vert (appdata v) {
				v2f o;
				o.vertex = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _MainTex);
				o.color = v.color * _Color;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				float2 scroll1 = i.uv + _Time.y * _scroll_speed.xy;
				float2 scroll2 = i.uv + _Time.y * _scroll_speed.zw;
				fixed4 mainCol = tex2D(_MainTex, i.uv);
				fixed4 s1 = tex2D(_ScrollTex_01, scroll1);
				fixed4 s2 = tex2D(_ScrollTex_02, scroll2);
				fixed4 finalCol = mainCol * s1 * s2 * i.color;
				return finalCol;
			}
			ENDCG
		}
	}
}