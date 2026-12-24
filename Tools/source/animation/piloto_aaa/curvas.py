"""Curves for the AAA pass. Every part has its own keys in time; a key is (t, value[, slope in, slope out]).
Weapon and hands travel on a sphere: the path through the keys is one curve (no corners at a pole), and how far along it she is at each time is another."""
import numpy as np
class Curve:
    def __init__(s,ks):
        s.t=np.array([k[0] for k in ks],float); s.v=np.array([k[1] for k in ks],float); n=len(ks); h=np.diff(s.t); d=np.diff(s.v)/h; m=np.zeros(n)
        for i in range(1,n-1):
            if d[i-1]*d[i]>0: w1,w2=2*h[i]+h[i-1],h[i]+2*h[i-1]; m[i]=(w1+w2)/(w1/d[i-1]+w2/d[i])
        s.a=m.copy(); s.b=m.copy()
        for i,k in enumerate(ks):
            if len(k)>2: s.a[i]=s.b[i]=k[2]
            if len(k)>3: s.b[i]=k[3]
    def evaluate(s,x):
        x=min(max(x,s.t[0]),s.t[-1]); i=min(max(np.searchsorted(s.t,x,'right')-1,0),len(s.t)-2); h=s.t[i+1]-s.t[i]; u=(x-s.t[i])/h
        return float((2*u**3-3*u*u+1)*s.v[i]+(u**3-2*u*u+u)*h*s.b[i]+(3*u*u-2*u**3)*s.v[i+1]+(u**3-u*u)*h*s.a[i+1])
def dirv(ang,el): a,e=np.radians(ang),np.radians(el); return np.array([np.cos(a)*np.cos(e),np.sin(a)*np.cos(e),np.sin(e)])     # forward, left, up
class Arc:
    """keys (t, angle to her left, elevation). Unit vectors joined by a curve over the sphere."""
    def __init__(s,ks):
        g=np.array([dirv(k[1],k[2]) for k in ks]); st=np.degrees(np.arccos(np.clip((g[1:]*g[:-1]).sum(1),-1,1))); st=np.maximum(st,.05); assert st.max()<150,('step too long',[(ks[i][0],round(x)) for i,x in enumerate(st) if x>150])
        s.g=g; s.c=np.concatenate([[0],np.cumsum(st)]); s.time=Curve([(k[0],c) for k,c in zip(ks,s.c)]); n=len(g); s.m=np.zeros_like(g)
        for i in range(n):
            if 0<i<n-1:
                a,b=st[i-1],st[i]; q=(g[i]-g[i-1])/a*b/(a+b)+(g[i+1]-g[i])/b*a/(a+b); s.m[i]=q
            else: q=(g[1]-g[0])/st[0] if i==0 else (g[-1]-g[-2])/st[-1]; s.m[i]=q
    def vec(s,x):
        c=min(max(s.time.evaluate(x),0),s.c[-1]); i=min(max(np.searchsorted(s.c,c,'right')-1,0),len(s.c)-2); h=s.c[i+1]-s.c[i]; u=(c-s.c[i])/h; k=1.
        v=(2*u**3-3*u*u+1)*s.g[i]+(u**3-2*u*u+u)*h*s.m[i]*k+(3*u*u-2*u**3)*s.g[i+1]+(u**3-u*u)*h*s.m[i+1]*k; return v/np.linalg.norm(v)
class Ang:
    def __init__(s,arc,which): s.arc,s.w=arc,which
    def evaluate(s,x): v=s.arc.vec(x); return float(np.degrees(np.arctan2(v[1],v[0]))) if s.w==0 else float(np.degrees(np.arcsin(np.clip(v[2],-1,1))))
def spring(x,fps,hz,z):
    'follows late, passes the mark and comes back'
    y=x[0]; v=0; out=np.empty_like(x); w=2*np.pi*hz; n=8; dt=1/fps/n
    for i in range(len(x)):
        a=x[max(i-1,0)]
        for k in range(n): g=a+(x[i]-a)*(k+1)/n; v+=(w*w*(g-y)-2*z*w*v)*dt; y+=v*dt
        out[i]=y
    return out
