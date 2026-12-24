"""args: D out h frames dir [dir..]: rows = dirs, columns = frames; no text"""
import bpy,sys,numpy as np
D,out,h,fr,*ds=sys.argv[sys.argv.index('--')+1:]; h=int(h); fr=[int(x) for x in fr.split(',')]; R=[]
for d in ds:
    row=[]
    for f in fr:
        im=bpy.data.images.load(f'{D}/tiles/{d}/{f:04d}.png'); w,H=im.size; a=np.array(im.pixels[:],'f4').reshape(H,w,4); row.append(a[:,13:413] if w>400 else a); bpy.data.images.remove(im)
    R.append(np.concatenate(row,1))
W=min(r.shape[1] for r in R); x=np.concatenate([r[:,:W] for r in R][::-1],0); o=bpy.data.images.new('o',x.shape[1],x.shape[0]); o.pixels=x.ravel(); o.filepath_raw=out; o.file_format='PNG'; o.save(); print('FOLHA',out,x.shape)
