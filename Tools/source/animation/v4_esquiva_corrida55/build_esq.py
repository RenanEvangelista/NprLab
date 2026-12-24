"""keys_esq -> esq_60.npz (with a still second before, so the coat starts at rest). Prints what matters."""
import bpy,sys,os,numpy as np; D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
TAG=os.environ.get('CLIPE','esq'); K=__import__('keys_'+TAG); from solve import *
src=open(D+'/build3.py',encoding='utf-8-sig').read(); exec(src[src.index("def herm"):src.index("def sample")])
bpy.ops.wm.read_factory_settings(use_empty=True); FC={}
for ctl,chs in K.C.items():
    o=bpy.data.objects.new('CTL_'+ctl,None); bpy.context.scene.collection.objects.link(o)
    for n,ks in chs.items():
        for f,v in ks: o[n]=float(v); o.keyframe_insert(f'["{n}"]',frame=f)
        fc=[c for c in o.animation_data.action.layers[0].strips[0].channelbags[0].fcurves if c.data_path==f'["{n}"]'][0]
        for q in fc.keyframe_points: q.interpolation='BEZIER'; q.handle_left_type=q.handle_right_type='AUTO_CLAMPED'
        if n=='f': q0=fc.keyframe_points[0]; q0.handle_right_type='FREE'; q0.handle_right=(.7,.09 if K.C['quadril']['f'][-1][1]>0 else -.09)          # already leaving at the first frame
        fc.update(); FC[ctl+'.'+n]=fc
bpy.ops.wm.save_as_mainfile(filepath=D+'/ctl_'+TAG+'.blend')
t=np.arange(0,K.END+1.); ch={n:np.array([fc.evaluate(float(x)) for x in t]) for n,fc in FC.items()}; ch['_dir']=95; ch['_solta']=.8; ch['_lim']=1.1
Z0=np.load(D+'/c3_60.npz')['axe'][141]; u0,x0=Z0[:3,2],Z0[:3,0]; b1=nrm(np.array([0,0,1.])-u0[2]*u0); ch['machado.fio']=np.full(len(t),float(np.degrees(np.arctan2(x0@np.cross(u0,b1),x0@b1))))
hip=lambda x:tuple(FC['quadril.'+n].evaluate(float(x)) for n in('f','r','u','yaw')); ft={}
for side,l in(('pe_E','Left'),('pe_D','Right')): q=np.array([foot(side,x,hip) for x in t]); ft[l]=dict(f=q[:,0],r=q[:,1],air=q[:,2],yaw=q[:,3],toe=np.clip(q[:,4],0,np.maximum(q[:,5],0)),heel=q[:,5])
info={}; full,axe,_=solve(ch,ft,60,None,info); PRE=60; F=np.concatenate([np.repeat(full[:1],PRE,0),full]); F=cloth(F,60)[PRE:]; np.savez(D+'/'+TAG+'_60.npz',full=F,axe=axe,t=t)
w=lambda x:f'{np.max(x):.0f} @{int(np.argmax(x))}'; J=lambda b:F[:,i_(b),:3,3]
for l in('Left','Right'):
    on=(ft[l]['air'][1:]==0)&(ft[l]['air'][:-1]==0); v=np.linalg.norm(np.diff(J(l+'ToeBase')[:,:2],axis=0),axis=1)*60*on
    print('MED',l,'perna curta mm',w(info['leg'+l]*1000),[int(x) for x in np.where(info['leg'+l]>.012)[0]],'deslize %.2f'%v.max(),'mao mm',w(info['hand'+l]*1000*((1-ch['braco.solta'] if l=='Left' else 1+0*t)>.99)),'punho',w(info['bend'+l]),'torcao',w(abs(info['tor'+l])),'joelho min %.3f'%info['knee'+l].min(),'chao min %.3f'%min(J(l+'ToeBase')[:,2].min(),9))
S=axe[:,:3,3][:,None]+axe[:,:3,2][:,None]*np.linspace(.17,.70,8)[None,:,None]; print('MED lamina altura min %.2f'%min((S+axe[:,:3,0][:,None]*x)[:,:,2].min() for x in(-.27,0,.27)))
