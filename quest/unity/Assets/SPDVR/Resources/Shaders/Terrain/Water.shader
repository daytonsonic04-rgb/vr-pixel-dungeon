// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// Water, lava and what falls over edges. Opaque: the pictures of the 2D game are too.
Shader "SPDVR/Terrain/Water" {
	Properties {
		[NoScaleOffset] _Tiles ("Tiles", 2DArray) = "" {}
		[NoScaleOffset] _Normals ("Normals", 2DArray) = "" {}
		[NoScaleOffset] _FogMap ("Fog of war", 2D) = "white" {}
		[NoScaleOffset] _WaterMap ("Water", 2D) = "white" {}
		_FogScale ("Cells to fog map", Vector) = (1,1,0,0)
		_Sky ("Ambient from above", Vector) = (1,1,1,0)
		_Ground ("Ambient from below", Vector) = (1,1,1,0)
		_Look ("Lava glow, water speed, wind", Vector) = (0,1,1,0)
		_Grid ("Cell lines", Float) = 0
	}
	SubShader {
		Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
		Pass {
			Tags { "LightMode" = "UniversalForward" }
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
			#pragma multi_compile_fog
			#include "TerrainLit.hlsl"
			TerrainOut vert(TerrainIn i) {
				float3 p = i.p;
				// A slow swell, the same on both sides of every cell border. Falling water keeps its place.
				p.y += (1 - i.uv.w) * 0.012 * sin(_Time.y * 1.1 + p.x * 1.7 + p.z * 2.3) * _Look.y;
				return TerrainVertex(i, p);
			}
			half4 frag(TerrainOut i) : SV_Target {
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
				float t = frac(_Time.y * 5 / 32 * _Look.y * (1 + 7 * i.uv.w)), lod;
				float2 drift = 0.012 * sin(_Time.y * float2(0.7, 0.9) + i.cell.zx * 2.1) * (1 - i.uv.w);
				float2 uv = Crisp(i.uv.xy + drift, 32, lod) - float2(0, t);
				half3 a = SAMPLE_TEXTURE2D_LOD(_WaterMap, sampler_WaterMap, uv, lod).rgb;
				// Ripples tilt the light and carry a glint towards the eye.
				half2 r = half2(sin(i.cell.x * 9.0 + _Time.y * 1.9 + sin(i.cell.z * 5.0)), sin(i.cell.z * 8.0 - _Time.y * 1.6 + sin(i.cell.x * 6.0)));
				half3 n = normalize(i.n.xyz + half3(r.x, 0, r.y) * (0.10h * (1 - (half)i.uv.w)));
				half own = max(i.n.w, _Look.x * 0.85h);
				half3 light = TerrainLight(i.w, n, own);
				#if defined(_ADDITIONAL_LIGHTS)
				half3 v = normalize(GetWorldSpaceViewDir(i.w));
				uint count = GetAdditionalLightsCount();
				for (uint k = 0u; k < count; k++) {
					Light l = GetAdditionalLight(k, i.w);
					half3 e = l.color * l.distanceAttenuation;
					half s = saturate(dot(n, normalize(l.direction + v)));
					s *= s; s *= s; s *= s; s *= s; s *= s;
					light += e * (s * 1.5h / (1.0h + max(e.r, max(e.g, e.b))));
				}
				#endif
				return half4(Finish(a * (i.c.rgb * i.c.rgb), light, own, FogOfWar(i.cell.xyz), i.cell.w), 1);
			}
			ENDHLSL
		}
	}
}
