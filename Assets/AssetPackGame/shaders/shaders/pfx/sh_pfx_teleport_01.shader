Shader "Overcooked_2/sh_pfx_Teleport_01" {
	Properties {
		_node_7737 ("node_7737", 2D) = "white" {}
		_scroll_speed_01 ("scroll_speed_01", Float) = -2
		_scroll_speed_02 ("scroll_speed_02", Float) = -0.5
		_scroll_speed_03 ("scroll_speed_03", Float) = -1.5
		_colour ("colour", Vector) = (0.12,0.74,0.9,1)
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
	//CustomEditor "ShaderForgeMaterialInspector"
}