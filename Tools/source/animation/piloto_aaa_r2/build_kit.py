"""Any action table -> bones. env CLIPE=module after keys_; SECO=1 without cloth. Writes <clipe>_60.npz, ctl_<clipe>.blend and prints the measures.
Table: C (channels), FEET, PERIOD or END, optional LOOPS TRAVEL TURN HITS LIN FIRME FIO(None: edge follows the swing)."""
import bpy,sys,os,numpy as np; D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
TAG=os.environ['CLIPE']; K=__import__('keys_'+TAG); from solve import *
src=open(D+'/build3.py',encoding='utf-8-sig').read(); exec(src[src.index("def herm"):src.index("def sample")])
if getattr(K,'RODA',0):
    src2=src[src.index('def herm'):src.index('def sample')].replace('hf,hr,hu,hy=hip(t);','hf,hr,hu,hy=hip(t); L_=np.radians(float(FC[\'quadril.lean\'].evaluate(float(t)))); v[0],v[2]=v[0]*np.cos(L_)+v[2]*np.sin(L_),-v[0]*np.sin(L_)+v[2]*np.cos(L_); v[3]+=np.degrees(L_);').replace('pz=max(0,','pz=(')
    exec(src2)
g=lambda n,v:getattr(K,n,v); END=g('PERIOD',None) or K.END; LOOPS=g('LOOPS',1); LIN=g('LIN',())
bpy.ops.wm.read_factory_settings(use_empty=True); FC={}
if g('AAA',0):
    import curvas as V, solve as SV
    SV.body=lambda yaw,lean,side:(lambda v:rot([0,0,1],yaw)@rot(v+[1e-9,0,0],np.linalg.norm(v,axis=-1)))(np.stack([np.asarray(lean,float),-np.asarray(side,float),0*np.asarray(lean,float)],-1))      # the tilt is one rotation (quaternion), not two Euler turns
    SV.SOFT=g('SOFT',.5); OV={(c+'.'+n) for c,n in g('MOLA',{})}
for ctl,chs in K.C.items():
    if g('AAA',0):
        for n,ks in chs.items():
            if n=='arco': arc=V.Arc(ks); a_,b_=dict(maos=('maos.az','maos.el'),machado=('machado.yaw','machado.arfagem'),esq=('esq.az','esq.el'))[ctl]; FC[a_]=V.Ang(arc,0); FC[b_]=V.Ang(arc,1)
            else: FC[ctl+'.'+n]=V.Curve(ks)
        continue
    o=bpy.data.objects.new('CTL_'+ctl,None); bpy.context.scene.collection.objects.link(o)
    for n,ks in chs.items():
        for f,v in ks: o[n]=float(v); o.keyframe_insert(f'["{n}"]',frame=f)
        fc=[c for c in o.animation_data.action.layers[0].strips[0].channelbags[0].fcurves if c.data_path==f'["{n}"]'][0]
        for q in fc.keyframe_points: q.interpolation='LINEAR' if (ctl+'.'+n,round(q.co.x,2)) in LIN else 'BEZIER'; q.handle_left_type=q.handle_right_type='AUTO_CLAMPED'
        fc.update(); FC[ctl+'.'+n]=fc
if not g('AAA',0): bpy.ops.wm.save_as_mainfile(filepath=D+f'/ctl_{TAG}.blend')
WRAP={'quadril.f':g('TRAVEL',0)}
for n in('quadril.yaw','peito.yaw','cabeca.yaw','maos.az','machado.yaw'): WRAP[n]=g('TURN',0)
t=np.arange(0,LOOPS*END+1.); lp=np.minimum(np.floor(t/END),LOOPS-1); lt=t-lp*END
ch={n:np.array([fc.evaluate(float(x)) for x in lt])+lp*WRAP.get(n,0) for n,fc in FC.items()}; ch['_dir']=g('DIR',95); ch['_solta']=.8; ch['_lim']=1.1; ch['_roda']=g('RODA',0); ch['_escapula']=g('ESCAPULA',1.); ch['_dedos']=g('DEDOS',0)
for (c_,n_),(hz,zz) in g('MOLA',{}).items(): ch[c_+'.'+n_]=V.spring(ch[c_+'.'+n_],60,hz,zz)
if g('FIRME',None): ch['_firme']=[tuple(l*END+x for x in K.FIRME) for l in range(LOOPS)]
hip=lambda x:tuple(FC['quadril.'+n].evaluate(float(x)) for n in('f','r','u','yaw')); ft={}
for side,l in(('pe_E','Left'),('pe_D','Right')): q=np.array([foot(side,x,hip) for x in lt]); ft[l]=dict(f=q[:,0]+lp*g('TRAVEL',0),r=q[:,1],air=q[:,2],yaw=q[:,3]+lp*g('TURN',0),toe=q[:,5] if g('RODA',0) else np.clip(q[:,4],0,np.maximum(q[:,5],0)),heel=q[:,5])
if 'esq.az' in ch:
    a_,e_=np.radians(ch['esq.az']),np.radians(ch['esq.el']); q_=np.stack([np.cos(a_)*np.cos(e_),np.sin(a_)*np.cos(e_),np.sin(e_)],-1)*ch['esq.raio'][:,None]; ch['esq']=np.stack([V.spring(q_[:,j],60,4.6,.5) for j in range(3)],-1); ch['_alcance']=g('ALCANCE',.475)
info={}; F,axe,_=solve(ch,ft,60,None,info)
if not os.environ.get('SECO'):
    PRE=0 if LOOPS>1 else 60; F=cloth(np.concatenate([np.repeat(F[:1],PRE,0),F]),60)[PRE:]
np.savez(D+f'/{TAG}_60.npz',full=F,axe=axe,t=t)
n=int(END); J=lambda b:F[:n+1,i_(b),:3,3]; w=lambda x:f'{np.max(x):.0f} @{int(np.argmax(x))}'
for l in('Left','Right'):
    a=ft[l]['air'][:n+1]; on=(a[1:]==0)&(a[:-1]==0); v=np.linalg.norm(np.diff(J(l+'ToeBase')[:,:2],axis=0),axis=1)*60*on; hold=(1-ch['braco.solta'][:n+1] if l=='Left' else np.ones(n+1))>.99
    print('MED',l,'perna curta mm',w(info['leg'+l][:n+1]*1000),[int(x) for x in np.where(info['leg'+l][:n+1]>.015)[0]],'deslize %.2f @%d, acima de 0.15 em'%(v.max(),v.argmax()),[int(x) for x in np.where(v>.15)[0]],'mao mm',w(info['hand'+l][:n+1]*1000*hold),'punho',w(info['bend'+l][:n+1]*hold),'torcao',w(abs(info['tor'+l][:n+1])*hold),'joelho min %.2f'%info['knee'+l][:n+1].min(),'no ar',[int(x) for x in np.where(a>0)[0]][:1],[int(x) for x in np.where(a>0)[0]][-1:])
both=np.where((ft['Left']['air'][:n+1]>0)&(ft['Right']['air'][:n+1]>0))[0]; print('MED dois pes no ar',both.tolist())
u=axe[:n+1,:3,2]; head=axe[:n+1,:3,3]+u*.435; ang=np.degrees(np.arccos(np.clip((u[1:]*u[:-1]).sum(-1),-1,1))); S=axe[:n+1,:3,3][:,None]+u[:,None]*np.linspace(.17,.70,8)[None,:,None]; B=np.concatenate([S+axe[:n+1,:3,0][:,None]*x for x in(-.27,0,.27)],1)[:,:,2].min(1)
print('MED lamina abaixo do chao',[(int(i),round(float(B[i]),2)) for i in np.where(B<-.005)[0]],'puxada %.2f'%info['off'][:n+1].max())
hu=J('Hips')[:,2]; print('QUADRIL altura por quadro',' '.join(f'{i}:{h:.2f}' for i,h in enumerate(hu)))
R=F[:n+1]; rel=R[:,:,:3,3]; ids=[i_(b) for b in('Hips','Spine2','Head','LeftHand','RightHand','LeftFoot','RightFoot')]; sp=np.linalg.norm(np.diff(rel[:,ids],axis=0),axis=-1).mean(1)*60; print('CORPO m/s',' '.join(f'{i}:{s:.1f}' for i,s in enumerate(sp))); print('MACHADO graus/quadro',' '.join(f'{i}:{s:.0f}' for i,s in enumerate(ang)))
for c in g('HITS',()): q=head[c]-J('Hips')[c]; y=np.radians(g('FRENTE',0)); print('CONTATO',c,round(c/60*1000),'ms: cabeca do machado a frente %.2f, lado %.2f, altura %.2f; giro %.0f/quadro'%(-q[1],-q[0],head[c,2],ang[max(0,c-1)]))
