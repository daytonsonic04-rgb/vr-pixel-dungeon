// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// Shared by Body.shader and Ghost.shader. Lit per vertex: the solids are small and made of many faces, and vertices are
// far cheaper than pixels on a headset.
#ifndef SPDVR_ACTOR_LIT
#define SPDVR_ACTOR_LIT
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
CBUFFER_START(UnityPerMaterial)
	float4 _BaseMap_ST;
	float _DstBlend, _Additive;
CBUFFER_END
// One set per solid, from its property block. In an instanced buffer, so that equal solids are drawn in one call.
UNITY_INSTANCING_BUFFER_START(Actor)
	UNITY_DEFINE_INSTANCED_PROP(float4, _Mul)  // gamma, a = opacity
	UNITY_DEFINE_INSTANCED_PROP(float4, _Add)  // gamma, a = opacity
	UNITY_DEFINE_INSTANCED_PROP(float4, _Rim)  // gamma colour of a glow around the outline, a = strength
	UNITY_DEFINE_INSTANCED_PROP(float, _Glow)  // 0..1: how much ignores the light
	UNITY_DEFINE_INSTANCED_PROP(float, _Away)  // 1: show the colours of the back
	UNITY_DEFINE_INSTANCED_PROP(float, _Fog)   // brightness left by the fog of war
UNITY_INSTANCING_BUFFER_END(Actor)
#define ACTOR(name) UNITY_ACCESS_INSTANCED_PROP(Actor, name)

#ifdef _PARTS
// One 3x4 matrix for each moving part of the solid (see Rig.cs); the part of a vertex is in the w of its normal.
float4 _Parts[144];
void MoveParts(inout float3 p, inout half4 n) {
	int k = (int)(n.w * 127.0 + 0.5) * 3;
	float4 v = float4(p, 1); half3 m = n.xyz;
	p = float3(dot(_Parts[k], v), dot(_Parts[k + 1], v), dot(_Parts[k + 2], v));
	n.xyz = half3(dot(_Parts[k].xyz, m), dot(_Parts[k + 1].xyz, m), dot(_Parts[k + 2].xyz, m));
}
#else
void MoveParts(inout float3 p, inout half4 n) {}
#endif

struct ActorIn {
	float4 p : POSITION;
	half4 n : NORMAL;
	float2 uv0 : TEXCOORD0;
	float2 uv1 : TEXCOORD1;
	UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct ActorOut {
	float4 p : SV_POSITION;
	centroid float2 uv : TEXCOORD0;
	half4 light : TEXCOORD1; // rgb linear light, a rim
	half fog : TEXCOORD2;
	UNITY_VERTEX_INPUT_INSTANCE_ID
	UNITY_VERTEX_OUTPUT_STEREO
};

half3 WrapLight(Light l, half3 n) { return l.color * (l.distanceAttenuation * saturate(dot(n, l.direction) * 0.65h + 0.35h)); }

ActorOut ActorVert(ActorIn i) {
	ActorOut o;
	UNITY_SETUP_INSTANCE_ID(i);
	UNITY_TRANSFER_INSTANCE_ID(i, o);
	UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
	MoveParts(i.p.xyz, i.n);
	float3 w = TransformObjectToWorld(i.p.xyz);
	half3 n = SafeNormalize(TransformObjectToWorldNormal(i.n.xyz, false));
	o.p = TransformWorldToHClip(w);
	o.uv = lerp(i.uv0, i.uv1, ACTOR(_Away));
	half3 light = max(SampleSH(n), 0) + WrapLight(GetMainLight(), n);
	#if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
		uint count = GetAdditionalLightsCount();
		for (uint k = 0; k < count; k++) light += WrapLight(GetAdditionalLight(k, w), n);
	#endif
	// The 2D game never hides a visible creature in the dark: keep a little light everywhere, with the shape still readable.
	half shape = 0.22h + 0.1h * n.y;
	light += shape * saturate(1.0h - light);
	// The player's own light is at his head: a body in the next cell gets far more than it can show, and everything pale would become
	// one white patch. So the light levels off from 0.75 on and never passes about 1.05, with its hue kept.
	half most = max(max(light.r, light.g), max(light.b, 0.01h));
	if (most > 0.75h) light *= (0.75h + 0.3h * (1.0h - exp(-min((most - 0.75h) / 0.3h, 10.0h)))) / most;
	light = lerp(light, half3(1, 1, 1), (half)ACTOR(_Glow));
	half seen = (half)ACTOR(_Fog);
	half3 v = normalize(GetWorldSpaceViewDir(w));
	half edge = 1.0h - saturate(dot(n, v));
	o.light = half4(light * (seen * seen), edge * edge * (half)ACTOR(_Rim).a * seen);
	o.fog = ComputeFogFactor(o.p.z);
	return o;
}

// The game's colour arithmetic, texture * mul + add, is meant for gamma values; light is linear. Gamma 2 is close enough.
half4 ActorColour(ActorOut i) {
	UNITY_SETUP_INSTANCE_ID(i);
	half4 mul = (half4)ACTOR(_Mul), add = (half4)ACTOR(_Add);
	half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
	half3 g = sqrt(max(t.rgb * i.light.rgb, 0.0h)) * mul.rgb;
	g += add.rgb * max(sqrt(i.light.g), 0.6h * (half)ACTOR(_Fog)) + (half3)ACTOR(_Rim).rgb * i.light.a;
	g = saturate(g);
	// a figure made of light fades to nothing in the distance, not to the colour of the air
	return half4(MixFogColor(g * g, (half3)unity_FogColor.rgb * (1.0h - (half)_Additive), i.fog), saturate(t.a * mul.a + add.a));
}
#endif
