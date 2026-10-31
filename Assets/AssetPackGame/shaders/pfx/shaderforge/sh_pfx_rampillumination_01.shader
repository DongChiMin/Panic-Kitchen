Shader "Overcooked_2/PFX/ShaderForge/OC2_RampIllumination_01" {
	Properties {
		_MainTexture ("MainTexture", 2D) = "white" {}
		_FresnelColour ("FresnelColour", Vector) = (0.5,0.5,0.5,1)
		_FreznelColourIntencity ("FreznelColourIntencity", Range(0, 1)) = 0.483
		_FreznelIntencity ("FreznelIntencity", Range(0, 10)) = 1.21
		_FreznelFalloff ("FreznelFalloff", Range(0, 3)) = 1
		_Brightnes ("Brightnes", Range(0, 5)) = 1.4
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