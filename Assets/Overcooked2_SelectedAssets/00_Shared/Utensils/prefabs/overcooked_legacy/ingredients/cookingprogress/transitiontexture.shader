Shader "Custom/TransitionTexture" {
	Properties {
		_Texture1 ("Starting Texture (RGB)", 2D) = "white" {}
		_Texture2 ("Ending Texture (RGB)", 2D) = "white" {}
		Prop ("Prop", Range(0, 1)) = 0
		_Color ("Color", Color) = (1,1,1,1)
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _Texture1;
		sampler2D _Texture2;
		half Prop;
		fixed4 _Color;

		struct Input {
			float2 uv_Texture1;
			float2 uv_Texture2;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 t1 = tex2D(_Texture1, IN.uv_Texture1);
			fixed4 t2 = tex2D(_Texture2, IN.uv_Texture2);
			fixed4 c = lerp(t1, t2, saturate(Prop)) * _Color;

			o.Albedo = c.rgb;
			o.Metallic = 0.04;
			o.Smoothness = 0.5;
			o.Alpha = c.a;
		}
		ENDCG
	}
	FallBack "Diffuse"
}