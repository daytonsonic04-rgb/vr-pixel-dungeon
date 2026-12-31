// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// Vertex-coloured geometry that is rebuilt every frame: polygons (flares, arcs) and floating text (_FX_FONT).
Shader "SPDVR/Fx/FxMesh" {
	Properties {
		_MainTex ("Font texture", 2D) = "white" {}
		[HideInInspector] _DstBlend ("Dst", Float) = 10
		[HideInInspector] _Additive ("Additive", Float) = 0
	}
	SubShader {
		Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }
		Pass {
			Tags { "LightMode" = "UniversalForward" }
			Blend SrcAlpha [_DstBlend], Zero One
			ZWrite Off
			Cull Off
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
			#pragma multi_compile_local _ _FX_FONT
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
			TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
			CBUFFER_START(UnityPerMaterial)
				float4 _MainTex_ST;
				float _DstBlend, _Additive;
			CBUFFER_END
			struct A { float3 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
			struct V { float4 p : SV_POSITION; half4 c : COLOR; float3 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
			V vert(A i) {
				V o = (V)0;
				UNITY_SETUP_INSTANCE_ID(i);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				o.p = TransformObjectToHClip(i.p);
				o.c = i.c;
				#ifndef UNITY_COLORSPACE_GAMMA
				o.c.rgb = SRGBToLinear(o.c.rgb);
				#endif
				o.uv = float3(i.uv, ComputeFogFactor(o.p.z));
				return o;
			}
			half4 frag(V i) : SV_Target {
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
				half4 c = i.c;
				#if defined(_FX_FONT)
				c.a *= SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.xy).a;
				#else
				c.rgb = MixFogColor(c.rgb, unity_FogColor.rgb * (half)(1 - _Additive), i.uv.z);
				#endif
				return c;
			}
			ENDHLSL
		}
	}
}
