"""Locomotion as one take: guard, start, run, curves, about-turn, brake, guard. Same frame of reference as keys.py, but forward runs along a path.
The clips are cut out of it (CLIPS). Speed of the game: 4.4 m/s."""
import math
V=4.4/60; CYC=40; STEP=CYC*V; LAND=.37; STANCE=12
C={c:{n:[] for n in ns} for c,ns in dict(quadril=('f','r','u','yaw','lean','lado'),peito=('yaw','lean','lado'),cabeca=('yaw','lean'),maos=('az','el','raio'),machado=('yaw','arfagem','escorrega','fio')).items()}
FEET=dict(pe_E=[],pe_D=[]); INI=dict(pe_E=(.30,-.13,2),pe_D=(-.28,.17,-48))
YAWS=('quadril.yaw','peito.yaw','cabeca.yaw','maos.az','machado.yaw')
def key(t,o,**kw):
    """o: (f0, direction). name as quadril_f."""
    f0,d=o
    for n,v in kw.items():
        a,b=n.split('_'); full=a+'.'+b
        if full=='quadril.f': v=f0+d*v
        elif full=='quadril.r': v=d*v
        elif full in YAWS and d<0: v+=180
        C[a][b].append((t,v))
def step(side,a,b,o,f,r,y,h,off,peak): f0,d=o; FEET[side].append((a,b,f0+d*f,d*r,y+(180 if d<0 else 0),h,off,peak,'p'))
def turn(side,a,b,y): FEET[side].append((a,b,0,0,y,0,0,0,'g'))
GUARD=dict(quadril_f=0,quadril_r=.03,quadril_u=.90,quadril_yaw=-35,quadril_lean=8,quadril_lado=2,peito_yaw=-55,peito_lean=14,peito_lado=6,cabeca_yaw=-10,cabeca_lean=4,maos_az=-60,maos_el=-54,maos_raio=.44,machado_yaw=-150,machado_arfagem=-26,machado_escorrega=-.02)
def guard(t,o,loops=1):
    """Two seconds of breath: chest first, shoulders, then the axe head sinks late."""
    for l in range(loops):
        q=t+120*l; key(q,o,**GUARD)
        key(q+30,o,quadril_u=.890,quadril_r=.045,quadril_f=-.012,quadril_lado=3.5,quadril_yaw=-36.5); key(q+75,o,quadril_u=.904,quadril_r=.018,quadril_f=.012,quadril_lado=1,quadril_yaw=-33.5)
        key(q+38,o,peito_lean=16.5,peito_yaw=-57,peito_lado=7.5); key(q+84,o,peito_lean=11.5,peito_yaw=-52.5,peito_lado=4.5); key(q+44,o,cabeca_lean=5.5,cabeca_yaw=-9); key(q+88,o,cabeca_lean=2.5,cabeca_yaw=-11)
        key(q+46,o,maos_el=-56,maos_az=-62); key(q+92,o,maos_el=-51.5,maos_az=-58); key(q+54,o,machado_arfagem=-29,machado_yaw=-152); key(q+100,o,machado_arfagem=-23.5,machado_yaw=-147.5)
    key(t+120*loops,o,**GUARD)
RUN=dict(quadril_f=[(0,0),(20,20*V)],quadril_u=[(0,.885),(5,.843),(17,.935),(20,.885),(25,.843),(37,.935)],quadril_r=[(5,-.034),(25,.034)],quadril_yaw=[(0,-21),(20,9)],quadril_lean=[(5,15),(15,10),(25,15),(35,10)],quadril_lado=[(4,7),(24,-7)],
 peito_yaw=[(3,-1),(23,-36)],peito_lean=[(7,25),(17,17),(27,25),(37,17)],peito_lado=[(7,-9),(27,5)],cabeca_yaw=[(2,-2),(22,2)],cabeca_lean=[(7,7),(17,3),(27,7),(37,3)],
 maos_az=[(5,-50),(25,-74)],maos_el=[(9,-62),(19,-49),(29,-62),(39,-49)],maos_raio=[(0,.45),(20,.45)],machado_yaw=[(10,-131),(30,-161)],machado_arfagem=[(11,-36),(1,-15),(31,-33),(21,-17)],machado_escorrega=[(0,-.02),(20,-.02)])
def run(t0,o,cycles,skip=0,until=1e9):
    """t0: left foot lands, with the hips at o."""
    for c in range(cycles):
        for n,ks in RUN.items():
            for p,v in ks:
                t=t0+c*CYC+p
                if skip<=p+c*CYC and t<until: key(t,o,**{n:v+(c*STEP if n=='quadril_f' else 0)})
def st(side,c,o,off=None): f0,d,t=o; step(side,c-(CYC-STANCE) if off is None else off,c,(f0,d),LAND+(c-t)*V,(-.055 if side=='pe_E' else .055),(-3 if side=='pe_E' else 3),.27,66,104)
# ------------------------------------------------ the take
o0=(0.,1); guard(0,o0); A=120
# start: sinks and leans, the back foot pushes, the axe is left behind and then follows
key(A+6,o0,quadril_f=.05,quadril_u=.815,quadril_lean=20,quadril_yaw=-30); key(A+11,o0,quadril_f=.20,quadril_u=.82,quadril_r=.0); key(A+17,o0,quadril_f=.54,quadril_u=.86,quadril_yaw=8,quadril_lean=27,quadril_lado=-3); key(A+23,o0,quadril_f=.955,quadril_u=.845,quadril_r=.02); key(A+34,o0,quadril_u=.925,quadril_lean=19)
key(A+8,o0,peito_lean=30,peito_yaw=-52,peito_lado=8); key(A+19,o0,peito_lean=36,peito_yaw=-30,peito_lado=0); key(A+31,o0,peito_lean=27); key(A+8,o0,cabeca_yaw=-4,cabeca_lean=10); key(A+20,o0,cabeca_lean=13,cabeca_yaw=0); key(A+32,o0,cabeca_lean=8)
key(A+9,o0,maos_az=-74,maos_el=-48,maos_raio=.48); key(A+20,o0,maos_az=-82,maos_el=-62,maos_raio=.48); key(A+31,o0,maos_az=-58,maos_el=-50,maos_raio=.45); key(A+8,o0,machado_yaw=-150,machado_arfagem=-20,machado_escorrega=-.02); key(A+20,o0,machado_yaw=-166,machado_arfagem=-12); key(A+32,o0,machado_yaw=-140,machado_arfagem=-33)
R1=A+40; h1=.955+17*V; o1=(h1,1,R1); O1=(h1,1)
step('pe_D',A+9,A+21,o0,1.13,.07,2,.13,46,62); st('pe_E',R1,o1,A+22); st('pe_D',R1+20,o1,A+33)
N1=9; T=R1+N1*CYC-20                                                                              # T: right foot lands for the about-turn
run(R1,O1,N1,until=T)
for c in range(1,N1): st('pe_E',R1+c*CYC,o1)
for c in range(1,N1-1): st('pe_D',R1+20+c*CYC,o1)
# about-turn to her left: long braking step, sinks, hips go first, the axe comes around last
hT=h1+(T-R1)*V; oT=(hT,1); step('pe_D',T-28,T,oT,.46,.07,42,.24,56,96)
key(T,oT,quadril_f=0,quadril_u=.84,quadril_yaw=8,quadril_lean=2,quadril_r=.0,quadril_lado=0)
key(T+4,oT,quadril_f=.215); key(T+8,oT,quadril_f=.31,quadril_u=.735,quadril_yaw=78,quadril_lean=8); key(T+12,oT,quadril_f=.30,quadril_u=.73,quadril_yaw=132,quadril_lado=-3); key(T+18,oT,quadril_f=.13,quadril_u=.80,quadril_yaw=176,quadril_lean=27); key(T+24,oT,quadril_f=-.20,quadril_u=.86); key(T+30,oT,quadril_f=-.59,quadril_yaw=170,quadril_lean=20)
key(T+1,oT,peito_yaw=-14,peito_lean=8,peito_lado=-3); key(T+9,oT,peito_yaw=52,peito_lean=20,peito_lado=-6); key(T+15,oT,peito_yaw=122,peito_lean=30); key(T+22,oT,peito_yaw=172,peito_lean=35,peito_lado=-2)
key(T,oT,cabeca_yaw=14,cabeca_lean=4); key(T+8,oT,cabeca_yaw=118,cabeca_lean=8); key(T+14,oT,cabeca_yaw=170,cabeca_lean=10); key(T+24,oT,cabeca_yaw=182,cabeca_lean=9)
key(T+2,oT,maos_az=-54,maos_el=-52,maos_raio=.46); key(T+10,oT,maos_az=2,maos_el=-44,maos_raio=.49); key(T+17,oT,maos_az=72,maos_el=-30,maos_raio=.50); key(T+25,oT,maos_az=126,maos_el=-46,maos_raio=.48)
key(T+3,oT,machado_yaw=-128,machado_arfagem=-20,machado_escorrega=-.02); key(T+11,oT,machado_yaw=-72,machado_arfagem=-16); key(T+18,oT,machado_yaw=-10,machado_arfagem=2); key(T+26,oT,machado_yaw=42,machado_arfagem=-10); key(T+35,oT,machado_yaw=34,machado_arfagem=-30)
R2=T+54; h2=hT-.59-24*V; O2=(h2,-1); o2=(h2,-1,R2)
step('pe_E',T-9,T+7,oT,-.10,.15,150,.16,66,80); turn('pe_E',T+12,T+24,176); turn('pe_D',T+5,T+17,128)
st('pe_D',T+34,o2,T+17); st('pe_E',R2,o2,T+31); run(R2-CYC,(h2+STEP,-1),1,skip=22)
N2=2; run(R2,O2,N2); st('pe_D',R2+20,o2)
for c in range(1,N2): st('pe_E',R2+c*CYC,o2); st('pe_D',R2+20+c*CYC,o2)
# brake: long left step, the weight goes past the foot, the axe swings forward and drags her back into guard
Z=R2+N2*CYC; oZ=(h2-N2*STEP,-1)
step('pe_E',Z-28,Z,oZ,.53,-.10,-2,.24,56,92); step('pe_D',Z-9,Z+8,oZ,-.05,.17,-48,.12,66,72); turn('pe_E',Z+16,Z+26,182)
key(Z,oZ,quadril_f=0,quadril_u=.84,quadril_yaw=-12,quadril_lean=0,quadril_r=0,quadril_lado=1); key(Z+4,oZ,quadril_f=.225); key(Z+9,oZ,quadril_f=.33,quadril_u=.745,quadril_yaw=-6,quadril_lean=7); key(Z+15,oZ,quadril_f=.355,quadril_u=.755,quadril_lean=15,quadril_lado=-1); key(Z+27,oZ,quadril_f=.27,quadril_u=.865,quadril_yaw=-28); key(Z+38,oZ,quadril_f=.225,quadril_u=.905,quadril_lean=7)
key(Z+2,oZ,peito_yaw=-12,peito_lean=6,peito_lado=-2); key(Z+13,oZ,peito_yaw=-2,peito_lean=32,peito_lado=-4); key(Z+26,oZ,peito_yaw=-40,peito_lean=22,peito_lado=5); key(Z+42,oZ,peito_yaw=-58,peito_lean=12,peito_lado=7)
key(Z+2,oZ,cabeca_yaw=0,cabeca_lean=2); key(Z+14,oZ,cabeca_yaw=2,cabeca_lean=11); key(Z+34,oZ,cabeca_yaw=-8,cabeca_lean=3)
key(Z+3,oZ,maos_az=-54,maos_el=-54,maos_raio=.45); key(Z+13,oZ,maos_az=-40,maos_el=-38,maos_raio=.50); key(Z+28,oZ,maos_az=-52,maos_el=-50,maos_raio=.46); key(Z+42,oZ,maos_az=-63,maos_el=-53)
key(Z+4,oZ,machado_yaw=-128,machado_arfagem=-26,machado_escorrega=-.02); key(Z+15,oZ,machado_yaw=-78,machado_arfagem=-17); key(Z+30,oZ,machado_yaw=-128,machado_arfagem=-30); key(Z+46,oZ,machado_yaw=-156,machado_arfagem=-24)
oG=(oZ[0]-.23,-1); guard(Z+56,oG); END=Z+56+120
CLIPS=dict(guarda=(0,120),arrancada=(A,R1),corrida=(R1+2*CYC,R1+3*CYC),meia_volta=(T,R2),freada=(Z,Z+56))
# ------------------------------------------------ path: straight, a curve to her left, one to her right, straight
RAIO=4.5; S1=h1+3.2*STEP; BEND=[(S1,S1+2.0*STEP,1/RAIO),(S1+2.3*STEP,S1+4.3*STEP,-1/RAIO)]
