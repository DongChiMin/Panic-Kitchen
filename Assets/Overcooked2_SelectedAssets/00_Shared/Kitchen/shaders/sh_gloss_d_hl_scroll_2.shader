Shader "Overcooked_2/OC2_d_hl_scroll" {
	Properties {
		_MainTex ("MainTex", 2D) = "white" {}
		_MaskColor ("Mask Color", Color) = (0.5019608,0.5019608,0.5019608,1)
		_Metallic ("Metallic", Float) = 0.04
		_Roughness ("Roughness", Float) = 0.5
		_Brightness ("Brightness", Range(0, 1)) = 0
		_highlight_colour ("highlight_colour", Color) = (0.9117647,0.8719588,0.7843858,1)
		_speed ("speed", Float) = 0.1
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _MainTex;
		fixed4 _MaskColor;
		half _Metallic;
		half _Roughness;
		half _Brightness;
		fixed4 _highlight_colour;
		half _speed;

		struct Input {
			float2 uv_MainTex;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			float2 scrollUV = IN.uv_MainTex + float2(0, _Time.y * _speed);
			fixed4 diff = tex2D(_MainTex, scrollUV);

			fixed3 tinted = diff.rgb * (_MaskColor.rgb * 2.0);
			fixed mask = 1.0 - diff.a;
			fixed3 col = lerp(diff.rgb, tinted, mask);

			o.Albedo = col;
			o.Emission = _highlight_colour.rgb * _Brightness;
			o.Metallic = _Metallic;
			o.Smoothness = 1.0 - saturate(_Roughness);
			o.Alpha = 1.0;
		}
		ENDCG
	}
	FallBack "Diffuse"
}