Shader "test" {
	Properties {
		_diffuse ("diffuse", 2D) = "white" {}
		_speedmultiplier ("speed multiplier", Float) = 0.01
		_intensity ("intensity", Float) = 0
		_node_385 ("node_385", Vector) = (0.5,0.5,0.5,1)
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" }
		LOD 200
		Blend One One
		Cull Off
		ZWrite Off

		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			sampler2D _diffuse;
			float4 _diffuse_ST;
			half _speedmultiplier;
			half _intensity;
			fixed4 _node_385;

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
				o.vertex = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _diffuse);
				o.color = v.color;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				float2 uv = i.uv + float2(-_Time.y * _speedmultiplier * 10.0, 0);
				fixed4 d = tex2D(_diffuse, uv);
				return d * _node_385 * (_intensity + 1.0) * i.color;
			}
			ENDCG
		}
	}
}
