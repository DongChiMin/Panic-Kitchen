Shader "Overcooked_2/OC2_gloss_d_map_flag" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_MaskColor ("Mask Color", Color) = (0.5019608,0.5019608,0.5019608,1)
		_Metallic ("Metallic", Float) = 0.04
		_Roughness ("Roughness", Float) = 0.5
		_TimeModifier ("Time Modifier", Float) = -1
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard vertex:vert fullforwardshadows
		#pragma target 3.0

		sampler2D _DiffuseMap;
		fixed4 _MaskColor;
		half _Metallic;
		half _Roughness;
		half _TimeModifier;

		struct Input {
			float2 uv_DiffuseMap;
		};

		void vert (inout appdata_full v) {
			float wave = sin(_Time.y * _TimeModifier * 3.0 + v.vertex.x * 4.0) * v.texcoord.x * 0.1;
			v.vertex.z += wave;
		}

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 diff = tex2D(_DiffuseMap, IN.uv_DiffuseMap);

			fixed3 tinted = diff.rgb * (_MaskColor.rgb * 2.0);
			fixed mask = 1.0 - diff.a;
			o.Albedo = lerp(diff.rgb, tinted, mask);

			o.Metallic = _Metallic;
			o.Smoothness = 1.0 - saturate(_Roughness);
			o.Alpha = 1.0;
		}
		ENDCG
	}
	Fallback "Diffuse"
}