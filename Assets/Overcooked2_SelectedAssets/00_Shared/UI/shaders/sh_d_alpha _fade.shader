Shader "Overcooked_2/OC2_d_alpha_fade" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_ColourMultiplier ("Colour Multiplier", Color) = (0.9333334,0.9529412,0.9568628,1)
		_AlphaMap2 ("Alpha Map 2", 2D) = "white" {}
		_Speed ("Speed", Float) = 0.1
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" }
		LOD 200
		Blend SrcAlpha OneMinusSrcAlpha
		ZWrite Off

		CGPROGRAM
		#pragma surface surf Standard alpha:fade
		#pragma target 3.0

		sampler2D _DiffuseMap;
		sampler2D _AlphaMap2;
		fixed4 _ColourMultiplier;
		half _Speed;

		struct Input {
			float2 uv_DiffuseMap;
			float2 uv_AlphaMap2;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			float2 scrollUV = IN.uv_DiffuseMap + float2(0, _Time.y * _Speed);
			fixed4 diff = tex2D(_DiffuseMap, scrollUV);
			fixed4 alpha2 = tex2D(_AlphaMap2, IN.uv_AlphaMap2);

			o.Albedo = diff.rgb * _ColourMultiplier.rgb;
			o.Alpha = diff.a * alpha2.a;
		}
		ENDCG
	}
	FallBack "Transparent/Cutout/Diffuse"
}