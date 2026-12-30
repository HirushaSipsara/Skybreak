"""Hard-surface and cloth detailing for one original character mesh. Bones stay rigid: every new face copies the bone of the
face it grew from. material_index carries slot + 64*bone through every operation."""
from common import *
import hashlib
from mathutils.bvhtree import BVHTree
from mathutils import noise
B = 64

class Part:
    def __init__(s, e, cfg, bvh):
        s.e, s.c, s.bvh, s.u = e, cfg, bvh, cfg['u']; s.slots = list(e['materials']); s.roles = {}; s.bm = bmesh.new(); s.uv = s.bm.loops.layers.uv.new('uv'); s.curved = s.bm.faces.layers.int.new('curved'); s.atlas = cfg.get('atlas'); s.fixed = set()
    # ---- materials
    def role(s, r):
        if s.atlas: return 0
        if r not in s.roles:
            name = s.c['roles'][r]; hit = [i for i, m in enumerate(s.slots) if m == name or name.endswith('_'+m)]
            if hit: s.roles[r] = hit[0]
            else: s.slots.append(name); s.roles[r] = len(s.slots)-1
        return s.roles[r]
    def paint(s, f, r, bone):
        f.material_index = s.role(r)+B*bone
        if s.atlas:
            for l in f.loops: l[s.uv].uv = s.atlas[r]
    # ---- source geometry
    def read(s):
        p, u, b, subs = load(s.e); seen = {}
        def vert(i):
            k = (round(p[i].x, 4), round(p[i].y, 4), round(p[i].z, 4), b[i])
            if k not in seen: seen[k] = s.bm.verts.new(p[i])
            return seen[k]
        for j, t in enumerate(subs):
            for i in range(0, len(t), 3):
                ix = t[i:i+3]; v = [vert(q) for q in ix]
                if len(set(v)) < 3: continue
                try: f = s.bm.faces.new(v)
                except ValueError: continue
                f.material_index = j+B*b[ix[0]]
                for l, q in zip(f.loops, ix): l[s.uv].uv = u[q]
        s.bm.normal_update()
    def base(s, bevel=1.):
        bm = s.bm; d = {'MATERIAL'} | ({'UV'} if s.atlas == 'x' or s.c.get('uvkeep') else set())
        bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(1.2), verts=bm.verts[:], edges=bm.edges[:], delimit=d); bm.normal_update()
        for f in bm.faces:                                   # facets of a rounded shell are not armour plates
            A = [math.degrees(e.calc_face_angle(0)) for e in f.edges if len(e.link_faces) == 2]; soft = sum(1.5 < a < 24 for a in A); near = [g.calc_area() for e in f.edges for g in e.link_faces if g is not f]; f[s.curved] = int(len(A) > 2 and soft >= len(A)*.5 and f.calc_area() < 2.2*sum(near)/max(1, len(near)))
        w = s.c['bevel']*s.u*bevel; E = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(38) and e.calc_length() > w*1.5]
        if E and w > 0: bmesh.ops.bevel(bm, geom=E, offset=w, offset_type='OFFSET', segments=2, profile=.5, affect='EDGES', clamp_overlap=True, loop_slide=True, harden_normals=False, material=-1)
        bm.normal_update()
    def rounder(s, pick, levels=1):
        """Catmull-Clark on chosen rounded pieces, with hard borders kept sharp"""
        bm = s.bm; F = [f for f in bm.faces if pick(f)]; bmesh.ops.join_triangles(bm, faces=F, cmp_materials=True, angle_face_threshold=math.radians(25), angle_shape_threshold=math.radians(50))
        c = bm.edges.layers.float.get('crease_edge') or bm.edges.layers.float.new('crease_edge')
        for e in bm.edges: e[c] = 1. if len(e.link_faces) != 2 or e.calc_face_angle(0) > math.radians(34) else 0.
        me = bpy.data.meshes.new('r'); bm.to_mesh(me); o = bpy.data.objects.new('r', me); bpy.context.scene.collection.objects.link(o); q = o.modifiers.new('s', 'SUBSURF'); q.levels = q.render_levels = levels; m = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bm.clear(); bm.from_mesh(m); bpy.data.objects.remove(o); s.uv = bm.loops.layers.uv.active; s.curved = bm.faces.layers.int.get('curved') or bm.faces.layers.int.new('curved'); bm.normal_update()
    # ---- helpers
    def rnd(s, f, salt=''):
        c = f.calc_center_median(); n = f.normal; k = f"{round(abs(c.x)*25)}|{round(c.y*25)}|{round(c.z*25)}|{round(abs(n.x)*4)}|{round(n.y*4)}|{round(n.z*4)}|{salt}"; return int(hashlib.md5(k.encode()).hexdigest()[:8], 16)/0xffffffff
    def frame(s, f):
        n = f.normal.copy(); e = max(f.edges, key=lambda q: q.calc_length()); t = (e.verts[1].co-e.verts[0].co).normalized(); t = (t-n*t.dot(n)).normalized(); b = n.cross(t); c = f.calc_center_median()
        a = [(v.co-c).dot(t) for v in f.verts]; q = [(v.co-c).dot(b) for v in f.verts]; w, h = max(a)-min(a), max(q)-min(q); c = c+t*(max(a)+min(a))/2+b*(max(q)+min(q))/2
        return (c, n, t, b, w, h) if w >= h else (c, n, b, -t, h, w)
    def convex(s, f):
        n = f.normal; L = list(f.loops); return all((l.link_loop_next.vert.co-l.vert.co).cross(l.link_loop_next.link_loop_next.vert.co-l.link_loop_next.vert.co).dot(n) > -1e-7 for l in L)
    def covered(s, f):
        n = f.normal; c = f.calc_center_median(); return s.bvh.ray_cast(c+n*.0015*s.u, n, .035*s.u)[0] is not None
    def busy(s, f):
        """something else is mounted on, or passes through, part of this plate"""
        n = f.normal; c = f.calc_center_median(); P = [c]+[c.lerp(v.co, k) for v in f.verts for k in (.45, .85)]
        if any(s.bvh.ray_cast(p+n*.004*s.u, n, .040*s.u)[0] is not None for p in P): return True
        V_ = [v.co for v in f.verts]                         # rays skimming the surface catch parts that pierce it
        return any((d := V_[(i+len(V_)//2) % len(V_)]-a).length > 1e-4 and s.bvh.ray_cast(a.lerp(a+d, .06)+n*.005*s.u, d.normalized(), d.length*.88)[0] is not None for i, a in enumerate(V_))
    def inset(s, f, t, d, r=None):
        """returns the ring; f becomes the inner face"""
        bone = f.material_index//B; q = bmesh.ops.inset_individual(s.bm, faces=[f], thickness=t, depth=d, use_even_offset=True, use_interpolate=True, use_relative_offset=False)['faces']
        if r:
            for g in q: s.paint(g, r, bone)
        return q
    def groove(s, f, m, raise_=.0):
        u = s.u; g, d = s.c['groove']*u, s.c['depth']*u; s.inset(f, m, 0); s.inset(f, g, -d, 'dark'); s.inset(f, g*.8, d+raise_, None if raise_ else 'dark')
    # ---- added solids
    def poly(s, pts, r, bone, smooth=True):
        f = s.bm.faces.new([s.bm.verts.new(p) for p in pts]) if not hasattr(pts[0], 'co') else s.bm.faces.new(pts); s.paint(f, r, bone); f.smooth = smooth; return f
    def loft(s, rings, r, bone, cap=True):
        V = [[s.bm.verts.new(p) for p in q] for q in rings]; k = len(V[0]); roles = r if isinstance(r, list) else [r]*(len(rings)+1)
        for i in range(len(V)-1):
            for j in range(k): s.poly([V[i][j], V[i][(j+1) % k], V[i+1][(j+1) % k], V[i+1][j]], roles[i], bone)
        if cap: s.poly(V[-1], roles[len(V)-1], bone); s.poly(V[0][::-1], roles[0], bone)
    def turn(s, c, n, prof, r, bone, sides=8, phase=0.):
        """lathe: prof = [(radius, height)...] along n"""
        n = n.normalized(); t = n.orthogonal().normalized(); b = n.cross(t); A = [math.tau*(i+phase)/sides for i in range(sides)]
        s.loft([[c+n*h+(t*math.cos(a)+b*math.sin(a))*max(q, 1e-5) for a in A] for q, h in prof], r, bone)
    def bolt(s, c, n, r, bone, role='metal'): s.turn(c-n*r*.3, n, [(r, 0), (r, r*.62), (r*.72, r*.95)], role, bone, 6)
    def box(s, c, ax, dims, r, bone, ch=.18):
        """chamfered box; ax = (x, y, z) axes with z outward"""
        x, y, z = ax; a, b, h = (q/2 for q in dims); k = min(a, b, h)*ch*2
        def ring(i, w): return [c+x*px+y*py+z*w for px, py in ((-a+i, -b), (a-i, -b), (a, -b+i), (a, b-i), (a-i, b), (-a+i, b), (-a, b-i), (-a, -b+i))]
        def shrink(q): return [c+(p-c)-(x*(k if (p-c).dot(x) > 0 else -k)+y*(k if (p-c).dot(y) > 0 else -k)) for p in q]
        k = min(k, a*.45, b*.45); lo, hi = ring(k, -h), ring(k, h-k); top = [p+z*k for p in shrink(ring(k, h-k))]; s.loft([lo, hi, top], r, bone)
    def tube(s, pts, r, role, bone, sides=8, ribs=0, step=None):
        """cable through a smooth curve; ribs alternates the radius"""
        P = [Vector(p) for p in pts]; C = []
        for i in range(len(P)-1):
            a, b, c, d = P[max(0, i-1)], P[i], P[i+1], P[min(len(P)-1, i+2)]; m = step or 5
            for j in range(m): t = j/m; C.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
        C.append(P[-1]); up = None; R = []
        for i, c in enumerate(C):
            d = (C[min(i+1, len(C)-1)]-C[max(i-1, 0)]).normalized(); up = d.orthogonal().normalized() if up is None else (up-d*up.dot(d)).normalized(); q = d.cross(up); rad = r*(1+ribs*(i % 2)); R.append([c+(up*math.cos(math.tau*j/sides)+q*math.sin(math.tau*j/sides))*rad for j in range(sides)])
        s.loft(R, role, bone)
    def piston(s, a, b, r, bone):
        a, b = Vector(a), Vector(b); d = b-a; L = d.length; n = d/L
        s.turn(a, n, [(r, 0), (r*1.15, r*.3), (r*1.15, L*.50), (r*1.3, L*.51), (r*1.3, L*.57), (r*.62, L*.58), (r*.62, L*.93)], ['dark', 'dark', 'metal', 'metal', 'dark', 'metal', 'metal', 'metal'], bone, 10)
        for c in (a, b): x = n.orthogonal().normalized(); s.turn(c-x*r*1.5, x, [(r*1.0, 0), (r*1.35, r*.3), (r*1.35, r*2.7), (r*1.0, r*3)], 'dark', bone, 10)
    # ---- placement on the real surface
    def ready(s): s.tree = BVHTree.FromBMesh(s.bm)
    def hit(s, o, d):
        d = Vector(d).normalized(); h = s.tree.ray_cast(Vector(o), d); return (h[0], h[1] if h[1].dot(d) < 0 else -h[1]) if h[0] else (None, None)
    def seam(s, rays, r, bone, role='dark', closed=False):
        """thin cord laid on a surface; reads as a panel joint on rounded shells"""
        P = [h[0]+h[1]*r*.15 for h in (s.hit(o, d) for o, d in rays) if h[0]]
        if len(P) > 2: s.tube(P+(P[:1] if closed else []), r, role, bone, 6, step=1)
    def strap(s, pts, side, w, t, role, bone):
        P = [Vector(p) for p in pts]; x = Vector(side).normalized(); R = []
        for i, c in enumerate(P):
            d = (P[min(i+1, len(P)-1)]-P[max(i-1, 0)]).normalized(); n = x.cross(d).normalized(); R.append([c+x*a*w/2+n*b*t/2 for a, b in ((-1, -.4), (-.8, -1), (.8, -1), (1, -.4), (1, .4), (.8, 1), (-.8, 1), (-1, .4))])
        s.loft(R, role, bone)
    def exhaust(s, c, n, r, h, bone, fins=0):
        c, n = Vector(c), Vector(n).normalized(); s.turn(c, n, [(r*.86, 0), (r*.86, h*.55), (r*1.08, h*.62), (r*1.08, h), (r*.84, h), (r*.78, h*.45), (r*.70, h*.40)], ['dark', 'metal', 'metal', 'metal', 'dark', 'dark', 'glow', 'glow'], bone, 16)
        if fins: s.fins(c+n*h*.3, n, r*.8, r*1.25, h*.36, fins, bone)
    def fins(s, c, n, r0, r1, h, k, bone, role='dark', t=.10):
        n = Vector(n).normalized(); x = n.orthogonal().normalized()
        for i in range(k): d = Matrix.Rotation(math.tau*i/k, 3, n) @ x; s.box(Vector(c)+d*(r0+r1)/2, (d, n.cross(d), n), (r1-r0, r1*t, h), role, bone)
    def cone(s, c, n, r, h, role, bone, sides=6): s.turn(Vector(c), Vector(n), [(r, 0), (r*.62, h*.55), (r*.08, h)], role, bone, sides)
    # ---- surface features
    def slats(s, f, n_=None):
        u = s.u; bone = f.material_index//B; c, n, t, b, w, h = s.frame(f); s.inset(f, min(h*.10, .012*u), 0); s.inset(f, .002*u, -s.c['depth']*u*2.2, 'dark'); s.paint(f, 'dark', bone); w *= .74; h *= .66; k = n_ or max(3, min(7, int(w/(.018*u)))); c = c-n*s.c['depth']*u*1.1
        tilt = (t*.82+n*.57).normalized(); z = tilt.cross(b)*-1
        if z.dot(n) < 0: z = -z
        for i in range(k): s.box(c+t*(w*((i+.5)/k-.5)), (tilt if z.dot(n) > 0 else -tilt, b, z), (w/k*.72, h, .006*u), 'metal', bone, .12)
    def ports(s, f):
        bone = f.material_index//B; c, n, t, b, w, h = s.frame(f); r = min(h*.24, .030*s.u)
        for i in (-1, 1) if w > h*1.7 else (0,): q = c+t*i*w*.24; s.turn(q-n*r*.1, n, [(r, 0), (r, r*.22), (r*.86, r*.30), (r*.66, r*.30), (r*.60, r*.14), (r*.30, r*.14), (r*.24, r*.26)], ['metal', 'metal', 'metal', 'dark', 'dark', 'metal', 'metal', 'metal'], bone, 14)
    def corners(s, f, r):
        c = f.calc_center_median(); n = f.normal.copy(); bone = f.material_index//B; P = [v.co.copy() for v in f.verts]; out = []
        # keep the outermost corners only, so chamfered plates get four bolts rather than eight
        for p in sorted(P, key=lambda q: -(q-c).length):
            if len(out) < 4 and all((p-o).length > r*7 for o in out): out.append(p)
        for p in out: d = c-p; s.bolt(p+d.normalized()*r*2.6, n, r, bone)
    def panels(s):
        c, u = s.c, s.u; F = [f for f in s.bm.faces if len(f.verts) >= 4 and f.calc_area() > c['area']*u*u and f not in s.fixed]; skip = c.get('plain', ()); todo = []
        for f in F:
            m = s.slots[f.material_index % B].lower()
            if any(w in m for w in ('glow', 'energy', 'lens', 'accent') + tuple(skip)) or f[s.curved] or not s.convex(f) or s.covered(f): continue
            if s.c.get('is_glow') and s.c['is_glow'](s, f): continue
            todo.append(f)
        # long plates become two or three separate ones
        for f in list(todo):
            C, n, t, b, w, h = s.frame(f)
            if w > .20*u and w > h*1.9 and h > .05*u and len(f.verts) <= 10 and s.rnd(f, 'split') < .8:
                k = s.rnd(f, 'where'); cuts = (-.17, .17) if w > h*3.4 else ((.12,) if k < .5 else (0,)); live = {f}
                if abs(t.z) > .7 and t.z < 0: cuts = tuple(-q for q in cuts)
                for q in cuts:
                    r = bmesh.ops.bisect_plane(s.bm, geom=list({g for x in live for g in [x, *x.edges, *x.verts]}), plane_co=C+t*w*q, plane_no=t, dist=1e-5); live |= {g for g in r['geom'] if isinstance(g, bmesh.types.BMFace)}
                    live = {g for g in live if g.is_valid and g.normal.dot(n) > .999}
                todo += [g for g in live if g not in todo]
        for f in dict.fromkeys(todo):
            if not f.is_valid: continue
            C, n, t, b, w, h = s.frame(f); k = s.rnd(f)
            if h < c['wmin']*u or f.calc_area() < c['area']*u*u*.6: continue
            P = [(v.co-C).length for v in f.verts]
            if len(P) >= 8 and max(P)/min(P) < 1.08:      # end cap of a joint or barrel
                r = max(P); s.inset(f, r*.16, 0); s.inset(f, r*.05, -r*.07, 'dark'); s.inset(f, r*.05, r*.07); s.inset(f, r*.24, 0); s.inset(f, r*.04, -r*.09, 'dark'); s.bolt(f.calc_center_median(), n, r*.2, f.material_index//B); continue
            m = min(h*.16, c['margin']*u); big = h > .085*u; hard = c.get('hard', True); busy = big and s.busy(f); big = big and not busy
            s.groove(f, m, c['raise']*u if k < .72 else 0); h2 = h-2*m
            if not hard:
                if big and k < .5: s.inset(f, min(h2*.14, .014*u), 0); s.inset(f, .002*u, c['raise']*u*1.3)
                continue
            if big and k < .22 and w < h*3.2: s.slats(f)
            elif big and k < .34: s.corners(f, .0052*u); s.ports(f)
            elif big and k < .62: s.corners(f, .0052*u); s.inset(f, min(h2*.24, .034*u), 0); s.inset(f, .0035*u, c['raise']*u*1.8)
            elif h > .05*u and k < .86 and not busy: s.corners(f, .0045*u)
        s.bm.normal_update()
    # ---- cloth, hair and skin: each separate piece becomes a denser, softened form
    def organic(s, kind, budget, voxel):
        bm = s.bm; left = set(bm.faces); isl = []
        while left:
            q = [left.pop()]; I = [q[0]]
            while q:
                for e in q.pop().edges:
                    for g in e.link_faces:
                        if g in left: left.discard(g); q.append(g); I.append(g)
            isl.append(I)
        out = bmesh.new(); area = [sum(f.calc_area() for f in I) for I in isl]; tot = sum(area)
        for n, I in enumerate(isl):
            mi = I[0].material_index; tmp = bmesh.new(); vm = {}
            for f in I: tmp.faces.new([vm.setdefault(v, None) or vm.__setitem__(v, tmp.verts.new(v.co)) or vm[v] for v in f.verts])
            me = bpy.data.meshes.new('t'); tmp.to_mesh(me); tmp.free(); o = bpy.data.objects.new('t', me); bpy.context.scene.collection.objects.link(o); dim = min(o.dimensions) if min(o.dimensions) > 0 else .02
            pts = [v.co.copy() for v in me.vertices]; lo = Vector([min(p[i] for p in pts) for i in range(3)]); hi = Vector([max(p[i] for p in pts) for i in range(3)]); dim = min(hi-lo); vx = min(voxel*s.u, dim/7); r = o.modifiers.new('r', 'REMESH'); r.mode = 'VOXEL'; r.voxel_size = max(vx, .003*s.u); r = o.modifiers.new('s', 'SMOOTH'); r.iterations = {'cloth': 6, 'skin': 7, 'hair': 4}[kind]; r.factor = .5
            dg = bpy.context.evaluated_depsgraph_get(); m2 = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); size = hi-lo; seed = Vector((n*3.7 if kind != 'cloth' else 0, 1.3, 2.1))
            nor = [v.normal.copy() for v in m2.vertices]
            for v, N in zip(m2.vertices, nor):
                p = v.co; q = Vector((abs(p.x), p.y, p.z)); amp = min(1, dim/.09)
                if kind == 'cloth':
                    z = (p.z-lo.z)/max(size.z, 1e-4); end = max(0, 1-min(z, 1-z)*3.2); a = noise.noise(Vector((q.x*5, q.y*5, q.z*3)))*1.6; f1 = noise.noise(Vector((q.x*4+a*.5, q.y*4, q.z*26+a*3))+seed); f2 = noise.noise(Vector((q.x*11, q.y*11, q.z*7))+seed); d = (.0075*(1-abs(f1)*2.4)*(.28+end)+.0035*f2)*amp*s.u
                    if size.z < .06*s.u: d *= .25
                elif kind == 'hair':
                    a = noise.noise(p*6)*.7; lock = noise.noise(Vector((p.x*34+a*3, p.y*7, p.z*6))); d = (.010*(1-abs(lock)*2.6)+.004*noise.noise(p*30))*amp*s.u
                else: d = .0012*noise.noise(p*14)*amp*s.u
                v.co = p+N*d
            o2 = bpy.data.objects.new('t2', m2); bpy.context.scene.collection.objects.link(o2); want = max(160, budget*area[n]/tot); tri = sum(len(q.vertices)-2 for q in m2.polygons)
            if tri > want: q = o2.modifiers.new('d', 'DECIMATE'); q.ratio = want/tri
            dg = bpy.context.evaluated_depsgraph_get(); m3 = bpy.data.meshes.new_from_object(o2.evaluated_get(dg)); k = len(out.faces); out.from_mesh(m3); out.faces.ensure_lookup_table()
            for f in out.faces[k:]: f.material_index = mi; f.smooth = True
            for x in (o, o2): bpy.data.objects.remove(x)
        s.bm.free(); s.bm = out; s.uv = out.loops.layers.uv.verify(); out.normal_update()
    # ---- output
    def finish(s, sharp=33):
        bm = s.bm; bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.calc_area() < 1e-10], context='FACES_ONLY')
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
        if not s.atlas:                                      # 1 UV unit = 1 metre on the dominant plane
            bm.normal_update()
            for f in bm.faces:
                n = f.normal; a = max(range(3), key=lambda i: abs(n[i])); i, j = [(1, 2), (0, 2), (0, 1)][a]
                for l in f.loops: l[s.uv].uv = (l.vert.co[i], l.vert.co[j])
        else: s.spread()
        me = bpy.data.meshes.new(s.e['mesh']); bm.to_mesh(me); bm.free()
        for m in s.slots: me.materials.append(unity_material(m))
        me.polygons.foreach_set('use_smooth', [True]*len(me.polygons)); me.set_sharp_from_angle(angle=math.radians(sharp)); mi = [p.material_index for p in me.polygons]
        o = bpy.data.objects.new(s.e['renderer'], me); bpy.context.scene.collection.objects.link(o); w = o.modifiers.new('w', 'WEIGHTED_NORMAL'); w.keep_sharp = True; w.weight = 80; t = o.modifiers.new('t', 'TRIANGULATE'); t.keep_custom_normals = True
        me2 = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); return s.write(me2, o)
    def spread(s):
        """faces painted with a single swatch get a tiny box projection inside that swatch, so a tiled detail map can show wear on them"""
        bm = s.bm; bm.normal_update(); dens, rad, cell = s.c.get('spread', (.07, .0060, None)); left = {f for f in bm.faces if max((f.loops[0][s.uv].uv-l[s.uv].uv).length for l in f.loops) < 1e-6}
        while left:
            q = [left.pop()]; I = [q[0]]
            while q:
                for e in q.pop().edges:
                    for g in e.link_faces:
                        if g in left: left.discard(g); q.append(g); I.append(g)
            P = [v.co for f in I for v in f.verts]; c = Vector([(max(p[i] for p in P)+min(p[i] for p in P))/2 for i in range(3)]); half = max(max(p[i] for p in P)-c[i] for i in range(3)); k = min(dens, rad/max(half, 1e-6))
            for f in I:
                n = f.normal; a = max(range(3), key=lambda i: abs(n[i])); i, j = [(1, 2), (0, 2), (0, 1)][a]
                for l in f.loops:
                    u = l[s.uv].uv.copy(); w = Vector((u.x+(l.vert.co[i]-c[i])*k, u.y+(l.vert.co[j]-c[j])*k))
                    if cell: m = .006; x0, y0 = math.floor(u.x/cell[0])*cell[0], math.floor(u.y/cell[1])*cell[1]; w = Vector((min(x0+cell[0]-m, max(x0+m, w.x)), min(y0+cell[1]-m, max(y0+m, w.y))))
                    l[s.uv].uv = w
    def write(s, me, o):
        uv = me.uv_layers.active.data; N = me.corner_normals; seen = {}; P, NN, U, BB = [], [], [], []; subs = [[] for _ in s.slots]
        for p in me.polygons:
            slot, bone = p.material_index % B, p.material_index//B; t = []
            for li in p.loop_indices:
                v = me.vertices[me.loops[li].vertex_index].co; n = N[li].vector; q = uv[li].uv; k = (round(v.x, 5), round(v.y, 5), round(v.z, 5), round(n.x, 2), round(n.y, 2), round(n.z, 2), round(q.x, 6), round(q.y, 6), bone)
                if k not in seen: seen[k] = len(P); P.append((v.x, v.z, v.y)); NN.append((n.x, n.z, n.y)); U.append((q.x, q.y)); BB.append(bone)
                t.append(seen[k])
            if len(set(t)) == 3: subs[slot] += (t[0], t[2], t[1])   # back to Unity's winding
        os.makedirs(OUT, exist_ok=True); fn = s.e['file']
        with open(f'{OUT}/{fn}', 'wb') as h:
            n = len(P); h.write(struct.pack('<i', n)); [h.write(struct.pack('<3f', *x)) for x in P]; [h.write(struct.pack('<3f', *x)) for x in NN]; [h.write(struct.pack('<2f', *x)) for x in U]; h.write(struct.pack(f'<{n}i', *BB)); h.write(struct.pack('<i', len(subs)))
            for x in subs: h.write(struct.pack('<i', len(x))); h.write(struct.pack(f'<{len(x)}i', *x))
        # preview object: plain slots, evaluated normals
        for p in me.polygons: p.material_index %= B
        o.modifiers.clear(); o.data = me; tris = sum(len(x) for x in subs)//3
        return o, dict(character=s.e['character'], file=fn, renderer=s.e['renderer'], mesh=s.e['mesh'], path=s.e['path'], triangles=tris, vertices=len(P), added=s.slots[len(s.e['materials']):])
