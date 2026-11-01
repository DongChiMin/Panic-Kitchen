Shader "Overcooked_2/PFX/OC2_RampIllumination_01" {
	Properties {
		_MainTexture ("MainTexture", 2D) = "white" {}
		_FresnelColour ("FresnelColour", Vector) = (0.5,0.5,0.5,1)
		_FreznelColourIntencity ("FreznelColourIntencity", Range(0, 1)) = 0.483
		_FreznelIntencity ("FreznelIntencity", Range(0, 10)) = 1.21
		_FreznelFalloff ("FreznelFalloff", Range(0, 3)) = 1
		_Brightnes ("Brightnes", Range(0, 5)) = 1.4
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "RenderType"="Opaque" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _MainTexture;
		fixed4 _FresnelColour;
		half _FreznelColourIntencity;
		half _FreznelIntencity;
		half _FreznelFalloff;
		half _Brightnes;

		struct Input {
			float2 uv_MainTexture;
			float3 worldNormal;
			float3 viewDir;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 c = tex2D(_MainTexture, IN.uv_MainTexture);
			half fresnel = pow(1.0 - saturate(dot(normalize(IN.viewDir), normalize(IN.worldNormal))), max(_FreznelFalloff, 0.1)) * _FreznelIntencity;

			o.Albedo = c.rgb * _Brightnes;
			o.Emission = _FresnelColour.rgb * fresnel * _FreznelColourIntencity;
			o.Smoothness = 0.5;
			o.Alpha = c.a;
		}
		ENDCG
	}
	FallBack "Diffuse"
}
