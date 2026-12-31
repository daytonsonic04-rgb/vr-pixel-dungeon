// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// Translucent pixels (wings, spirits, glass), whole figures that are invisible or fading, and, with _DstBlend One, figures
// made of light (GhostSprite, the light ally). The first pass only writes
// depth, so that one sees the figure's surface and not its inside.
Shader "SPDVR/Actors/Ghost" {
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
		Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" }
		Pass {
			Tags { "LightMode" = "SRPDefaultUnlit" }
			ColorMask 0
			ZWrite On
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#include "ActorLit.hlsl"
			struct D { float4 p : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
			D vert(ActorIn i) {
				D o;
				UNITY_SETUP_INSTANCE_ID(i);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				o.p = TransformWorldToHClip(TransformObjectToWorld(i.p.xyz));
				return o;
			}
			half4 frag(D i) : SV_Target { return 0; }
			ENDHLSL
		}
		Pass {
			Tags { "LightMode" = "UniversalForward" }
			Blend SrcAlpha [_DstBlend]
			ZWrite Off
			ZTest LEqual
			HLSLPROGRAM
			#pragma vertex ActorVert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#pragma multi_compile_vertex _ _ADDITIONAL_LIGHTS
			#pragma multi_compile_fog
			#include "ActorLit.hlsl"
			half4 frag(ActorOut i) : SV_Target {
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
				return ActorColour(i);
			}
			ENDHLSL
		}
	}
}
