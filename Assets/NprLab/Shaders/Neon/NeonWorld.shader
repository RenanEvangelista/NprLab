// Buildings and wet slab of the night style. No textures: everything comes from world position, except the reflection (_NeonCube).
Shader "NPR Lab/Neon World"
{
    Properties { [Toggle(_NEON_FLOOR)] _Floor("Slab", Float) = 0 }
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
            #pragma shader_feature_local_fragment _NEON_FLOOR
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "NeonUnity.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Floor;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };
            Varyings Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(normalOS);
                return o;
            }

            float3 Around(float3 from, float3 dir, float lod)
            {
                float3 p = from - _NeonCentre.xyz;                                    // the ray meets a sphere as wide as the square of buildings
                float b = dot(p, dir), t = -b + sqrt(max(b * b - dot(p, p) + _NeonCentre.w * _NeonCentre.w, 0.0));
                return SAMPLE_TEXTURECUBE_LOD(_NeonCube, sampler_NeonCube, p + dir * t, lod).rgb;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS), eye = i.positionWS - _WorldSpaceCameraPos;
                float dist = max(-TransformWorldToView(i.positionWS).z, 0.01), px = MetresPerPixel(dist);
                float3 glow = 0.0, c;
            #if defined(_NEON_FLOOR)
                Light key = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float3 P = ToPage(i.positionWS), dir = normalize(eye);
                float up = step(0.5, n.y);
                NeonWet w = NeonFloor(P, px);
                float sky = saturate(dot(n, normalize(float3(0.3, 0.8, 0.2))) * 0.5 + 0.5);
                c = up > 0.5 ? w.base : lerp(float3(0.045, 0.066, 0.080), float3(0.090, 0.120, 0.135), sky) * (0.75 + 0.5 * VNoise(float2(P.x + P.y, P.z * 0.3) * 1.4));
                c *= lerp(0.45, 1.0, key.shadowAttenuation);
                if (up > 0.5 && _NeonOn.x > 0.0)
                {
                    float3 bent = normalize(n + float3(w.tilt.x, 0, w.tilt.y)), r = reflect(dir, bent);
                    r.y = abs(r.y);
                    float graze = pow(1.0 - saturate(-dir.y), 2.5), wet = lerp(0.34, 1.35, graze) * lerp(0.55, 1.0, w.puddle) * (1.0 - 0.6 * w.seam);
                    // wet ground smears lights toward the eye, so the samples go up and down only
                    float lod = lerp(3.0, 1.2, w.puddle), stretch = lerp(0.13, 0.05, w.puddle);
                    float3 seen = Around(i.positionWS, r, lod) * 0.36;
                    seen += Around(i.positionWS, normalize(r + float3(0, stretch, 0)), lod) * 0.26;
                    seen += Around(i.positionWS, normalize(r + float3(0, stretch * 2.2, 0)), lod + 0.6) * 0.20;
                    seen += Around(i.positionWS, normalize(float3(r.x, max(r.y - stretch, 0.01), r.z)), lod) * 0.18;
                    glow = seen * wet * 0.95;
                    float2 outward = normalize(ToPage(dir).xy); float3 mirrored = ToPage(r);
                    [unroll] for (int k = 0; k < 3; k++)
                        glow += _NeonGlowTint[k].rgb * _NeonGlowAt[k].w * NeonStripe(ToPage(_NeonGlowAt[k].xyz - i.positionWS), outward, mirrored, w.puddle);
                }
                c = lerp(c, NeonFogLow * 0.80, 0.55 * NeonHaze(dist + 6.0, 0.0) * _NeonOn.y);
            #else
                c = NeonCity(ToPage(i.positionWS), ToPage(n), dist, px, glow);
            #endif
                float dim = 1.0 - 0.65 * _VerseDim;
                return NeonOut(NeonDim(c), glow * dim);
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
                float _Floor;
            CBUFFER_END
            float4 DepthVert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half DepthFrag(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
            ENDHLSL
        }
    }
    Fallback Off
}
