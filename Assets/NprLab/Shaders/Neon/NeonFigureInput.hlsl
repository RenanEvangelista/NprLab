#ifndef NPRLAB_NEON_FIGURE_INPUT
#define NPRLAB_NEON_FIGURE_INPUT
// Included by every pass so the constant buffer matches (SRP Batcher).
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
TEXTURE2D(_BaseMap);    SAMPLER(sampler_BaseMap);
TEXTURE2D(_MaskMap);    SAMPLER(sampler_MaskMap);
CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    float _LineWidth, _Masked, _Saturation, _Value;
    float _GlowForce, _ShellPush, _Pad0, _Pad1;
CBUFFER_END
#endif
