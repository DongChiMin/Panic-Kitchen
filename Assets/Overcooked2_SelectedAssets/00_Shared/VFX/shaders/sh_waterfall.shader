Shader "Overcooked_2/OC2_waterfall" {
	Properties {
		_Alpha_Test ("Alpha_Test", 2D) = "white" {}
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_Diffusemap2 ("Diffuse map 2", 2D) = "white" {}
		_water_flow ("water_flow", Range(0.1, 0.9)) = 0.1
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

		sampler2D _Alpha_Test;
		sampler2D _DiffuseMap;
		sampler2D _Diffusemap2;
		half _water_flow;

		struct Input {
			float2 uv_DiffuseMap;
			float2 uv_Diffusemap2;
			float2 uv_Alpha_Test;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			float2 uv1 = IN.uv_DiffuseMap + float2(0, -_Time.y * _water_flow * 2.0);
			float2 uv2 = IN.uv_Diffusemap2 + float2(0, -_Time.y * _water_flow * 3.0);
			fixed4 c1 = tex2D(_DiffuseMap, uv1);
			fixed4 c2 = tex2D(_Diffusemap2, uv2);
			fixed4 alpha = tex2D(_Alpha_Test, IN.uv_Alpha_Test);

			fixed4 col = lerp(c1, c2, 0.5);
			o.Albedo = col.rgb;
			o.Smoothness = 0.8;
			o.Alpha = saturate(col.a * alpha.r);
		}
		ENDCG
	}
	FallBack "Diffuse"
}
