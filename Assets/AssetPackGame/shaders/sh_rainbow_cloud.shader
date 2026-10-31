Shader "Overcooked_2/OC2_rainbow_cloud" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_MaskColor ("Mask Color", Vector) = (0.5019608,0.5019608,0.5019608,1)
		_Metallic ("Metallic", Float) = 0.04
		_Roughness ("Roughness", Float) = 0.5
		_RimPower ("Rim Power", Float) = 1
		_RimIntensity ("Rim Intensity", Float) = 1.3
		_BumpMap ("Normal Map", 2D) = "bump" {}
		_Emission ("Emission", Vector) = (0.5,0.5,0.5,1)
	}
	SubShader {
		Tags { "RenderType"="Opaque" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _DiffuseMap;
		fixed4 _MaskColor;
		half _Metallic;
		half _Roughness;
		half _RimPower;
		half _RimIntensity;
		sampler2D _BumpMap;
		fixed4 _Emission;

		struct Input {
			float2 uv_DiffuseMap;
			float2 uv_BumpMap;
			float3 worldNormal;
			float3 viewDir;
			INTERNAL_DATA
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 c = tex2D(_DiffuseMap, IN.uv_DiffuseMap) * _MaskColor;
			half3 n = UnpackNormal(tex2D(_BumpMap, IN.uv_BumpMap));

			half rim = pow(1.0 - saturate(dot(normalize(IN.viewDir), normalize(IN.worldNormal))), max(_RimPower, 0.1));

			o.Albedo = c.rgb;
			o.Normal = n;
			o.Metallic = _Metallic;
			o.Smoothness = 1.0 - _Roughness;
			o.Emission = _Emission.rgb * 0.5 + rim * _RimIntensity * fixed3(1, 1, 1);
			o.Alpha = c.a;
		}
		ENDCG
	}
	FallBack "Diffuse"
}
