Shader "Overcooked_2/OC2_rainbow" {
	Properties {
		_Diffuse ("Diffuse", 2D) = "white" {}
		_Metal ("Metal", Float) = 0
		_Gloss ("Gloss", Float) = 0
		_Whipe ("Whipe", 2D) = "white" {}
		_node_6224 ("node_6224", Float) = 0.01
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" }
		LOD 200
		Blend SrcAlpha OneMinusSrcAlpha

		CGPROGRAM
		#pragma surface surf Standard alpha:fade
		#pragma target 3.0

		sampler2D _Diffuse;
		half _Metal;
		half _Gloss;
		sampler2D _Whipe;
		half _node_6224;

		struct Input {
			float2 uv_Diffuse;
			float2 uv_Whipe;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			float2 wUV = IN.uv_Whipe + float2(_Time.y * _node_6224 * 5.0, 0);
			fixed4 d = tex2D(_Diffuse, IN.uv_Diffuse);
			fixed4 w = tex2D(_Whipe, wUV);

			o.Albedo = d.rgb;
			o.Emission = d.rgb * 0.3;
			o.Metallic = _Metal;
			o.Smoothness = _Gloss;
			o.Alpha = saturate(d.a * w.r);
		}
		ENDCG
	}
	FallBack "Diffuse"
}
