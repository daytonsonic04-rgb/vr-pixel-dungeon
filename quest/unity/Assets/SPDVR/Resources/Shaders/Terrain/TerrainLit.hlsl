// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// Shared by all terrain shaders. Object space is the world root's: 1 unit = 1 cell, x east, z north.
#ifndef SPDVR_TERRAIN_LIT
#define SPDVR_TERRAIN_LIT
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D_ARRAY(_Tiles); SAMPLER(sampler_Tiles);
TEXTURE2D_ARRAY(_Normals); SAMPLER(sampler_Normals);
TEXTURE2D(_FogMap); SAMPLER(sampler_FogMap);
TEXTURE2D(_WaterMap); SAMPLER(sampler_WaterMap);

CBUFFER_START(UnityPerMaterial)
	float4 _FogScale; // cells to fog map
	half4 _Sky, _Ground; // answer to the ambient light from above and below
	half4 _Look;      // lava glow, water speed, wind
	half _Grid;       // strength of cell lines on the floor
CBUFFER_END

struct TerrainIn {
	float3 p : POSITION;
	half4 n : NORMAL;     // w: own light
	half4 c : COLOR;      // gamma
	float4 uv : TEXCOORD0; // u, v (down), slice, sway
	UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct TerrainOut {
	float4 p : SV_POSITION;
	float4 uv : TEXCOORD0;    // u, v, slice, sway
	float4 cell : TEXCOORD1;  // position in cells, atmospheric fog factor
	float3 w : TEXCOORD2;
	half4 n : TEXCOORD3;      // world normal, own light
	half4 c : TEXCOORD4;
	half4 t : TEXCOORD5;      // world direction of the picture's right side; w: 1 on upward faces
	half3 b : TEXCOORD6;      // world direction of the picture's top
	UNITY_VERTEX_OUTPUT_STEREO
};

TerrainOut TerrainVertex(TerrainIn i, float3 p) {
	TerrainOut o;
	UNITY_SETUP_INSTANCE_ID(i);
	UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
	o.w = TransformObjectToWorld(p);
	o.p = TransformWorldToHClip(o.w);
	o.uv = i.uv;
	o.cell = float4(p, ComputeFogFactor(o.p.z));
	half3 n = normalize(i.n.xyz);
	// No tangents in the mesh: pictures always stand upright on walls and face south on floors.
	bool flat = abs(n.y) > 0.9h;
	half3 t = flat ? half3(1, 0, 0) : normalize(half3(-n.z, 0, n.x));
	half3 b = flat ? half3(0, 0, 1) : cross(t, n) * (cross(t, n).y < 0 ? -1.0h : 1.0h);
	o.n = half4(TransformObjectToWorldNormal(n), i.n.w);
	o.t = half4(TransformObjectToWorldDir(t), n.y > 0.9h);
	o.b = TransformObjectToWorldDir(b);
	o.c = i.c;
	return o;
}

// Crisp texels with smooth borders one screen pixel wide, and a mip level for the distance.
float2 Crisp(float2 uv, float size, out float lod) {
	float2 px = uv * size, f = fwidth(px);
	float hi = max(f.x, f.y), lo = min(f.x, f.y);
	lod = max(0, log2(max(lerp(lo, hi, 0.6), 1e-4)));
	float2 seam = floor(px + 0.5);
	return (seam + clamp((px - seam) / max(f, 1e-4), -0.5, 0.5)) / size;
}

// rgb: colour multiplier of the fog of war. The 2D game lays black (or blue, for mapped cells) over the picture.
half2 FogOfWar(float3 cell) { return SAMPLE_TEXTURE2D_LOD(_FogMap, sampler_FogMap, cell.xz * _FogScale.xy + _FogScale.zw, 0).rg; }

half3 TerrainLight(float3 w, half3 n, half own) {
	half3 light = max(SampleSH(n), 0) * lerp(_Ground.rgb, _Sky.rgb, n.y * 0.5h + 0.5h);
	Light main = GetMainLight();
	light += main.color * (main.distanceAttenuation * saturate(dot(n, main.direction) * 0.75h + 0.25h));
	#if defined(_ADDITIONAL_LIGHTS)
		uint count = GetAdditionalLightsCount();
		for (uint k = 0u; k < count; k++) {
			Light l = GetAdditionalLight(k, w);
			half3 e = l.color * l.distanceAttenuation;
			// Point lights grow without limit close up: bend the curve so that a wall at arm's length keeps its colours.
			e = e * 1.9h / (1.0h + max(e.r, max(e.g, e.b)) * 1.5h);
			light += e * saturate(dot(n, l.direction) * 0.75h + 0.25h);
		}
	#endif
	return lerp(light, max(light, 1.25h), own);
}

half3 Finish(half3 albedo, half3 light, half own, half2 fow, float atmosphere) {
	half3 c = albedo * light;
	c = c / (1.0h + 0.22h * max(c.r, max(c.g, c.b))); // soft shoulder
	half f = fow.r * fow.r;
	c = c * f + half3(0.010, 0.033, 0.133) * (0.35h * fow.g * step(0.001h, fow.r) * f * 2.0h);
	return MixFog(c, atmosphere);
}

half3 Bumped(TerrainOut i, float2 uv, float lod) {
	half3 m = SAMPLE_TEXTURE2D_ARRAY_LOD(_Normals, sampler_Normals, uv, round(i.uv.z), lod).xyz * 2.0h - 1.0h;
	return normalize(i.n.xyz * m.z + i.t.xyz * m.x + i.b * m.y);
}
#endif
