Shader "Overcooked_2/PFX/OC2_Heathaze_01" {
	Properties {
		_DistorionTex ("DistorionTex", 2D) = "white" {}
		_DistortionPower ("DistortionPower", Range(0, 0.05)) = 0.02
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "Queue"="Transparent+100" "RenderType"="Transparent" }
		LOD 200

		GrabPass { "_GrabTexture" }

		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			sampler2D _GrabTexture;
			sampler2D _DistorionTex;
			float4 _DistorionTex_ST;
			half _DistortionPower;

			struct appdata {
				float4 vertex : POSITION;
				float2 uv : TEXCOORD0;
			};

			struct v2f {
				float4 vertex : SV_POSITION;
				float2 uv : TEXCOORD0;
				float4 grabPos : TEXCOORD1;
			};

			v2f vert (appdata v) {
				v2f o;
				o.vertex = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _DistorionTex);
				o.grabPos = ComputeGrabScreenPos(o.vertex);
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				float2 scroll = float2(0, _Time.y * 0.1);
				half4 dist = tex2D(_DistorionTex, i.uv + scroll);
				half2 offset = (dist.rg * 2.0 - 1.0) * _DistortionPower;

				i.grabPos.xy += offset * i.grabPos.w;
				return tex2Dproj(_GrabTexture, UNITY_PROJ_COORD(i.grabPos));
			}
			ENDCG
		}
	}
	FallBack "Diffuse"
}