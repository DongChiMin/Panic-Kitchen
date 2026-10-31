Shader "Overcooked2_Wilderness/OC2_Interactable" {
	Properties {
		_ColourAlpha ("Colour/Alpha", 2D) = "white" {}
		_RMEAO ("R/M/E/AO", 2D) = "black" {}
		_Normal ("Normal", 2D) = "bump" {}
		_EmissiveColour ("Emissive Colour", Color) = (0.5,0.5,0.5,1)
		[MaterialToggle] _DiffuseEmissiveToggle ("Diffuse Emissive Toggle", Float) = 0.5
		_Brightness ("Brightness", Range(0, 1)) = 0
		_highlight_colour ("highlight_colour", Color) = (0.9117647,0.8719588,0.7843858,1)
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _ColourAlpha;
		sampler2D _RMEAO;
		sampler2D _Normal;
		fixed4 _EmissiveColour;
		half _DiffuseEmissiveToggle;
		half _Brightness;
		fixed4 _highlight_colour;

		struct Input {
			float2 uv_ColourAlpha;
			float2 uv_Normal;
			float2 uv_RMEAO;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 c = tex2D(_ColourAlpha, IN.uv_ColourAlpha);
			fixed4 rmeao = tex2D(_RMEAO, IN.uv_RMEAO);

			o.Albedo = c.rgb;
			o.Normal = UnpackNormal(tex2D(_Normal, IN.uv_Normal));
			o.Metallic = saturate(rmeao.g);
			o.Smoothness = 1.0 - saturate(rmeao.r);
			o.Occlusion = rmeao.a;

			fixed3 emissive = _EmissiveColour.rgb * rmeao.b;
			if (_DiffuseEmissiveToggle > 0.5) {
				emissive *= c.rgb;
			}
			o.Emission = emissive + (_highlight_colour.rgb * _Brightness);
			o.Alpha = c.a;
		}
		ENDCG
	}
	FallBack "Diffuse"
}