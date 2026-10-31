Shader "Overcooked_2/PFX/ShaderForge/OC2_Illumination_01" {
	Properties {
		_Texture ("Texture", 2D) = "white" {}
		_Disolve ("Disolve", Range(0, 15)) = 1
		_Lightclamp ("Light clamp", Range(-100, 100)) = 0
		_LightRange ("Light Range", Range(-100, 100)) = 0
		_LightFalloff ("Light Falloff", Range(-10, 10)) = 0
		_Brightness ("Brightness", Range(-5, 5)) = 0
		[HideInInspector] _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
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