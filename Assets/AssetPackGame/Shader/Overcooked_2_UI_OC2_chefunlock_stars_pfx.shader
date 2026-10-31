Shader "Overcooked_2/UI/OC2_chefunlock_stars_pfx" {
	Properties {
		_StarSpeed ("Star Speed", Float) = -0.01
		_StarTwinkleSpeed ("Star Twinkle Speed", Float) = 3
		_StarAlpha ("Star Alpha", 2D) = "white" {}
		_StarScroll ("Star Scroll", 2D) = "white" {}
		_StarColour ("Star Colour", Vector) = (0.5,0.5,0.5,1)
		_Stencil ("Stencil ID", Float) = 0
		_StencilReadMask ("Stencil Read Mask", Float) = 255
		_StencilWriteMask ("Stencil Write Mask", Float) = 255
		_StencilComp ("Stencil Comparison", Float) = 8
		_StencilOp ("Stencil Operation", Float) = 0
		_StencilOpFail ("Stencil Fail Operation", Float) = 0
		_StencilOpZFail ("Stencil Z-Fail Operation", Float) = 0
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

			sampler2D _StarAlpha;
			sampler2D _StarScroll;
			fixed4 _StarColour;
			half _StarSpeed;
			half _StarTwinkleSpeed;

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
				o.uv = v.uv;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				float2 scrollUV = i.uv + float2(0, _Time.y * _StarSpeed * 5.0);
				fixed4 alpha = tex2D(_StarAlpha, i.uv);
				fixed4 scroll = tex2D(_StarScroll, scrollUV);

				float twinkle = 0.7 + 0.3 * sin(_Time.y * _StarTwinkleSpeed);
				return alpha * scroll * _StarColour * twinkle;
			}
			ENDCG
		}
	}
}
