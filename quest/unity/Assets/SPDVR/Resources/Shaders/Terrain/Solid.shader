// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// Floors, walls and everything else without holes.
Shader "SPDVR/Terrain/Solid" {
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
		Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
		Pass {
			Tags { "LightMode" = "UniversalForward" }
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
			#pragma multi_compile_fog
			#include "TerrainLit.hlsl"
			TerrainOut vert(TerrainIn i) { return TerrainVertex(i, i.p); }
			half4 frag(TerrainOut i) : SV_Target {
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
				float lod;
				float2 uv = Crisp(i.uv.xy, 16, lod);
				half3 a = SAMPLE_TEXTURE2D_ARRAY_LOD(_Tiles, sampler_Tiles, uv, round(i.uv.z), lod).rgb * (i.c.rgb * i.c.rgb);
				if (_Grid > 0 && i.t.w > 0.5h && abs(i.cell.y) < 0.02) {
					float2 d = abs(frac(i.cell.xz + 0.5) - 0.5), f = max(fwidth(i.cell.xz), 1e-4);
					a *= 1.0h - _Grid * (half)saturate(1.5 - min(d.x / f.x, d.y / f.y) / 1.5);
				}
				half3 light = TerrainLight(i.w, Bumped(i, uv, lod), i.n.w);
				return half4(Finish(a, light, i.n.w, FogOfWar(i.cell.xyz), i.cell.w), 1);
			}
			ENDHLSL
		}
	}
}
