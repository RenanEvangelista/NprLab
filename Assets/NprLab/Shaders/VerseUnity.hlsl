#ifndef NPRLAB_VERSE_UNITY
#define NPRLAB_VERSE_UNITY
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "VerseCore.hlsl"

float4 _VerseAnchor;    // world position the page patterns hang from
float4 _VerseRim;       // world direction to the rim light
float4 _VerseSun;       // world direction to the painted sun
float4 _VerseSunLight;  // world direction the city is lit from
float _VerseDim;        // 0 to 1: the scenery sinks into the shadow colour behind the fighters. Never applied to them

float3 SceneryDim(float3 c) { return lerp(c, VRgb(0x120a38), _VerseDim); }

// Unity (x right, y up, z forward) to the authoring space of VerseCore, matching Blender's FBX export
float3 ToPage(float3 v) { return float3(-v.x, -v.z, v.y); }

float PageScale() { return _ScaledScreenParams.y / 1080.0; }
float MetresPerPixel(float dist) { return dist * 2.0 / (abs(UNITY_MATRIX_P._m11) * _ScaledScreenParams.y); }

/// Pixel position of a clip-space point, in the same convention as SV_Position.
float2 ClipToPixel(float4 c) { return float2(0.5 + 0.5 * c.x / c.w, 0.5 - 0.5 * c.y / c.w) * _ScaledScreenParams.xy; }

/// VerseCore mixes display values; the target is sRGB, so convert once on the way out.
half4 PageOut(float3 c, float slip) { return half4(SRGBToLinear(max(c, 0.0)), slip); }

/// URP's own lighting on the same assets: the performance and stability baseline.
half4 UrpLitOut(float3 displayAlbedo, float3 positionWS, float4 positionCS, float3 normalWS, float3 viewWS)
{
    InputData i = (InputData)0;
    i.positionWS = positionWS;
    i.positionCS = positionCS;
    i.normalWS = normalWS;
    i.viewDirectionWS = half3(viewWS);
    i.shadowCoord = TransformWorldToShadowCoord(positionWS);
    i.bakedGI = half3(SampleSH(half3(normalWS)));
    i.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    i.shadowMask = half4(1, 1, 1, 1);
    SurfaceData d = (SurfaceData)0;
    d.albedo = half3(SRGBToLinear(displayAlbedo));
    d.smoothness = 0.25;
    d.occlusion = 1.0;
    d.alpha = 1.0;
    return half4(UniversalFragmentPBR(i, d).rgb, 0.0);
}
#endif
