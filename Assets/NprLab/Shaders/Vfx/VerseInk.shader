// Drawn combat effects: flat polygons with a hard edge. Vertex colours are display values, like every colour of VerseCore.
// Data: x along the stroke, y across it in metres, z tone, w depth pull in metres.
// Tone 0 is solid, 0 to 1 is a dry brush running out, below 0 is halftone with that much ink.
Shader "NPR Lab/Verse Ink"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One     // keeps the slip value underneath
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "../VerseUnity.hlsl"

            float4 _VfxFace;        // world position of her face, radius in metres; radius 0 turns it off

            struct Attributes { float4 positionOS : POSITION; float4 colour : COLOR; float4 data : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half3 colour : COLOR; float3 data : TEXCOORD0; float3 ray : TEXCOORD1; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                o.ray = ws - _WorldSpaceCameraPos;
                float far = length(o.ray);
                // slides along the view ray: the shape on the page stays, only the depth test changes
                o.ray *= max(far - v.data.w, 0.2) / far;
                o.positionCS = TransformWorldToHClip(_WorldSpaceCameraPos + o.ray);
                o.colour = v.colour.rgb;
                o.data = v.data.xyz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float tone = i.data.z, ink = 1.0;
                if (tone < -0.01) ink = VDots(i.positionCS.xy, 9.0 * PageScale(), 33.0, -tone, 1.0);
                else if (tone > 0.01)
                {
                    float grain = VNoise(float2(i.data.x * 7.0, i.data.y * 46.0)) * 0.75 + VNoise(float2(i.data.x * 19.0, i.data.y * 110.0)) * 0.25;
                    ink = saturate((grain - tone * 0.92) * 9.0 + 0.5);
                }
                // nothing is drawn over her face, whatever the camera does
                float3 face = _VfxFace.xyz - _WorldSpaceCameraPos;
                float along = dot(face, i.ray) / dot(i.ray, i.ray);
                ink *= saturate(max((length(face - i.ray * along) - _VfxFace.w) * 120.0, (1.0 - along) * 50.0));
                clip(ink - 0.02);
                return half4(SRGBToLinear(i.colour), ink);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
