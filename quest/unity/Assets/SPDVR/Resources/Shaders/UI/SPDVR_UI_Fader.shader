// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// A sphere around the head: fades between scenes, a flash, and the comfort vignette. Panels draw after it.
Shader "SPDVR/UI/Fader" {
	Properties {
		_Color ("Colour", Color) = (0,0,0,1)
		_Fade ("Whole view", Range(0,1)) = 0
		_Vignette ("Vignette", Range(0,1)) = 0
		_Inner ("Clear angle (cosine)", Float) = 0.8
		_Outer ("Dark angle (cosine)", Float) = 0.6
	}
	SubShader {
		Tags { "RenderType"="Transparent" "Queue"="Overlay" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
		Pass {
			Tags { "LightMode"="UniversalForward" }
			Blend SrcAlpha OneMinusSrcAlpha
			ZWrite Off
			ZTest Always
			Cull Off
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			CBUFFER_START(UnityPerMaterial)
				half4 _Color;
				float _Fade, _Vignette, _Inner, _Outer;
			CBUFFER_END
			struct appdata { float4 pos : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
			struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
			v2f vert (appdata v) {
				v2f o;
				UNITY_SETUP_INSTANCE_ID(v);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				o.pos = TransformObjectToHClip(v.pos.xyz);
				o.dir = v.pos.xyz;
				return o;
			}
			half4 frag (v2f i) : SV_Target {
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
				float c = normalize(i.dir).z;
				float ring = _Vignette * smoothstep(_Inner, _Outer, c);
				float a = 1 - (1 - _Fade) * (1 - ring);
				return half4(_Color.rgb * (_Fade / max(a, 1e-3)), a);
			}
			ENDHLSL
		}
	}
}
