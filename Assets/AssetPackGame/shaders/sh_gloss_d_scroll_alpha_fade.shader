Shader "Overcooked_2/sh_gloss_d_scroll_alpha_fade" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_MaskColor ("Mask Color", Color) = (0.5019608,0.5019608,0.5019608,1)
		_scroll_speed ("scroll_speed", Float) = 0
		_Fade ("Fade", Float) = 1
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "RenderType"="Transparent" "Queue"="Transparent" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows alpha:fade
		#pragma target 3.0

		sampler2D _DiffuseMap;
		fixed4 _MaskColor;
		half _scroll_speed;
		half _Fade;

		struct Input {
			float2 uv_DiffuseMap;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			float2 uv = IN.uv_DiffuseMap + float2(0, _Time.y * _scroll_speed);
			fixed4 diff = tex2D(_DiffuseMap, uv);

			fixed3 tinted = diff.rgb * (_MaskColor.rgb * 2.0);
			fixed mask = 1.0 - diff.a;
			o.Albedo = lerp(diff.rgb, tinted, mask);

			o.Metallic = 0.04;
			o.Smoothness = 0.5;
			o.Alpha = diff.a * saturate(_Fade);
		}
		ENDCG
	}
	Fallback "Diffuse"
}