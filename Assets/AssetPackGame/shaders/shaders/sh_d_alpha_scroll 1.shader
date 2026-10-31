Shader "Overcooked_2/OC2_vortex_lightning" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_Speed ("Speed", Float) = 0.1
		_Speed_copy ("Speed_copy", Float) = 0.2
		_DiffuseMap_copy ("Diffuse Map_copy", 2D) = "white" {}
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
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

			sampler2D _DiffuseMap;
			sampler2D _DiffuseMap_copy;
			float4 _DiffuseMap_ST;
			half _Speed;
			half _Speed_copy;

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
				o.uv = TRANSFORM_TEX(v.uv, _DiffuseMap);
				o.color = v.color;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				float2 scroll1 = float2(_Time.y * _Speed, _Time.y * _Speed * 0.5);
				float2 scroll2 = float2(-_Time.y * _Speed_copy, _Time.y * _Speed_copy);
				fixed4 tex1 = tex2D(_DiffuseMap, i.uv + scroll1);
				fixed4 tex2 = tex2D(_DiffuseMap_copy, i.uv + scroll2);

				fixed4 c = (tex1 + tex2) * i.color * 1.5;
				return c;
			}
			ENDCG
		}
	}
	FallBack "Particles/Additive"
}