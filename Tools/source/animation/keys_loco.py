"""Locomotion as one take: guard, start, run, curves, about-turn, brake, guard. Same frame of reference as keys.py, but forward runs along a path.
Second acting, after Renan: an athlete with super strength. Long spine (chest never leans more than the hips), head up, long springy stride with a clear
flight, high knee, the axe trails in one hand and the other arm pumps. VEL in the environment tries another speed; the game uses 4.4 m/s."""
import math,os
VEL=float(os.environ.get('VEL','4.4')); V=VEL/60; CYC=42 if VEL<5 else 40; H=CYC//2; STEP=CYC*V; STANCE=10 if VEL<5 else 8; LAND=.5*STANCE*V-.03; q_=CYC/40; SW=CYC-STANCE
C={c:{n:[] for n in ns} for c,ns in dict(quadril=('f','r','u','yaw','lean','lado'),peito=('yaw','lean','lado'),cabeca=('yaw','lean'),maos=('az','el','raio'),machado=('yaw','arfagem','escorrega','fio'),braco=('solta','balanco','cotovelo')).items()}
FEET=dict(pe_E=[],pe_D=[]); INI=dict(pe_E=(.36,-.17,4),pe_D=(-.36,.20,-52))
LADO=os.environ.get('LADO','E'); SG=180 if LADO=='E' else -180                          # which way the about-turn goes
YAWS=('quadril.yaw','peito.yaw','cabeca.yaw','maos.az','machado.yaw')
def key(t,o,**kw):
    """o: (f0, direction). name as quadril_f."""
    f0,d=o
    for n,v in kw.items():
        a,b=n.split('_'); full=a+'.'+b
        if full=='quadril.f': v=f0+d*v
        elif full=='quadril.r': v=d*v
        elif full in YAWS and d<0: v+=SG
        C[a][b].append((t,v))
def step(side,a,b,o,f,r,y,h,off,peak): f0,d=o; FEET[side].append((a,b,f0+d*f,d*r,y+(SG if d<0 else 0),h,off,peak,'p'))
def turn(side,a,b,y): FEET[side].append((a,b,0,0,y,0,0,0,'g'))
GUARD=dict(quadril_f=.02,quadril_r=.02,quadril_u=.915,quadril_yaw=-38,quadril_lean=7,quadril_lado=1,peito_yaw=-52,peito_lean=3,peito_lado=3,cabeca_yaw=-6,cabeca_lean=-1,maos_az=-62,maos_el=-50,maos_raio=.47,machado_yaw=-146,machado_arfagem=-20,machado_escorrega=-.02,braco_solta=0,braco_balanco=0,braco_cotovelo=60)
def guard(t,o,loops=1):
    """Two seconds on springs: knees give twice, ribs open once, the axe head sways late."""
    for l in range(loops):
        q=t+120*l; key(q,o,**GUARD)
        for a,b in((16,.888),(33,.920),(60,.912),(78,.890),(97,.922)): key(q+a,o,quadril_u=b)
        key(q+32,o,quadril_r=.045,quadril_lado=2.5,quadril_yaw=-40); key(q+84,o,quadril_r=-.005,quadril_lado=-.5,quadril_yaw=-35.5)
        key(q+40,o,peito_lean=-1,peito_yaw=-54,peito_lado=4); key(q+92,o,peito_lean=6,peito_yaw=-49.5,peito_lado=2); key(q+50,o,cabeca_lean=-3,cabeca_yaw=-5); key(q+96,o,cabeca_lean=1,cabeca_yaw=-7)
        key(q+44,o,maos_el=-47,maos_az=-64); key(q+94,o,maos_el=-52.5,maos_az=-60); key(q+54,o,machado_arfagem=-16.5,machado_yaw=-149); key(q+102,o,machado_arfagem=-23,machado_yaw=-143)
    key(t+120*loops,o,**GUARD)
# phases in fortieths of the stride; 0 left foot lands, 20 right foot lands
RUN=dict(quadril_u=[(0,.945),(4.5,.905),(15,1.000),(20,.945),(24.5,.905),(35,1.000)],quadril_r=[(5,-.030),(25,.030)],quadril_yaw=[(0,-20),(20,14)],quadril_lean=[(5,15),(13,20),(25,15),(33,20)],quadril_lado=[(4,6),(24,-6)],
 peito_yaw=[(1,16),(21,-26)],peito_lean=[(5,16),(16,10),(25,16),(36,10)],peito_lado=[(6,-5),(26,4)],cabeca_yaw=[(1,3),(21,-3)],cabeca_lean=[(6,0),(17,-4),(26,0),(37,-4)],
 maos_az=[(2,-92),(22,-112)],maos_el=[(8,-66),(17,-58),(28,-66),(37,-58)],maos_raio=[(0,.50),(20,.50)],machado_yaw=[(8,-157),(28,-172)],machado_arfagem=[(9,-17),(19,-5),(29,-17),(39,-5)],machado_escorrega=[(0,-.02),(20,-.02)],
 braco_solta=[(0,1),(20,1)],braco_balanco=[(0,-52),(20,44)],braco_cotovelo=[(1,88),(11,78),(21,102),(31,80)])
def run(t0,o,cycles,skip=0,until=1e9):
    """t0: left foot lands, with the hips at o."""
    for c in range(cycles):
        for p in(0,20): 
            if skip<=p+c*40 and t0+(c*40+p)*q_<until: key(t0+(c*40+p)*q_,o,quadril_f=(c*40+p)*q_*V)
        for n,ks in RUN.items():
            for p,v in ks:
                t=t0+(c*40+p)*q_
                if skip<=p+c*40 and t<until: key(t,o,**{n:v})
def st(side,c,o,off=None): f0,d,t=o; step(side,c-SW if off is None else off,c,(f0,d),LAND+(c-t)*V,(-.05 if side=='pe_E' else .05),(-3 if side=='pe_E' else 3),.40,70,112)
# ------------------------------------------------ the take
o0=(0.,1); guard(0,o0); A=120
# start: one short coil, then the back leg fires her forward; the axe is torn off its place and trails
k=VEL/4.4
key(A+5,o0,quadril_f=.05,quadril_u=.835,quadril_lean=17,quadril_yaw=-34); key(A+9,o0,quadril_f=.20*k,quadril_u=.865,quadril_r=.0,quadril_lado=0); key(A+14,o0,quadril_f=.51*k,quadril_u=.94,quadril_yaw=14,quadril_lean=30); key(A+19,o0,quadril_f=.86*k,quadril_u=.885,quadril_r=.02); key(A+29,o0,quadril_u=.985,quadril_lean=22)
key(A+6,o0,peito_lean=15,peito_yaw=-54,peito_lado=4); key(A+15,o0,peito_lean=27,peito_yaw=-34,peito_lado=0); key(A+27,o0,peito_lean=16); key(A+6,o0,cabeca_yaw=-4,cabeca_lean=2); key(A+16,o0,cabeca_lean=3,cabeca_yaw=0); key(A+28,o0,cabeca_lean=-3)
key(A+6,o0,maos_az=-66,maos_el=-50,maos_raio=.47); key(A+16,o0,maos_az=-106,maos_el=-58,maos_raio=.50); key(A+28,o0,maos_az=-96,maos_el=-60,maos_raio=.50); key(A+6,o0,machado_yaw=-150,machado_arfagem=-18,machado_escorrega=-.02); key(A+17,o0,machado_yaw=-174,machado_arfagem=2); key(A+29,o0,machado_yaw=-164,machado_arfagem=-19)
key(A+5,o0,braco_solta=0); key(A+13,o0,braco_solta=1,braco_balanco=30,braco_cotovelo=85); key(A+19,o0,braco_balanco=46,braco_cotovelo=98)
R1=A+19+H-2; h1=(.86+(H-2)*V*1.)if VEL==4.4 else .86*k+(H-2)*V; o1=(h1,1,R1); O1=(h1,1)
step('pe_D',A+7,A+18,o0,.86*k-V+LAND+.02,.06,2,.20,58,84); st('pe_E',R1,o1,A+17); st('pe_D',R1+H,o1,A+18+STANCE)
N1=9; T=R1+N1*CYC-(H if LADO=='E' else 0)                                                                              # T: right foot lands for the about-turn
run(R1,O1,N1,until=T)
for c in range(1,N1): st('pe_E',R1+c*CYC,o1)
for c in range(1,N1-(LADO=='E')): st('pe_D',R1+H+c*CYC,o1)
# about-turn to her left: long braking step, hips go first, the axe comes around last with the arm at full length
hT=h1+(T-R1)*V; oT=(hT,1)
if LADO=='E':
 step('pe_D',T-SW,T,oT,.41,.07,42,.34,70,106)
 key(T,oT,quadril_f=0,quadril_u=.86,quadril_yaw=10,quadril_lean=0,quadril_r=.0,quadril_lado=0)
 key(T+4,oT,quadril_f=.215*k); key(T+8,oT,quadril_f=.30*k,quadril_u=.79,quadril_yaw=80,quadril_lean=8); key(T+12,oT,quadril_f=.28*k,quadril_u=.80,quadril_yaw=134,quadril_lado=-3); key(T+18,oT,quadril_f=.10*k,quadril_u=.87,quadril_yaw=176,quadril_lean=29); key(T+24,oT,quadril_f=-.24*k,quadril_u=.94); key(T+30,oT,quadril_f=-.64*k,quadril_yaw=166,quadril_lean=20)
 key(T+1,oT,peito_yaw=-10,peito_lean=-4,peito_lado=-3); key(T+9,oT,peito_yaw=56,peito_lean=9,peito_lado=-7); key(T+15,oT,peito_yaw=124,peito_lean=20); key(T+22,oT,peito_yaw=174,peito_lean=27,peito_lado=-2)
 key(T,oT,cabeca_yaw=14,cabeca_lean=-2); key(T+8,oT,cabeca_yaw=118,cabeca_lean=1); key(T+14,oT,cabeca_yaw=170,cabeca_lean=2); key(T+24,oT,cabeca_yaw=182,cabeca_lean=0)
 key(T+2,oT,maos_az=-70,maos_el=-42,maos_raio=.50); key(T+10,oT,maos_az=-14,maos_el=-20,maos_raio=.52); key(T+17,oT,maos_az=52,maos_el=-20,maos_raio=.52); key(T+26,oT,maos_az=92,maos_el=-54,maos_raio=.50)
 key(T+3,oT,machado_yaw=-124,machado_arfagem=-6,machado_escorrega=-.02); key(T+11,oT,machado_yaw=-62,machado_arfagem=4); key(T+18,oT,machado_yaw=2,machado_arfagem=8); key(T+27,oT,machado_yaw=36,machado_arfagem=-6); key(T+37,oT,machado_yaw=14,machado_arfagem=-16)
 key(T+2,oT,braco_balanco=52,braco_cotovelo=70,braco_solta=1); key(T+11,oT,braco_balanco=-20,braco_cotovelo=50); key(T+20,oT,braco_balanco=-48,braco_cotovelo=84); key(T+34,oT,braco_balanco=44,braco_cotovelo=100)
 R2=T+34+H; h2=hT-.64*k-(4+H)*V; O2=(h2,-1); o2=(h2,-1,R2)
 step('pe_E',T-H+STANCE,T+7,oT,-.10,.16,150,.20,68,84); turn('pe_E',T+12,T+24,176); turn('pe_D',T+5,T+17,128)
 st('pe_D',T+34,o2,T+17); st('pe_E',R2,o2,T+27); run(R2-CYC,(h2+STEP,-1),1,skip=24)
else:
 # to her right: the left foot brakes outside, the hips open first, the axe trails wide at arm's length and arrives last
 step('pe_E',T-SW,T,oT,.41,-.07,-42,.34,70,106)
 key(T,oT,quadril_f=0,quadril_u=.86,quadril_yaw=-14,quadril_lean=0,quadril_r=.0,quadril_lado=0)
 key(T+4,oT,quadril_f=.215*k); key(T+8,oT,quadril_f=.30*k,quadril_u=.79,quadril_yaw=-84,quadril_lean=8); key(T+12,oT,quadril_f=.28*k,quadril_u=.80,quadril_yaw=-138,quadril_lado=3); key(T+18,oT,quadril_f=.10*k,quadril_u=.87,quadril_yaw=-182,quadril_lean=27); key(T+24,oT,quadril_f=-.24*k,quadril_u=.985)
 key(T+1,oT,peito_yaw=6,peito_lean=-4,peito_lado=3); key(T+9,oT,peito_yaw=-66,peito_lean=8,peito_lado=8); key(T+15,oT,peito_yaw=-134,peito_lean=18); key(T+22,oT,peito_yaw=-180,peito_lean=22,peito_lado=2)
 key(T,oT,cabeca_yaw=-14,cabeca_lean=-2); key(T+7,oT,cabeca_yaw=-118,cabeca_lean=0); key(T+13,oT,cabeca_yaw=-172,cabeca_lean=1); key(T+24,oT,cabeca_yaw=-180,cabeca_lean=-3)
 key(T+2,oT,maos_az=-84,maos_el=-48,maos_raio=.50); key(T+10,oT,maos_az=-112,maos_el=-26,maos_raio=.53); key(T+17,oT,maos_az=-196,maos_el=-26,maos_raio=.53); key(T+26,oT,maos_az=-268,maos_el=-56,maos_raio=.50)
 key(T+3,oT,machado_yaw=-150,machado_arfagem=-10,machado_escorrega=-.02); key(T+11,oT,machado_yaw=-180,machado_arfagem=0); key(T+18,oT,machado_yaw=-246,machado_arfagem=4); key(T+27,oT,machado_yaw=-334,machado_arfagem=-10)
 key(T+2,oT,braco_balanco=-52,braco_cotovelo=70,braco_solta=1); key(T+11,oT,braco_balanco=24,braco_cotovelo=60); key(T+20,oT,braco_balanco=44,braco_cotovelo=96)
 R2=T+34; h2=hT-.64*k-4*V; O2=(h2,-1); o2=(h2,-1,R2)
 step('pe_D',T-H+STANCE,T+7,oT,-.10,-.16,-150,.20,68,84); turn('pe_D',T+12,T+24,-176); turn('pe_E',T+5,T+17,-128)
 st('pe_E',R2,o2,T+17); st('pe_D',R2+H,o2,T+27); run(R2-CYC,(h2+2*STEP,-1),1,skip=34)
N2=2; run(R2,O2,N2)
if LADO=='E': st('pe_D',R2+H,o2)
for c in range(1,N2): st('pe_E',R2+c*CYC,o2); st('pe_D',R2+H+c*CYC,o2)
# brake: one long step, chest stays proud, the axe flies forward and both hands catch it into guard
Z=R2+N2*CYC; oZ=(h2-N2*STEP,-1)
step('pe_E',Z-SW,Z,oZ,.46,-.12,-2,.32,70,100); step('pe_D',Z-H+STANCE,Z+8,oZ,-.24,.20,-52,.16,68,80); turn('pe_E',Z+14,Z+23,184)
key(Z,oZ,quadril_f=0,quadril_u=.86,quadril_yaw=-14,quadril_lean=-3,quadril_r=0,quadril_lado=1); key(Z+4,oZ,quadril_f=.19*k); key(Z+9,oZ,quadril_f=.255*k,quadril_u=.80,quadril_yaw=-8,quadril_lean=5); key(Z+14,oZ,quadril_f=.265*k,quadril_u=.81,quadril_lean=13,quadril_lado=-1); key(Z+24,oZ,quadril_f=.19,quadril_u=.905,quadril_yaw=-34); key(Z+33,oZ,quadril_f=.12,quadril_u=.925,quadril_lean=6)
key(Z+2,oZ,peito_yaw=-14,peito_lean=-5,peito_lado=-2); key(Z+12,oZ,peito_yaw=8,peito_lean=16,peito_lado=-4); key(Z+24,oZ,peito_yaw=-42,peito_lean=9,peito_lado=3); key(Z+36,oZ,peito_yaw=-55,peito_lean=0,peito_lado=4)
key(Z+2,oZ,cabeca_yaw=0,cabeca_lean=-3); key(Z+13,oZ,cabeca_yaw=2,cabeca_lean=3); key(Z+30,oZ,cabeca_yaw=-5,cabeca_lean=-2)
key(Z+3,oZ,maos_az=-84,maos_el=-50,maos_raio=.50); key(Z+12,oZ,maos_az=-30,maos_el=-30,maos_raio=.51); key(Z+24,oZ,maos_az=-48,maos_el=-46,maos_raio=.47); key(Z+36,oZ,maos_az=-65,maos_el=-49)
key(Z+4,oZ,machado_yaw=-128,machado_arfagem=-14,machado_escorrega=-.02); key(Z+14,oZ,machado_yaw=-66,machado_arfagem=-8); key(Z+26,oZ,machado_yaw=-122,machado_arfagem=-24); key(Z+39,oZ,machado_yaw=-151,machado_arfagem=-18)
key(Z+1,oZ,braco_solta=1,braco_balanco=-40,braco_cotovelo=70); key(Z+11,oZ,braco_balanco=30,braco_cotovelo=60); key(Z+13,oZ,braco_solta=.8); key(Z+20,oZ,braco_solta=0)
oG=(oZ[0]-.10,-1); G0=Z+46; guard(G0,oG); END=G0+120
CLIPS=dict(guarda=(0,120),arrancada=(A,R1),corrida=(R1+2*CYC,R1+3*CYC),meia_volta=(T,R2),freada=(Z,G0))
# ------------------------------------------------ path: straight, a curve to her left, one to her right, straight
RAIO=4.5*k*k if os.environ.get('RETA')!='1' else 1e9; S1=h1+3.2*STEP; BEND=[(S1,S1+2.0*STEP,1/RAIO),(S1+2.3*STEP,S1+4.3*STEP,-1/RAIO)]