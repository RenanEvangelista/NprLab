"""npz of the takes -> jogo.blend with one Action per clip on heroina_rig, all bones keyed at 60 fps, loops closed. Prints what the game will see."""
import bpy,sys,os,json,numpy as np; D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
from solve import *
from mathutils import Matrix
T5=lambda n:np.arange(n)/60.
def sim_go(n): t=T5(n); return np.where(t<.2,.5*27.5*t*t,.55+5.5*(t-.2))          # FightSim: 0 to 5.5 m/s in 200 ms
def sim_stop(n): t=np.minimum(T5(n),.25); return 5.5*t-11.*t*t                      # 5.5 to 0 in 250 ms
def onsim(F,yaw,S):
    'the body relative to where the simulation has her, so the feet stay put on screen'
    G=world(F.copy(),yaw); d=-(G[:,h,1,3]-G[0,h,1,3])-S; print('SIM quadril contra a simulacao: %.0f a %.0f mm'%(d.min()*1000,d.max()*1000)); G[:,:,1,3]+=S[:,None]; return G
h=i_('Hips')
def world(F,yaw):
    G=np.eye(4); G[:3,:3]=rot([0,0,1],np.array([float(yaw)]))[0]; F=G@F; p=F[0,h,:3,3].copy(); F[:,:,0,3]-=p[0]; F[:,:,1,3]-=p[1]; return F
def cyc(F,a,b,n=6):
    """The body repeated n times, so coat and hair reach the motion that repeats; the last turn is the clip."""
    L=b-a; way=F[b,h,:3,3]-F[a,h,:3,3]; way[2]=0; out=[]
    for c in range(n+1): q=F[a:b].copy(); q[:,:,:3,3]+=way*c; out.append(q)
    A=cloth(np.concatenate(out)[:n*L+1],60); return A[(n-1)*L:n*L+1]
SAVE={}; z=lambda n:np.load(D+'/'+n+'_60.npz')['full']
CL=dict(COMBO_LEVE=(z('vid1')[117:235],0,0),GUARDA=(z('guarda1')[120:241],0,1),COMBO_FIM=(z('fim1')[90:191],0,0),COMBO_LEVE_SALTO_DUAS_MAOS=(z('vid2')[117:235],0,0))
ar=i_('arma_r')
def lig(a,b,x,y):
    A,B=CL[a][0][x],CL[b][0][y]; G=np.linalg.inv(A[h])@A; H=np.linalg.inv(B[h])@B; q=[(round(float(np.degrees(np.arccos(np.clip((np.trace(G[i,:3,:3].T@H[i,:3,:3])-1)/2,-1,1))))),N[i][10:]) for i in range(len(N)) if 'cab' not in N[i] and 'cas' not in N[i]]; print('LIGA',a,x,b,y,sorted(q)[-3:],'arma %.0f'%np.degrees(np.arccos(np.clip((np.trace(G[ar,:3,:3].T@H[ar,:3,:3])-1)/2,-1,1))))
AXQ=np.array(json.load(open(D+'/rest.json'))['axe']); MQ=M0[ar]; Z4=lambda g:(lambda m:(m.__setitem__((slice(0,3),slice(0,3)),rot([0,0,1],np.array([float(g)]))[0]),m)[1])(np.eye(4)); ROL=lambda g:np.linalg.inv(MQ)@AXQ@Z4(g)@np.linalg.inv(AXQ)@MQ
def rel(F,t): return np.linalg.inv(F[t,h])@F[t,ar]
def melhor(X,Y): return min(range(-180,180,2),key=lambda g:np.degrees(np.arccos(np.clip((np.trace((X@ROL(g))[:3,:3].T@Y[:3,:3])-1)/2,-1,1)))+.05*abs(g))      # the shaft is round: the axe may turn in her hand
g0=melhor(rel(CL['GUARDA'][0],0),rel(CL['COMBO_LEVE'][0],117)); CL['GUARDA'][0][:,ar]=CL['GUARDA'][0][:,ar]@ROL(g0)
def gira(n,t0,t1,t):
    F=CL[n][0]; g=melhor(rel(F,t),rel(CL['GUARDA'][0],0))
    for i in range(len(F)): x=np.clip((i-t0)/(t1-t0),0,1); F[i,ar]=F[i,ar]@ROL(g*x*x*(3-2*x))
    print('ROLA',n,g)
gira('COMBO_FIM',55,95,100); gira('COMBO_LEVE_SALTO_DUAS_MAOS',98,115,117)
F=CL['COMBO_LEVE'][0]; g=melhor(rel(F,0),rel(CL['GUARDA'][0],0)); g=g-180*round(g/180); print('ROLA inicio',g0,g)
for n in('COMBO_LEVE','COMBO_LEVE_SALTO_DUAS_MAOS'):
    for i in range(7): x=1-i/7; CL[n][0][i,ar]=CL[n][0][i,ar]@ROL(g*x*x*(3-2*x))
lig('GUARDA','COMBO_LEVE',0,0); lig('COMBO_LEVE','GUARDA',117,0); lig('COMBO_LEVE','COMBO_FIM',90,0); lig('COMBO_FIM','GUARDA',100,0); lig('COMBO_LEVE_SALTO_DUAS_MAOS','GUARDA',117,0); lig('GUARDA','COMBO_LEVE_SALTO_DUAS_MAOS',0,0)
VIRA=[]; AXR=np.array(json.load(open(D+'/rest.json'))['axe']); MA=M0[i_('arma_r')]; TURN180=np.linalg.inv(MA)@AXR@np.diag([-1.,-1,1,1])@np.linalg.inv(AXR)@MA      # the axe is the same after half a turn around its shaft
for n in VIRA: F_,y_,l_=CL[n]; F_=F_.copy(); F_[:,i_('arma_r')]=F_[:,i_('arma_r')]@TURN180; CL[n]=(F_,y_,l_)
ONLY=os.environ.get('SO','').split(','); CL={k:v for k,v in CL.items() if ONLY==[''] or k in ONLY}
bpy.ops.wm.open_mainfile(filepath=D+'/hero.blend'); rig=bpy.data.objects['heroina_rig']; bones=rig.data.bones
for o in list(bpy.data.objects):
    if o!=rig: bpy.data.objects.remove(o)
B0=np.array([np.array(bones[n].matrix_local) for n in N]); RL=np.array([np.linalg.inv(np.linalg.inv(B0[PAR[i]])@B0[i] if PAR[i]>=0 else B0[i]) for i in range(len(N))])
rig.matrix_world=Matrix.Identity(4) if rig.matrix_world!=Matrix.Identity(4) else rig.matrix_world
assert set(N)==set(b.name for b in bones); rig.data.pose_position='POSE'
if not rig.animation_data: rig.animation_data_create()
for t in list(rig.animation_data.nla_tracks): rig.animation_data.nla_tracks.remove(t)
for b in rig.pose.bones:
    b.rotation_mode='QUATERNION'
    for c in list(b.constraints): print('CONSTRAINT removida',b.name,c.type); b.constraints.remove(c)
def quat(Q):
    out=np.array([Matrix(m).to_quaternion() for m in Q]); 
    for t in range(1,len(out)):
        if out[t]@out[t-1]<0: out[t]=-out[t]
    return out
sc=bpy.context.scene; sc.render.fps=60; sc.render.fps_base=1
for name,(F,yaw,loop) in CL.items():
    F=world(F.copy(),yaw); T=len(F); Lb=np.empty_like(F)
    for i in range(len(N)): Lb[:,i]=RL[i]@((np.linalg.inv(F[:,PAR[i]])@F[:,i]) if PAR[i]>=0 else F[:,i])
    if loop:
        s=np.clip((np.arange(T)/(T-1)-.45)/.55,0,1); s=s*s*(3-2*s); gap=[]
        for i in range(len(N)):
            q=Lb[0,i,:3,:3]@Lb[-1,i,:3,:3].T; v=logv(q[None])[0]; gap.append((round(float(np.degrees(np.linalg.norm(v))),1),N[i])); Lb[:,i,:3,:3]=rot(np.tile(v+[0,0,1e-12],(T,1)),np.degrees(np.linalg.norm(v))*s)@Lb[:,i,:3,:3]
            w=Lb[0,i,:3,3]-Lb[-1,i,:3,3]
            if i==h:
                way=F[-1,h,:3,3]-F[0,h,:3,3]; m=B0[h][:3,:3]; wz=np.array([0,0,-way[2]]); w=m.T@wz           # only the height closes; the way over the floor stays
            Lb[:,i,:3,3]+=s[:,None]*w
        print('LACO',name,'maior giro corrigido (graus)',sorted(gap)[-4:])
    SAVE[name]=Lb.copy(); act=bpy.data.actions.new(name); act.use_fake_user=True; slot=act.slots.new('OBJECT',rig.name); cb=act.layers.new('base').strips.new(type='KEYFRAME').channelbag(slot,ensure=True)
    fr=np.arange(T,dtype=float)
    for i,n in enumerate(N):
        for path,val in(('location',Lb[:,i,:3,3]),('rotation_quaternion',quat(Lb[:,i,:3,:3]))):
            for j in range(val.shape[1]):
                fc=cb.fcurves.new(f'pose.bones["{n}"].{path}',index=j); fc.keyframe_points.add(T); fc.keyframe_points.foreach_set('co',np.stack([fr,val[:,j]],1).ravel()); fc.keyframe_points.foreach_set('interpolation',[1]*T); fc.update()
    rig.animation_data.action=act; rig.animation_data.action_slot=slot
    err=0; seam=0; first=None
    for t in(0,T//3,T//2,T-1):
        sc.frame_set(t); P=np.array([np.array(rig.pose.bones[n].matrix) for n in N]); err=max(err,np.linalg.norm(P[:,:3,3]-F[t,:,:3,3],axis=1).max() if not loop or t<T*.4 else 0)
        if t==0: first=P
        if t==T-1: seam=np.linalg.norm((P-first)[:,:3,3]-(P-first)[h,:3,3],axis=1).max()
    p=F[:,h,:3,3]; print(f'CLIPE {name}: {T-1} quadros {(T-1)/60*1000:.0f} ms; anda frente {-p[-1,1]:.2f} lado {-p[-1,0]:.2f}; quadril {p[:,2].min():.2f} a {p[:,2].max():.2f}; erro do bake {err*1000:.2f} mm'+(f'; emenda {seam*1000:.1f} mm' if loop else ''))
bpy.ops.wm.save_as_mainfile(filepath=D+'/jogo_aaa.blend'); np.savez(D+'/locais_aaa.npz',**SAVE)
