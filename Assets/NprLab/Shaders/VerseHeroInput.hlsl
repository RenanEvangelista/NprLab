#ifndef NPRLAB_VERSE_HERO_INPUT
#define NPRLAB_VERSE_HERO_INPUT
// Included by every pass so the constant buffer matches (SRP Batcher).
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
TEXTURE2D(_BaseMap);    SAMPLER(sampler_BaseMap);
TEXTURE2D(_StrokeMap);  SAMPLER(sampler_StrokeMap);
CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    float _InkWidth, _InkPush, _RimWidth, _RimForce;
    float _Shade, _ShadeInk, _QuietFace, _Pad0;
CBUFFER_END
#endif
