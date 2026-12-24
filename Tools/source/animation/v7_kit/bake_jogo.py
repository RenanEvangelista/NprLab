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
C3=np.load(D+'/c3_60.npz')['full']; E=np.load(D+'/loco60.npz')['full']; R_=np.load(D+'/loco60_D.npz')['full']; h=i_('Hips')
def world(F,yaw):
    G=np.eye(4); G[:3,:3]=rot([0,0,1],np.array([float(yaw)]))[0]; F=G@F; p=F[0,h,:3,3].copy(); F[:,:,0,3]-=p[0]; F[:,:,1,3]-=p[1]; return F
def cyc(F,a,b,n=6):
    """The body repeated n times, so coat and hair reach the motion that repeats; the last turn is the clip."""
    L=b-a; way=F[b,h,:3,3]-F[a,h,:3,3]; way[2]=0; out=[]
    for c in range(n+1): q=F[a:b].copy(); q[:,:,:3,3]+=way*c; out.append(q)
    A=cloth(np.concatenate(out)[:n*L+1],60); return A[(n-1)*L:n*L+1]
CL=dict(COMBO_LEVE=(C3[141:283],0,0),GUARDA=(cyc(E,671,791),180,1),CORRIDA=(cyc(E,235,275,8),0,1),ARRANCADA=(onsim(E[120:156],0,sim_go(36)),0,0),FREADA=(onsim(E[629:672],180,sim_stop(43)),0,0),CURVA_E=(E[495:550],180,0),CURVA_D=(R_[515:550],180,0)); SAVE={}
CL['ESQUIVA_RECUO']=(np.load(D+'/rec_60.npz')['full'],0,0); CL['ESQUIVA']=(np.load(D+'/esq_60.npz')['full'],0,0)
z=lambda n:np.load(D+'/'+n+'_60.npz')['full']
CL['COMBO_LEVE']=(z('combo7')[117:235],0,0); CL['CARGA']=(z('carga')[96:145],0,1)
for a,b in(('PESADO','pesado'),('LANCADOR','lancador'),('AEREO_1','aereo1'),('AEREO_2','aereo2'),('MERGULHO','mergulho'),('QUEDA','queda')): CL[a]=(z(b),0,0)
VIRA=json.load(open(D+'/vira.json')) if os.path.exists(D+'/vira.json') else []
AXR=np.array(json.load(open(D+'/rest.json'))['axe']); MA=M0[i_('arma_r')]; TURN180=np.linalg.inv(MA)@AXR@np.diag([-1.,-1,1,1])@np.linalg.inv(AXR)@MA      # the axe is the same after half a turn around its shaft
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
bpy.ops.wm.save_as_mainfile(filepath=D+'/jogo.blend'); np.savez(D+'/locais.npz',**SAVE)
