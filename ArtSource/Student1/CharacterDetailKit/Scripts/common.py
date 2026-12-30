"""Shared helpers: read the meshes exported from Unity, materials and studio renders. Blender = Unity (x, z, y)."""
import bpy, bmesh, json, struct, math, os
from mathutils import Vector, Matrix
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../../..'))
IN, OUT, KIT = ROOT+'/Library/CharacterDetail/In', ROOT+'/Library/CharacterDetail/Out', os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
SCALE = {}
TEX = {'RW_WardenV2': ('RiftWarden/RW_WardenV2_Albedo', 'RiftWarden/RW_WardenV2_Emission'), 'VaultHound': ('VaultHound/VaultHound_BaseColor', 'VaultHound/VaultHound_Emission')}

def index(): return json.load(open(IN+'/index.json', encoding='utf-8'))
def load(e):
    d = open(f"{IN}/{e['file']}", 'rb').read(); o = 0
    n, = struct.unpack_from('<i', d, o); o += 4
    p = struct.unpack_from(f'<{3*n}f', d, o); o += 12*n; u = struct.unpack_from(f'<{2*n}f', d, o); o += 8*n; b = struct.unpack_from(f'<{n}i', d, o); o += 4*n
    s, = struct.unpack_from('<i', d, o); o += 4; subs = []
    for _ in range(s):   # swapping y and z mirrors the model, so each triangle is reversed to keep faces pointing outwards
        c, = struct.unpack_from('<i', d, o); o += 4; t = struct.unpack_from(f'<{c}i', d, o); o += 4*c; subs.append([q for i in range(0, c, 3) for q in (t[i], t[i+2], t[i+1])])
    k = SCALE.get(e['character'], 1); return [Vector((p[3*i], p[3*i+2], p[3*i+1]))*k for i in range(n)], [(u[2*i], u[2*i+1]) for i in range(n)], b, subs

def unity_material(name):
    """approximate the live Unity material for previews"""
    import glob, re
    m = bpy.data.materials.get(name)
    if m: return m
    if name == '$original': m = bpy.data.materials.new(name); m.use_nodes = True; next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (.03, .13, .16, 1); return m
    m = bpy.data.materials.new(name); m.use_nodes = True; b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); f = [g for g in glob.glob(ROOT+'/Assets/Materials/Characters/**/*.mat', recursive=True) if os.path.basename(g) == name+'.mat' or os.path.basename(g).endswith('_'+name+'.mat') or os.path.basename(g).startswith('VaultHound') and name.startswith(('VaultHound', 'VH_'))]
    if f:
        t = open(f[0]).read(); c = [float(x) for x in re.findall(r'_BaseColor: {r: (\S+), g: (\S+), b: (\S+),', t)[0]]; e = [float(x) for x in re.findall(r'_EmissionColor: {r: (\S+), g: (\S+), b: (\S+),', t)[0]]
        b.inputs['Base Color'].default_value = [x**2.2 for x in c]+[1]; b.inputs['Roughness'].default_value = 1-float(re.findall(r'_Smoothness: (\S+)', t)[0]); b.inputs['Metallic'].default_value = float(re.findall(r'_Metallic: (\S+)', t)[0])
        glow = '_EMISSION' in t
        key = os.path.basename(f[0])[:-4]
        if key in TEX:
            for path, sock in zip(TEX[key], ('Base Color', 'Emission Color')):
                i = m.node_tree.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(f'{ROOT}/Assets/Textures/Characters/{path}.png', check_existing=True); m.node_tree.links.new(i.outputs[0], b.inputs[sock])
            b.inputs['Emission Strength'].default_value = 2
        elif glow or any(w in name.lower() for w in ('glow', 'energy', 'lens')): b.inputs['Emission Color'].default_value = (e if max(e) > .02 else c)+[1]; b.inputs['Emission Strength'].default_value = 1.5
    return m

def studio(res=(700, 800)):
    sc = bpy.context.scene; sc.render.resolution_x, sc.render.resolution_y = res; sc.render.image_settings.file_format = 'PNG'
    for e in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT'):
        try: sc.render.engine = e; break
        except TypeError: pass
    sc.view_settings.view_transform = 'AgX'; w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (.12, .14, .17, 1)
    for loc, en, col, sz in (((-3, 4, 5), 420, (1, .93, .84), 2), ((4, 2, 3), 170, (.6, .8, 1), 3), ((1, -5, 4), 380, (.5, .8, 1), 2)):
        l = bpy.data.lights.new('l', 'AREA'); l.energy, l.color, l.size = en, col, sz; o = bpy.data.objects.new('l', l); o.location = loc; o.rotation_euler = (Vector((0, 0, 1))-Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)
    c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(c); sc.camera = c; c.data.lens = 60; return c
def shoot(cam, objs, yaw, path, zoom=1., look=None, pitch=8):
    """yaw 0 looks at the character's front (Unity +Z = Blender +Y)"""
    pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]; lo = Vector([min(p[i] for p in pts) for i in range(3)]); hi = Vector([max(p[i] for p in pts) for i in range(3)]); mid = look or (lo+hi)/2; r = (hi-lo).length/2/zoom
    a, b = math.radians(yaw), math.radians(pitch); d = Vector((math.sin(a)*math.cos(b), math.cos(a)*math.cos(b), math.sin(b))); cam.location = mid+d*r*3.9; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.render.filepath = path; bpy.ops.render.render(write_still=True)
