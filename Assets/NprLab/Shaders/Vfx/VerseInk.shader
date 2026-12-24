// Drawn combat effects: flat polygons with a hard edge. Vertex colours are display values, like every colour of VerseCore.
// Data: x along the stroke, y across it in metres, z tone, w depth pull in metres.
// Tone 0 is solid, 0 to 1 is a dry brush running out, below 0 is halftone with that much ink. 2 more than that: an edge line, drawn even in front of her.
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

            float4 _VfxBody[4];     // head, hips and feet of the heroine, each with a radius in metres

            // Distance from a ray to the bone a-b. at: metres along the ray
            float ToBone(float4 a, float4 b, float3 ray, out float at)
            {
                float3 ab = b.xyz - a.xyz;
                float along = dot(ab, ray), s = saturate((along * dot(a.xyz, ray) - dot(ab, a.xyz)) / max(dot(ab, ab) - along * along, 1e-4));
                float3 p = a.xyz + ab * s;
                at = dot(p, ray);
                return length(p - ray * at) - lerp(a.w, b.w, s);
            }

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
                bool edge = tone > 1.5;
                if (edge) tone -= 2.0;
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
                // in front of her body only the edge lines are left, so she and what she does stay readable
                if (!edge)
                {
                    float far = length(i.ray), torn = 0.05 * VNoise(i.positionCS.xy * 0.09);
                    float3 ray = i.ray / far;
                    float4 eye = float4(_WorldSpaceCameraPos, 0.0), hips = _VfxBody[1] - eye;
                    float at, open = 1.0, apart = ToBone(_VfxBody[0] - eye, hips, ray, at) + torn;
                    if (far < at) open = min(open, apart);
                    apart = ToBone(hips, _VfxBody[2] - eye, ray, at) + torn;
                    if (far < at) open = min(open, apart);
                    apart = ToBone(hips, _VfxBody[3] - eye, ray, at) + torn;
                    if (far < at) open = min(open, apart);
                    ink *= saturate(open * 120.0);
                }
                clip(ink - 0.02);
                return half4(SRGBToLinear(i.colour), ink);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
