// Overlay highlight cho mesh dùng blend cộng (vd: sh_plate_station_return_fx).
// Cùng công thức với shader gốc, thêm nhân màu _HighlightColor. Không dùng ánh sáng.
Shader "PanicKitchen/Highlight/AdditiveTint" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_Alpha2 ("Alpha 2", 2D) = "white" {}
		_HighlightColor ("Highlight Color", Color) = (1, 0.83, 0, 1)
		_Intensity ("Intensity", Float) = 1
	}
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" }
		LOD 200
		Blend One One
		ZWrite Off

		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			sampler2D _DiffuseMap;
			float4 _DiffuseMap_ST;
			sampler2D _Alpha2;
			fixed4 _HighlightColor;
			float _Intensity;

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
				o.uv = TRANSFORM_TEX(v.uv, _DiffuseMap);
				o.color = v.color;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				fixed4 diff = tex2D(_DiffuseMap, i.uv);
				fixed4 a2 = tex2D(_Alpha2, i.uv + float2(0, _Time.y * 0.5));
				return diff * a2.r * i.color * _HighlightColor * _Intensity;
			}
			ENDCG
		}
	}
}
