// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// The hall around the menu panel: light baked into vertex colours, pixel-art stone, torches that flicker, and fog.
// Vertex alpha is the share of torch light; uv2 = (sway in metres, phase) for the flames.
Shader "SPDVR/UI/Lobby" {
	Properties {
		[NoScaleOffset] _MainTex ("Stone", 2D) = "white" {}
		_FogColor ("Fog", Color) = (0.012,0.012,0.02,1)
		_FogStart ("Fog start", Float) = 4
		_FogEnd ("Fog end", Float) = 14
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
		Pass {
			Tags { "LightMode"="UniversalForward" }
			Cull Back
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
			CBUFFER_START(UnityPerMaterial)
				half4 _FogColor;
				float _FogStart, _FogEnd;
			CBUFFER_END
			struct appdata { float4 pos : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 sway : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
			struct v2f { float4 pos : SV_POSITION; half3 color : COLOR; float2 uv : TEXCOORD0; half fog : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
			v2f vert (appdata v) {
				v2f o;
				UNITY_SETUP_INSTANCE_ID(v);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				float3 p = v.pos.xyz;
				float t = _Time.y;
				p.x += sin(t * 7.0 + v.sway.y) * v.sway.x;
				p.y += sin(t * 11.0 + v.sway.y * 1.7) * v.sway.x * 0.6;
				p.z += cos(t * 6.0 + v.sway.y) * v.sway.x;
				float3 w = TransformObjectToWorld(p);
				o.pos = TransformWorldToHClip(w);
				o.uv = v.uv;
				float flicker = sin(t * 9.0 + v.sway.y) * 0.5 + sin(t * 17.3 + v.sway.y * 2.1) * 0.3 + sin(t * 4.1) * 0.2;
				o.color = v.color.rgb * (1.0 + v.color.a * 0.16 * flicker);
				o.fog = saturate((length(p) - _FogStart) / (_FogEnd - _FogStart));
				return o;
			}
			half4 frag (v2f i) : SV_Target {
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
				half3 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb * i.color;
				return half4(lerp(c, _FogColor.rgb, i.fog), 1);
			}
			ENDHLSL
		}
	}
}
