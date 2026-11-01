Shader "Toon/Basic" {
	Properties {
		_Color ("Main Color", Vector) = (0.5,0.5,0.5,1)
		_MainTex ("Base (RGB)", 2D) = "white" {}
		_ToonShade ("ToonShader Cubemap(RGB)", Cube) = "" {}
	}
	SubShader {
		Tags { "RenderType"="Opaque" }
		Pass {
			Name "BASE"
			Cull Back
			SetTexture [_MainTex] {
				constantColor [_Color]
				Combine texture * constant
			}
			SetTexture [_ToonShade] {
				combine texture * previous DOUBLE, previous
			}
		}
	}
	Fallback "Diffuse"
}
