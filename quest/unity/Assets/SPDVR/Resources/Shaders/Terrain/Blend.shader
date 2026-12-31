// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// Pictures laid over the floor: stains, webs, faded edges.
Shader "SPDVR/Terrain/Blend" {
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
		Tags { "RenderType" = "Transparent" "Queue" = "Transparent-100" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
		Pass {
			Tags { "LightMode" = "UniversalForward" }
			Blend SrcAlpha OneMinusSrcAlpha, Zero One
			ZWrite Off
			Offset -1, -1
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
				// Always one whole picture: stay inside it, or the gold rim of a carpet shines through at its inner edge.
				float inset = min(0.5, exp2(ceil(lod)) / 32);
				uv = clamp(uv, inset, 1 - inset);
				half4 a = SAMPLE_TEXTURE2D_ARRAY_LOD(_Tiles, sampler_Tiles, uv, round(i.uv.z), lod);
				half3 light = TerrainLight(i.w, normalize(i.n.xyz), i.n.w);
				return half4(Finish(a.rgb * (i.c.rgb * i.c.rgb), light, i.n.w, FogOfWar(i.cell.xyz), i.cell.w), a.a * i.c.a);
			}
			ENDHLSL
		}
	}
}
