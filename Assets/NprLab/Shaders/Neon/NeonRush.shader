// The speed lines of the Verse composite, for the style that has no such pass: one triangle over the picture, drawn only while _VerseRush is on.
Shader "NPR Lab/Neon Rush"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+100" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "NeonUnity.hlsl"
            float _VerseRush;
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings Vert(float4 positionOS : POSITION) { Varyings o; o.positionCS = float4(positionOS.xy, UNITY_NEAR_CLIP_VALUE, 1.0); return o; }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.positionCS.xy / _ScaledScreenParams.xy; float aspect = _ScaledScreenParams.x / _ScaledScreenParams.y, px = 1.0 / _ScaledScreenParams.y;
                float3 none = VerseRushLines(0.0, uv, aspect, _VerseRush, px), all_ = VerseRushLines(1.0, uv, aspect, _VerseRush, px);
                float cover = 1.0 - saturate(all_.g - none.g);
                clip(cover - 0.004);
                return half4(SRGBToLinear(none / cover) * cover, cover);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
