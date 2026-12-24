"""The charge, for as long as the button is held: frame 11 of the heavy, alive. The axe pulls, she holds it."""
import keys_pesado as P
END=48; LOOPS=3; S=dict(C=None)
def at(ks,t):
    for (a,x),(b,y) in zip(ks,ks[1:]):
        if a<=t<=b: return x+(y-x)*(t-a)/(b-a)
A={c:{n:at(ks,11) for n,ks in o.items()} for c,o in P.C.items()}
W={'quadril.u':(-.022,0),'quadril.f':(-.02,6),'quadril.lean':(2,4),'peito.yaw':(-4,8),'peito.lean':(3,12),'maos.az':(-5,12),'maos.el':(2.5,16),'machado.arfagem':(-4,18),'machado.yaw':(-4,14),'cabeca.lean':(-2,10),'quadril.yaw':(-2,4)}
import math
C={c:{n:[(t,v+W.get(c+'.'+n,(0,0))[0]*.5*(1-math.cos(2*math.pi*(t-W.get(c+'.'+n,(0,0))[1])/24))) for t in range(0,49,3)] for n,v in o.items()} for c,o in A.items()}
FEET=dict(pe_E=dict(ini=(.36,-.17,4,0),ev=[]),pe_D=dict(ini=(-.36,.20,-66,0),ev=[]))
