// Rain: streaks that belong to the world. The box of rain follows the camera by whole steps, so a drop never moves with it.
Shader "NPR Lab/Neon Rain"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "NeonUnity.hlsl"
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float fade : TEXCOORD1; };
            // positionOS: where the drop starts inside the unit box. uv.x: side, -1 or 1. uv.y: 0 foot, 1 head
            Varyings Vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                const float3 box = float3(18.0, 11.0, 18.0), fall = float3(0.9, -13.0, 0.4);
                float3 low = _WorldSpaceCameraPos - box * 0.5, p = positionOS.xyz * box + fall * _Time.y * (0.85 + 0.3 * frac(positionOS.x * 91.7));
                p = low + box * frac((p - low) / box);
                float3 line_ = normalize(fall), to = p - _WorldSpaceCameraPos;
                float far = length(to);
                float3 side = normalize(cross(line_, to / far));
                p += line_ * (uv.y - 0.5) * -0.55 + side * uv.x * max(0.0022, 0.45 * MetresPerPixel(far));
                Varyings o;
                o.positionCS = TransformWorldToHClip(p); o.uv = uv;
                o.fade = saturate((far - 1.2) / 1.5) * saturate((9.0 - far) / 3.0) * step(0.02, p.y);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { return half4(0.30, 0.42, 0.50, i.fade * 0.20 * i.uv.y * (1.0 - i.uv.y) * 4.0); }
            ENDHLSL
        }
    }
    Fallback Off
}
