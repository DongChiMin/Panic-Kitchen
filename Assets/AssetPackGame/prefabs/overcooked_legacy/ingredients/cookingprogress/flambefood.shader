Shader "Custom/FlambeFood" {
	Properties {
		_Texture1 ("Starting Texture (RGB)", 2D) = "white" {}
		_Texture2 ("Ending Texture (RGB)", 2D) = "white" {}
		Prop ("Prop", Range(0, 1)) = 0
		_Color ("Color", Vector) = (1,1,1,1)
		_Brightness ("Brightness", Range(0, 5)) = 1
		_BumpMap ("Bumpmap", 2D) = "bump" {}
		_WrapAmount ("Wrap Amount", Range(0, 1)) = 0.5
		_RimColor ("Rim Color", Vector) = (0.26,0.19,0.16,0)
		_RimPower ("Rim Power", Range(0.5, 8)) = 0
		_Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
		FlambeProp ("FlambeProp", Range(0, 1)) = 0
		_FlambeColor ("FlambeColor", Vector) = (1,1,1,1)
		_FlambeBrightness ("FlambeBrightness", Range(0, 5)) = 1
		_FlambeWrapAmount ("Flambe Wrap Amount", Range(0, 1)) = 0.5
		_FlambeRimColor ("Flambe Rim Color", Vector) = (0.26,0.19,0.16,0)
		_FlambeRimPower ("Flambe Rim Power", Range(0.5, 8)) = 0
	}
	//DummyShaderTextExporter
	SubShader{
		Tags { "RenderType"="Opaque" }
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

			float4 _Color;

			float4 frag(Vertex_Stage_Output input) : SV_TARGET
			{
				return _Color; // RGBA
			}

			ENDHLSL
		}
	}
}