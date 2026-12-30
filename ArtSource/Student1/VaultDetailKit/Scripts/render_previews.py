"""blender --background Source/SkybreakVaultDetailKit.blend --python Scripts/render_previews.py"""
import bpy, os, math
from mathutils import Vector
OUT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Previews')); S = bpy.context.scene
S.render.engine = 'BLENDER_WORKBENCH'; d = S.display.shading; d.light = 'STUDIO'; d.color_type = 'MATERIAL'; d.show_cavity = True; d.cavity_type = 'BOTH'; d.show_shadows = True
S.render.resolution_x = S.render.resolution_y = 560; S.render.film_transparent = False; S.world = S.world or bpy.data.worlds.new('w'); S.world.color = (.05, .06, .07)
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); S.collection.objects.link(cam); S.camera = cam; cam.data.lens = 60; cam.data.clip_end = 600
for c in S.collection.children:
    if c.name == 'CavernCeiling': continue
    for x in S.collection.children:
        for o in x.objects: o.hide_render = not (x == c and o.name.endswith('_LOD0'))
    o = next(o for o in c.objects if o.name.endswith('_LOD0')); P = [v.co for v in o.data.vertices]
    lo = Vector([min(p[k] for p in P) for k in range(3)]); hi = Vector([max(p[k] for p in P) for k in range(3)]); m = (lo+hi)/2; r = (hi-lo).length/2
    v = Vector((.55, -1, -.5 if c.name in ('AetherRing',) else .35)).normalized(); cam.location = m+v*r*3.7; cam.rotation_euler = (-v).to_track_quat('-Z', 'Y').to_euler(); S.render.filepath = f'{OUT}/{c.name}.png'; bpy.ops.render.render(write_still=True)
