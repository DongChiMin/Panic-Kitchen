Shader "Overcooked_2/OC2_cloth" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_MaskColor ("Mask Color", Color) = (0.5019608,0.5019608,0.5019608,1)
		_Metallic ("Metallic", Range(0, 1)) = 0.04
		_Roughness ("Roughness", Range(0, 1)) = 0.5
		_MovementRange ("Movement Range", Float) = 0.5
		_MovementSpeed ("Movement Speed", Float) = 0.5
		_NoiseTexture ("Noise Texture", 2D) = "white" {}
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows vertex:vert
		#pragma target 3.0

		sampler2D _DiffuseMap;
		sampler2D _NoiseTexture;
		fixed4 _MaskColor;
		half _Metallic;
		half _Roughness;
		half _MovementRange;
		half _MovementSpeed;

		struct Input {
			float2 uv_DiffuseMap;
		};

		void vert (inout appdata_full v) {
			float wave = sin(_Time.y * _MovementSpeed + v.vertex.x + v.vertex.z) * _MovementRange * 0.05;
			v.vertex.xyz += v.normal * wave;
		}

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 diff = tex2D(_DiffuseMap, IN.uv_DiffuseMap);

			fixed3 tinted = diff.rgb * (_MaskColor.rgb * 2.0);
			fixed mask = 1.0 - diff.a;
			o.Albedo = lerp(diff.rgb, tinted, mask);

			o.Metallic = saturate(_Metallic);
			o.Smoothness = 1.0 - saturate(_Roughness);
			o.Alpha = 1.0;
		}
		ENDCG
	}
	FallBack "Overcooked_2/OC2_gloss_d"
	CustomEditor "ShaderForgeMaterialInspector"
}