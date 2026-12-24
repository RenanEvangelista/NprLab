// Buildings and roof. No textures: windows, tiles and brushwork come from world position.
Shader "NPR Lab/Verse City"
{
    Properties { [Toggle(_VERSE_ROOF)] _Roof("Roof", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _VERSE_ROOF
            #pragma multi_compile_local_fragment _ _NPR_LIT _NPR_CEL
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "VerseUnity.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Roof;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; nointerpolation float2 sunPx : TEXCOORD2; };
            Varyings Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(normalOS);
                float4 c = TransformWorldToHClip(_WorldSpaceCameraPos + _VerseSun.xyz * 40.0);
                o.sunPx = c.w > 0.0 ? ClipToPixel(c) : float2(-1e4, 0);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS), view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float dist = max(-TransformWorldToView(i.positionWS).z, 0.01);
            #if defined(_NPR_LIT)
                return UrpLitOut(float3(0.42, 0.34, 0.52), i.positionWS, i.positionCS, n, view);
            #else
                float U = PageScale();
              #if defined(_VERSE_ROOF)
                Light key = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float toward = abs(i.positionCS.x - i.sunPx.x) / _ScaledScreenParams.x;
                float3 c = VerseRoof(ToPage(i.positionWS), ToPage(n), ToPage(key.direction), ToPage(_VerseSunLight.xyz), key.shadowAttenuation, toward, i.positionCS.xy, U, MetresPerPixel(dist));
              #else
                float3 c = VerseCity(ToPage(i.positionWS), ToPage(n), dist, ToPage(_VerseSunLight.xyz), i.positionCS.xy, U);
              #endif
                return PageOut(SceneryDim(c), VerseSlip(dist));
            #endif
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Roof;
            CBUFFER_END
            float4 DepthVert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half DepthFrag(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
            ENDHLSL
        }
    }
    Fallback Off
}
