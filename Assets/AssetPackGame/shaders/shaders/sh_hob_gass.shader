Shader "Overcooked_2/sh_Hob_Gass" {
	Properties {
		_node_5904 ("Flame Texture", 2D) = "white" {}
		_DistortionTex ("DistortionTex", 2D) = "white" {}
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

		sampler2D _node_5904;
		sampler2D _DistortionTex;

		struct Input {
			float2 uv_node_5904;
			float2 uv_DistortionTex;
		};

		void surf (Input IN, inout SurfaceOutput o) {
			float2 distUV = IN.uv_DistortionTex + float2(0, _Time.y * 0.5);
			fixed4 dist = tex2D(_DistortionTex, distUV);

			float2 uv = IN.uv_node_5904 + (dist.rg - 0.5) * 0.1;
			fixed4 flame = tex2D(_node_5904, uv);

			o.Albedo = flame.rgb * 1.5;
			o.Alpha = flame.a;
		}
		ENDCG
	}
	Fallback "Diffuse"
}