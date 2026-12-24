#ifndef NPRLAB_NEON_UNITY
#define NPRLAB_NEON_UNITY
#include "../VerseUnity.hlsl"
#include "NeonCore.hlsl"

TEXTURECUBE(_NeonCube); SAMPLER(sampler_NeonCube);      // the still city around the slab, drawn once when the style starts
float4 _NeonCentre;     // where it was drawn from; w: how far the buildings are
float4 _NeonGlowAt[3];  // axe, heroine, enemy: world position, w = strength
float4 _NeonGlowTint[3];
float4 _NeonOn;         // x reflections, y haze: for measuring what each part costs

float3 NeonDim(float3 c) { return lerp(c, NeonDark, _VerseDim * 0.8); }

/// Display colour plus light that glows. The target of this style is HDR; alpha is not stored (11-bit floats) and nothing reads it.
half4 NeonOut(float3 c, float3 glow) { return half4(SRGBToLinear(max(c, 0.0)) + glow, 1.0); }
#endif
