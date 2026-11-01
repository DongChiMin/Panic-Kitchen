Shader "Overcooked_2/PFX/OC2_Wizardshool_BG_01" {
	Properties {
		_MainTex ("MainTex", 2D) = "white" {}
		_MainColour ("MainColour", Vector) = (0.5,0.5,0.5,1)
		_Opacity ("Opacity", Range(0, 1)) = 1
		_Colourmix1 ("Colourmix1", Vector) = (0.5,0.5,0.5,1)
		_Colourmix2 ("Colourmix2", Vector) = (0.5,0.5,0.5,1)
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" }
		LOD 100
		Blend SrcAlpha OneMinusSrcAlpha
		ZWrite Off

		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			sampler2D _MainTex;
			float4 _MainTex_ST;
			fixed4 _MainColour;
			fixed4 _Colourmix1;
			fixed4 _Colourmix2;
			half _Opacity;

			struct appdata {
				float4 vertex : POSITION;
				float2 uv : TEXCOORD0;
			};

			struct v2f {
				float4 vertex : SV_POSITION;
				float2 uv : TEXCOORD0;
			};

			v2f vert (appdata v) {
				v2f o;
				o.vertex = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _MainTex);
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				fixed4 tex = tex2D(_MainTex, i.uv);
				fixed4 mixCol = lerp(_Colourmix1, _Colourmix2, i.uv.y);
				fixed4 col = tex * _MainColour * mixCol;
				col.a *= _Opacity;
				return col;
			}
			ENDCG
		}
	}
}
