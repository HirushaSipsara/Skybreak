"""Skybreak Vault detail kit: builds every model, its LODs, UVs and FBX.
blender --background --factory-startup --python build_kit.py [-- NAME ...]
Blender Z up, 1 unit = 1 m. Wall pieces sit on the wall plane y=0 and face -Y (Unity +Z)."""
import bpy, bmesh, math, random, sys, os, json
from mathutils import Vector, Matrix, noise, Euler
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
ONLY = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
bpy.ops.wm.read_factory_settings(use_empty=True)
COL = {'VaultRock': (.35, .37, .38), 'VaultMasonry': (.55, .53, .48), 'VaultMasonryDark': (.3, .3, .3), 'VaultWood': (.28, .17, .1), 'VaultIron': (.1, .11, .12),
       'VaultBronze': (.55, .3, .14), 'VaultCrystal': (.1, .8, .9), 'VaultCloth': (.05, .3, .33), 'VaultClothTrim': (.6, .42, .18)}
TILE = {'VaultRock': 5.0, 'VaultMasonry': 1.6, 'VaultMasonryDark': 1.6, 'VaultWood': 1.1, 'VaultIron': 1.0, 'VaultBronze': 1.0, 'VaultCrystal': 1.0, 'VaultCloth': .6, 'VaultClothTrim': .6}
def mat(n):
    m = bpy.data.materials.get(n)
    if m is None:
        m = bpy.data.materials.new(n); m.diffuse_color = (*COL[n], 1); m.use_nodes = True
        b = next(x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = (*COL[n], 1)
        if n == 'VaultCrystal': b.inputs['Emission Color'].default_value = (*COL[n], 1); b.inputs['Emission Strength'].default_value = 2
    return m

class Build:
    """Collects bevelled blocks, revolved profiles and prisms into one multi-material mesh."""
    def __init__(s, lod, seed): s.lod = lod; s.r = random.Random(seed); s.bm = bmesh.new(); s.uv = s.bm.loops.layers.uv.new('UVMap'); s.mats = []
    def slot(s, n):
        if n not in s.mats: s.mats.append(n)
        return s.mats.index(n)
    def take(s, part, m, M=Matrix(), grain=None, smooth=True):
        """Box-projects UVs in the part's own space, so wood grain follows each plank, then appends it."""
        i = s.slot(m); t = TILE[m]; ox, oy = s.r.random()*7, s.r.random()*7; vs = {}
        flip = M.determinant() < 0
        for v in part.verts: vs[v] = s.bm.verts.new(M @ v.co)
        part.normal_update()
        for f in part.faces:
            loop = [vs[v] for v in f.verts]; co = [v.co for v in f.verts]
            if flip: loop.reverse(); co.reverse()
            try: nf = s.bm.faces.new(loop)
            except ValueError: continue
            nf.material_index = i; nf.smooth = smooth; a = max(range(3), key=lambda k: abs(f.normal[k]))
            u, w = [(1, 2), (0, 2), (0, 1)][a]
            if grain is not None and w == grain: u, w = w, u
            for l, c in zip(nf.loops, co): l[s.uv].uv = (c[u]/t+ox, c[w]/t+oy)
        part.free()
    def block(s, c, size, m, bevel=.02, rot=(0, 0, 0), grain=None, taper=1., M=Matrix(), jitter=0.):
        b = bmesh.new(); bmesh.ops.create_cube(b, size=1)
        for v in b.verts:
            k = taper if v.co.z > 0 else 1
            v.co = Vector((v.co.x*size[0]*k, v.co.y*size[1]*k, v.co.z*size[2])) + Vector([s.r.uniform(-jitter, jitter) for _ in range(3)])
        if s.lod == 0 and bevel > 0: bmesh.ops.bevel(b, geom=b.edges[:], offset=min(bevel, min(size)*.4), segments=1, affect='EDGES', profile=.5)
        s.take(b, m, M @ Matrix.Translation(c) @ Euler(rot).to_matrix().to_4x4(), grain)
    def lathe(s, prof, m, seg=24, M=Matrix(), rad=None, phase=0.):
        """prof = [(radius, z)...]; rad(angle, z) optionally scales the radius (flutes, chips)."""
        seg = seg if s.lod == 0 else max(6, seg//2); b = bmesh.new(); rows = []
        for r, z in prof:
            rows.append([b.verts.new((r*(rad(2*math.pi*i/seg, z) if rad else 1)*math.cos(2*math.pi*i/seg+phase), r*(rad(2*math.pi*i/seg, z) if rad else 1)*math.sin(2*math.pi*i/seg+phase), z)) for i in range(seg)])
        for a, c in zip(rows, rows[1:]):
            for i in range(seg): b.faces.new((a[i], a[(i+1) % seg], c[(i+1) % seg], c[i]))
        if prof[0][0] > .001: b.faces.new(rows[0][::-1])
        if prof[-1][0] > .001: b.faces.new(rows[-1])
        bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-5); s.take(b, m, M)
    def crystal(s, base, d, length, radius, sides=6):
        b = bmesh.new(); d = Vector(d).normalized(); ph = s.r.random()*6; off = Vector((s.r.uniform(-.3, .3), s.r.uniform(-.3, .3), 0))*radius
        rings = [[b.verts.new((math.cos(ph+2*math.pi*i/sides)*radius*k*s.r.uniform(.88, 1.1), math.sin(ph+2*math.pi*i/sides)*radius*k*s.r.uniform(.88, 1.1), z+(s.r.uniform(-.07, .07)*length if z else 0))) for i in range(sides)] for k, z in ((.72, 0), (1, length*.62))]
        tip = b.verts.new(off+Vector((0, 0, length)))
        for i in range(sides):
            j = (i+1) % sides; b.faces.new((rings[0][i], rings[0][j], rings[1][j], rings[1][i])); b.faces.new((rings[1][i], rings[1][j], tip))
        # facet UVs: u picks a brightness column, v runs from the cloudy root to the clear tip
        i = s.slot('VaultCrystal'); M = Matrix.Translation(base) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4(); b.normal_update()
        for f in b.faces:
            nf = s.bm.faces.new([s.bm.verts.new(M @ v.co) for v in f.verts]); nf.material_index = i; nf.smooth = False; u = (s.r.randrange(16)+.5)/16
            for l, v in zip(nf.loops, f.verts): l[s.uv].uv = (u, min(.99, max(.01, v.co.z/length)))
        b.free()
    def stone(s, c, size, m='VaultRock', n=16, squash=.75):
        b = bmesh.new()
        for _ in range(n if s.lod == 0 else 9):
            v = Vector([s.r.gauss(0, 1) for _ in range(3)]).normalized()*s.r.uniform(.8, 1); b.verts.new((v.x*size, v.y*size*.9, v.z*size*squash))
        h = bmesh.ops.convex_hull(b, input=b.verts[:]); bmesh.ops.delete(b, geom=list({g for g in h['geom_interior'] if isinstance(g, bmesh.types.BMVert)}), context='VERTS')
        if s.lod == 0: bmesh.ops.bevel(b, geom=b.edges[:], offset=size*.05, segments=1, affect='EDGES')
        s.take(b, m, Matrix.Translation(c) @ Euler([s.r.random()*6 for _ in range(3)]).to_matrix().to_4x4())
    def done(s, name):
        bmesh.ops.recalc_face_normals  # individual parts already have outward winding
        me = bpy.data.meshes.new(name); s.bm.to_mesh(me); s.bm.free()
        for n in s.mats: me.materials.append(mat(n))
        o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o

def apply(o):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    for m in o.modifiers[:]: bpy.ops.object.modifier_apply(modifier=m.name)
def harden(o):
    m = o.modifiers.new('n', 'WEIGHTED_NORMAL'); m.mode = 'FACE_AREA'; m.keep_sharp = True; apply(o)
def tris(o): return sum(len(p.vertices)-2 for p in o.data.polygons)

ASSETS = {}
def asset(f): ASSETS[f.__name__] = f; return f
def built(name, fn, lods=2, seed=1):
    out = []
    for l in range(lods):
        b = Build(l, seed); fn(b); o = b.done(f'{name}_LOD{l}'); harden(o); out.append(o)
    return out

# ---------------------------------------------------------------- built props
@asset
def VaultCrate():
    def f(b):
        H, t = .6, .13
        for a in range(3):                                             # twelve frame beams
            for u in (-1, 1):
                for v in (-1, 1):
                    c = [0, 0, 0]; k = [i for i in range(3) if i != a]; c[k[0]] = u*(H-t/2); c[k[1]] = v*(H-t/2)
                    sz = [t, t, t]; sz[a] = 1.2 if a == 2 else 1.2-2*t+.02; b.block(c, sz, 'VaultWood', .014, grain=a, jitter=.004)
        for a in range(3):                                             # inset planks and one brace per face
            for sgn in (-1, 1):
                along = 2 if a != 2 else 0; across = 3-a-along; n = 5; w = (1.2-2*t)/n
                for i in range(n):
                    c = [0, 0, 0]; c[a] = sgn*(H-.075+b.r.uniform(-.012, .008)); c[across] = -H+t+w*(i+.5)
                    sz = [0, 0, 0]; sz[a] = .035; sz[across] = w-.014; sz[along] = 1.2-2*t+.03; b.block(c, sz, 'VaultWood', .008, grain=along)
                if a != 2:
                    c = [0, 0, 0]; c[a] = sgn*(H-.032); rot = [0, 0, 0]; rot[a] = math.radians(45)*sgn
                    sz = [0, 0, 0]; sz[a] = .05; sz[across] = .12; sz[2] = 1.25; b.block(c, sz, 'VaultWood', .012, rot=rot, grain=2)
        for x in (-1, 1):                                              # iron corner straps with rivets
            for y in (-1, 1):
                for z in (-1, 1):
                    for a in range(3):
                        s = (x, y, z); p = [s[k]*(H-.10) for k in range(3)]; p[a] = s[a]*(H+.004); sz = [.2]*3; sz[a] = .016; b.block(p, sz, 'VaultIron', .005)
                        if b.lod == 0:
                            for q in ((.05, .05), (.05, .15), (.15, .05)):
                                e = [k for k in range(3) if k != a]; r = [0, 0, 0]; r[a] = s[a]*(H+.014); r[e[0]] = s[e[0]]*(H-q[0]); r[e[1]] = s[e[1]]*(H-q[1])
                                b.block(r, [.024]*3, 'VaultBronze', .007)
    return built('VaultCrate', f)

@asset
def VaultColumn():
    def f(b):
        M = 'VaultMasonry'; D = 'VaultMasonryDark'
        b.block((0, 0, .14), (1.5, 1.5, .28), D, .04); b.block((0, 0, .37), (1.32, 1.32, .18), M, .035)
        for sx in (-1, 1):
            for sy in (-1, 1): b.block((sx*.62, sy*.62, .36), (.2, .2, .2), 'VaultBronze', .02, taper=.7)
        b.lathe([(.62, .46), (.64, .5), (.64, .56), (.6, .61), (.54, .63), (.54, .67), (.58, .7), (.58, .75), (.5, .8)], M, 32)
        def flute(a, z):
            k = 1-.105*max(0, math.sin(16*a/2))**.7 if .92 < z < 4.5 else 1
            return k - .05*max(0, noise.noise(Vector((math.cos(a)*2.2, math.sin(a)*2.2, z*1.4)))-.25)
        zs = [.8, .9, .94]+[.94+3.5*i/9 for i in range(1, 10)]+[4.5, 4.56]
        b.lathe([(.5-.07*((z-.8)/3.8)**1.4, z) for z in zs], M, 64 if b.lod == 0 else 24, rad=flute if b.lod == 0 else None)
        for z in (1.5, 3.9): b.lathe([(.44, z-.09), (.53, z-.08), (.55, z-.04), (.55, z+.04), (.53, z+.08), (.44, z+.09)], 'VaultBronze', 32)
        for i in range(8):
            a = math.pi/4*i; b.block((math.cos(a)*.55, math.sin(a)*.55, 3.9), (.05, .09, .1), 'VaultCrystal', .014, rot=(0, 0, a))
        b.lathe([(.43, 4.56), (.5, 4.6), (.5, 4.66), (.45, 4.7), (.47, 4.8), (.58, 4.98), (.7, 5.1), (.7, 5.14)], M, 32)
        for i in range(12):                                            # carved leaves under the capital
            a = 2*math.pi*i/12; R = Matrix.Rotation(a, 4, 'Z'); b.block((.52, 0, 4.86), (.09, .2, .32), M, .03, rot=(0, .42, 0), M=R, taper=.8); b.block((.655, 0, 5.02), (.11, .15, .08), M, .025, M=R)
        b.block((0, 0, 5.22), (1.34, 1.34, .16), M, .03); b.block((0, 0, 5.38), (1.5, 1.5, .18), D, .04); b.block((0, 0, 5.53), (1.36, 1.36, .13), M, .03)
        for k in range(4):
            R = Matrix.Rotation(k*math.pi/2, 4, 'Z')
            for i in range(-3, 4): b.block((i*.19, -.755, 5.38), (.09, .04, .1), M, .01, M=R)
    return built('VaultColumn', f)

@asset
def WallShaft():
    """Gothic shaft on a corbel; starts 2.95 m up so nothing changes at player or agent height."""
    def f(b):
        M = 'VaultMasonry'; D = 'VaultMasonryDark'
        for z, w, d, h in ((3.0, .30, .16, .16), (3.16, .46, .26, .18), (3.35, .64, .36, .2), (3.54, .84, .46, .18)): b.block((0, -d/2+.04, z), (w, d+.08, h), M if h != .18 else D, .03)
        b.crystal((0, -.10, 2.96), (0, -.2, -1), .3, .07)
        for x, y, r in ((0, -.24, .17), (-.24, -.13, .125), (.24, -.13, .125)):
            b.lathe([(r*1.4, 3.63), (r*1.45, 3.7), (r*1.2, 3.76), (r*1.05, 3.8), (r, 3.84), (r*.97, 5.7), (r*1.05, 5.74), (r*1.35, 5.8), (r*1.35, 5.86), (r*1.1, 5.9), (r*1.5, 6.08)], M, 16, Matrix.Translation((x, y, 0)))
            b.lathe([(r, 4.72), (r*1.28, 4.74), (r*1.32, 4.8), (r*1.28, 4.86), (r, 4.88)], 'VaultBronze', 16, Matrix.Translation((x, y, 0)))
        b.block((0, -.19, 6.16), (.96, .54, .16), D, .03)
        b.block((0, .1, 6.42), (1.02, 1.12, .36), M, .05); b.block((0, .1, 6.68), (1.14, 1.24, .16), D, .04)
        b.block((0, .1, 6.98), (.74, .74, .44), M, .04, taper=.92)
        for k in range(4):
            R = Matrix.Translation((0, .1, 0)) @ Matrix.Rotation(k*math.pi/2, 4, 'Z'); b.block((0, -.36, 6.98), (.3, .06, .3), 'VaultBronze', .02, M=R)
        b.block((0, .1, 7.62), (.62, .62, .86), M, .03, taper=.18); b.crystal((0, .1, 7.98), (0, 0, 1), .5, .1)
    return built('WallShaft', f, seed=3)

def arch(span, name, rise):
    def f(b):
        M = 'VaultMasonry'; D = 'VaultMasonryDark'; h = span/2; R = (h*h+rise*rise)/(2*h); a1 = math.asin(rise/R); spring = 4.0
        for side in (-1, 1):
            cx = side*(h-R)
            for z, dx, w, hh in ((3.18, .13, .5, .2), (3.4, .22, .7, .24), (3.66, .3, .9, .26), (3.89, .36, 1.04, .2)): b.block((side*(h-dx+.05), 0, z), (2*dx+.1, w, hh), M if hh != .2 else D, .03)
            for order, (rad, dep, th) in enumerate(((R-.02, .78, .42), (R-.33, .46, .28))):
                n = max(6, round(rad*a1/.46)); lim = math.acos(min(1, (R-h)/rad)) if rad > R-h else a1
                for i in range(n):
                    a = lim*(i+.5)/n; L = rad*lim/n; dr = b.r.uniform(-.02, .02)
                    p = (cx+side*math.cos(a)*(rad+dr), b.r.uniform(-.012, .012), spring+math.sin(a)*(rad+dr))
                    b.block(p, (th, dep+b.r.uniform(-.03, .03), L-.014), M if (i+order) % 3 else D, .028, rot=(0, -a if side > 0 else a, b.r.uniform(-.012, .012)), jitter=.006)
        top = spring+rise
        b.block((0, 0, top-.1), (.5, .94, .78), D, .05, taper=1.25); b.block((0, -.5, top-.06), (.26, .1, .34), 'VaultBronze', .03); b.block((0, .5, top-.06), (.26, .1, .34), 'VaultBronze', .03)
        b.crystal((0, -.52, top-.18), (0, 0, 1), .26, .07); b.crystal((0, .52, top-.18), (0, 0, 1), .26, .07)
        z = top-.48                                                    # hanging crystal cage
        for i in range(9): link(b, (0, 0, z-i*.105), .075, .013, i % 2)
        z -= 9*.105+.05; b.lathe([(.02, z+.1), (.17, z), (.19, z-.04), (.05, z-.05)], 'VaultIron', 8); b.lathe([(.05, z-.55), (.19, z-.56), (.17, z-.6), (.02, z-.72)], 'VaultIron', 8)
        for i in range(4): a = math.pi/2*i+math.pi/4; b.block((math.cos(a)*.165, math.sin(a)*.165, z-.3), (.024, .024, .54), 'VaultIron', .004)
        b.crystal((0, 0, z-.5), (0, 0, 1), .4, .08); b.crystal((0, 0, z-.5), (.5, .2, 1), .22, .045)
    return built(name, f, seed=int(span*10))
def link(b, c, r, t, turn, stretch=1.45):
    q = bmesh.new(); A, B = (10, 6) if b.lod == 0 else (6, 3); g = []
    for i in range(A):
        a = 2*math.pi*i/A; g.append([q.verts.new(((r+t*math.cos(2*math.pi*j/B))*math.cos(a), t*math.sin(2*math.pi*j/B), (r*stretch+t*math.cos(2*math.pi*j/B))*math.sin(a))) for j in range(B)])
    for i in range(A):
        for j in range(B): q.faces.new((g[i][j], g[i][(j+1) % B], g[(i+1) % A][(j+1) % B], g[(i+1) % A][j]))
    bmesh.ops.recalc_face_normals(q, faces=q.faces[:]); b.take(q, 'VaultIron', Matrix.Translation(c) @ Matrix.Rotation(turn*math.pi/2, 4, 'Z'))
@asset
def Arch_5m(): return arch(4.6, 'Arch_5m', 3.0)
@asset
def Arch_8m(): return arch(7.6, 'Arch_8m', 4.2)
@asset
def Arch_10m(): return arch(9.6, 'Arch_10m', 4.8)

@asset
def GiantChain():
    def f(b):
        for i in range(26): link(b, (0, 0, -.42-i*.62), .30, .085, i % 2, 1.5)
    return built('GiantChain', f)

@asset
def AetherRing():
    """Shattered stone ring (7.5 m radius) for the space above the boss arena."""
    def f(b):
        segs = 7
        for s in range(segs):
            r = random.Random(50+s); a0 = 2*math.pi*s/segs+.07+r.uniform(0, .06); a1 = 2*math.pi*(s+1)/segs-.07-r.uniform(0, .06)
            T = Matrix.Translation((r.uniform(-.25, .25), r.uniform(-.25, .25), r.uniform(-.45, .45))) @ Euler((r.uniform(-.05, .05), r.uniform(-.05, .05), 0)).to_matrix().to_4x4()
            def sweep(prof, m, n, rough=0., lo=a0, hi=a1):
                q = bmesh.new(); rows = []
                for i in range(n+1):
                    a = lo+(hi-lo)*i/n; row = []
                    for (x, z) in prof:
                        e = r.uniform(-1, 1)*rough*(3 if i in (0, n) else 1); ea = a+(r.uniform(-.035, .035) if rough and i in (0, n) else 0)
                        row.append(q.verts.new(((x+e)*math.cos(ea), (x+e)*math.sin(ea), z+r.uniform(-1, 1)*rough)))
                    rows.append(row)
                k = len(prof)
                for u, v in zip(rows, rows[1:]):
                    for j in range(k): q.faces.new((u[j], u[(j+1) % k], v[(j+1) % k], v[j]))
                q.faces.new(rows[0][::-1]); q.faces.new(rows[-1]); bmesh.ops.recalc_face_normals(q, faces=q.faces[:]); b.take(q, m, T)
            N = 14 if b.lod == 0 else 5
            sweep([(6.9, -.45), (7.05, -.6), (7.95, -.6), (8.1, -.45), (8.1, .45), (7.95, .6), (7.05, .6), (6.9, .45)], 'VaultMasonryDark', N, .022)
            for z in (-.64, .56): sweep([(7.2, z), (7.36, z), (7.36, z+.08), (7.2, z+.08)], 'VaultBronze', N, lo=a0+.06, hi=a1-.06); sweep([(7.64, z), (7.8, z), (7.8, z+.08), (7.64, z+.08)], 'VaultBronze', N, lo=a0+.06, hi=a1-.06)
            for i in range(5):
                a = a0+(a1-a0)*(i+1)/6; W = T @ Matrix.Rotation(a, 4, 'Z')
                b.block((6.88, 0, 0), (.1, .42, .5), 'VaultMasonry', .03, M=W); b.block((6.83, 0, 0), (.07, .16, .3), 'VaultCrystal', .02, rot=(math.pi/4 if i % 2 else 0, 0, 0), M=W); b.block((7.5, 0, -.61), (.2, .1, .07), 'VaultCrystal', .02, M=W)
            a = a1+.06; p = T @ Vector((7.5*math.cos(a), 7.5*math.sin(a), 0))
            for i in range(4): b.crystal(p+Vector([r.uniform(-.3, .3) for _ in range(3)]), [r.uniform(-1, 1) for _ in range(3)], r.uniform(.4, .95), r.uniform(.07, .15))
    return built('AetherRing', f, seed=9)

def banner(name, seed, w, L):
    def f(b):
        r = random.Random(seed); nx, nz = (14, 26) if b.lod == 0 else (6, 9); ph = r.random()*6
        def P(u, v): # u -1..1 across, v 0..1 down
            y = -.13-.05*math.sin(u*7+ph+v*1.2)*(.35+v)-.03*math.sin(v*9+ph); return Vector((u*w/2*(1-.05*v), y, 6.1-v*L*(1-.10*abs(u))))
        def tear(u): return 1-.10*max(0, noise.noise(Vector((u*4.2, seed, 0)))+.35)-.05*abs(math.sin(u*11+seed))
        for back in (0, 1):
            q = bmesh.new(); g = [[q.verts.new(P(-1+2*i/nx, tear(-1+2*i/nx)*j/nz)+Vector((0, .012*back, 0))) for j in range(nz+1)] for i in range(nx+1)]
            for i in range(nx):
                for j in range(nz):
                    c = (g[i][j], g[i][j+1], g[i+1][j+1], g[i+1][j]); q.faces.new(c if not back else c[::-1])
            b.take(q, 'VaultCloth')
        def strip(pts, m='VaultClothTrim', off=.012):                    # appliqué emblem that follows the folds
            q = bmesh.new(); vs = [q.verts.new(P(u, v)+Vector((0, -off, 0))) for u, v in pts]; q.faces.new(vs); q.normal_update()
            if q.faces[:][0].normal.y > 0: bmesh.ops.reverse_faces(q, faces=q.faces[:])
            b.take(q, m)
        n = nz
        for sgn in (-1, 1):
            for j in range(n):
                v0, v1 = .9*j/n, .9*(j+1)/n; strip([(sgn*.86, v0), (sgn*.86, v1), (sgn*.94, v1), (sgn*.94, v0)])
        cv = .40; hu, hv = .55, .55*w/2/L*1.25; N = 8
        for k in range(4):
            sx, sy = ((1, 1), (1, -1), (-1, -1), (-1, 1))[k]
            for i in range(N):
                t0, t1 = i/N, (i+1)/N; o = lambda t, s: (sx*hu*s*(1-t), cv+sy*hv*s*t); strip([o(t0, 1), o(t1, 1), o(t1, .8), o(t0, .8)]); strip([o(t0, .45), o(t1, .45), (0, cv), (0, cv)][:3])
        b.lathe([(.035, -w/2-.16), (.035, w/2+.16)], 'VaultIron', 10, Matrix.Translation((0, -.13, 6.13)) @ Matrix.Rotation(math.pi/2, 4, 'Y'))
        for sgn in (-1, 1):
            b.lathe([(.001, -.09), (.06, -.05), (.075, 0), (.06, .05), (.001, .09)], 'VaultBronze', 10, Matrix.Translation((sgn*(w/2+.2), -.13, 6.13)) @ Matrix.Rotation(math.pi/2, 4, 'Y'))
            b.block((sgn*w*.36, -.05, 6.16), (.07, .24, .07), 'VaultIron', .012); b.block((sgn*w*.36, .01, 6.16), (.16, .05, .26), 'VaultIron', .012)
    return built(name, f, seed=seed)
@asset
def Banner_A(): return banner('Banner_A', 4, 1.25, 2.55)
@asset
def Banner_B(): return banner('Banner_B', 8, 1.0, 2.2)

def cluster(name, seed, n, L, spread):
    def f(b):
        for i in range(n):
            a = b.r.random()*6.283; q = (i/n)**.7; d = (math.cos(a)*q*spread, math.sin(a)*q*spread, 1); k = L*(1-.72*q)*b.r.uniform(.8, 1.1)
            b.crystal((math.cos(a)*q*L*.22, math.sin(a)*q*L*.22, -.08*L), d, k, k*b.r.uniform(.135, .20))
        for i in range(7): a = i*.9+b.r.random()*.4; b.stone((math.cos(a)*L*.28, math.sin(a)*L*.28, -.02*L), L*b.r.uniform(.07, .14))
    return built(name, f, seed=seed)
@asset
def Crystals_A(): return cluster('Crystals_A', 21, 12, 1., .7)
@asset
def Crystals_B(): return cluster('Crystals_B', 22, 9, 1., .5)
@asset
def Crystals_C(): return cluster('Crystals_C', 23, 16, 1., .95)

def rubble(name, seed, n):
    def f(b):
        for i in range(n):
            k = b.r.random()**1.7; s = .17-.13*k; b.stone((b.r.uniform(-1, 1)*.9*(.4+.6*k), -.04-b.r.random()*.42*(.3+k), s*.42), s, b.r.choice(['VaultMasonry', 'VaultMasonryDark', 'VaultRock']), 13)
    return built(name, f, seed=seed)
@asset
def Rubble_A(): return rubble('Rubble_A', 31, 17)
@asset
def Rubble_B(): return rubble('Rubble_B', 32, 13)

# ---------------------------------------------------------------- sculpted rock
def rock_uv(o, t=TILE['VaultRock']):
    me = o.data; uv = me.uv_layers.new(name='UVMap') if not me.uv_layers else me.uv_layers[0]
    for p in me.polygons:
        n = p.normal; a = 2 if abs(n.z) > .75 else (0 if abs(n.x) > abs(n.y) else 1)
        for li in p.loop_indices:
            c = me.vertices[me.loops[li].vertex_index].co; uv.data[li].uv = {0: (c.y/t, c.z/t), 1: (c.x/t+.37, c.z/t), 2: (c.x/t, c.y/t+.61)}[a]
def sculpt(p, n, k, seed):
    """Chiselled rock: tall columnar slabs with their own depth, a few broken ledges, deep fractures, fine chipping."""
    q = p + Vector((seed*13.7, seed*5.1, seed*3.3)); w = Vector((noise.noise(q*.3), noise.noise(q*.3+Vector((9, 0, 0))), 0))*.5
    d = .7*noise.noise(q*.17)
    f, c = noise.voronoi(Vector((q.x*.5, q.y*.5, q.z*.085))+w*.35); d += .95*(noise.cell(c[0]*7.3+Vector((.5, .5, .5)))-.5) - .5*max(0, 1-(f[1]-f[0])*6)
    g, e = noise.voronoi(Vector((q.x*.95, q.y*.95, q.z*.30))+w); d += .36*(noise.cell(e[0]*9.1+Vector((.5, .5, .5)))-.5) - .16*max(0, 1-(g[1]-g[0])*6)
    z = q.z*.2+noise.noise(q*.2)*.9; fr = z-math.floor(z); d += .42*(fr if fr < .86 else (1-fr)*6.1)-.2
    d += .10*noise.noise(q*1.7)+.05*noise.noise(q*4)
    m = Vector((n.x, n.y, n.z*.35)); return p + m*d*k
def finish_rock(o, name, targets, k, seed, trim=None):
    me = o.data; co = [sculpt(v.co, v.normal, k, seed) for v in me.vertices]
    for v, c in zip(me.vertices, co): v.co = c
    if trim is not None:
        b = bmesh.new(); b.from_mesh(me); bmesh.ops.bisect_plane(b, geom=b.verts[:]+b.edges[:]+b.faces[:], plane_co=(0, 0, trim), plane_no=(0, 0, -1), clear_outer=True); b.to_mesh(me); b.free()
    out = []; total = tris(o)
    for l, t in enumerate(targets):
        c = o.copy(); c.data = o.data.copy(); c.name = c.data.name = f'{name}_LOD{l}'; bpy.context.scene.collection.objects.link(c)
        m = c.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, t/total); apply(c); c.data.materials.clear(); c.data.materials.append(mat('VaultRock')); rock_uv(c)
        for p in c.data.polygons: p.use_smooth = True
        c.data.set_sharp_from_angle(angle=math.radians(38)); out.append(c)
    bpy.data.objects.remove(o); return out
def masses(parts, voxel):
    """parts = [(x, y, z0, z1, r0, r1)] leaning tapered towers fused by a voxel remesh."""
    b = bmesh.new(); r = random.Random(len(parts)*7+int(parts[0][0]*100))
    for x, y, z0, z1, r0, r1 in parts:
        A, rows = 14, []; lx, ly = r.uniform(-.05, .05), r.uniform(-.05, .05)
        for i in range(13):
            t = i/12; z = z0+(z1-z0)*t; rad = r0+(r1-r0)*t**1.8; rad *= 1 if t < .93 else 1-.4*((t-.93)/.07)**1.6; rows.append([b.verts.new((x+lx*(z-z0)+math.cos(2*math.pi*j/A)*rad*(1+.13*noise.noise(Vector((j*.8, x, t*3)))), y+ly*(z-z0)+math.sin(2*math.pi*j/A)*rad*.85, z)) for j in range(A)])
        for u, v in zip(rows, rows[1:]):
            for j in range(A): b.faces.new((u[j], u[(j+1) % A], v[(j+1) % A], v[j]))
        b.faces.new(rows[0][::-1]); b.faces.new(rows[-1])
    me = bpy.data.meshes.new('m'); b.to_mesh(me); b.free(); o = bpy.data.objects.new('m', me); bpy.context.scene.collection.objects.link(o)
    m = o.modifiers.new('r', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = voxel; apply(o); return o
CLIFFS = {1: [(-1.6, 0, -7, 17.6, 3.1, 1.9), (1.7, .4, -7, 14.2, 2.9, 1.7), (3.2, -.8, -7, 8.8, 1.7, .8), (-3.4, -.9, -7, 10.2, 1.6, .7), (.2, -1.9, -7, 6.5, 1.7, .8)],
          2: [(.8, .1, -7, 18, 3.1, 1.8), (-2.4, .3, -7, 12.4, 2.6, 1.6), (3.3, -.4, -7, 10.8, 1.6, .7), (-1, -1.8, -7, 8.2, 1.7, .7), (2.1, -2, -7, 4.8, 1.4, .8)],
          3: [(-2.2, 0, -7, 15.2, 2.7, 1.7), (1.2, .2, -7, 17.2, 2.8, 1.7), (3.4, .1, -7, 12.6, 1.6, .8), (-.4, -1.8, -7, 10, 1.6, .7), (-3.4, -1.1, -7, 5.6, 1.5, .8)],
          4: [(0, .2, -7, 16.4, 3.3, 2.1), (-3, 0, -7, 13.4, 2, .9), (2.9, -.2, -7, 15, 1.9, 1.2), (1.4, -1.9, -7, 7.6, 1.7, .8), (-1.7, -1.9, -7, 9.2, 1.5, .6)]}
def cliff(i): return finish_rock(masses(CLIFFS[i], .16), f'Cliff_{i}', (8000, 2400, 650), 1.0, i, -4.5)
@asset
def Cliff_1(): return cliff(1)
@asset
def Cliff_2(): return cliff(2)
@asset
def Cliff_3(): return cliff(3)
@asset
def Cliff_4(): return cliff(4)
def stalactite(name, seed, parts):
    o = masses(parts, .13); o.data.transform(Matrix.Scale(-1, 4, (0, 0, 1))); o.data.flip_normals(); return finish_rock(o, name, (3000, 900, 260), .5, seed)
@asset
def Stalactite_A(): return stalactite('Stalactite_A', 41, [(0, 0, -1.5, 9.5, 1.7, .16), (1.3, .4, -1.5, 5.6, 1.1, .12), (-1.2, .6, -1.5, 4.2, 1, .12), (.2, -1.3, -1.5, 3.2, .9, .12)])
@asset
def Stalactite_B(): return stalactite('Stalactite_B', 42, [(0, 0, -1.5, 6.6, 1.5, .14), (1.7, -.3, -1.5, 7.4, 1.1, .12), (-1.6, .1, -1.5, 3.2, 1.2, .14), (.7, 1.3, -1.5, 2.8, .9, .12), (3, .4, -1.5, 3, .8, .1)])
@asset
def CavernCeiling():
    """Dome over the whole map (centre 29, 45 in Unity x, z), split into chunks for culling."""
    X0, X1, Z0, Z1 = -46, 104, -44, 134; step = 2.6; nx, nz = round((X1-X0)/step), round((Z1-Z0)/step)
    def P(i, j):
        x, z = X0+(X1-X0)*i/nx, Z0+(Z1-Z0)*j/nz; u, w = (x-29)/75, (z-45)/89; e = (abs(u)**3.2+abs(w)**3.2)**(1/3.2)
        h = 33*max(0, 1-e**3.4)**.5-9*(e > .999); q = Vector((x, z, 0))
        rough = 3.4*noise.noise(q*.05)+2.4*(1-abs(noise.noise(q*.11))*2)+1.3*noise.noise(q*.3); v = noise.voronoi(q*.16)[0]; rough += 1.6*max(0, 1-(v[1]-v[0])*3)
        r = random.Random(i*991+j); s = 0 if i in (0, nx) or j in (0, nz) else .8
        return Vector((-(x+r.uniform(-s, s)), -(z+r.uniform(-s, s)), h+rough*min(1, max(0, 1.05-e)*3+.15)))      # Unity (x, y, z) = Blender (-x, z, -y)
    pts = [[P(i, j) for j in range(nz+1)] for i in range(nx+1)]; out = []; C = 5
    for a in range(C):
        for c in range(C):
            i0, i1, j0, j1 = nx*a//C, nx*(a+1)//C, nz*c//C, nz*(c+1)//C; b = bmesh.new(); g = {(i, j): b.verts.new(pts[i][j]) for i in range(i0, i1+1) for j in range(j0, j1+1)}
            for i in range(i0, i1):
                for j in range(j0, j1): b.faces.new((g[i, j], g[i, j+1], g[i+1, j+1], g[i+1, j]))
            b.normal_update()
            if sum(f.normal.z for f in b.faces) > 0: bmesh.ops.reverse_faces(b, faces=b.faces[:])
            me = bpy.data.meshes.new(f'Ceiling_{a}{c}'); b.to_mesh(me); b.free(); me.materials.append(mat('VaultRock')); o = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(o); rock_uv(o, 11.)
            out.append(o)
    json.dump([[round(-p.x, 2), round(p.z, 2), round(-p.y, 2)] for r in pts for p in r], open(f'{ROOT}/Exports/CeilingPoints.json', 'w')); return out

report = {}
for name, fn in ASSETS.items():
    if ONLY and name not in ONLY: continue
    objs = fn(); bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=f'{ROOT}/Exports/{name}.fbx', use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='OFF', use_tspace=False, bake_anim=False, add_leaf_bones=False)
    lo = [min((v.co[k] for v in objs[0].data.vertices)) for k in range(3)]; hi = [max((v.co[k] for v in objs[0].data.vertices)) for k in range(3)]
    report[name] = {'triangles': [tris(o) for o in objs] if 'Ceiling' not in name else sum(tris(o) for o in objs), 'min': [round(x, 2) for x in lo], 'max': [round(x, 2) for x in hi], 'materials': [m.name for m in objs[0].data.materials]}
    print('KIT', name, report[name], flush=True)
    c = bpy.data.collections.new(name); bpy.context.scene.collection.children.link(c)
    for o in objs: bpy.context.scene.collection.objects.unlink(o); c.objects.link(o)
if not ONLY:
    os.makedirs(f'{ROOT}/Documentation', exist_ok=True); json.dump(report, open(f'{ROOT}/Documentation/Kit.json', 'w'), indent=1); bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(f'{ROOT}/Source/SkybreakVaultDetailKit.blend'))
