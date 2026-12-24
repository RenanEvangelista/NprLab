Shader "NPR Lab/Verse Hero"
{
    Properties
    {
        [MainTexture] _BaseMap("Colour (RGB, display values) and class (A)", 2D) = "white" {}
        [NoScaleOffset] _StrokeMap("Stroke map (linear)", 2D) = "grey" {}
        _InkWidth("Ink width", Range(0, 2)) = 1
        _InkPush("Ink depth push (m)", Range(0, 0.03)) = 0.004
        [Header(The defaults are the approved look)]
        _RimWidth("Rim light width", Range(0, 1)) = 1
        _RimForce("Rim light force", Range(0, 1)) = 1
        _Shade("Lighter, coloured shadow", Range(0, 1)) = 0
        _ShadeInk("Hatching", Range(0, 1)) = 1
        _QuietFace("No dots on the skin of the face", Range(0, 1)) = 0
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
            #pragma multi_compile_local_fragment _ _NPR_LIT _NPR_CEL
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "VerseHeroInput.hlsl"
            #include "VerseUnity.hlsl"
            float4 _VfxFace;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float4 tangentWS : TEXCOORD3;
                nointerpolation float2 anchor : TEXCOORD4;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                VertexNormalInputs n = GetVertexNormalInputs(v.normalOS, v.tangentOS);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = n.normalWS;
                o.tangentWS = float4(n.tangentWS, v.tangentOS.w * GetOddNegativeScale());
                o.uv = v.uv;
                o.anchor = ClipToPixel(TransformWorldToHClip(_VerseAnchor.xyz));
                return o;
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                float4 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float3 g = normalize(i.normalWS), n = front ? g : -g;
            #if defined(_NPR_LIT)
                return UrpLitOut(paint.rgb, i.positionWS, i.positionCS, n, view);
            #else
                Light key = GetMainLight(TransformWorldToShadowCoord(i.positionWS + n * 0.012));
              #if defined(_NPR_CEL)
                float lit = step(0.55, dot(n, key.direction) * 0.5 + 0.5) * step(0.5, key.shadowAttenuation);
                return PageOut(paint.rgb * lerp(float3(0.42, 0.34, 0.62), float3(1.1, 1.05, 1.0), lit), 0.0);
              #else
                float4 m = SAMPLE_TEXTURE2D(_StrokeMap, sampler_StrokeMap, i.uv);
                float3 t = SafeNormalize(i.tangentWS.xyz - g * dot(i.tangentWS.xyz, g)), b = cross(g, t) * i.tangentWS.w;
                float2 xy = m.rg * 2.0 - 1.0;
                float3 s = normalize(xy.x * t + xy.y * b + sqrt(max(1.0 - dot(xy, xy), 0.02)) * g);
                VerseSurface v;
                v.albedo = paint.rgb;
                v.cls = paint.a;
                v.N = ToPage(n);
                v.S = ToPage(dot(s, n) < 0.0 ? -s : s);
                v.height = m.b;
                v.id = m.a;
                v.V = ToPage(view);
                v.L = ToPage(key.direction);
                v.R = ToPage(_VerseRim.xyz);
                v.shadow = key.shadowAttenuation;
                v.page = i.positionCS.xy - i.anchor;
                v.U = PageScale();
                VerseTaste taste;
                taste.rimWidth = _RimWidth; taste.rimForce = _RimForce; taste.shade = _Shade; taste.shadeInk = _ShadeInk;
                // _VfxFace: centre and radius of the face. Skin is redder than blue; hair and collar are not, so the reach can be generous
                float skin = saturate((paint.r - paint.b) * 8.0) * saturate((1.75 - distance(i.positionWS, _VfxFace.xyz) / max(_VfxFace.w, 1e-3)) * 2.2);
                taste.quietFace = _QuietFace * skin;
                float tone;
                return PageOut(VerseHero(v, taste, tone), 0.0);
              #endif
            #endif
            }
            ENDHLSL
        }

        // Contour: back faces pushed out in pixels. Heavier on the shadow side, uneven like a pen.
        Pass
        {
            Name "Ink"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local_vertex _ _NPR_LIT _NPR_CEL
            #include "VerseHeroInput.hlsl"
            #include "VerseUnity.hlsl"

            float4 Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL) : SV_POSITION
            {
            #if defined(_NPR_LIT)
                return float4(0, 0, -10, 1);       // clipped: the baseline has no ink
            #else
                float3 p = TransformObjectToWorld(positionOS.xyz), n = TransformObjectToWorldNormal(normalOS);
                float tone = saturate(dot(n, _MainLightPosition.xyz) * 0.5 + 0.5);
                float pen = 0.55 + 0.45 * sin(positionOS.z * 23.0 + positionOS.x * 17.0 + positionOS.y * 23.0);
                float width = (1.3 + 3.8 * saturate(1.05 - tone)) * pen * _InkWidth * PageScale();
                float4 c = TransformWorldToHClip(p + normalize(p - _WorldSpaceCameraPos) * _InkPush);
                float2 d = mul((float2x3)UNITY_MATRIX_VP, n) * _ScaledScreenParams.xy;
                c.xy += d / max(length(d), 1e-5) * width * 2.0 / _ScaledScreenParams.xy * c.w;
                return c;
            #endif
            }
            half4 Frag() : SV_Target { return PageOut(VRgb(0x0d0730), 0.0); }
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
            #include "VerseHeroInput.hlsl"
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
            #include "VerseHeroInput.hlsl"
            float4 DepthVert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half DepthFrag(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "MotionVectors"
            Tags { "LightMode" = "MotionVectors" }
            ColorMask RG Cull Off
            HLSLPROGRAM
            #include "VerseHeroInput.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ObjectMotionVectors.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
