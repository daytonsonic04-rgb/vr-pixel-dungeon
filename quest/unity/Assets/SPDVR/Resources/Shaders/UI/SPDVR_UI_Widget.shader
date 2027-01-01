// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// Flat coloured shapes, text and icons of the VR-only panels (keyboard, settings, wheel, messages, pointers).
// _Mode 0: vertex colour. 1: glyph coverage in the alpha of _MainTex. 2: _MainTex is a picture with straight alpha.
// 3: the same, for pictures drawn smaller than they are: four samples to a pixel.
Shader "SPDVR/UI/Widget" {
	Properties {
		[NoScaleOffset] _MainTex ("Texture", 2D) = "white" {}
		_Mode ("Mode", Float) = 0
		_Fade ("Opacity", Range(0,1)) = 1
		[Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 4
	}
	SubShader {
		Tags { "RenderType"="Transparent" "Queue"="Overlay" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
		Pass {
			Tags { "LightMode"="UniversalForward" }
			Blend One OneMinusSrcAlpha
			ZWrite Off
			ZTest [_ZTest]
			Cull Off
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
			CBUFFER_START(UnityPerMaterial)
				float4 _MainTex_TexelSize;
				float _Mode;
				half _Fade;
				float _ZTest;
			CBUFFER_END
			struct appdata { float4 pos : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
			// centroid: at an edge the sample stays inside, so nothing of the picture's neighbours shows
			struct v2f { float4 pos : SV_POSITION; half4 color : COLOR; centroid float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
			half3 ToLinear (half3 c) { return c * (c * (c * 0.305306011h + 0.682171111h) + 0.012522878h); }
			half4 Texel (float2 p) {
				half4 t = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, (p + 0.5) * _MainTex_TexelSize.xy, 0);
				return half4(t.rgb * t.a, t.a);
			}
			// blocky art whose texel borders are blended over one screen pixel, so it neither blurs nor shimmers; w: that pixel in texels
			half4 Blocky (float2 px, float2 w) {
				float2 f = px - 0.5, b = floor(f);
				float2 m = saturate((f - b - 0.5) / w + 0.5);
				half4 t00 = Texel(b), t10 = Texel(b + float2(1, 0)), t01 = Texel(b + float2(0, 1)), t11 = Texel(b + 1);
				return lerp(lerp(t00, t10, m.x), lerp(t01, t11, m.x), m.y);
			}
			v2f vert (appdata v) {
				v2f o;
				UNITY_SETUP_INSTANCE_ID(v);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				o.pos = TransformObjectToHClip(v.pos.xyz);
				o.uv = v.uv;
				o.color = v.color;
				#ifndef UNITY_COLORSPACE_GAMMA
				o.color.rgb = ToLinear(o.color.rgb);
				#endif
				return o;
			}
			half4 frag (v2f i) : SV_Target {
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
				half4 c = i.color;
				if (_Mode > 2.5) {
					float2 px = i.uv * _MainTex_TexelSize.zw, dx = ddx(px) * 0.25, dy = ddy(px) * 0.25;
					float2 w = clamp(fwidth(px) * 0.5, 1e-5, 1.0);
					half4 t = (Blocky(px + dx + dy, w) + Blocky(px + dx - dy, w) + Blocky(px - dx + dy, w) + Blocky(px - dx - dy, w)) * 0.25h;
					t.rgb /= max(t.a, 0.002h);
					c = half4(c.rgb * t.rgb, c.a * t.a);
				} else if (_Mode > 1.5) {
					// blocky art whose texel borders are blended over one screen pixel, so it neither blurs nor shimmers
					float2 px = i.uv * _MainTex_TexelSize.zw;
					float2 w = clamp(fwidth(px), 1e-5, 1.0);
					float2 f = px - 0.5, b = floor(f);
					float2 m = saturate((f - b - 0.5) / w + 0.5);
					half4 t00 = Texel(b), t10 = Texel(b + float2(1, 0)), t01 = Texel(b + float2(0, 1)), t11 = Texel(b + 1);
					half4 t = lerp(lerp(t00, t10, m.x), lerp(t01, t11, m.x), m.y);
					t.rgb /= max(t.a, 0.002h);
					c = half4(c.rgb * t.rgb, c.a * t.a);
				} else if (_Mode > 0.5) {
					float2 dx = ddx(i.uv) * 0.25, dy = ddy(i.uv) * 0.25;
					half a = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, i.uv + dx + dy, 0).a;
					a += SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, i.uv + dx - dy, 0).a;
					a += SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, i.uv - dx + dy, 0).a;
					a += SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, i.uv - dx - dy, 0).a;
					c.a *= a * 0.25h;
				}
				c.a *= _Fade;
				return half4(c.rgb * c.a, c.a);
			}
			ENDHLSL
		}
	}
}
