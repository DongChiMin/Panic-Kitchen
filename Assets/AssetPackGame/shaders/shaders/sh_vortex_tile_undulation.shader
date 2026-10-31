Shader "Overcooked_2/OC2_vortex_tile_undulation" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_MaskColor ("Mask Color", Vector) = (0.5019608,0.5019608,0.5019608,1)
		_Metallic ("Metallic", Float) = 0.04
		_Roughness ("Roughness", Float) = 0.5
	}
	SubShader {
		Tags { "RenderType"="Opaque" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard vertex:vert fullforwardshadows
		#pragma target 3.0

		sampler2D _DiffuseMap;
		fixed4 _MaskColor;
		half _Metallic;
		half _Roughness;

		struct Input {
			float2 uv_DiffuseMap;
		};

		void vert (inout appdata_full v) {
			v.vertex.y += sin(_Time.y * 2.0 + v.vertex.x * 3.0 + v.vertex.z * 3.0) * 0.08;
		}

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 c = tex2D(_DiffuseMap, IN.uv_DiffuseMap) * _MaskColor;
			o.Albedo = c.rgb;
			o.Metallic = _Metallic;
			o.Smoothness = 1.0 - _Roughness;
			o.Alpha = c.a;
		}
		ENDCG
	}
	FallBack "Diffuse"
}
