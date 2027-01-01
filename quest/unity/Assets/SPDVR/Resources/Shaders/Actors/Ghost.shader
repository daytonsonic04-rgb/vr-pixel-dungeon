// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// Translucent pixels (wings, spirits, glass), whole figures that are invisible or fading, and, with _DstBlend One, figures
// made of light (GhostSprite, the light ally). The first pass only writes
// depth, so that one sees the figure's surface and not its inside.
// Black light is none, so the eyes and the mouth of a figure of light would be holes. Where _Additive meets the usual _DstBlend
// (the sad ghost), black pixels cover what is behind them and all others still only add their light, in the same pass.
Shader "SPDVR/Actors/Ghost" {
	Properties {
		[MainTexture] _BaseMap ("Sheet", 2D) = "white" {}
		_Mul ("Multiply", Vector) = (1,1,1,1)
		_Add ("Add", Vector) = (0,0,0,0)
		_Rim ("Outline glow", Vector) = (0,0,0,0)
		_Glow ("Own light", Float) = 0
		_Away ("Seen from behind", Float) = 0
		_Fog ("Fog of war", Float) = 1
		[HideInInspector] _SrcBlend ("Src", Float) = 5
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
			#pragma multi_compile_local_vertex _ _PARTS
			#include "ActorLit.hlsl"
			struct D { float4 p : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
			D vert(ActorIn i) {
				D o;
				UNITY_SETUP_INSTANCE_ID(i);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				MoveParts(i.p.xyz, i.n);
				o.p = TransformWorldToHClip(TransformObjectToWorld(i.p.xyz));
				return o;
			}
			half4 frag(D i) : SV_Target { return 0; }
			ENDHLSL
		}
		Pass {
			Tags { "LightMode" = "UniversalForward" }
			Blend [_SrcBlend] [_DstBlend]
			ZWrite Off
			ZTest LEqual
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
				half4 c = ActorColour(i);
				if (_Additive * _DstBlend > 5) { // blended One OneMinusSrcAlpha: a is only how much it covers
					half3 t = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, i.uv, 0).rgb;
					half black = step(max(t.r, max(t.g, t.b)), 0.01h);
					// it fades in the distance and in the fog of war as the light around it does
					half seen = MixFogColor(half3(1, 1, 1), half3(0, 0, 0), i.fog).r * saturate((half)ACTOR(_Fog));
					c = half4(c.rgb * c.a, c.a * black * seen);
				}
				return c;
			}
			ENDHLSL
		}
	}
}
