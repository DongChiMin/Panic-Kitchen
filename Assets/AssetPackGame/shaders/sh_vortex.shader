Shader "Overcooked_2/OC2_vortex" {
	Properties {
		_BottomSpeed ("Bottom Speed", Float) = 0.1
		_TopSpeed ("Top Speed", Float) = 1
		_TopColour ("Top Colour", Color) = (1,1,1,1)
		_BottomColour ("Bottom Colour", Color) = (1,0,0,1)
		_BottomTexture ("Bottom Texture", 2D) = "white" {}
		_TopTexture ("Top Texture", 2D) = "white" {}
	}
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" }
		LOD 200
		Blend SrcAlpha One
		ZWrite Off
		Cull Off

		CGPROGRAM
		#pragma surface surf Unlit alpha:fade

		half4 LightingUnlit (SurfaceOutput s, half3 lightDir, half atten) {
			return half4(s.Albedo, s.Alpha);
		}

		sampler2D _BottomTexture;
		sampler2D _TopTexture;
		fixed4 _TopColour;
		fixed4 _BottomColour;
		half _BottomSpeed;
		half _TopSpeed;

		struct Input {
			float2 uv_BottomTexture;
			float2 uv_TopTexture;
		};

		void surf (Input IN, inout SurfaceOutput o) {
			float2 uvBot = IN.uv_BottomTexture + float2(0, _Time.y * _BottomSpeed);
			float2 uvTop = IN.uv_TopTexture + float2(0, _Time.y * _TopSpeed);
			fixed4 bot = tex2D(_BottomTexture, uvBot) * _BottomColour;
			fixed4 top = tex2D(_TopTexture, uvTop) * _TopColour;
			fixed4 finalCol = (bot + top);
			o.Albedo = finalCol.rgb * 1.5;
			o.Alpha = saturate(bot.a + top.a);
		}
		ENDCG
	}
	Fallback "Diffuse"
}