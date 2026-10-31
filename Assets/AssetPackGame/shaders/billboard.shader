Shader "Unlit/BillBoard" {
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
		_Scale ("Scale", Float) = 1
	}
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
		LOD 100
		Blend SrcAlpha OneMinusSrcAlpha
		Cull Off
		ZWrite Off

		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			sampler2D _MainTex;
			float4 _MainTex_ST;
			float _Scale;

			struct appdata {
				float4 vertex : POSITION;
				float2 uv : TEXCOORD0;
				fixed4 color : COLOR;
			};

			struct v2f {
				float2 uv : TEXCOORD0;
				float4 vertex : SV_POSITION;
				fixed4 color : COLOR;
			};

			v2f vert (appdata v) {
				v2f o;
				float4 worldOrigin = mul(unity_ObjectToWorld, float4(0, 0, 0, 1));
				float4 viewPos = mul(UNITY_MATRIX_V, worldOrigin);
				viewPos.xy += v.vertex.xy * _Scale;
				o.vertex = mul(UNITY_MATRIX_P, viewPos);
				o.uv = TRANSFORM_TEX(v.uv, _MainTex);
				o.color = v.color;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				return tex2D(_MainTex, i.uv) * i.color;
			}
			ENDCG
		}
	}
}
