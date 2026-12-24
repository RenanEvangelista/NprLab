import bpy,sys,numpy as np
D,run,cols,k,out,fr=sys.argv[sys.argv.index('--')+1:][:6]; cols=int(cols); k=int(k); a,b,s=map(int,fr.split(':')); T=[]
from os.path import exists
for f in range(a,b,s):
    p_=f'{D}/tiles/{run}/{f:04d}.png'
    if not exists(p_): continue
    i=bpy.data.images.load(p_); w,h=i.size; p=np.empty(w*h*4,np.float32); i.pixels.foreach_get(p); p=p.reshape(h,w,4); h2,w2=h//k*k,w//k*k; T.append(p[:h2,:w2].reshape(h2//k,k,w2//k,k,4).mean((1,3)))
h,w=T[0].shape[:2]; R=-(-len(T)//cols); S=np.ones((R*h,cols*w,4),np.float32)
for n,t in enumerate(T): r=R-1-n//cols; c=n%cols; t[:2]=t[:,:2]=1; S[r*h:r*h+h,c*w:c*w+w]=t
o=bpy.data.images.new('s',cols*w,R*h); o.pixels.foreach_set(S.ravel()); o.filepath_raw=out; o.file_format='PNG'; o.save()