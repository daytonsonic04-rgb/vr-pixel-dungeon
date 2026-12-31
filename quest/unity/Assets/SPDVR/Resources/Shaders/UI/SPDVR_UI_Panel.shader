// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// Draws a part of the original UI (premultiplied, gamma-space RGBA, top row at v = 0) on a panel in the world.
// Four rotated samples per pixel from sharper mips keep small pixel text crisp and still at Quest 3 resolution.
Shader "SPDVR/UI/Panel" {
	Properties {
		[NoScaleOffset] _MainTex ("UI surface", 2D) = "black" {}
		_Fade ("Opacity", Range(0,1)) = 1
		_Tint ("Tint", Color) = (1,1,1,1)
		[Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 4
	}
	SubShader {
		Tags { "RenderType"="Transparent" "Queue"="Overlay" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
		Pass {
			Tags { "LightMode"="UniversalForward" }
			Blend One OneMinusSrcAlpha
			ZWrite Off
			ZTest [_ZTest]
			Cull Back
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
			CBUFFER_START(UnityPerMaterial)
				half4 _Tint;
				half _Fade;
				float _ZTest;
			CBUFFER_END
			struct appdata { float4 pos : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
			// centroid: at an edge the sample stays inside, so nothing of the picture's neighbours shows
			struct v2f { float4 pos : SV_POSITION; centroid float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
			v2f vert (appdata v) {
				v2f o;
				UNITY_SETUP_INSTANCE_ID(v);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				o.pos = TransformObjectToHClip(v.pos.xyz);
				o.uv = v.uv;
				return o;
			}
			half3 ToLinear (half3 c) { return c * (c * (c * 0.305306011h + 0.682171111h) + 0.012522878h); }
			half4 frag (v2f i) : SV_Target {
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
				float2 dx = ddx(i.uv), dy = ddy(i.uv);
				half4 c = SAMPLE_TEXTURE2D_BIAS(_MainTex, sampler_MainTex, i.uv + dx * 0.125 + dy * 0.375, -1.0);
				c += SAMPLE_TEXTURE2D_BIAS(_MainTex, sampler_MainTex, i.uv - dx * 0.125 - dy * 0.375, -1.0);
				c += SAMPLE_TEXTURE2D_BIAS(_MainTex, sampler_MainTex, i.uv + dx * 0.375 - dy * 0.125, -1.0);
				c += SAMPLE_TEXTURE2D_BIAS(_MainTex, sampler_MainTex, i.uv - dx * 0.375 + dy * 0.125, -1.0);
				c *= 0.25h;
				c.a = max(c.a, max(c.r, max(c.g, c.b))); // additive glows have more colour than alpha
				half3 rgb = c.rgb / max(c.a, 0.002h);
				#ifndef UNITY_COLORSPACE_GAMMA
				rgb = ToLinear(rgb);
				#endif
				half a = c.a * _Fade;
				return half4(rgb * _Tint.rgb * a, a);
			}
			ENDHLSL
		}
	}
}
