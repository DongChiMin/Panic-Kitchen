Shader "UI/Screen Transition" {
	Properties {
		_FillColour ("Fill Colour", Color) = (0,0,0,1)
		_MaskTexture ("Mask Texture", 2D) = "white" {}
		_Fade ("Fade", Range(0, 1)) = 0
		_Cutoff ("Cutoff", Range(0, 1)) = 0.4
		_MaxScale ("_MaxScale", Float) = 50
	}
	SubShader {
		Tags { "Queue"="Overlay" "RenderType"="Transparent" }
		LOD 200
		Blend SrcAlpha OneMinusSrcAlpha
		ZWrite Off
		Cull Off

		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			struct appdata {
				float4 vertex : POSITION;
				float2 uv : TEXCOORD0;
			};

			struct v2f {
				float2 uv : TEXCOORD0;
				float4 vertex : SV_POSITION;
			};

			fixed4 _FillColour;
			sampler2D _MaskTexture;
			float _Fade;

			v2f vert (appdata v) {
				v2f o;
				o.vertex = UnityObjectToClipPos(v.vertex);
				o.uv = v.uv;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				fixed4 mask = tex2D(_MaskTexture, i.uv);
				float alpha = saturate((_Fade - mask.r) * 10.0);
				return fixed4(_FillColour.rgb, _FillColour.a * alpha);
			}
			ENDCG
		}
	}
}