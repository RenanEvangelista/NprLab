"""Guard, one hand: the axe hangs low behind the right hip, the left hand is out in front. She breathes, the weight moves from foot to foot, the wrist lets the axe swing late."""
import math, keys_vid1 as U
AAA=1; PERIOD=120; LOOPS=2; ESCAPULA=1.8; DEDOS=1; SOFT=.45; ALCANCE=.505; HITS=()
b=lambda c,n:U.C[c][n][0][1]
def w(v,a,ph=0,n=1,a2=0,p2=0): return [(t,v+a*(math.sin(2*math.pi*(n*t/120-ph))+math.sin(2*math.pi*ph*1.))+a2*(math.sin(2*math.pi*(2*t/120-p2))+math.sin(2*math.pi*p2))) for t in range(0,121,6)]
C={c:{n:[(0,ks[0][1]),(120,ks[0][1])] for n,ks in o.items() if n!='arco'} for c,o in U.C.items()}
C['quadril'].update(u=w(b('quadril','u'),0,0,1,-.007,.02),r=w(b('quadril','r'),.022,.0),lado=w(b('quadril','lado'),1.6,.02),yaw=w(b('quadril','yaw'),1.6,.06),lean=w(b('quadril','lean'),0,0,1,.8,.04))
C['peito'].update(lean=w(b('peito','lean'),0,0,1,-2.2,.08),yaw=w(b('peito','yaw'),2.6,.12),lado=w(b('peito','lado'),-1.4,.08)); C['cabeca'].update(lean=w(b('cabeca','lean'),0,0,1,1.4,.14),yaw=w(b('cabeca','yaw'),2.2,.2))
a=U.C['maos']['arco'][0]; m=U.C['machado']['arco'][0]; e=U.C['esq']['arco'][0]
C['maos']['arco']=[(t,x,y) for (t,x),(_,y) in zip(w(a[1],2.4,.14),w(a[2],0,0,1,1.8,.12))]
C['machado']['arco']=[(t,x,y) for (t,x),(_,y) in zip(w(m[1],4.2,.22),w(m[2],1.4,.25,1,1.6,.2))]
C['esq']['arco']=[(t,x,y) for (t,x),(_,y) in zip(w(e[1],5,.18),w(e[2],0,0,1,4,.16))]
FEET={k:dict(ini=v['ini'],ev=[]) for k,v in U.FEET.items()}
