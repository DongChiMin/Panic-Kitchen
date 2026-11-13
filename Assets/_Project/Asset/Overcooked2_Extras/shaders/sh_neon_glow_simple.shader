Shader "Overcooked_2/OC2_neon_glow_simple" {
	Properties {
		_MaskColor ("Mask Color", Color) = (0.5019608,0.5019608,0.5019608,1)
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

		fixed4 _MaskColor;

		struct Input {
			float4 color : COLOR;
		};

		void surf (Input IN, inout SurfaceOutput o) {
			o.Albedo = _MaskColor.rgb * 1.5;
			o.Alpha = _MaskColor.a;
		}
		ENDCG
	}
	Fallback "Diffuse"
}