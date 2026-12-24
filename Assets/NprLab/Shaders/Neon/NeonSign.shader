// Signs on the walls and the light they leave in the mist. One mesh, one draw.
// uv: 0 to 1 over the quad. data: x seed, y 0 sign, 1 mist, 2 tube; zw glyphs across and up.
Shader "NPR Lab/Neon Sign"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-20" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "NeonUnity.hlsl"
            struct Attributes { float4 positionOS : POSITION; float4 colour : COLOR; float2 uv : TEXCOORD0; float4 data : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 colour : COLOR; float2 uv : TEXCOORD0; nointerpolation float4 data : TEXCOORD1; float dist : TEXCOORD2; float height : TEXCOORD3; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(p); o.colour = v.colour; o.uv = v.uv; o.data = v.data;
                o.dist = distance(p, _WorldSpaceCameraPos); o.height = p.y;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 tint = SRGBToLinear(i.colour.rgb);
                float clear = (1.0 - 0.55 * NeonHaze(i.dist, i.height)) * (1.0 - 0.65 * _VerseDim);
                float2 q = i.uv * 2.0 - 1.0;
                if (i.data.y > 0.5 && i.data.y < 1.5)
                {
                    float r = dot(q, q), fall = max(exp(-r * 4.2) - 0.015, 0.0);
                    return half4(lerp(tint, SRGBToLinear(NeonFogLow) * 3.0, 0.35) * fall * 0.115 * clear, 0.0);
                }
                float2 cells = i.data.zw;
                float soft = 0.10 + 0.0085 * i.dist + 2.0 * max(fwidth(i.uv.x) * cells.x, fwidth(i.uv.y) * cells.y);
                float2 e = (1.0 - abs(q)) * cells * 0.5;                              // from the border, in glyphs
                float in_ = NEdge(min(e.x, e.y) - 0.08, soft);
                if (i.data.y > 1.5) return half4(lerp(tint, 1.0, 0.45) * 2.4 * in_ * clear, in_);
                float frame = in_ * NEdge(0.20 - min(e.x, e.y), soft);
                float text = NeonGlyphs(i.uv, cells, i.data.x, soft) * in_;
                float pattern = VNoise(i.uv * cells * 2.3 + i.data.x * 17.0);
                float3 c = tint * (0.20 + 0.18 * pattern) + tint * frame * 1.1 + lerp(tint, 1.0, 0.35) * text * 1.7;
                return half4(c * in_ * clear, in_ * 0.96);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
