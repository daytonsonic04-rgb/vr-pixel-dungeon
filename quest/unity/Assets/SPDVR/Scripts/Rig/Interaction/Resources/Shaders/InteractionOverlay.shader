// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// Vertex colour, blended: cell marks, path dots, the pointing ray and the aiming preview.
Shader "SPDVR/InteractionOverlay" {
	Properties {
		[Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 4
		_Strength ("Strength", Range(0, 1)) = 1
	}
	SubShader {
		Tags { "RenderType" = "Transparent" "Queue" = "Transparent+100" "RenderPipeline" = "UniversalPipeline" }
		Pass {
			Tags { "LightMode" = "UniversalForward" }
			Cull Off
			ZWrite Off
			ZTest [_ZTest]
			Offset -1, -1
			Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
			CBUFFER_START(UnityPerMaterial)
				float _ZTest;
				half _Strength;
			CBUFFER_END
			struct A { float4 p : POSITION; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
			struct V { float4 p : SV_POSITION; half4 c : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
			V vert(A i) {
				V o;
				UNITY_SETUP_INSTANCE_ID(i);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				o.p = TransformObjectToHClip(i.p.xyz);
				o.c = half4(SRGBToLinear(i.c.rgb), i.c.a * _Strength);
				return o;
			}
			half4 frag(V i) : SV_Target { return i.c; }
			ENDHLSL
		}
	}
}
