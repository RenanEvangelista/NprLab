"""From control curves to bones. numpy only; every function works on all the frames at once."""
import json,os,math,numpy as np
D=os.path.dirname(os.path.abspath(__file__)); R=json.load(open(D+'/rest.json')); X='mixamorig:'
N=R['bones']; I={n:i for i,n in enumerate(N)}; PAR=[I[p] if p else -1 for p in R['parent']]; M0=np.array(R['M']); H0=M0[:,:3,3]; T0=np.array(R['tail'])
i_=lambda n:I[n] if n in I else I[X+n]; h0=lambda n:H0[i_(n)]
def nrm(v): return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-9)
def dot(a,b): return (a*b).sum(-1,keepdims=True)
def rot(ax,deg):
    """Rotation about one axis (constant or per frame)."""
    a=np.radians(np.asarray(deg,float))[...,None,None]; ax=nrm(np.broadcast_to(np.asarray(ax,float),np.shape(deg)+(3,))); K=np.zeros(ax.shape[:-1]+(3,3)); K[...,0,1]=-ax[...,2];K[...,0,2]=ax[...,1];K[...,1,0]=ax[...,2];K[...,1,2]=-ax[...,0];K[...,2,0]=-ax[...,1];K[...,2,1]=ax[...,0]
    return np.eye(3)+np.sin(a)*K+(1-np.cos(a))*K@K
def logv(Q):
    c=np.clip((np.trace(Q,axis1=-2,axis2=-1)-1)/2,-1,1); a=np.arccos(c); w=np.stack([Q[...,2,1]-Q[...,1,2],Q[...,0,2]-Q[...,2,0],Q[...,1,0]-Q[...,0,1]],-1); return nrm(w)*a[...,None]
def part(Q,f): v=logv(Q)*f; return rot(v+[0,0,1e-12],np.degrees(np.linalg.norm(v,axis=-1)))
def ap(Q,v): return (Q@np.asarray(v)[...,None])[...,0]
def tri(d,up): d=nrm(d); z=nrm(up-dot(up,d)*d); return np.stack([d,z,np.cross(d,z)],-1)
def body(yaw,lean,side): return rot([0,0,1],yaw)@rot([1,0,0],lean)@rot([0,1,0],-side)       # turn first, then lean her own way
def W(f,r,u): return np.stack([-r,-f,u],-1)
def smooth(a,s):
    if s<=0: return a
    n=int(4*s+1); k=np.exp(-.5*(np.arange(-n,n+1)/s)**2); k/=k.sum(); p=np.concatenate([np.repeat(a[:1],n,0),a,np.repeat(a[-1:],n,0)]); return np.apply_along_axis(lambda x:np.convolve(x,k,'valid'),0,p)
def two(a,b,c,A,goal,pole,pole0):
    """Two bones reach a goal. Returns rotations over rest, the middle joint, the end."""
    A0,B0,C0=h0(a),h0(b),h0(c); la,lb=np.linalg.norm(B0-A0),np.linalg.norm(C0-B0); v=goal-A; d=np.linalg.norm(v,axis=-1,keepdims=True); L=np.minimum(d,(la+lb)*.997); v=nrm(v); x=(la*la-lb*lb+L*L)/(2*L); h=np.sqrt(np.maximum(la*la-x*x,1e-9)); p=nrm(pole-dot(pole,v)*v); B=A+v*x+p*h; E=A+v*L
    return tri(B-A,p)@tri(B0-A0,pole0).T, tri(E-B,p)@tri(C0-B0,pole0).T, B, E
G={l:[np.array(x) for x in R['grip'][l]] for l in R['grip']}; AX0=np.array(R['axe']); FOOTYAW={}
G['Left'][0]=G['Left'][0]+M0[i_('LeftHand'),:3,:3]@np.array([.0011,-.0051,-.0086])      # character-artist: the shaft sits this much off in the left hand; the hand moves the other way
for l in('Left','Right'): v=h0(l+'ToeBase')-h0(l+'Foot'); FOOTYAW[l]=math.degrees(math.atan2(v[0],-v[1]))
CHEST=np.array([.003,-.05,1.385])                                                            # between the shoulders
def side_turns(tor,free):
    'whole turns of the forearm counted anew each time the hand is back on the shaft; the jump falls where the arm is free'
    tor=tor.copy(); held=free<.5; i=0; T=len(tor)
    while i<T:
        if held[i]:
            j=i
            while j<T and held[j]: j+=1
            a=i
            while a>0 and not held[a-1] and free[a-1]<.999: a-=1
            b=j
            while b<T and not held[b] and free[b]<.999: b+=1
            tor[a:b]-=2*math.pi*np.round(np.median(tor[i:j])/2/math.pi); i=j
        else: i+=1
    return tor
LIMP=float(os.environ.get('LIMP','9'))
def solve(ch,feet,fps,arms=None,info=None):
    """ch: channel -> array. feet: side -> dict(p, yaw, heel, air). arms: hand roll and elbow swivel already chosen."""
    T=len(ch['quadril.f']); Q={}; P={}
    c=lambda n:ch[n]
    Rh=body(c('quadril.yaw'),c('quadril.lean'),c('quadril.lado')); Rc=body(c('peito.yaw'),c('peito.lean'),c('peito.lado')); hip=W(c('quadril.f'),c('quadril.r'),c('quadril.u'))
    def put(n,q,at): Q[i_(n)]=q; P[i_(n)]=at
    child=lambda n,p:P[i_(p)]+ap(Q[i_(p)],h0(n)-h0(p))
    put('Hips',Rh,hip); d=Rh.transpose(0,2,1)@Rc
    for n,p,f in(('Spine','Hips',.3),('Spine1','Spine',.65),('Spine2','Spine1',1.)): put(n,Rh@part(d,f),child(n,p))
    Rk=body(c('cabeca.yaw'),c('cabeca.lean'),0*c('cabeca.lean')); dk=Rc.transpose(0,2,1)@Rk
    lim=np.degrees(np.linalg.norm(logv(dk),axis=-1)); dk=part(dk,1.) if lim.max()<78 else np.stack([part(dk[i],min(1,78/max(lim[i],1e-6))) for i in range(T)])
    put('Neck',Rc@part(dk,.42),child('Neck','Spine2')); put('Head',Rc@dk,child('Head','Neck'))
    # ---- legs
    for l,s in(('Left',1),('Right',-1)):
        f=feet[l]; Ry=rot([0,0,1],f['yaw']-FOOTYAW[l]); side_=rot([0,0,1],FOOTYAW[l])@np.array([1,0,0.]); Rf=Ry@rot(side_,f['heel']); ball=W(f['f'],f['r'],h0(l+'ToeBase')[2]+f['air']); ank=ball+ap(Rf,h0(l+'Foot')-h0(l+'ToeBase'))
        fwd=lambda y:np.stack([np.sin(np.radians(y)),-np.cos(np.radians(y)),0*y],-1)
        hy=c('quadril.yaw')+s*10; dy=(f['yaw']-hy+180)%360-180; pole=fwd(hy+dy*.55)
        if ch.get('_roda'): pole=ap(Rh,np.array([s*.15,-1,.1])); 
        j=child(l+'UpLeg','Hips'); a,b,K,E=two(l+'UpLeg',l+'Leg',l+'Foot',j,ank,pole,np.array([s*.12,-1,0.])); put(l+'UpLeg',a,j); put(l+'Leg',b,K); put(l+'Foot',Rf,E); put(l+'ToeBase',Ry@rot(side_,f['toe']),child(l+'ToeBase',l+'Foot'))
        if info is not None: info['leg'+l]=np.linalg.norm(ank-E,axis=-1); info['knee'+l]=dot(K-(j+E)/2,fwd(c('quadril.yaw')))[:,0]
    # ---- axe
    cen=P[i_('Spine2')]+ap(Rc,CHEST-h0('Spine2')); pol=lambda y,p:np.stack([np.sin(np.radians(y))*np.cos(np.radians(p)),-np.cos(np.radians(y))*np.cos(np.radians(p)),np.sin(np.radians(p))],-1)
    u=pol(c('machado.yaw'),c('machado.arfagem')); hand=cen+pol(c('maos.az'),c('maos.el'))*c('maos.raio')[:,None]; sl=c('machado.escorrega'); gap=.235
    def clav(hr,hl):
        out={}
        for l,s,t in(('Left',1,hl),('Right',-1,hr)):
            v=nrm(ap(Rc.transpose(0,2,1),t-cen)); fw=np.clip(-v[:,1],-.6,1); up=np.clip(v[:,2]+.25,0,1.2); ac=np.clip(-s*v[:,0],0,1)
            e_=ch.get('_escapula',1.); q=Rc@rot([0,0,1],-s*(13*fw+9*ac)*e_)@rot([0,1,0],-s*25*up*(1+(e_-1)*.4)); at=P[i_('Spine2')]+ap(Rc,h0(l+'Shoulder')-h0('Spine2')); out[l]=(q,at,at+ap(q,h0(l+'Arm')-h0(l+'Shoulder')))
        return out
    off=np.zeros_like(hand)
    for it in range(14):                                                                     # the axe comes closer until both hands reach it
        hr=hand+off; hl=hr-u*gap; S=clav(hr,hl); add=0
        for t,l in((hr,'Right'),(hl,'Left')):
            v=t-S[l][2]; dist=np.linalg.norm(v,axis=-1,keepdims=True); k_=1. if l=='Right' or 'braco.solta' not in ch else 1-c('braco.solta')[:,None]; add=add+(-nrm(v)*np.maximum(dist-(ch.get('_alcance',.475) if l=='Right' else .475),0)*.55+nrm(v)*np.maximum(.20-dist,0)*.5)*k_
        # the shaft stays out of the trunk
        for z in(-.12,-.235,-.34,-.45):
            z2=np.maximum(z,-.52-sl)[:,None]; q=hr+u*z2; low=P[i_('Hips')]; ax=nrm(cen-low); m=np.clip(dot(q-low,ax),-.1,.62); w=q-(low+ax*m); dd=np.linalg.norm(w,axis=-1,keepdims=True); add=add+nrm(w+Rc@np.array([0,-.02,0]))*np.maximum(.165-dd,0)*.35
        off=off+add
        if it in(6,10): off=smooth(off,1.2*fps/60)
    hr=hand+off; hl=hr-u*gap; org=hr-u*sl[:,None]                                             # org: origin of the axe
    if info is not None: info['off']=np.linalg.norm(off,axis=-1)
    # the edge leads: blade direction along the way of the axe head
    hd=org+u*.435; v=np.gradient(hd,axis=0)*fps; e1=np.zeros_like(u); e1[0]=nrm(np.cross(u[0],[0,0,1.]))
    for i in range(1,T): e1[i]=nrm(e1[i-1]-(e1[i-1]@u[i])*u[i])
    e2=np.cross(u,e1); a=dot(v,e1)[:,0]; b=dot(v,e2)[:,0]; z=smooth(np.stack([a*a-b*b,2*a*b],-1),2.2*fps/60); th=np.unwrap(np.arctan2(z[:,1],z[:,0]))/2; th=smooth(th[:,None],1.6*fps/60)[:,0]
    for a_,b_,c_ in ch.get('_firme',()):                                                     # the blade stays buried: no roll while the axe rests, then it eases back
        a_,b_,c_=(int(round(x*fps/60)) for x in(a_,b_,c_)); th[a_:b_]=th[a_]; x=np.linspace(0,1,c_-b_); x=x*x*(3-2*x); d_=(th[b_:c_]-th[a_]+np.pi/2)%np.pi-np.pi/2; k_=th[b_:c_]-d_-th[a_]; th[b_:c_]=th[a_]+d_*x; th[c_:]-=k_[-1]; th[b_:c_]+=0
    xb=e1*np.cos(th)[:,None]+e2*np.sin(th)[:,None]
    if 'machado.fio' in ch: b1=nrm(np.array([0,0,1.])-u[:,2:]*u); b2=np.cross(u,b1); q_=np.radians(c('machado.fio'))[:,None]; xb=b1*np.cos(q_)+b2*np.sin(q_)
    if info is not None: b1=nrm(np.array([0,0,1.])-u[:,2:]*u); info['fio']=np.degrees(np.arctan2(dot(xb,np.cross(u,b1)),dot(xb,b1)))[:,0]
    Ra=np.stack([xb,np.cross(u,xb),u],-1); free=None
    if 'esq' in ch:                                                                          # the left hand has its own path, in the frame of the shoulders
        Rb_=body(c('peito.yaw')*.75+c('quadril.yaw')*.25,c('peito.lean')*.7,c('peito.lado')*.8); e_=c('esq'); free=ap(Rb_,np.stack([e_[:,1],-e_[:,0],e_[:,2]],-1)); w_=c('braco.solta')[:,None]; hl2=hl*(1-w_)+(cen+ap(Rc,np.array([.17,0,.02]))+free)*w_
    S=clav(hr,hl if free is None else hl2)
    # ---- arms: hand roll around the shaft and elbow swivel, best path over time
    Rct=Rc.transpose(0,2,1); up0=np.array([0,1.,0]); res={}
    for l,s,t in(('Left',1,hl),('Right',-1,hr)):
        q,at,sh=S[l]; put(l+'Shoulder',q,at); o,e,n=G[l]; W0=h0(l+'Hand'); base=np.stack([e,n,np.cross(e,n)],-1); f0=nrm(W0-h0(l+'ForeArm')); d0=nrm(h0(l+'ForeArm')-h0(l+'Arm'))
        ref=np.zeros_like(u); a0=Rc[0]@np.array([0,-1.,0]); a0=a0 if abs(a0@u[0])<.9 else Rc[0]@np.array([0,0,1.]); ref[0]=nrm(a0-(a0@u[0])*u[0])      # reference across the shaft, carried without twist
        for i in range(1,T): ref[i]=nrm(ref[i-1]-(ref[i-1]@u[i])*u[i])
        def arm(ph,sw):
            ph=np.asarray(ph,float); n1=ref*np.cos(ph)[:,None]+np.cross(u,ref)*np.sin(ph)[:,None]; Qh=np.stack([u,n1,np.cross(u,n1)],-1)@base.T; wr=t+ap(Qh,W0-o)
            pole=ap(Rc@rot([0,1,0],np.degrees(sw)*s),np.array([s*.5,.35,-1.])*np.ones((T,1))); a,b,E,Wp=two(l+'Arm',l+'ForeArm',l+'Hand',sh,wr,pole,up0); return Qh,wr,a,b,E,Wp
        def twist(Q,ax):
            ax=np.asarray(ax)*np.ones((T,3)); p=nrm(np.cross(ax,np.where(abs(ax[:,2:])<.8,[0,0,1.],[1.,0,0]))); q=ap(Q,p); q=q-dot(q,ax)*ax; return np.arctan2((np.cross(p,q)*ax).sum(-1),(p*q).sum(-1))
        if arms is None:
            PH=np.arange(24)*math.pi/12; SW=np.radians(np.arange(-5,6)*26.); cost=np.zeros((T,24,11))
            for i,p in enumerate(PH):
                for j,w in enumerate(SW):
                    Qh,wr,a,b,E,Wp=arm(np.full(T,p),np.full(T,w)); f=nrm(Wp-E); m=ap(Qh,f0*np.ones((T,1))); bend=np.arccos(np.clip(dot(f,m)[:,0],-1,1)); tor=twist(Qh@b.transpose(0,2,1),f); ta=twist(Rct@a,d0); td=(tor-math.radians(-60 if s>0 else ch.get('_dir',30))+math.pi)%(2*math.pi)-math.pi; miss=np.linalg.norm(wr-Wp,axis=-1); el=ap(Rct,E-sh); inn=0
                    for x in(E,(E+Wp)/2,Wp):
                        for A_,B_,r_ in((P[i_('Hips')],P[i_('Spine2')],.165),(P[i_('Spine2')],P[i_('Head')],.12)):
                            dd=B_-A_; tt=np.clip(dot(x-A_,dd)/dot(dd,dd),0,1); inn=inn+np.maximum(0,r_-np.linalg.norm(x-A_-dd*tt,axis=-1))
                    cost[:,i,j]=miss*300+(bend/.6)**2+np.maximum(0,bend-.9)**2*60+(td/ch.get('_solta',1.3))**2+np.maximum(0,abs(td)-ch.get('_lim',1.75))**2*150+(ta/1.4)**2+inn*40+np.maximum(0,nrm(el)@np.array([0,1,.3]))*1.5+np.maximum(0,.05-s*el[:,0])*20+(w/1.4)**2*.3+np.maximum(0,E[:,2]-np.maximum(sh[:,2]-.10,Wp[:,2]-.02))*45
            if l=='Left' and 'braco.solta' in ch: cost=cost*(1.02-c('braco.solta'))[:,None,None]
            TP=np.array([[min((a-b)%24,(b-a)%24)*15. for b in range(24)] for a in range(24)]); TS=abs(np.arange(11)[:,None]-np.arange(11))*26.
            TR=((TP[:,None,:,None]/LIMP)**2+(TS[None,:,None,:]/22)**2).reshape(264,264); J=cost[0].ravel(); back=[]
            for i in range(1,T): m=J[None]+TR; k=m.argmin(1); back.append(k); J=m.min(1)+cost[i].ravel()
            k=int(J.argmin()); path=[k]
            for bk in back[::-1]: k=int(bk[k]); path.append(k)
            path=np.array(path[::-1]); ph=np.unwrap(PH[path//11]); sw=SW[path%11]; ph=smooth(ph[:,None],2.4*fps/60)[:,0]; sw=smooth(sw[:,None],2.4*fps/60)[:,0]
        else: ph,sw=arms[l]
        res[l]=(ph,sw); Qh,wr,a,b,E,Wp=arm(ph,sw); f=nrm(Wp-E); tor=np.unwrap(twist(Qh@b.transpose(0,2,1),f)); tor=tor-2*math.pi*np.round(np.median(tor)/2/math.pi); tor=side_turns(tor,ch['braco.solta']) if l=='Left' and 'braco.solta' in ch else tor; put(l+'Arm',a,sh); put(l+'ForeArm',rot(f,np.degrees(tor)*.5)@b,E); put(l+'Hand',Qh,Wp)
        if info is not None: info['hand'+l]=np.linalg.norm(wr-Wp,axis=-1); info['bend'+l]=np.degrees(np.arccos(np.clip(dot(f,ap(Qh,f0*np.ones((T,1))))[:,0],-1,1))); info['tor'+l]=np.degrees(tor); info['elbow'+l]=s*ap(Rct,E-sh)[:,0]
        if l=='Left' and 'braco.solta' in ch:                                                    # the left hand lets go and the arm pumps on its own
            w=c('braco.solta')[:,None]; a_=np.radians(c('braco.balanco')); e_=np.radians(c('braco.cotovelo')); ab=np.radians(ch.get('braco.abre',np.full(T,17.))); la=np.linalg.norm(h0('LeftForeArm')-h0('LeftArm')); lb=np.linalg.norm(W0-h0('LeftForeArm'))
            Rb=body(c('peito.yaw')*.7+c('quadril.yaw')*.3,c('peito.lean')*.6,c('peito.lado')); d1=np.stack([np.sin(ab),-np.cos(ab)*np.sin(a_),-np.cos(ab)*np.cos(a_)],-1); d2=nrm(np.stack([np.sin(ab)-.45,-np.sin(a_+e_),-np.cos(a_+e_)],-1)); g_=sh+ap(Rb,d1*la+d2*lb)
            po_=ap(Rb,np.stack([0*a_+.12,np.cos(a_+e_/2),-np.sin(a_+e_/2)],-1))
            if free is not None: g_=sh+free; po_=ap(Rb_,np.array([.55,.35,-.75])*np.ones((T,1)))
            qa,qb,_,_=two('LeftArm','LeftForeArm','LeftHand',sh,g_,po_,up0)
            for n_,q1 in(('LeftArm',qa),('LeftForeArm',qb),('LeftHand',qb)): q0=Q[i_(n_)]; Q[i_(n_)]=q0@part(q0.transpose(0,2,1)@q1,w)
            for n_,p_ in(('LeftForeArm','LeftArm'),('LeftHand','LeftForeArm')): P[i_(n_)]=P[i_(p_)]+ap(Q[i_(p_)],h0(n_)-h0(p_))
            Qh=Q[i_('LeftHand')]; Wp=P[i_('LeftHand')]
        for b_,q_ in sorted(R['fingers'].items()):
            if b_.startswith(l): p_=R['parent'][i_(b_)].replace(X,''); put(b_,Qh@(part(np.array(q_)*np.ones((T,1,1)),1-ch['mao.aberta'][:,None]) if l=='Right' and 'mao.aberta' in ch else part(np.array(q_)*np.ones((T,1,1)),1-.62*c('braco.solta')[:,None]) if l=='Left' and ch.get('_dedos') else np.array(q_)),P[i_(p_)]+ap(Q[i_(p_)],h0(b_)-h0(p_)))
    # ---- all the other bones follow their parents
    full=np.zeros((T,len(N),4,4)); full[...,3,3]=1
    for i,n in enumerate(N):
        if i not in Q: p=PAR[i]; Q[i]=Q[p]; P[i]=P[p]+ap(Q[p],H0[i]-H0[p])
        full[:,i,:3,:3]=Q[i]@M0[i,:3,:3]; full[:,i,:3,3]=P[i]
    axe=np.zeros((T,4,4)); axe[:,3,3]=1; axe[:,:3,:3]=Ra; axe[:,:3,3]=org; full[:,I['arma_r']]=axe@np.linalg.inv(AX0)@M0[I['arma_r']]
    return full,axe,res

# ---------------------------------------------------------------- coat and hair
hash_=dict(casaco_FE=0.,casaco_FD=2.1,casaco_TE=1.1,casaco_TD=3.4,cabelo_E=.6,cabelo_D=2.7,cabelo_T=4.)
CH=[('casaco_FE',1),('casaco_FD',1),('casaco_TE',1),('casaco_TD',1),('cabelo_E',0),('cabelo_D',0),('cabelo_T',0)]
SOFT=1.
def cloth(full,fps,gust=0):
    """Chains of points with weight, air and a soft memory of the rest shape. Steps of 1/480 s; legs and back push them away."""
    T=len(full); sub=max(1,round(480/fps)); dt=1/fps/sub
    for name,coat in CH:
        ids=[I[f'{name}_{i}'] for i in(1,2,3)]; par=PAR[ids[0]]; pts0=np.array([H0[ids[0]],T0[ids[0]],T0[ids[1]],T0[ids[2]]]); L=np.linalg.norm(np.diff(pts0,axis=0),axis=1); Mp=full[:,par]@np.linalg.inv(M0[par]); rest=np.einsum('tij,pj->tpi',Mp,np.c_[pts0,np.ones(4)])[...,:3]
        x=rest[0].copy(); v=np.zeros((4,3)); out=np.zeros((T,4,3))
        stiff=(np.array([0,110,60,36.]) if coat else np.array([0,120,55,28.]))*SOFT; drag=(6.5 if coat else 5.5)*(1 if SOFT==1 else .7); g=np.array([0,0,-9.8])
        caps=[]
        if coat:
            for l in('Left','Right'): caps+=[(full[:,i_(l+'UpLeg'),:3,3],full[:,i_(l+'Leg'),:3,3],.105,.085),(full[:,i_(l+'Leg'),:3,3],full[:,i_(l+'Foot'),:3,3],.085,.07)]
        else: caps+=[(full[:,i_('Spine1'),:3,3],full[:,i_('Neck'),:3,3],.15,.10),(full[:,i_('LeftArm'),:3,3],full[:,i_('RightArm'),:3,3],.085,.085)]
        for t in range(T):
            t0=max(t-1,0)
            for k in range(sub if t else 60):
                w=(k+1)/sub if t else 1.; tg=rest[t0]*(1-w)+rest[t]*w
                a=g+stiff[:,None]*(tg-x)-drag*v
                if gust:                                                                 # the air of the run shakes the ends; whole beats per stride, so the loop closes
                    w_=(rest[t,0]-rest[t0,0])*fps; sv=float(np.linalg.norm(w_[:2])); ph_=2*math.pi*(t0+w)/fps/gust; n_=np.array([-w_[1],w_[0],0])/max(sv,.3)
                    a=a+np.array([0,.25,.6,1.])[:,None]*sv*((n_*1.5*math.sin(4*ph_+hash_[name])+np.array([0,0,1.1])*math.sin(6*ph_+2*hash_[name])))
                v=v+a*dt; sp=np.linalg.norm(v,axis=1,keepdims=True); v*=np.minimum(1,9/np.maximum(sp,1e-6)); y=x+v*dt; y[0]=tg[0]
                for it in range(3):
                    for j in(1,2,3):
                        e=y[j]-y[j-1]; y[j]=y[j-1]+e/max(np.linalg.norm(e),1e-6)*L[j-1]
                        for A,B,ra,rb in caps:
                            A_=A[t0]*(1-w)+A[t]*w; B_=B[t0]*(1-w)+B[t]*w; dd=B_-A_; m=np.clip((y[j]-A_)@dd/(dd@dd),0,1); q=y[j]-A_-dd*m; r=ra+(rb-ra)*m; n=np.linalg.norm(q)
                            if n<r: y[j]=y[j]+q/max(n,1e-6)*(r-n)
                        y[j,2]=max(y[j,2],.03)
                    for j in(1,2,3):                                                         # never far from the shape
                        d=tg[j]-tg[j-1]; d/=np.linalg.norm(d); e=y[j]-y[j-1]; e/=max(np.linalg.norm(e),1e-6); cs=d@e; lim=math.cos(math.radians(44+9*j))
                        if cs<lim: p=e-cs*d; p/=max(np.linalg.norm(p),1e-6); y[j]=y[j-1]+(d*lim+p*math.sqrt(1-lim*lim))*L[j-1]
                v=(y-x)/dt; x=y
            out[t]=x
        for k in range(3):
            i=ids[k]; Rp=Mp[:,:3,:3]; d0=nrm(ap(Rp,(pts0[k+1]-pts0[k])*np.ones((T,1)))); d1=nrm(out[:,k+1]-out[:,k]); ax=np.cross(d0,d1); an=np.degrees(np.arctan2(np.linalg.norm(ax,axis=-1),dot(d0,d1)[:,0])); q=rot(ax+[0,0,1e-9],an)@Rp; full[:,i,:3,:3]=q@M0[i,:3,:3]; full[:,i,:3,3]=out[:,k]
    return full
