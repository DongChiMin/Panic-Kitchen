Shader "Overcooked_2/OC2_Character_Skin_UI" {
	Properties {
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		_Roughness ("Roughness", Range(0, 1)) = 0.25
		_Metallic ("Metallic", Range(0, 1)) = 0.04
		_Brightness_Power ("Brightness_Power", Float) = 2
		_RimPower ("Rim Power", Float) = 1.5
		_RimIntensity ("Rim Intensity", Float) = 1.5
		_AmbientLighting ("Ambient Lighting", Vector) = (0,0,0,0)
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		LOD 200

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _DiffuseMap;
		fixed4 _AmbientLighting;
		half _Metallic;
		half _Roughness;
		half _RimPower;
		half _RimIntensity;

		struct Input {
			float2 uv_DiffuseMap;
			float3 viewDir;
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 diff = tex2D(_DiffuseMap, IN.uv_DiffuseMap);
			o.Albedo = diff.rgb + _AmbientLighting.rgb;

			o.Metallic = saturate(_Metallic);
			o.Smoothness = 1.0 - saturate(_Roughness);

			half rim = 1.0 - saturate(dot(normalize(IN.viewDir), o.Normal));
			half rimTerm = pow(rim, max(_RimPower, 0.1)) * _RimIntensity;
			o.Emission = rimTerm * 0.15;
			o.Alpha = 1.0;
		}
		ENDCG
	}
	FallBack "Diffuse"
	CustomEditor "ShaderForgeMaterialInspector"
}