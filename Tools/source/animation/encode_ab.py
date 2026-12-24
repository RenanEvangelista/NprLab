"""args: D out: old rear view on the left, new one on the right, one loop, then again"""
import bpy,sys
D,out=sys.argv[sys.argv.index('--')+1:]; sc=bpy.context.scene; r=sc.render; r.resolution_x=1280; r.resolution_y=720; r.resolution_percentage=100; r.fps=60; sc.view_settings.view_transform='Standard'; se=sc.sequence_editor_create()
for ch,(tag,n,x) in enumerate((('ft',323,-320),('ft3',283,320))):
    s=se.strips.new_image(name=tag,filepath=f'{D}/tiles/{tag}/0000.png',channel=ch+1,frame_start=1,fit_method='ORIGINAL')
    for i in range(1,323): s.elements.append(f'{min(i,n-1):04d}.png')
    s.crop.min_x=270; s.crop.max_x=370; s.transform.offset_x=x+(-50 if 0 else 0); s.blend_type='ALPHA_OVER'
sc.frame_start=1; sc.frame_end=323; r.use_sequencer=True; r.image_settings.media_type='VIDEO'; r.image_settings.file_format='FFMPEG'; f=r.ffmpeg; f.format='MPEG4'; f.codec='H264'; f.constant_rate_factor='HIGH'; f.ffmpeg_preset='GOOD'; f.gopsize=30; r.filepath=out; bpy.ops.render.render(animation=True); print('ENCODED',out)