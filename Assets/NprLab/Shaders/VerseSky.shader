Shader "NPR Lab/Verse Sky"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Pass
        {
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "VerseUnity.hlsl"
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };
            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.dir = positionOS.xyz;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { return PageOut(SceneryDim(VerseSky(ToPage(normalize(i.dir)), ToPage(_VerseSun.xyz), MetresPerPixel(1.0))), VerseSlipSky); }
            ENDHLSL
        }
    }
    Fallback Off
}
