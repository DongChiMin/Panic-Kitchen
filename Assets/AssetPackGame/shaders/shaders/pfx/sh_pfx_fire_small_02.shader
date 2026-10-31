Shader "Overcooked_2/PFX/OC2_Fire_Small_02" {
	Properties {
		_DistortionPower ("DistortionPower", Range(0, 1)) = 0.3019373
		_Speed ("Speed", Range(-2, 2)) = -0.8671207
		_MainTex ("MainTex", 2D) = "white" {}
		_DistortionTex ("DistortionTex", 2D) = "white" {}
		_node_6526 ("node_6526", Vector) = (0.953,0.472,0.02068949,1)
		_node_3118 ("node_3118", Vector) = (1,0.934,0.147,1)
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" }
		LOD 100
		Blend One One
		Cull Off
		ZWrite Off

		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			sampler2D _MainTex;
			float4 _MainTex_ST;
			sampler2D _DistortionTex;
			half _DistortionPower;
			half _Speed;
			fixed4 _node_6526;
			fixed4 _node_3118;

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
				o.uv = TRANSFORM_TEX(v.uv, _MainTex);
				o.color = v.color;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				float2 distUV = i.uv + float2(0, _Time.y * _Speed);
				fixed4 dist = tex2D(_DistortionTex, distUV);
				float2 mainUV = i.uv + (dist.rg - 0.5) * _DistortionPower;

				fixed4 tex = tex2D(_MainTex, mainUV);
				fixed4 col = lerp(_node_6526, _node_3118, tex.r);
				return col * tex.a * i.color * 1.5;
			}
			ENDCG
		}
	}
}
