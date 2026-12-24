"""args: D out W H seg [seg ...]; seg = dir,x,a,b,hold[,loops][+dir,...]: panels side by side, 60 fps, hold=4 is 25%"""
import bpy,sys
D,out,W,H,*S=sys.argv[sys.argv.index('--')+1:]; W,H=int(W),int(H); sc=bpy.context.scene; r=sc.render; r.resolution_x=W; r.resolution_y=H; r.resolution_percentage=100; r.fps=60; sc.view_settings.view_transform='Standard'; se=sc.sequence_editor_create(); at=1
for sg in S:
    n=0
    for ch,pn in enumerate(sg.split('+')):
        d,x,a,b,h,*l=pn.split(','); x,a,b,h=int(x),int(a),int(b),int(h); fr=[f for _ in range(int(l[0]) if l else 1) for f in range(a,b) for _ in range(h)]
        s=se.strips.new_image(name=f'{d}{at}',filepath=f'{D}/tiles/{d}/{fr[0]:04d}.png',channel=ch+1,frame_start=at,fit_method='ORIGINAL')
        for f in fr[1:]: s.elements.append(f'{f:04d}.png')
        w=bpy.data.images.load(f'{D}/tiles/{d}/{fr[0]:04d}.png').size[0]; s.transform.offset_x=x+w/2-W/2; s.blend_type='ALPHA_OVER'; n=max(n,len(fr))
    at+=n
sc.frame_start=1; sc.frame_end=at-1; r.use_sequencer=True; r.image_settings.media_type='VIDEO'; r.image_settings.file_format='FFMPEG'; f=r.ffmpeg; f.format='MPEG4'; f.codec='H264'; f.constant_rate_factor='HIGH'; f.ffmpeg_preset='GOOD'; f.gopsize=30; r.filepath=out; bpy.ops.render.render(animation=True); print('ENCODED',out,at-1)
