Shader "Overcooked_2/PFX/OC2_Dissolve_02_ztest" {
	Properties {
		_node_8083 ("node_8083", 2D) = "white" {}
		_node_686 ("node_686", Range(0, 5)) = 0
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" }
		LOD 100
		Blend SrcAlpha OneMinusSrcAlpha
		ZWrite Off
		ZTest LEqual

		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			sampler2D _node_8083;
			float4 _node_8083_ST;
			half _node_686;

			struct appdata {
				float4 vertex : POSITION;
				float2 uv : TEXCOORD0;
				fixed4 color : COLOR;
			};

			struct v2f {
				float4 vertex : SV_POSITION;
				float2 uv : TEXCOORD0;
				fixed4 color : COLOR;
			};

			v2f vert (appdata v) {
				v2f o;
				o.vertex = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _node_8083);
				o.color = v.color;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				fixed4 tex = tex2D(_node_8083, i.uv);
				float dissolve = saturate(tex.r - _node_686 * 0.2);
				clip(dissolve - 0.01);
				return i.color * tex;
			}
			ENDCG
		}
	}
}
