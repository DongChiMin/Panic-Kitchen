Shader "Overcooked_2/PFX/OC2_Godray_01" {
	Properties {
		_Opacity ("Opacity", Range(0, 1)) = 0.9230769
		_MainTex ("MainTex", 2D) = "white" {}
		_Rotation ("Rotation", Range(-2, 2)) = 1
		_TilingV ("TilingV", Range(1, 10)) = 1.32
		_TilingU ("TilingU", Range(1, 10)) = 3
		_Rotation2 ("Rotation2", Range(-2, 2)) = 0
		_Colour ("Colour", Color) = (0.5,0.5,0.5,1)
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

			sampler2D _MainTex;
			float4 _MainTex_ST;
			half _Opacity;
			half _Rotation;
			half _Rotation2;
			half _TilingU;
			half _TilingV;
			fixed4 _Colour;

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
				o.uv = v.uv;
				o.color = v.color;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				float2 uv1 = i.uv * float2(_TilingU, _TilingV) + float2(0, _Time.y * _Rotation * 0.1);
				float2 uv2 = i.uv * float2(_TilingU * 0.8, _TilingV * 1.2) + float2(0, _Time.y * _Rotation2 * 0.1);
				fixed4 tex1 = tex2D(_MainTex, uv1);
				fixed4 tex2 = tex2D(_MainTex, uv2);

				fixed4 c = (tex1 * 0.6 + tex2 * 0.4) * _Colour * i.color;
				c.a *= _Opacity;
				c.rgb *= c.a;
				return c;
			}
			ENDCG
		}
	}
	FallBack "Particles/Alpha Blended"
}