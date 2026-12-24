// The only fullscreen pass: plates slip by the amount stored in alpha, then grade, vignette and paper grain.
Shader "Hidden/NPR Lab/VerseComposite"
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
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "VerseCore.hlsl"
            float4 _VerseGrain;     // xy offset, changed on twos
            float _VerseRush;       // 0 to 1: speed at the border of the picture, for one big blow. 0 skips it
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.texcoord;
                float4 mid = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0);
                float px = (mid.a * 6.4 + 1.0) / 1080.0;                       // slip in screen heights
                float2 k = float2(px * _ScreenParams.y / _ScreenParams.x, -px * 0.35);
                float3 c;
                c.r = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + k, 0).r;
                c.g = mid.g;
                c.b = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv - k, 0).b;
                c = LinearToSRGB(c);
                UNITY_BRANCH if (_VerseRush > 0.0) c = VerseRushLines(c, uv, _ScreenParams.x / _ScreenParams.y, _VerseRush, 1.0 / _ScreenParams.y);
                float2 page = float2(uv.x, 1.0 - uv.y);
                c = VerseGrade(c, page, VHash(floor(i.positionCS.xy) + _VerseGrain.xy));
                return half4(SRGBToLinear(c), 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
