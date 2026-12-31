// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// Grass, chains, bars: pictures with holes, seen from both sides. Swayed by the air and by nothing else.
Shader "SPDVR/Terrain/Cutout" {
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
		Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
		Pass {
			Tags { "LightMode" = "UniversalForward" }
			Cull Off
			AlphaToMask On
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
			#pragma multi_compile_fog
			#include "TerrainLit.hlsl"
			TerrainOut vert(TerrainIn i) {
				float3 p = i.p;
				float2 s = sin(_Time.y * float2(1.3, 1.7) + p.xz * float2(1.9, 2.3)) + 0.5 * sin(_Time.y * 2.9 + p.zx * 4.1);
				p.xz += s * (i.uv.w * _Look.z);
				return TerrainVertex(i, p);
			}
			half4 frag(TerrainOut i, bool front : SV_IsFrontFace) : SV_Target {
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
				float lod;
				float2 uv = Crisp(i.uv.xy, 16, lod);
				half4 a = SAMPLE_TEXTURE2D_ARRAY_LOD(_Tiles, sampler_Tiles, uv, round(i.uv.z), lod);
				a.a = saturate((a.a - 0.5h) / max(fwidth(a.a), 0.001h) + 0.5h);
				clip(a.a - 0.004h);
				// Mostly lit from above: blades that face away must not turn black, they are thin.
				half3 n = normalize(normalize(i.n.xyz) * (front ? 0.45h : -0.45h) + half3(0, 1, 0));
				half3 light = TerrainLight(i.w, n, i.n.w);
				return half4(Finish(a.rgb * (i.c.rgb * i.c.rgb), light, i.n.w, FogOfWar(i.cell.xyz), i.cell.w), a.a);
			}
			ENDHLSL
		}
	}
}
