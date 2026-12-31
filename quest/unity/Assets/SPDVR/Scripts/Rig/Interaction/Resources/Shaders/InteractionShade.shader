// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// A sphere around the head: black for blinks and mode changes, and a dark edge while the view moves. The edge is
// measured from each eye's own forward axis, so both eyes see it in the same direction.
Shader "SPDVR/InteractionShade" {
	Properties {
		_Fade ("Fade", Range(0, 1)) = 0
		_Edge ("Edge", Range(0, 1)) = 0
	}
	SubShader {
		Tags { "RenderType" = "Transparent" "Queue" = "Transparent+900" "RenderPipeline" = "UniversalPipeline" }
		Pass {
			Tags { "LightMode" = "UniversalForward" }
			Cull Off
			ZWrite Off
			ZTest Always
			Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			CBUFFER_START(UnityPerMaterial)
				float _Fade;
				float _Edge;
			CBUFFER_END
			struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
			struct V { float4 p : SV_POSITION; float3 v : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
			V vert(A i) {
				V o;
				UNITY_SETUP_INSTANCE_ID(i);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				float3 w = TransformObjectToWorld(i.p.xyz);
				o.v = TransformWorldToView(w);
				o.p = TransformWorldToHClip(w);
				return o;
			}
			half4 frag(V i) : SV_Target {
				float c = -normalize(i.v).z;                 // cosine of the angle off the view axis
				float inner = lerp(0.45, 0.92, _Edge);       // 63 degrees when hardly moving, 23 at the strongest
				float edge = saturate((inner - c) / 0.16) * saturate(_Edge * 6);
				return half4(0, 0, 0, max(_Fade, edge));
			}
			ENDHLSL
		}
	}
}
