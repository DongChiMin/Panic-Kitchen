Shader "Overcooked_2/OC2_d" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _DiffuseMap;

		struct Input {
			float2 uv_DiffuseMap;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 diff = tex2D(_DiffuseMap, IN.uv_DiffuseMap);
			o.Albedo = diff.rgb;
			o.Metallic = 0.04;
			o.Smoothness = 0.5;
			o.Alpha = 1.0;
		}
		ENDCG
	}
	Fallback "Diffuse"
}