// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// Draws a part of the UI surface (see UiSurface.cs): premultiplied gamma-space colour, top row at v = 0.
Shader "SPDVR/UISurface" {
	Properties {
		[MainTexture] _MainTex ("UI surface", 2D) = "black" {}
		_Opacity ("Opacity", Range(0, 1)) = 1
		[Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 4
	}
	SubShader {
		Tags { "RenderType" = "Transparent" "Queue" = "Transparent+100" "RenderPipeline" = "UniversalPipeline" }
		Pass {
			Tags { "LightMode" = "UniversalForward" }
			Cull Off
			ZWrite Off
			ZTest [_ZTest]
			Blend One OneMinusSrcAlpha
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
			TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
			CBUFFER_START(UnityPerMaterial)
				float4 _MainTex_ST;
				half _Opacity;
				float _ZTest;
			CBUFFER_END
			struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
			struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
			V vert(A i) {
				V o;
				UNITY_SETUP_INSTANCE_ID(i);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				o.p = TransformObjectToHClip(i.p.xyz);
				o.uv = i.uv;
				return o;
			}
			half4 frag(V i) : SV_Target {
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
				half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
				// the game blended in gamma space: undo the premultiplication before converting to linear
				half3 rgb = SRGBToLinear(saturate(c.rgb / max(c.a, 0.004)));
				half a = c.a * _Opacity;
				return half4(rgb * a, a);
			}
			ENDHLSL
		}
	}
}
