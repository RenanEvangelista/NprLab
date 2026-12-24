#ifndef NPRLAB_VERSE_CORE
#define NPRLAB_VERSE_CORE
// The approved look, as pure functions. No Unity dependencies, so it can be tested outside the engine.
// Colours are display-referred (gamma) values: paint and ink are mixed as they appear on the page.
// Directions and positions use the authoring space: x right, y away from the opening camera, z up.

float3 VRgb(uint h) { return float3((h >> 16) & 255u, (h >> 8) & 255u, h & 255u) / 255.0; }
float  VStep(float a, float b, float x) { float t = saturate((x - a) / (b - a)); return t * t * (3.0 - 2.0 * t); }
float  VHash(float2 p) { float3 q = frac(float3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float  VNoise(float2 p)
{
    float2 i = floor(p), f = p - i; f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(VHash(i), VHash(i + float2(1, 0)), f.x), lerp(VHash(i + float2(0, 1)), VHash(i + float2(1, 1)), f.x), f.y);
}
/// Antialiased halftone. p and cell share units; px is one screen pixel in those units.
float VDots(float2 p, float cell, float angle, float amount, float px)
{
    float s, c; sincos(radians(angle), s, c);
    float2 q = float2(p.x * c + p.y * s, -p.x * s + p.y * c) / cell;
    float r = length(q - floor(q) - 0.5);
    return saturate((sqrt(saturate(amount)) * 0.72 - r) * cell / (1.1 * px) + 0.5);
}
float VLines(float v, float period, float width, float U)
{
    float q = v / period;
    return saturate((width - abs(q - floor(q) - 0.5) * period / U) / 1.1 + 0.5);
}
float3 VKnee(float3 c) { return c / (1.0 + max(c - 0.85, 0.0) * 0.55); }

struct VerseSurface
{
    float3 albedo;      // display-space colour
    float  cls;         // 0 matte, 0.5 gloss, 1 emissive
    float3 N, S;        // smooth normal, stroke normal
    float  height, id;  // stroke height and id
    float3 V, L, R;     // view, key light, rim light directions
    float  shadow;      // key shadow, 1 = lit
    float2 page;        // pixels from the character's anchor, y down
    float  U;           // pixels per 1080p pixel
};

/// What a material may change of the approved look. The defaults are the approved look itself.
struct VerseTaste
{
    float rimWidth;     // 1: the rim light goes as far in as the strokes take it; lower keeps it to the edge of the body
    float rimForce;     // 0 to 1
    float shade;        // 0: approved shadow; 1: lighter, and keeps more of the colour of the surface
    float shadeInk;     // 1: full hatching in the shadow
    float quietFace;    // 0 to 1 at this pixel: takes dots, hatching and cast shadow away, for the skin of a face
};
VerseTaste VerseApproved() { VerseTaste t; t.rimWidth = 1.0; t.rimForce = 1.0; t.shade = 0.0; t.shadeInk = 1.0; t.quietFace = 0.0; return t; }

float3 VerseHero(VerseSurface s, VerseTaste taste, out float tone)
{
    s.shadow = lerp(s.shadow, 1.0, taste.quietFace);
    float gloss = step(0.25, s.cls) * step(s.cls, 0.75), emissive = step(0.75, s.cls);
    float3 n = normalize(lerp(s.N, s.S, 0.86));
    float w = dot(n, s.L) * 0.5 + 0.5 + (s.height - 0.6) * 0.13;
    float k = saturate(min(w, 0.30 + 0.70 * s.shadow));
    tone = k;

    float3 ramp = lerp(float3(0.30, 0.17, 0.62), float3(0.40, 0.20, 0.72), saturate(k / 0.34));
    ramp = lerp(ramp, float3(0.74, 0.34, 0.78), saturate((k - 0.34) / 0.18));
    ramp = lerp(ramp, float3(1.02, 0.92, 1.00), saturate((k - 0.52) / 0.12));
    ramp = lerp(ramp, float3(1.28, 1.24, 1.12), saturate((k - 0.64) / 0.31));
    float dusk = taste.shade * saturate((0.50 - k) / 0.12);
    ramp = lerp(ramp, float3(0.66, 0.56, 1.02), dusk);
    float3 c = s.albedo * ramp + dusk * float3(0.02, 0.01, 0.10);
    c += saturate(-n.z * 0.5 + 0.35) * saturate(1.0 - k * 1.4) * float3(0.30, 0.05, 0.20);
    c *= 1.0 + (s.id - 0.5) * float3(0.20, 0.16, 0.26);

    float rimRaw = saturate(dot(n, s.R)) * saturate(1.12 - dot(s.N, s.V));
    float edge = saturate((taste.rimWidth - saturate(dot(s.N, s.V))) / 0.10 + 1.0) * taste.rimForce;
    float rim = VStep(0.24, 0.34, rimRaw + (s.height - 0.6) * 0.08) * edge;
    c = lerp(c, VRgb(0xff8f4a) * 1.12, rim * 0.92);
    c = lerp(c, VRgb(0xfff0b5), VStep(0.50, 0.62, rimRaw) * 0.85 * edge);

    float sp = dot(n, normalize(s.L + s.V));
    c = lerp(c, clamp(s.albedo * 1.2 + 0.45, 0.0, 1.2), VStep(0.955, 0.972, sp + (s.height - 0.6) * 0.02) * gloss * s.shadow * 0.75);

    // halftone lives in the terminator; hatching only in the dark
    float quiet = step(rim, 0.35);
    float band = saturate(1.0 - abs(k - 0.50) / 0.15);
    float dots = VDots(s.page, 8.6 * s.U, 33.0, band * 0.62, 1.0) * quiet * (1.0 - taste.quietFace);
    c = lerp(c, clamp(s.albedo * float3(1.55, 1.0, 1.35) + float3(0.30, 0.02, 0.16), 0.0, 1.2), dots * 0.72);
    float wobble = 5.0 * s.U * sin(s.page.y / (37.0 * s.U)) + (s.N.x * 26.0 + s.N.z * 18.0) * s.U;
    float ink = taste.shadeInk * (1.0 - taste.quietFace);
    float broken = step(0.30, VNoise(s.page / (float2(98.0, 14.0) * s.U)));
    float h1 = VLines(dot(s.page, float2(0.6157, 0.7880)) + wobble, 9.0 * s.U, 1.25, s.U) * saturate((0.36 - k) / 0.16);
    float h2 = VLines(dot(s.page, float2(0.7880, -0.6157)) + wobble, 11.0 * s.U, 1.10, s.U) * saturate((0.22 - k) / 0.12);
    c = lerp(c, VRgb(0x120a38), h1 * 0.72 * broken * quiet * ink);
    c = lerp(c, VRgb(0x120a38), h2 * 0.60 * broken * quiet * ink);
    return VKnee(lerp(c, s.albedo * 1.12, emissive));
}

float3 VerseHero(VerseSurface s, out float tone) { return VerseHero(s, VerseApproved(), tone); }

/// d: direction from the camera. sun: direction to the disc. px: size of a pixel in tangent units.
float3 VerseSky(float3 d, float3 sun, float px)
{
    float3 r = normalize(cross(sun, float3(0, 0, 1))), u = cross(r, sun);
    float f = dot(d, sun);
    float2 t = float2(dot(d, r), -dot(d, u)) / max(f, 0.05);                       // tangent plane of the sun, y down
    float n1 = VNoise(t * float2(3.6, 18.0)), n3 = VNoise(t * float2(2.4, 5.4) + 9.0);
    float g = saturate(0.81 - d.z * 1.50 + 0.10 * (n3 - 0.5) + 0.07 * (n1 - 0.5));
    float3 c = lerp(VRgb(0x1b1250), VRgb(0x5a1a8c), saturate(g / 0.30));
    c = lerp(c, VRgb(0xd3247f), saturate((g - 0.30) / 0.25));
    c = lerp(c, VRgb(0xff6a4d), saturate((g - 0.55) / 0.23));
    c = lerp(c, VRgb(0xffc15a), saturate((g - 0.78) / 0.22));
    const float R = 0.340;
    float dist = f > 0.05 ? length(t) + 0.004 * (n1 - 0.5) : 9.0;
    c += exp(-max(dist - R, 0.0) * 6.5) * float3(0.55, 0.22, 0.10) * 0.9;
    float halo = VDots(t, 0.01275, 24.0, saturate(0.62 - (dist - R) * 2.35) * 0.8, px) * step(R, dist);
    c = lerp(c, VRgb(0xffb45e), halo * 0.42);
    float disc = saturate((R - dist) / px + 0.5), v = t.y / R;
    float3 paper = lerp(VRgb(0xfff0b0), VRgb(0xff8a4a), saturate(v * 0.5 + 0.5 + 0.12 * (n1 - 0.5)));
    paper = lerp(paper, VRgb(0xff5a4d), VDots(t, 0.0110, 24.0, clamp(v * 0.75 + 0.05, 0.0, 0.8), px) * 0.55);
    return VKnee(lerp(c, paper, disc));
}

float3 VerseCity(float3 P, float3 N, float dist, float3 sun, float2 page, float U)
{
    float fog = saturate((dist - 12.0) / 72.0), q = saturate(floor((dist - 12.0) / 9.0) / 8.0);
    float3 c = lerp(VRgb(0x1a0f4a), VRgb(0xc2307f), pow(q, 0.8));
    c += saturate(dot(N, sun)) * float3(0.75, 0.30, 0.22) * (0.35 + 0.5 * fog);
    float2 w = float2(abs(N.x) > abs(N.y) ? P.y : P.x, P.z) / float2(1.05, 1.35);
    float2 cell = floor(w), f = w - cell;
    float win = step(0.22, f.x) * step(f.x, 0.78) * step(0.25, f.y) * step(f.y, 0.75) * step(abs(N.z), 0.5);
    float rnd = VHash(cell + 71.0);
    float3 glass = rnd > 0.975 ? VRgb(0x45f0ff) : (rnd > 0.86 ? VRgb(0xffd25e) : c * 0.72);
    c = lerp(c, lerp(glass, c, fog * 0.55), win);
    c = lerp(c, VRgb(0xff7a5a), exp(-max(P.z + 8.0, 0.0) / 7.0) * fog * 0.75);
    c *= 1.0 + 0.16 * (VNoise(page / (float2(300, 60) * U)) - 0.5) + 0.10 * (VNoise(page / (float2(98, 14) * U)) - 0.5);
    return VKnee(c);
}

/// px: metres per pixel at this point. toward: 0 under the sun, 1 far to the side.
float3 VerseRoof(float3 P, float3 N, float3 L, float3 sun, float shadow, float toward, float2 page, float U, float px)
{
    float up = step(0.5, N.z), k = saturate(dot(N, L)) * shadow, r = saturate(dot(N, sun));
    float br = VNoise(page / (float2(90, 10) * U)), n1 = VNoise(page / (float2(300, 60) * U));
    float3 c = VRgb(0x241552) + k * VRgb(0x3f66c8) * 0.75 + r * VRgb(0xff6a4d) * 1.05;
    c = lerp(c, VRgb(0xff7a4a), exp(-toward * toward / 0.029) * up * VStep(0.35, 0.62, br * 0.75 + 0.35 * n1) * 0.80);
    float2 t = float2(P.x * 0.99281 + P.y * 0.11971, -P.x * 0.11971 + P.y * 0.99281) / 1.1 + 0.5, cell = floor(t), e = abs(t - cell - 0.5);
    c *= lerp(1.0, 0.80 + 0.34 * VHash(cell + 17.0), up);
    float seam = saturate((max(e.x, e.y) - 0.488) * 1.1 / max(px, 0.002) + 0.5);
    c *= 1.0 - 0.55 * seam * up;
    c *= 0.80 + 0.40 * br;
    float tone = saturate(k * 0.8 + r * 0.5);
    float fine = saturate(1.0 - px / 0.018);                                        // dots fade out before they can shimmer
    c = lerp(c, VRgb(0xff4fa0), VDots(P.xy, 0.060, 45.0, clamp(0.75 - abs(tone - 0.45) * 1.7, 0.0, 0.7), px) * 0.22 * up * fine);
    c *= lerp(1.0, 0.92 - 0.50 * saturate(toward * 1.5), up);
    return VKnee(c);
}

void VBand(inout float4 o, float lay, float r, float px, float r0, float r1, uint hex, float opacity, float gap)
{
    float m = saturate((r - r0) / px + 0.5) * saturate((r1 - r) / px + 0.5) * VStep(gap, gap + 0.12, lay) * opacity;
    float cover = o.a + m - o.a * m;
    o.rgb = lerp(o.rgb, VRgb(hex), m / max(cover, 1e-4));
    o.a = cover;
}

/// Sword smear. age: 0 at the blade, 1 at the tail. r: metres from the grip. Returns colour and coverage.
float4 VerseSmear(float age, float r, float px)
{
    float lay = pow(saturate(1.0 - age), 0.8);
    float4 o = float4(0, 0, 0, 0);
    VBand(o, lay, r, px, 0.62, 1.310, 0x38e8ff, 0.50, 0.10);
    VBand(o, lay, r, px, 0.86, 1.330, 0x9ffcff, 0.62, 0.22);
    VBand(o, lay, r, px, 1.10, 1.335, 0xffffff, 0.92, 0.34);
    VBand(o, lay, r, px, 1.20, 1.360, 0xff3fa4, 0.85, 0.05);
    VBand(o, lay, r, px, 1.24, 1.335, 0xffffff, 1.00, 0.10);
    VBand(o, lay, r, px, 0.70, 0.730, 0xffffff, 0.90, 0.30);
    VBand(o, lay, r, px, 0.78, 0.790, 0xffffff, 0.80, 0.22);
    VBand(o, lay, r, px, 0.98, 1.000, 0x0d0730, 0.75, 0.20);
    return o;
}

/// Stored in colour alpha by every material: how far the print plates slip at this pixel.
float VerseSlip(float dist) { return (1.2 + 5.2 * saturate((dist - 9.0) / 40.0)) / 6.4; }
static const float VerseSlipSky = (1.2 + 5.2 * 0.45) / 6.4;

/// Speed lines drawn in ink, running to the middle. rush: 0 to 1 makes them longer and thicker. They stop before the middle 60% of the
/// picture, where the fight is. No white, so it never flashes. uv: 0 to 1. px: height of a pixel.
float3 VerseRushLines(float3 c, float2 uv, float aspect, float rush, float px)
{
    float grow = sqrt(rush);
    float2 p = (uv - 0.5) * float2(aspect, 1.0), q = abs(uv * 2.0 - 1.0); q *= q; q *= q;
    float r = length(p), box = sqrt(sqrt(q.x + q.y)), turn = atan2(p.y, p.x) / 6.2831853 + 0.5;
    [unroll] for (int i = 0; i < 2; i++)
    {
        float count = i == 0 ? 74.0 : 47.0, a = turn * count, id = floor(a), h = VHash(float2(id, 3.0 + i * 11.0)), g = VHash(float2(id, 29.0 + i * 7.0));
        float start = lerp(1.18, 0.74, grow * (0.45 + 0.55 * g)), along = saturate((box - start) / 0.34);
        float half_ = along * lerp(0.10, 0.34, h) * lerp(0.6, 1.0, grow);                       // in widths of a cell: a point toward the middle, thick outside
        float metres = (half_ - abs(a - id - 0.5 - (h - 0.5) * 0.25)) * 6.2831853 * r / count;
        float ink = saturate(metres / px + 0.5) * step(i == 0 ? 0.42 : 0.62, g) * step(0.001, along) * saturate(rush * 4.0);
        c = lerp(c, i == 0 ? VRgb(0x120a38) : (h > 0.5 ? VRgb(0xe02a86) : VRgb(0x2f9fd0)), ink * (i == 0 ? 0.92 : 0.80));
    }
    return c;
}

float3 VerseGrade(float3 c, float2 uv, float grain)
{
    c = lerp(dot(c, float3(0.30, 0.55, 0.15)).xxx, c, 1.08);
    float2 q = (uv - float2(0.52, 0.48)) * float2(1.05, 1.0);
    c *= 1.0 - 0.67 * pow(saturate(length(q) - 0.36), 1.3);
    return saturate(c + (grain - 0.5) * 0.030);
}
#endif
