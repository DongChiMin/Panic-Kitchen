Shader "Overcooked_2/PFX/OC2_pfx_fresnel_add" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_ColourMultiplier ("Colour Multiplier", Vector) = (0.9333334,0.9529412,0.9568628,1)
		_FresnelPower ("Fresnel Power", Float) = 0
		_FresnelIntensity ("Fresnel Intensity", Float) = 0
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" }
		LOD 100
		Blend One One
		ZWrite Off

		CGPROGRAM
		#pragma surface surf Standard alpha:fade
		#pragma target 3.0

		sampler2D _DiffuseMap;
		fixed4 _ColourMultiplier;
		half _FresnelPower;
		half _FresnelIntensity;

		struct Input {
			float2 uv_DiffuseMap;
			float3 worldNormal;
			float3 viewDir;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 c = tex2D(_DiffuseMap, IN.uv_DiffuseMap) * _ColourMultiplier;
			half fresnel = 0;
			if (_FresnelPower > 0) {
				fresnel = pow(1.0 - saturate(dot(normalize(IN.viewDir), normalize(IN.worldNormal))), _FresnelPower) * _FresnelIntensity;
			}
			o.Albedo = c.rgb;
			o.Emission = c.rgb * (1.0 + fresnel);
			o.Alpha = c.a;
		}
		ENDCG
	}
	FallBack "Diffuse"
}
