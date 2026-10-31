Shader "Overcooked_2/OC2_d_alpha_scroll_mult" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_ColourMultiplier ("Colour Multiplier", Vector) = (0.9333334,0.9529412,0.9568628,1)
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
		fixed4 _ColourMultiplier;

		struct Input {
			float2 uv_DiffuseMap;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			float2 uv = IN.uv_DiffuseMap + float2(_Time.y * 0.1, 0);
			fixed4 c = tex2D(_DiffuseMap, uv) * _ColourMultiplier;
			o.Albedo = c.rgb;
			o.Alpha = c.a;
		}
		ENDCG
	}
	FallBack "Diffuse"
}
