"""Rebuilds hero (mesh, rig, clips), stroke map, albedo and city. Run from anywhere: python build_assets.py [--install]
Needs: pip install bpy numpy scipy opencv-python pillow   (made with Python 3.13, bpy 5.3.1)
Everything lands in build/. --install also copies the five game files into Assets/NprLab/Art, over the old ones."""
import os, shutil, subprocess, sys
here = os.path.dirname(os.path.abspath(__file__)); os.chdir(here); os.makedirs('build/Hero', exist_ok=True)
def run(*a): print('>', *a, flush=True); subprocess.run([sys.executable, *a], check=True)
run('export_hero.py')                                                        # build/hero.blend, build/hero.json
run('../bake_stroke_map.py', 'build/hero.blend', 'build/Hero', '--stroke-width', '.046', '--min-size', '.42', '--detail', '.62', '--fbx-anim')   # exact recipe of the shipped map
run('regions.py')                                                            # build/Hero/albedo.png, build/city.fbx
if '--install' in sys.argv:
    art = '../../Assets/NprLab/Art/'
    for f in ('mesh.fbx', 'stroke_map.png', 'albedo.png'): shutil.copyfile('build/Hero/'+f, art+'Hero/'+f)
    shutil.copyfile('build/city.fbx', art+'City/city.fbx'); print('installed into', art)
