Shader "NPR Lab/Neon Figure"
{
    Properties
    {
        [MainTexture] _BaseMap("Colour (RGB, display values) and class (A)", 2D) = "white" {}
        [NoScaleOffset] _MaskMap("Masks (R glow, G material in steps of 32, B inner line, A gloss)", 2D) = "black" {}
        _Masked("Has a mask of its own", Range(0, 1)) = 0
        _LineWidth("Line, in pixels of a 1080p picture", Range(0, 4)) = 1.7
        _Saturation("Saturation", Range(0, 1.5)) = 1
        _Value("Value", Range(0, 1.5)) = 1
        _GlowForce("Glow", Range(0, 3)) = 1
        _ShellPush("Line depth push (m)", Range(0, 0.03)) = 0.004
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "NeonFigureInput.hlsl"
            #include "NeonUnity.hlsl"
            float4 _VfxFace;

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; };
            Varyings Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(normalOS);
                o.uv = uv;
                return o;
            }
            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                float4 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv), mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv);
                float3 n = normalize(i.normalWS); if (!front) n = -n;
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                Light key = GetMainLight(TransformWorldToShadowCoord(i.positionWS + n * 0.015));
                NeonSurface s;
                s.albedo = saturate(lerp(dot(paint.rgb, float3(0.30, 0.55, 0.15)).xxx, paint.rgb, _Saturation) * _Value);
                s.glow = mask.r * _GlowForce; s.gloss = mask.a; s.drawn = mask.b;
                float kind = mask.g * 255.0 / 32.0;                                   // 0 skin, 1 hair, 2 cloth, 3 leather, 4 metal, 5 light, 6 eye
                s.hair = saturate(1.5 - abs(kind - 1.0) * 3.0) * _Masked;
                s.leather = saturate(1.5 - abs(kind - 3.0) * 3.0) * _Masked;
                s.eye = saturate(kind * 2.0 - 10.5) * _Masked;
                s.skin = saturate(1.5 - kind * 3.0) * _Masked;
                s.face = max(s.skin, s.eye) * saturate((1.75 - distance(i.positionWS, _VfxFace.xyz) / max(_VfxFace.w, 1e-3)) * 2.2);
                // the mesh of the face is coarse and would break the edge of the shadow: there the light sees a rounder head
                s.N = ToPage(normalize(lerp(n, normalize(i.positionWS - _VfxFace.xyz), 0.75 * s.face))); s.V = ToPage(view); s.L = ToPage(key.direction); s.R = ToPage(normalize(UNITY_MATRIX_V[0].xyz * 0.55 + float3(0, 0.75, 0) - view * 0.45));      // the city is lit all around: some of it is always behind her
                s.shadow = key.shadowAttenuation;
                float3 glow, c = NeonFigure(s, glow);
                return NeonOut(c, glow);
            }
            ENDHLSL
        }
        // A thin even line: back faces pushed out by a fixed number of pixels, a little less far away.
        Pass
        {
            Name "Line"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "NeonFigureInput.hlsl"
            #include "NeonUnity.hlsl"
            float4 Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL) : SV_POSITION
            {
                float3 p = TransformObjectToWorld(positionOS.xyz), n = TransformObjectToWorldNormal(normalOS), eye = p - _WorldSpaceCameraPos;
                float far = length(eye), width = _LineWidth * PageScale() * clamp(5.0 / far, 0.6, 1.5);
                float4 c = TransformWorldToHClip(p + eye / far * _ShellPush);
                float2 d = mul((float2x3)UNITY_MATRIX_VP, n) * _ScaledScreenParams.xy;
                c.xy += d / max(length(d), 1e-5) * width * 2.0 / _ScaledScreenParams.xy * c.w;
                return c;
            }
            half4 Frag() : SV_Target { return NeonOut(float3(0.030, 0.026, 0.055), 0.0); }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "NeonFigureInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #include "NeonFigureInput.hlsl"
            float4 DepthVert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half DepthFrag(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
            ENDHLSL
        }
    }
    Fallback Off
}
