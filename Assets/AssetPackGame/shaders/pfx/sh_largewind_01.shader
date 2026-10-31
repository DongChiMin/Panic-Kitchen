Shader "Shader Forge/sh_LargeWind_01" {
	Properties {
		_diffuse ("diffuse", 2D) = "white" {}
		_speedmultiplier ("speed multiplier", Float) = 1
	}
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
		LOD 200
		Blend SrcAlpha One
		ZWrite Off
		Cull Off

		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			sampler2D _diffuse;
			float4 _diffuse_ST;
			half _speedmultiplier;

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
				o.uv = TRANSFORM_TEX(v.uv, _diffuse);
				o.color = v.color;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				float2 scroll = float2(_Time.y * _speedmultiplier, 0);
				fixed4 tex = tex2D(_diffuse, i.uv + scroll);
				return tex * i.color;
			}
			ENDCG
		}
	}
	FallBack "Particles/Additive"
}