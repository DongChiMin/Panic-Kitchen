Shader "Overcooked_2/UI/OC2_chefunlock_pfx" {
	Properties {
		_GlowRotate1 ("Glow Rotate 1", Float) = -1
		_1 ("1", 2D) = "white" {}
		_GlowRotate2 ("Glow Rotate 2", Float) = 1
		_2 ("2", 2D) = "white" {}
		_COlourLayer1 ("COlour Layer 1", Vector) = (0.5,0.5,0.5,1)
		_ColourLayer2 ("Colour Layer 2", Vector) = (0.5,0.5,0.5,1)
		_3 ("3", 2D) = "white" {}
		_4 ("4", 2D) = "white" {}
		_StarRotateSpeed ("Star Rotate Speed", Float) = -0.1
		_StarBackgroundScroll ("Star Background Scroll", Float) = -1
		_StarBackgroundRotate ("Star Background Rotate", Float) = 0
		_node_1154 ("node_1154", Vector) = (0.5,0.5,0.5,1)
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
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

			sampler2D _1;
			sampler2D _2;
			fixed4 _COlourLayer1;
			fixed4 _ColourLayer2;
			half _GlowRotate1;
			half _GlowRotate2;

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
				float2 c = i.uv - 0.5;
				float a1 = _Time.y * _GlowRotate1;
				float a2 = _Time.y * _GlowRotate2;
				float2 r1 = float2(c.x * cos(a1) - c.y * sin(a1), c.x * sin(a1) + c.y * cos(a1)) + 0.5;
				float2 r2 = float2(c.x * cos(a2) - c.y * sin(a2), c.x * sin(a2) + c.y * cos(a2)) + 0.5;

				fixed4 t1 = tex2D(_1, r1) * _COlourLayer1;
				fixed4 t2 = tex2D(_2, r2) * _ColourLayer2;

				return t1 + t2;
			}
			ENDCG
		}
	}
}
