Shader "Overcooked_2/OC2_rough_preview" {
	Properties {
		_BumpMap ("Normal Map", 2D) = "bump" {}
		_DiffuseMap ("Diffuse Map", 2D) = "white" {}
		[MaterialToggle] _DiffusePreview ("Diffuse Preview", Float) = 0
		_MaskColor ("Mask Color", Vector) = (0.5019608,0.5019608,0.5019608,1)
		_DetailMap ("Detail Map", 2D) = "gray" {}
		_WorldUVMultipllier ("World UV Multipllier", Range(0, 10)) = 0
		_WorldUVRotator ("World UV Rotator", Range(0, 6.4)) = 0
		[MaterialToggle] _DetailPreview ("Detail Preview", Float) = 0
		_Roughness ("Roughness", Range(0, 1)) = 0.8
		[MaterialToggle] _UseRoughnessTexture ("Use Roughness Texture", Float) = 0
		_Metallic ("Metallic", Range(0, 1)) = 0.04
		[MaterialToggle] _UseMetallicTexture ("Use Metallic Texture", Float) = 0
		_SAORRoughnessGMetallicBAOAEmission ("SAO (R-Roughness G-Metallic B-AO A-Emission)", 2D) = "white" {}
		[MaterialToggle] _PreviewAO ("Preview AO", Float) = 0
		_EmissionColour ("Emission Colour", Vector) = (1,1,1,1)
		[MaterialToggle] _PreviewEmission ("Preview Emission", Float) = 0
		_Reflection_Cubemap ("Reflection_Cubemap", Cube) = "_Skybox" {}
		_ReflectionCubemap_Preivew ("Reflection Cubemap_Preivew", Range(0, 1)) = 0
		[MaterialToggle] _RimPreview ("Rim Preview", Float) = 0
		_RimPower ("Rim Power", Float) = 1
		_RimIntensity ("Rim Intensity", Float) = 1.3
		_Brightness ("Brightness", Range(0, 1)) = 0
		_highlight_colour ("highlight_colour", Vector) = (0.9117647,0.8719588,0.7843858,1)
	}
	//DummyShaderTextExporter
	SubShader{
		Tags { "RenderType" = "Opaque" }
		LOD 200

		Pass
		{
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag

			float4x4 unity_ObjectToWorld;
			float4x4 unity_MatrixVP;

			struct Vertex_Stage_Input
			{
				float4 pos : POSITION;
			};

			struct Vertex_Stage_Output
			{
				float4 pos : SV_POSITION;
			};

			Vertex_Stage_Output vert(Vertex_Stage_Input input)
			{
				Vertex_Stage_Output output;
				output.pos = mul(unity_MatrixVP, mul(unity_ObjectToWorld, input.pos));
				return output;
			}

			float4 frag(Vertex_Stage_Output input) : SV_TARGET
			{
				return float4(1.0, 1.0, 1.0, 1.0); // RGBA
			}

			ENDHLSL
		}
	}
	Fallback "Diffuse"
	//CustomEditor "ShaderForgeMaterialInspector"
}