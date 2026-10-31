Shader "Overcooked_2/OC2_d_alpha_scroll" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_ColourMultiplier ("Colour Multiplier", Color) = (0.9333334,0.9529412,0.9568628,1)
		_Speed ("Speed", Float) = 0.1
		_Alpha_Test ("Alpha_Test", 2D) = "white" {}
		_Alpha_Threshold ("Alpha_Threshold", Float) = 0
		_alpha_multiplier ("alpha_multiplier", Float) = 1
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
		sampler2D _Alpha_Test;
		fixed4 _ColourMultiplier;
		half _Speed;
		half _Alpha_Threshold;
		half _alpha_multiplier;

		struct Input {
			float2 uv_DiffuseMap;
			float2 uv_Alpha_Test;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			float2 scrollUV = IN.uv_DiffuseMap + float2(0, _Time.y * _Speed);
			fixed4 diff = tex2D(_DiffuseMap, scrollUV);
			fixed4 alphaTest = tex2D(_Alpha_Test, IN.uv_Alpha_Test);

			fixed3 col = diff.rgb * _ColourMultiplier.rgb;
			o.Albedo = col;
			o.Alpha = saturate(diff.a * alphaTest.a * max(_alpha_multiplier, 1.0));
		}
		ENDCG
	}
	FallBack "Transparent/Cutout/Diffuse"
}