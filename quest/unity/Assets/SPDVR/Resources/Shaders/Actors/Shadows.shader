// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// Soft round contact shadows, all in one mesh on the floor. Colour alpha = darkness.
Shader "SPDVR/Actors/Shadows" {
	SubShader {
		Tags { "RenderType" = "Transparent" "Queue" = "Transparent-50" "RenderPipeline" = "UniversalPipeline" }
		Pass {
			Tags { "LightMode" = "UniversalForward" }
			Blend Zero OneMinusSrcAlpha
			ZWrite Off
			Offset -1, -1
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
			struct V { float4 p : SV_POSITION; half a : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
			V vert(A i) {
				V o;
				UNITY_SETUP_INSTANCE_ID(i);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				o.p = TransformObjectToHClip(i.p.xyz);
				o.a = i.c.a;
				o.uv = i.uv;
				return o;
			}
			half4 frag(V i) : SV_Target {
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
				half f = saturate(1.0h - dot(i.uv, i.uv));
				return half4(0, 0, 0, i.a * f * (2.0h - f));
			}
			ENDHLSL
		}
	}
}
