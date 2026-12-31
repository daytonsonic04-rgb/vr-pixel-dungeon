// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// All instanced effects. The instance data comes from a structured buffer written by FxBatcher.cs; one keyword per look.
// Colours are computed in gamma space as in the 2D game (texture * mul + add) and converted at the end.
Shader "SPDVR/Fx/FxInstanced" {
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
		[HideInInspector] _SrcBlend ("Src", Float) = 5
		[HideInInspector] _DstBlend ("Dst", Float) = 10
		[HideInInspector] _ZWrite ("ZWrite", Float) = 0
		[HideInInspector] _Cull ("Cull", Float) = 0
		[HideInInspector] _Additive ("Additive", Float) = 0
	}
	SubShader {
		Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }
		Pass {
			Tags { "LightMode" = "UniversalForward" }
			Blend [_SrcBlend] [_DstBlend], Zero One
			ZWrite [_ZWrite]
			Cull [_Cull]
			HLSLPROGRAM
			#pragma target 4.5
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#pragma instancing_options procedural:FxSetup
			#include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
			#pragma multi_compile_local _FX_PICTURE _FX_SOLID _FX_CUTOUT _FX_GLOW _FX_PUFF _FX_BUBBLE _FX_BEAM _FX_CURTAIN _FX_RING
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

			struct FxInstance {
				float4 position; // xyz, seed
				float4 rotation; // quaternion
				float4 size;     // xyz, near fade
				float4 uv;       // xMin yMin xMax yMax
				uint mul, add;
				float p0, p1;
			};
			StructuredBuffer<FxInstance> _FxInstances;
			float _FxBase; // a whole number; integers in property blocks are not reliable on every graphics API
			void FxSetup() {}

			TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
			CBUFFER_START(UnityPerMaterial)
				float4 _MainTex_ST;
				float _SrcBlend, _DstBlend, _ZWrite, _Cull, _Additive;
			CBUFFER_END
			float4 _FxNear; // x..y metres: invisible .. fully visible
			float _FxTime;

			struct A { float3 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
			struct V {
				float4 p : SV_POSITION;
				float4 uv : TEXCOORD0;             // atlas uv, face uv
				half4 mul : TEXCOORD1;
				half4 add : TEXCOORD2;
				float4 k : TEXCOORD3;              // seed, p0, p1, fog
				#if defined(_FX_BUBBLE)
				float3 n : TEXCOORD4;
				float3 view : TEXCOORD5;
				#endif
				UNITY_VERTEX_OUTPUT_STEREO
			};

			float3 Turn(float4 q, float3 v) { float3 t = 2 * cross(q.xyz, v); return v + q.w * t + cross(q.xyz, t); }
			half4 Unpack(uint c) { return half4(c >> 24, c >> 16 & 255, c >> 8 & 255, c & 255) / 255.0h; }

			V vert(A i) {
				V o = (V)0;
				UNITY_SETUP_INSTANCE_ID(i);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				#if defined(UNITY_PROCEDURAL_INSTANCING_ENABLED)
				FxInstance d = _FxInstances[(int)(_FxBase + 0.5) + (int)unity_InstanceID];
				#else
				FxInstance d = (FxInstance)0;
				#endif
				float3 world = d.position.xyz + Turn(d.rotation, i.p * d.size.xyz);
				o.p = TransformWorldToHClip(world);
				o.uv = float4(lerp(d.uv.xy, d.uv.zw, i.uv), i.uv);
				o.mul = Unpack(d.mul);
				o.add = (Unpack(d.add) * 255.0h - 128.0h) / 127.0h;
				o.k = float4(d.position.w, d.p0, d.p1, ComputeFogFactor(o.p.z));
				float dist = distance(world, GetCameraPositionWS());
				if (d.size.w > 0.5) o.mul.a *= saturate((dist - _FxNear.x) / max(_FxNear.y - _FxNear.x, 1e-4));
				#if defined(_FX_SOLID)
				// a fixed light from above, so that a voxel reads as a small block
				float3 n = Turn(d.rotation, i.n);
				half shade = 0.78h + 0.22h * n.y + 0.07h * n.x;
				o.mul.rgb *= lerp(shade, 1.0h, (half)_Additive);
				#endif
				#if defined(_FX_CUTOUT)
				o.mul.rgb *= 1.0h - 0.3h * step(0.01, 0.5 - abs(i.p.z)); // the edge of the slab is darker than its two faces
				#endif
				#if defined(_FX_BUBBLE)
				o.n = Turn(d.rotation, i.n);
				o.view = GetCameraPositionWS() - world;
				#endif
				return o;
			}

			half4 Picture(V i) {
				half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.xy);
				#ifndef UNITY_COLORSPACE_GAMMA
				c.rgb = LinearToSRGB(c.rgb);
				#endif
				return c;
			}

			float Dither(float2 px) { // ordered 4x4
				uint2 q = (uint2)px & 3;
				uint x = q.x ^ q.y;
				uint v = (x & 1) << 3 | (q.y & 1) << 2 | (x & 2) | (q.y & 2) >> 1;
				return (v + 0.5) / 16.0;
			}

			half4 frag(V i) : SV_Target {
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
				half4 c;
				float2 r = i.uv.zw * 2 - 1;
				float t = _FxTime;
				#if defined(_FX_PICTURE)
				c = Picture(i) * i.mul + i.add;
				clip(c.a - 0.01h);
				#elif defined(_FX_SOLID)
				c = i.mul + i.add;
				#elif defined(_FX_CUTOUT)
				half4 tex = Picture(i);
				clip(tex.a - 0.7h); // half transparent outlines and shadows only make sense on a flat picture
				c = half4(tex.rgb * i.mul.rgb + i.add.rgb, saturate(i.mul.a + i.add.a));
				clip(c.a - (half)Dither(i.p.xy) * 0.98h);
				#elif defined(_FX_GLOW)
				half g = (half)saturate(1 - length(r));
				c = half4(i.mul.rgb, i.mul.a * g * g);
				#elif defined(_FX_PUFF)
				// a chunky, lumpy cloud: 14 x 14 "pixels", as if drawn for the game
				float2 q = (floor(i.uv.zw * 14) + 0.5) / 14 * 2 - 1;
				float s = i.k.x * 37, an = atan2(q.y, q.x);
				float lump = 0.72 + 0.12 * sin(an * 3 + s + t * 0.5) + 0.09 * sin(an * 5 - s * 2 - t * 0.7);
				half d = (half)saturate((lump - length(q)) * 2.6);
				half shade = 0.86h + 0.14h * (half)q.y; // lit from above
				c = half4(i.mul.rgb * lerp(shade, 1.0h, (half)_Additive), i.mul.a * d);
				#elif defined(_FX_BUBBLE)
				half f = 1 - (half)abs(dot(normalize(i.n), normalize(i.view)));
				float2 h = i.uv.zw * float2(24, 14);
				half cell = (half)step(0.86, frac(h.x + 0.5 * floor(h.y))) + (half)step(0.86, frac(h.y));
				half wave = 0.6h + 0.4h * (half)sin(i.uv.w * 20 - t * 3);
				c = half4(i.mul.rgb, i.mul.a * saturate(f * f * 1.4h + saturate(cell) * 0.22h * wave));
				#elif defined(_FX_BEAM)
				// p0: 0 smooth beam, 1 crackling bolt; p1: length in cells
				float y = abs(r.y), flow = i.uv.z * i.k.z;
				half core = (half)saturate(1 - y * 3.2), glow = (half)saturate(1 - y);
				half n = 0.82h + 0.18h * (half)sin(flow * 9 - t * 26 + i.k.x * 9);
				glow *= glow;
				c = half4(lerp(i.mul.rgb, half3(1, 1, 1), core * 0.85h), i.mul.a * saturate(glow * 0.65h * n + core));
				#elif defined(_FX_CURTAIN)
				// a wall of light round a cell in danger: bright at the floor, with stripes that climb
				half fade = (half)(1 - i.uv.w); fade *= fade;
				half stripe = (half)step(0.5, frac(i.uv.w * 4 - t * 1.6 + abs(r.x) * 0.5));
				half edge = (half)saturate((abs(r.x) - 0.9) * 10);
				half foot = (half)step(i.uv.w, 0.05);
				c = half4(i.mul.rgb, i.mul.a * saturate(fade * (0.4h + 0.35h * stripe) + edge * fade * 0.5h + foot * 0.8h));
				#else // _FX_RING: water ripple; p0: 0..1 progress
				float d = length(r), p = i.k.y;
				half a = (half)saturate(1 - abs(d - p) * 9) + 0.5h * (half)saturate(1 - abs(d - p * 0.6) * 9);
				c = half4(i.mul.rgb, i.mul.a * a);
				#endif

				c = saturate(c);
				#ifndef UNITY_COLORSPACE_GAMMA
				c.rgb = SRGBToLinear(c.rgb);
				#endif
				c.rgb = MixFogColor(c.rgb, unity_FogColor.rgb * (half)(1 - _Additive), i.k.w);
				return c;
			}
			ENDHLSL
		}
	}
}
