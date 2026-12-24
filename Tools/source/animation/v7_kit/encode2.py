"""args: D out dir:n [dir:n ...]: one after the other, 60 fps"""
import bpy,sys
D,out,*ds=sys.argv[sys.argv.index('--')+1:]; sc=bpy.context.scene; r=sc.render; r.resolution_x=1280; r.resolution_y=720; r.resolution_percentage=100; r.fps=60; sc.view_settings.view_transform='Standard'; se=sc.sequence_editor_create(); at=1
for d in ds:
    d,p,q=d.split(':'); p=int(p); q=int(q); s=se.strips.new_image(name=f'{d}{p}',filepath=f'{D}/tiles/{d}/{p:04d}.png',channel=1,frame_start=at,fit_method='ORIGINAL')
    for i in range(p+1,q): s.elements.append(f'{i:04d}.png')
    at+=q-p
sc.frame_start=1; sc.frame_end=at-1; r.use_sequencer=True; r.image_settings.media_type='VIDEO'; r.image_settings.file_format='FFMPEG'; f=r.ffmpeg; f.format='MPEG4'; f.codec='H264'; f.constant_rate_factor='HIGH'; f.ffmpeg_preset='GOOD'; f.gopsize=30; r.filepath=out; bpy.ops.render.render(animation=True); print('ENCODED',out,at-1)