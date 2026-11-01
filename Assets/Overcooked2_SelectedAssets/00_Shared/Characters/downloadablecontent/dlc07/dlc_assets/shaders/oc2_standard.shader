Shader "Overcooked2_Medieval/OC2_Standard" {
	Properties {
		_ColourAlpha ("Colour/Alpha", 2D) = "white" {}
		_RMEAO ("R/M/E/AO", 2D) = "black" {}
		_Normal ("Normal", 2D) = "bump" {}
		_EmissiveColour ("Emissive Colour", Vector) = (0.5,0.5,0.5,1)
	}
	SubShader {
		Tags { "RenderType"="Opaque" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _ColourAlpha;
		sampler2D _RMEAO;
		sampler2D _Normal;
		fixed4 _EmissiveColour;

		struct Input {
			float2 uv_ColourAlpha;
			float2 uv_Normal;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 c = tex2D(_ColourAlpha, IN.uv_ColourAlpha);
			fixed4 rmeao = tex2D(_RMEAO, IN.uv_ColourAlpha);

			o.Albedo = c.rgb;
			o.Normal = UnpackNormal(tex2D(_Normal, IN.uv_Normal));
			o.Smoothness = 1.0 - saturate(rmeao.r);
			o.Metallic = rmeao.g;
			o.Emission = _EmissiveColour.rgb * rmeao.b;
			o.Occlusion = rmeao.a;
			o.Alpha = c.a;
		}
		ENDCG
	}
	Fallback "Standard"
}