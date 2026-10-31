Shader "Overcooked_2/OC2_water_foam_02" {
	Properties {
		_MaskColor ("Mask Color", Color) = (0.3529412,0.7254902,0.7960785,1)
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_WorldUVScale ("World UV Scale", Float) = 0
		_Speed ("Speed", Float) = 0
		_Alpha ("Alpha", 2D) = "white" {}
		_Alpha_Threshold_1 ("Alpha_Threshold_1", Range(0, 1)) = 0.3
		_DiffuseMap_2 ("Diffuse Map_2", 2D) = "white" {}
		_Speed_2 ("Speed_2", Float) = 0
		_WorldUVScale2 ("World UV Scale 2", Float) = 0
		_node_3389 ("node_3389", Float) = 3
		_MaskColor_copy ("Mask Color_copy", Color) = (0.7843138,1,0.9215687,1)
		_node_9344_copy ("node_9344_copy", Range(0, 1)) = 0
		_Alpha_copy ("Alpha_copy", 2D) = "white" {}
		_node_3389_copy ("node_3389_copy", Float) = 3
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
		sampler2D _Alpha;
		fixed4 _MaskColor;
		half _Speed;

		struct Input {
			float2 uv_DiffuseMap;
			float2 uv_Alpha;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			float2 uv = IN.uv_DiffuseMap + float2(0, _Time.y * _Speed * 0.1);
			fixed4 diff = tex2D(_DiffuseMap, uv);
			fixed4 alphaTex = tex2D(_Alpha, IN.uv_Alpha);

			fixed3 col = diff.rgb * _MaskColor.rgb * 1.5;
			o.Albedo = col;
			o.Emission = col * 0.2;
			o.Metallic = 0.0;
			o.Smoothness = 0.8;
			o.Alpha = diff.a * alphaTex.r * _MaskColor.a;
		}
		ENDCG
	}
	Fallback "Diffuse"
}