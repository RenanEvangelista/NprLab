Shader "NPR Lab/Verse Smear"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One     // keeps the slip value underneath
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "VerseUnity.hlsl"
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float dist : TEXCOORD1; };
            Varyings Vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.uv = uv;                                 // x age, y metres from the grip
                o.dist = o.positionCS.w;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float4 c = VerseSmear(i.uv.x, i.uv.y, MetresPerPixel(i.dist));
                return half4(SRGBToLinear(c.rgb), c.a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
