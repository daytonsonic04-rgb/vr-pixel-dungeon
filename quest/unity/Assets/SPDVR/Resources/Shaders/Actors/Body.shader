// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// The solid pixels of characters, items and plants.
Shader "SPDVR/Actors/Body" {
	Properties {
		[MainTexture] _BaseMap ("Sheet", 2D) = "white" {}
		_Mul ("Multiply", Vector) = (1,1,1,1)
		_Add ("Add", Vector) = (0,0,0,0)
		_Rim ("Outline glow", Vector) = (0,0,0,0)
		_Glow ("Own light", Float) = 0
		_Away ("Seen from behind", Float) = 0
		_Fog ("Fog of war", Float) = 1
		[HideInInspector] _DstBlend ("Dst", Float) = 10
		[HideInInspector] _Additive ("Additive", Float) = 0
	}
	SubShader {
		Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
		Pass {
			Tags { "LightMode" = "UniversalForward" }
			HLSLPROGRAM
			#pragma vertex ActorVert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#pragma multi_compile_local_vertex _ _PARTS
			#pragma multi_compile_vertex _ _ADDITIONAL_LIGHTS
			#pragma multi_compile_fog
			#include "ActorLit.hlsl"
			half4 frag(ActorOut i) : SV_Target {
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
				return half4(ActorColour(i).rgb, 1);
			}
			ENDHLSL
		}
	}
}
