"""blender --background --factory-startup --python build_characters.py -- [CHARACTER ...]"""
import sys, os; sys.path.insert(0, os.path.dirname(__file__))
from detail import *
V = Vector
RW = dict(dark=(.468, .063), metal=(.2114, .6646), glow=(.1656, .2754), accent=(.1656, .2754))
VH = dict(dark=(.10, .25), metal=(.875, .25), bronze=(.125, .75), glow=(.62, .75), accent=(.40, .75), paint=(.38, .25), trim=(.62, .25))
A, E_, C_ = 'Arc_Arc - ', 'EchoWarden_Warden ', 'Carbine_Carbine '
BASE = dict(u=1., bevel=.006, groove=.0028, depth=.0045, margin=.013, area=.0042, wmin=.034, **{'raise': .0022})
CFG = {
    'Arc': dict(BASE, bevel=.009, hard=False, area=.0035, wmin=.03, roles=dict(dark=A+'graphite rubber', metal=A+'blue grey armor', accent=A+'orange rescue vest', glow=A+'cyan illuminated lens', trim=A+'reflective ivory')),
    'RiftWarden': dict(BASE, u=1.45, atlas=RW, uvkeep=True, bevel=.005, area=.0110, wmin=.058, margin=.020, groove=.0040, depth=.0070),
    'Relay': dict(BASE, u=.42, bevel=.006, roles=dict(dark='Relay_DarkMetal', metal='Relay_DarkMetal', accent='Relay_Orange', glow='Relay_CyanGlow', trim='Relay_Cream', paint='Relay_Teal')),
    'EchoWarden': dict(BASE, u=.9, bevel=.007, roles=dict(dark=E_+'Dark Joint', metal=E_+'Edge Alloy', accent=E_+'Amber Accent', glow=E_+'Cyan Energy', paint=E_+'Blue Armour')),
    'Disruptor': dict(BASE, roles=dict(dark='RD_DarkMetal', metal='RD_Bronze', accent='RD_Bronze', glow='RD_Glow', trim='RD_CreamPlate', paint='RD_TealPaint')),
    'VaultHound': dict(BASE, u=.80, atlas=VH, spread=(.10, .11, (.25, .5)), area=.0055, wmin=.04),
    'Carbine': dict(BASE, u=.42, roles=dict(dark=C_+'graphite polymer', metal=C_+'blue steel', accent=C_+'rescue orange', glow=C_+'cyan energy', trim=C_+'safety ivory')),
}
_img = {}
def pixels(rel):
    import numpy as np
    if rel not in _img: i = bpy.data.images.load(f'{ROOT}/Assets/Textures/Characters/{rel}.png', check_existing=True); a = np.empty(i.size[0]*i.size[1]*4, 'f'); i.pixels.foreach_get(a); _img[rel] = a.reshape(i.size[1], i.size[0], 4)
    return _img[rel]
def glows(rel):
    def g(s, f):
        a = pixels(rel); u = sum((l[s.uv].uv for l in f.loops), Vector((0, 0)))/len(f.loops); return a[int(u.y % 1*a.shape[0]) % a.shape[0], int(u.x % 1*a.shape[1]) % a.shape[1], :3].max() > .15
    return g
CFG['RiftWarden']['is_glow'] = glows('RiftWarden/RW_WardenV2_Emission'); CFG['VaultHound']['is_glow'] = glows('VaultHound/VaultHound_Emission')

def bounds(s, bone=None, pick=None):
    P = [v.co for f in s.bm.faces if (bone is None or f.material_index//B == bone) and (pick is None or pick(f)) for v in f.verts]
    return (V([min(p[i] for p in P) for i in range(3)]), V([max(p[i] for p in P) for i in range(3)])) if P else (None, None)
import extras
def build(only):
    I = index(); info = []; sets = {}
    for ch in CFG:
        if only and ch not in only: continue
        E = [e for e in I if e['character'] == ch]; P, T = [], []
        for e in E:
            p, u, b, subs = load(e); k = len(P); P += p; T += [(t[i]+k, t[i+1]+k, t[i+2]+k) for t in subs for i in range(0, len(t), 3)]
        bvh = BVHTree.FromPolygons(P, T); total = 0
        for e in E:
            s = Part(e, CFG[ch], bvh); s.read(); lo, hi = bounds(s); s.lo, s.hi = lo, hi; kind = extras.organic(ch, e); s.size = {b: bounds(s, b) for b in {f.material_index//B for f in s.bm.faces}}
            if kind: s.organic(*kind)
            else:
                pre = getattr(extras, 'pre_'+ch, None)
                if pre: pre(s, e)
                s.base(); e['renderer'].startswith(('RW_ChestPlate', 'RW_Shutter')) or s.panels()   # the boss's chest is detailed by hand so both sides match
            f = getattr(extras, 'add_'+ch, None)
            if f: f(s, e)
            o, r = s.finish(60 if kind else 33); info.append(r); sets.setdefault(ch, []).append(o); total += r['triangles']
        print('BUILT', ch, total, 'triangles')
    if not only or 'Rifle' in only:
        cfg = dict(CFG['Carbine'], u=.5, roles=dict(CFG['Carbine']['roles'], base='$original')); far = BVHTree.FromPolygons([V((99, 99, 99)), V((98, 99, 99)), V((99, 98, 99))], [(0, 1, 2)])
        for i, n in enumerate(extras.RIFLE):
            s = Part(dict(character='Rifle', file=f'Rifle__{i:02}.bin', renderer=n, mesh=n, path='', materials=['$original'], bones=[]), cfg, far); extras.rifle(s, n); o, r = s.finish(33); (x, y, z), (w, h, l) = extras.RIFLE[n]; r.update(position=[x, y, z], size=[w, h, l]); info.append(r); sets.setdefault('Rifle', []).append(o)
        print('BUILT Rifle', sum(r['triangles'] for r in info if r['character'] == 'Rifle'), 'triangles')
    path = OUT+'/index.json'; old = json.load(open(path)) if only and os.path.exists(path) else []; json.dump([r for r in old if r['character'] not in {x['character'] for x in info}]+info, open(path, 'w'), indent=1)
    return sets
if __name__ == '__main__':
    only = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    bpy.ops.wm.read_factory_settings(use_empty=True); sets = build(only); cam = studio((900, 900))
    for c, objs in sets.items():
        for q in sets.values():
            for o in q: o.hide_render = q is not objs
        bpy.context.view_layer.update()
        for y, n in ((32, 'front'), (205, 'back')): shoot(cam, objs, y, f'{KIT}/Previews/{c}_{n}.png', 1.25)
    if not only: bpy.ops.wm.save_as_mainfile(filepath=KIT+'/Source/SkybreakCharacterDetail.blend')
