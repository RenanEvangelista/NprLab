import slangpy as spy, numpy as np, cv2, sys
S = '../../Assets/NprLab/Shaders/'; G = np.load('build/gbuf.npz'); H, W = G['Z'].shape
from preview_stroke_map import mips, sample
def tex(p): return cv2.cvtColor(cv2.imread(p, -1), cv2.COLOR_BGRA2RGBA).astype(np.float32)/255
b = G['b']; hero = G['id'] == 1; uv = b[..., 10:12][hero]; lod = np.full(hero.sum(), .6); st = np.zeros((H, W, 4), np.float32); al = st.copy(); st[hero] = sample(mips(tex('build/Hero/stroke_map.png')), uv, lod); al[hero] = sample(mips(tex('build/Hero/albedo.png')), uv, lod*0+.3)
# smear quads in screen space: age and radius per pixel, from the approved arc
from shot import *; hd = G['hand'][:3, 3]; proj, K = look(G['eye'], np.array([-.20, .05, .98]), 46, W, H, -7); sys.argv = ['x']; import pose_test as pt; o_, hd0, sd, be, g_, h_ = pt.hero_mesh(); pl = norm(np.array([.10, -.80, .62])); pl = norm(pl-sd*(pl@sd)); th = np.linspace(0, -158, 90); arc = lambda r: np.stack([hd0+(axis(pl, t)@(sd*r+be*.10*(r/1.28)**2)) for t in th]); A0, A1 = arc(.6), arc(1.38); X = np.concatenate([A0, A1]); F = np.array([[i, i+90, i+91] for i in range(89)]+[[i, i+91, i+1] for i in range(89)]); at = np.concatenate([np.stack([np.linspace(0, 1, 90), np.full(90, r)], 1) for r in (.6, 1.38)]); xy, z = proj(X); from bake_stroke_map import raster; w = 1/z[F][..., None]; q, t, _ = raster(xy[F], np.concatenate([at[F]*w, w], -1), W, H, -w[..., 0]); sm = np.zeros((H, W, 4), np.float32); m = (t >= 0) & ~hero; sm[m, :2] = (q[..., :2]/np.maximum(q[..., 2:], 1e-9))[m]; sm[m, 2] = 1; sm[m, 3] = (1/q[..., 2])[m]/K
code = open(S+'VerseCore.hlsl').read()+'''
RWStructuredBuffer<float> B; RWStructuredBuffer<float4> ST, AL, SM, D, OUT, FIN; RWStructuredBuffer<float> I;
cbuffer C { float3 eye; float K; float2 anchor; float2 res; float3 sun; float pad; };
float3 b3(uint i, uint k) { return float3(B[i*13+k], B[i*13+k+1], B[i*13+k+2]); }
[shader("compute")][numthreads(64,1,1)] void shade(uint3 id : SV_DispatchThreadID)
{
    uint i = id.x; if (i >= uint(res.x*res.y)) return; float2 px = float2(i % uint(res.x), i / uint(res.x)) + 0.5; float U = res.y/1080.0; uint kind = uint(I[i*3]); float Z = I[i*3+1];
    float3 P = b3(i,0), N = normalize(b3(i,3)+1e-6), V = normalize(eye-P); if (dot(N,V) < 0) N = -N; float3 L = normalize(float3(-0.75,-0.45,0.75)), R = normalize(float3(0.90,0.30,0.42)); float4 o; float tone;
    if (kind == 1) { VerseSurface s; float3 T = normalize(b3(i,6)-N*dot(b3(i,6),N)); float3 Bt = cross(N,T)*sign(B[i*13+9]); float2 m = ST[i].rg*2-1; float3 g = normalize(b3(i,3)); Bt = cross(g,T)*sign(B[i*13+9]); s.S = normalize(m.x*T+m.y*Bt+sqrt(max(1-dot(m,m),0.02))*g); if (dot(s.S,N)<0) s.S = -s.S;
        s.N = N; s.albedo = AL[i].rgb; s.cls = AL[i].a; s.height = ST[i].b; s.id = ST[i].a; s.V = V; s.L = L; s.R = R; s.shadow = I[i*3+2]; s.page = px-anchor; s.U = U; o = float4(VerseHero(s, tone), 0); }
    else if (kind == 2) o = float4(VerseCity(P, N, Z, normalize(float3(0.75,0.80,0.38)), px, U), VerseSlip(Z));
    else if (kind == 3) o = float4(VerseRoof(P, N, L, normalize(float3(0.75,0.80,0.38)), I[i*3+2], abs(px.x/res.x-0.6), px, U, Z/K), VerseSlip(Z));
    else o = float4(VerseSky(D[i].xyz, sun, 1.0/K), VerseSlipSky);
    if (SM[i].z > 0) { float4 e = VerseSmear(SM[i].x, SM[i].y, SM[i].w); o.rgb = lerp(o.rgb, e.rgb, e.a); }
    OUT[i] = o;
}
[shader("compute")][numthreads(64,1,1)] void composite(uint3 id : SV_DispatchThreadID)
{
    uint i = id.x; if (i >= uint(res.x*res.y)) return; int2 p = int2(i % uint(res.x), i / uint(res.x)); float U = res.y/1080.0; float s = (OUT[i].a*6.4+1.0)*U; int2 k = int2(round(float2(s, s*0.35))); int2 a = clamp(p+k, 0, int2(res)-1), c = clamp(p-k, 0, int2(res)-1);
    float3 col = float3(OUT[a.y*int(res.x)+a.x].r, OUT[i].g, OUT[c.y*int(res.x)+c.x].b); FIN[i] = float4(VerseGrade(col, (float2(p)+0.5)/res, VHash(float2(p))), 1);
}'''
dev = spy.create_device(spy.DeviceType.cpu) if hasattr(spy, 'create_device') else spy.Device(type=spy.DeviceType.cpu); mod = dev.load_module_from_source('versetest', code)
def buf(a): a = np.ascontiguousarray(a.astype(np.float32)); return dev.create_buffer(element_count=a.size, struct_size=4, usage=spy.BufferUsage.unordered_access | spy.BufferUsage.shader_resource, data=a.reshape(-1))
def buf4(a): a = np.ascontiguousarray(a.astype(np.float32)); return dev.create_buffer(element_count=a.size//4, struct_size=16, usage=spy.BufferUsage.unordered_access | spy.BufferUsage.shader_resource, data=a.reshape(-1))
n = W*H; V = dict(B=buf(b), I=buf(np.stack([G['id'], G['Z'], G['s']], -1)), ST=buf4(st), AL=buf4(al), SM=buf4(sm), D=buf4(np.concatenate([G['d'], np.zeros((H, W, 1))], -1)), OUT=buf4(np.zeros((n, 4))), FIN=buf4(np.zeros((n, 4))), C=dict(eye=spy.float3(*map(float, G['eye'])), K=float(G['K']), anchor=spy.float2(*map(float, G['anchor'])), res=spy.float2(W, H), sun=spy.float3(*map(float, G['sun'])), pad=0.))
for ep in ('shade', 'composite'):
    pr = dev.link_program([mod], [mod.entry_point(ep)]); k = dev.create_compute_kernel(pr); refl = {p.name for p in pr.layout.parameters}; k.dispatch([n, 1, 1], vars={a: v for a, v in V.items() if a in refl})
f = V['FIN'].to_numpy().view(np.float32).reshape(H, W, 4); cv2.imwrite('build/core.png', (np.clip(f[..., [2, 1, 0]], 0, 1)*255+.5).astype(np.uint8)); print('ok', np.isnan(f).sum())
