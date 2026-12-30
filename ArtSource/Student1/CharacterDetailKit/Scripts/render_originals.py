import sys, os; sys.path.insert(0, os.path.dirname(__file__))
from common import *
bpy.ops.wm.read_factory_settings(use_empty=True); cam = studio(); out = sys.argv[sys.argv.index('--')+1]; os.makedirs(out, exist_ok=True); sets = {}
for e in index():
    p, u, b, subs = load(e); me = bpy.data.meshes.new(e['mesh']); f = [(s[i], s[i+1], s[i+2]) for s in subs for i in range(0, len(s), 3)]; me.from_pydata(p, [], f); k = 0
    for j, s in enumerate(subs):
        me.materials.append(unity_material(e['materials'][min(j, len(e['materials'])-1)]))
        for i in range(len(s)//3): me.polygons[k].material_index = j; k += 1
    l = me.uv_layers.new()
    for q in me.loops: l.data[q.index].uv = u[q.vertex_index]
    o = bpy.data.objects.new(e['renderer'], me); bpy.context.scene.collection.objects.link(o); sets.setdefault(e['character'], []).append(o)
for c, objs in sets.items():
    for s in sets.values():
        for o in s: o.hide_render = s is not objs
    bpy.context.view_layer.update()
    for y, n in ((35, 'front'), (205, 'back')): shoot(cam, objs, y, f'{out}/{c}_{n}.png')
