Shader "Overcooked_2/OC2_sky_d_cheap" {
	Properties {
		_DiffuseMap_1 ("Diffuse Map_1", 2D) = "white" {}
		_ground_d ("ground_d", 2D) = "white" {}
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Background" }
		LOD 200
		Cull Off
		ZWrite Off

		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			sampler2D _DiffuseMap_1;
			float4 _DiffuseMap_1_ST;
			sampler2D _ground_d;

			struct appdata {
				float4 vertex : POSITION;
				float2 uv : TEXCOORD0;
			};

			struct v2f {
				float2 uv : TEXCOORD0;
				float4 vertex : SV_POSITION;
			};

			v2f vert (appdata v) {
				v2f o;
				o.vertex = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _DiffuseMap_1);
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				fixed4 sky = tex2D(_DiffuseMap_1, i.uv);
				fixed4 ground = tex2D(_ground_d, i.uv);
				return lerp(ground, sky, saturate(i.uv.y));
			}
			ENDCG
		}
	}
}
