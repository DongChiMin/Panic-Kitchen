Shader "Overcooked_2/PFX/OC2_Illumination_01" {
	Properties {
		_Texture ("Texture", 2D) = "white" {}
		_Disolve ("Disolve", Range(0, 15)) = 1
		_Lightclamp ("Light clamp", Range(-100, 100)) = 0
		_LightRange ("Light Range", Range(-100, 100)) = 0
		_LightFalloff ("Light Falloff", Range(-10, 10)) = 0
		_Brightness ("Brightness", Range(-5, 5)) = 0
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
		LOD 200
		Blend SrcAlpha OneMinusSrcAlpha
		ZWrite Off
		Cull Off

		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			sampler2D _Texture;
			float4 _Texture_ST;
			half _Disolve;
			half _Brightness;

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
				o.uv = TRANSFORM_TEX(v.uv, _Texture);
				o.color = v.color;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				fixed4 tex = tex2D(_Texture, i.uv);
				fixed4 c = tex * i.color;
				c.rgb *= max(1.0 + _Brightness, 0.0);
				c.a = saturate(c.a * _Disolve);
				return c;
			}
			ENDCG
		}
	}
	FallBack "Particles/Alpha Blended"
}