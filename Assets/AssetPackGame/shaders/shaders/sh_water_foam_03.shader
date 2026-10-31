Shader "Overcooked_2/OC2_water_foam_03" {
	Properties {
		_MaskColor ("Mask Color", Vector) = (0.3529412,0.7254902,0.7960785,1)
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_WorldUVScale ("World UV Scale", Float) = 0
		_Speed ("Speed", Float) = 0
		_Alpha ("Alpha", 2D) = "white" {}
		_node_9344 ("node_9344", Range(0, 1)) = 0
		_DiffuseMap_2 ("Diffuse Map_2", 2D) = "white" {}
		_Speed_2 ("Speed_2", Float) = 0
		_WorldUVScale2 ("World UV Scale 2", Float) = 0
		_MaskColor_copy ("Mask Color_copy", Vector) = (0.7843138,1,0.9215687,1)
		_node_9344_copy ("node_9344_copy", Range(0, 1)) = 0
		_Alpha_copy ("Alpha_copy", 2D) = "white" {}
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

		fixed4 _MaskColor;
		sampler2D _DiffuseMap;
		half _Speed;
		sampler2D _Alpha;
		sampler2D _DiffuseMap_2;
		half _Speed_2;
		fixed4 _MaskColor_copy;

		struct Input {
			float2 uv_DiffuseMap;
			float2 uv_DiffuseMap_2;
			float2 uv_Alpha;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			float2 uv1 = IN.uv_DiffuseMap + float2(_Time.y * _Speed * 0.05, 0);
			float2 uv2 = IN.uv_DiffuseMap_2 + float2(0, _Time.y * _Speed_2 * 0.05);

			fixed4 c1 = tex2D(_DiffuseMap, uv1) * _MaskColor;
			fixed4 c2 = tex2D(_DiffuseMap_2, uv2) * _MaskColor_copy;
			fixed4 a = tex2D(_Alpha, IN.uv_Alpha);

			fixed4 col = lerp(c1, c2, 0.5);
			o.Albedo = col.rgb;
			o.Smoothness = 0.8;
			o.Alpha = saturate(col.a * a.r);
		}
		ENDCG
	}
	FallBack "Diffuse"
}
