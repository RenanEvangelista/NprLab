#ifndef NPRLAB_NEON_CORE
#define NPRLAB_NEON_CORE
// The night look of the reference video, as pure functions. No Unity dependencies. Same conventions as VerseCore, whose helpers it uses:
// colours are display values, directions and positions have z up. What glows is kept apart, in linear light above 1, for the bloom.
#include "../VerseCore.hlsl"

static const float3 NeonFogLow = float3(0.180, 0.312, 0.352), NeonZenith = float3(0.095, 0.158, 0.205), NeonDark = float3(0.030, 0.052, 0.070);

/// Edge of a drawn shape: 1 inside. d: distance to the edge, positive inside. soft: metres.
float NEdge(float d, float soft) { return saturate(d / max(soft, 1e-4) + 0.5); }

// ---- characters ----

struct NeonSurface
{
    float3 albedo;              // display values
    float glow, hair, leather, eye, gloss, drawn;    // masks; drawn: the thin lines painted inside
    float skin, face;           // warm shadow on the skin; on the face no shadow of the hair or the hands, and little of its own
    float3 N, V, L, R;          // normal, view, key light, rim light
    float shadow;               // of the key light, 1 = lit
};

/// Two or three clean tones with a short passage, thin cold rim, streaks on the hair. glow is linear and goes above 1.
float3 NeonFigure(NeonSurface s, out float3 glow)
{
    float k = dot(s.N, s.L) * 0.5 + 0.5 + 0.24 * s.face + 0.4 * s.eye, ndv = saturate(dot(s.N, s.V));
    float shadow = lerp(s.shadow, 1.0, s.face);
    float lit = VStep(lerp(0.535, 0.50, s.face), lerp(0.575, 0.60, s.face), k) * shadow, mid = VStep(0.27, 0.35, k);
    float3 deep = lerp(float3(0.36, 0.38, 0.58), float3(0.68, 0.51, 0.53), s.skin), half_ = lerp(float3(0.60, 0.62, 0.82), float3(0.87, 0.77, 0.77), s.skin);
    float3 c = s.albedo * lerp(lerp(deep, half_, mid), float3(1.10, 1.09, 1.13), lit);
    float clean = 1.0 - 0.85 * s.drawn;                                              // light never washes out the drawing
    c += float3(0.006, 0.016, 0.026) * (1.0 - s.albedo);                            // the damp air: black is never a hole

    // light of the signs from behind: a line, not a band
    float edge = 1.0 - ndv, back = saturate(dot(s.N, s.R) * 1.4 + 0.25);
    float rim = VStep(0.60, 0.72, edge * lerp(0.62, 1.0, back)) * back * (1.0 - 0.6 * s.skin);
    c = lerp(c, saturate(s.albedo * 0.55 + float3(0.30, 0.36, 0.62)), rim * 0.85 * clean);

    float3 h = normalize(s.L + s.V);
    float streak = dot(s.N, normalize(h + float3(0, 0, 0.35))) + (s.gloss - 0.5) * 0.10;
    c = lerp(c, float3(0.42, 0.47, 0.64), VStep(0.85, 0.89, streak) * VStep(0.25, 0.6, s.gloss) * s.hair * (0.35 + 0.65 * lit) * 0.8);
    // leather and the plates of the sleeves: a wide soft shine under the small hard one
    c += float3(0.10, 0.11, 0.17) * VStep(0.80, 0.96, dot(s.N, h)) * (s.leather * 0.8 + s.gloss * 0.6) * (1.0 - s.hair) * (1.0 - s.skin) * (0.4 + 0.6 * lit) * clean;
    c = lerp(c, saturate(s.albedo * 1.15 + 0.38), VStep(0.955, 0.975, dot(s.N, h)) * s.gloss * (1.0 - s.hair) * (1.0 - s.face) * clean * (0.3 + 0.7 * lit) * 0.7);
    c = min(c, 0.97);

    glow = pow(s.albedo, 2.2) * float3(1.0, 0.72, 1.12) * s.glow * lerp(0.5, 2.6, saturate(s.glow * 1.4 - 0.4));      // the paint has the colour of the lamp
    return lerp(c, s.albedo * 0.9, saturate(s.glow));
}

// ---- world ----

float NeonHaze(float dist, float height) { return saturate(1.0 - exp(-max(dist - 14.0, 0.0) / (30.0 + 1.0 * max(height, 0.0)))); }

float3 NeonSky(float3 d)
{
    float up = saturate(d.z);
    float3 c = lerp(NeonFogLow, NeonZenith, 1.0 - exp(-up * 3.6));
    float2 p = d.xy / (up + 0.35);
    float cloud = VNoise(p * 1.7) * 0.65 + VNoise(p * 4.1 + 7.0) * 0.35;
    return c * (0.86 + 0.34 * cloud);
}

/// Wall of a building far out of focus: soft windows, ledges and pipes. px: metres per pixel. glow: linear.
float3 NeonCity(float3 P, float3 N, float dist, float px, out float3 glow)
{
    float along = abs(N.x) > abs(N.y) ? P.y : P.x, side = abs(N.x) > abs(N.y) ? 13.0 : 0.0;
    float soft = 0.06 + dist * 0.0070 + px;                                          // loss of focus belongs to the wall, so it cannot swim
    float wall = step(abs(N.z), 0.5);
    float block = VHash(floor(float2(along / 9.0 + side, side)) + 3.0);
    float3 c = lerp(float3(0.052, 0.085, 0.105), float3(0.085, 0.118, 0.130), block);
    c *= 0.72 + 0.56 * VNoise(float2(along * 0.45 + side, P.z * 0.10));                // rain stains run down
    float light = saturate(dot(N, normalize(float3(0.4, 0.5, 0.75))) * 0.5 + 0.5);
    c *= 0.70 + 0.55 * light;

    float2 size = float2(1.15, 1.95), w = float2(along + side, P.z) / size, cell = floor(w), f = (w - cell - 0.5) * size;
    float ledge = NEdge(0.10 - abs(f.y + 0.88), soft), pipe = NEdge(0.07 - abs(frac((along + side) / 6.2) - 0.5) * 6.2, soft);
    c *= 1.0 - 0.30 * ledge * wall; c *= 1.0 - 0.35 * pipe * wall;
    float2 open = float2(0.36, 0.50) - abs(f);
    float glass = NEdge(open.x, soft) * NEdge(open.y, soft) * NEdge(abs(f.x) - 0.015, soft * 0.6) * wall;
    float rnd = VHash(cell + 71.0), busy = VHash(floor(float2((along + side) / 7.75, P.z / 7.8)) + 19.0);
    float on = step(0.955 - 0.16 * step(0.72, busy), rnd);
    c *= 1.0 - 0.34 * glass * (1.0 - on);
    float warm = VHash(cell + 5.0);
    float3 lamp = warm > 0.30 ? float3(0.86, 0.45, 0.14) : float3(0.18, 0.62, 0.66);
    lamp *= 0.35 + 0.65 * VNoise(float2(along * 3.1, P.z * 2.3));                      // curtains, shelves, people
    float haze = NeonHaze(dist, P.z);
    glow = lamp * glass * on * 0.85 * (1.0 - 0.72 * haze);
    float low = exp(-max(P.z + 6.0, 0.0) / 9.0);                                       // the street below lights the mist
    c = lerp(c, NeonFogLow * (0.80 + 0.55 * low), saturate(haze + 0.35 * low * saturate(dist / 40.0)));
    return c;
}

/// Lettering of a sign: strokes on a small grid, never real writing. uv: 0 to 1 over the sign. cells: glyphs across and up.
float NeonGlyphs(float2 uv, float2 cells, float seed, float soft)
{
    float2 g = uv * cells, id = floor(g), f = (g - id - 0.5) / 0.40;
    float ink = 0.0;
    [unroll] for (int i = 0; i < 5; i++)
    {
        float a = VHash(id * 7.0 + float2(i * 3.7, seed)), b = VHash(id * 5.0 + float2(seed, i * 9.1)), l = VHash(id * 3.0 + float2(i * 5.3, seed + 4.0));
        float2 at = float2(a, b) * 1.7 - 0.85, half_ = i % 2 == 0 ? float2(0.35 + 0.6 * l, 0.10) : float2(0.10, 0.35 + 0.6 * l);
        at = i % 2 == 0 ? float2(at.x * 0.3, at.y) : float2(at.x, at.y * 0.3);
        float2 d = half_ - abs(f - at);
        ink = max(ink, NEdge(min(d.x, d.y), soft));
    }
    return ink * step(max(abs(f.x), abs(f.y)), 1.2);
}

struct NeonWet { float3 base; float puddle, rough, seam; float2 tilt; };

/// The slab: dark, cracked, wet. The reflection itself is added by the caller, with these numbers.
NeonWet NeonFloor(float3 P, float px)
{
    NeonWet o;
    float2 t = P.xy / 2.2 + 0.5, cell = floor(t), e = abs(t - cell - 0.5) * 2.2;
    float fine = saturate(1.0 - px / 0.05);
    float n1 = VNoise(P.xy * 0.42 + 3.0), n2 = VNoise(P.xy * 1.35), n3 = VNoise(P.xy * 9.0);
    float bent = (VNoise(P.xy * 2.1) - 0.5) * 0.10 + (VNoise(P.xy * 7.0) - 0.5) * 0.03;
    o.seam = NEdge(max(e.x, e.y) - 1.082 + bent * 0.25, 0.012 + px);
    float crackAt = abs(VNoise(P.xy * 0.62 + 11.0) - 0.5 + bent * 0.35), crack = NEdge(0.006 - crackAt, 0.006 + px * 0.6) * step(0.70, n1) * 0.7;
    o.seam = max(o.seam, crack * fine);
    o.puddle = VStep(0.46, 0.60, n1 * 0.68 + n2 * 0.32);
    o.base = lerp(float3(0.108, 0.146, 0.166), float3(0.140, 0.178, 0.194), VHash(cell + 17.0)) * (0.80 + 0.40 * lerp(0.5, n3, fine));
    o.base *= lerp(1.0, 0.62, o.puddle);
    o.base *= 1.0 - 0.55 * o.seam;
    o.rough = lerp(1.0, 0.30, o.puddle);
    o.tilt = (float2(VNoise(P.xy * 5.0 + 1.0), VNoise(P.xy * 5.0 + 41.0)) - 0.5) * lerp(0.10, 0.018, o.puddle) * fine;
    return o;
}

/// Something bright standing over wet ground: a tall blurred stripe toward the eye and a pool of light. to: from the ground point to the light. out: from the eye to the ground, flat and unit.
float NeonStripe(float3 to, float2 outward, float3 mirrored, float puddle)
{
    float dist = length(to) + 0.05, across = dot(to.xy, float2(outward.y, -outward.x));
    float3 d = to / dist;
    float rise = d.z - mirrored.z;
    float ahead = saturate(dot(to.xy, outward) * 3.0 + 0.6);
    return ahead * exp(-across * across / 0.035) * exp(-rise * rise / 0.10) * lerp(0.35, 0.9, puddle) + 0.16 * exp(-dot(to, to) / 0.55);
}
#endif
