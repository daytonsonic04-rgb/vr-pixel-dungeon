// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// A shell round the head for flashes and warnings at the edge of view. Object space is head space: +z is ahead.
Shader "SPDVR/Fx/FxScreen" {
	Properties {
		_Fill ("Whole view", Vector) = (0,0,0,0)
		_Edge ("Edge of view", Vector) = (0,0,0,0)
		_Side ("Direction (x, y, amount)", Vector) = (0,0,0,0)
		_Shape ("Edge begins, edge full, bands, flash adds light", Vector) = (0.85,0.64,0,0)
	}
	SubShader {
		Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Overlay" "IgnoreProjector" = "True" }
		Pass {
			Tags { "LightMode" = "UniversalForward" }
			Blend One OneMinusSrcAlpha, Zero One
			ZWrite Off
			ZTest Always
			Cull Off
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
			CBUFFER_START(UnityPerMaterial)
				half4 _Fill, _Edge;
				float4 _Side, _Shape;
			CBUFFER_END
			struct A { float3 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
			struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
			V vert(A i) {
				V o = (V)0;
				UNITY_SETUP_INSTANCE_ID(i);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				o.p = TransformObjectToHClip(i.p);
				o.d = i.p;
				return o;
			}
			half4 frag(V i) : SV_Target {
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
				float3 d = normalize(i.d);
				// 0 in the middle of the view, 1 at its edge
				half e = (half)smoothstep(_Shape.x, _Shape.y, d.z);
				float2 away = d.xy / max(length(d.xy), 1e-4);
				half side = lerp(1.0h, (half)saturate(dot(away, _Side.xy) * 1.5 - 0.35), (half)_Side.z);
				// broad swirls that stand still
				half band = 0.55h + 0.45h * (half)sin(atan2(away.y, away.x) * 6 + d.z * 14);
				half ea = _Edge.a * e * side * lerp(1.0h, band, (half)_Shape.z);
				half3 fill = _Fill.rgb, edge = _Edge.rgb;
				#ifndef UNITY_COLORSPACE_GAMMA
				fill = SRGBToLinear(fill); edge = SRGBToLinear(edge);
				#endif
				// light is added to the view, everything else covers it; the edge lies over the flash
				half cover = 1.0h - (1.0h - ea) * (1.0h - _Fill.a * (1.0h - (half)_Shape.w));
				return half4(fill * _Fill.a * (1.0h - ea) + edge * ea, cover);
			}
			ENDHLSL
		}
	}
}
