// Writes motion (rg), linear eye depth (b) and a surface flag (a) for the stability meter. Capture runs only.
Shader "Hidden/NPR Lab/AuxCapture"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off Blend Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            TEXTURE2D_X(_AuxMotion);
            TEXTURE2D_X_FLOAT(_AuxDepth);
            float4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 mv = SAMPLE_TEXTURE2D_X_LOD(_AuxMotion, sampler_PointClamp, i.texcoord, 0).rg;
                float raw = SAMPLE_TEXTURE2D_X_LOD(_AuxDepth, sampler_PointClamp, i.texcoord, 0).r;
            #if UNITY_REVERSED_Z
                float hit = raw > 0.0 ? 1.0 : 0.0;
            #else
                float hit = raw < 1.0 ? 1.0 : 0.0;
            #endif
                return float4(mv, LinearEyeDepth(raw, _ZBufferParams), hit);
            }
            ENDHLSL
        }
    }
}
