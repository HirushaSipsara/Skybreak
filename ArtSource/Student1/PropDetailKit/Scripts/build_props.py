"""Skybreak prop detail kit: crystal pedestal, wall lantern, guardian statue, wall crystal panel, holding gate, final shrine, floor circles.
blender --background --factory-startup --python build_props.py [-- NAME ...]
All sizes are world metres. Blender Z up; the front of every prop faces -Y (Unity +Z). Reuses the Build class of the Vault detail kit."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); _src = open(os.path.join(HERE, '../../VaultDetailKit/Scripts/build_kit.py'), encoding='utf-8').read().split('# ---------------------------------------------------------------- built props')[0]
exec(compile(_src, 'build_kit.py', 'exec')); ROOT = os.path.join(HERE, '..')
COL.update({'PropStone': (.50, .50, .46), 'PropStoneDark': (.12, .14, .15), 'PropBronze': (.62, .36, .15), 'PropIron': (.10, .11, .12), 'PropCrystal': (.10, .75, .9), 'PropGlow': (.1, .8, 1), 'PropLampGlass': (1, .62, .22), 'PropShrineCrystal': (.1, .6, .8)})
TILE.update({'PropStone': 1.1, 'PropStoneDark': 1.1, 'PropBronze': .55, 'PropIron': .55, 'PropCrystal': 1., 'PropGlow': 1., 'PropLampGlass': 1., 'PropShrineCrystal': 1.})
S, D, Z, I, C, G, L = 'PropStone', 'PropStoneDark', 'PropBronze', 'PropIron', 'PropCrystal', 'PropGlow', 'PropLampGlass'
pi, tau, sin, cos, rad = math.pi, math.tau, math.sin, math.cos, math.radians
T = lambda *p: Matrix.Translation(p)
def R(ax, deg): return Matrix.Rotation(rad(deg), 4, ax)
Id = Matrix()

class Prop(Build):
    def rivet(s, c, d, r, m=Z, M=Id):
        """domed rivet at c pointing along d"""
        if s.lod: return
        s.lathe([(r, -r*.2), (r, r*.25), (r*.72, r*.62), (r*.3, r*.78)], m, 8, M @ Matrix.Translation(c) @ Vector(d).to_track_quat('Z', 'Y').to_matrix().to_4x4())
    def bar(s, a, b, w, d, m, bevel=.01, taper=1., M=Id, roll=0, up=(0, 0, 1)):
        """block between two points; w across, d along the 'up' reference"""
        a, b = Vector(a), Vector(b); z = (b-a); n = z.length; z.normalize(); u = Vector(up); x = u.cross(z)
        if x.length < 1e-4: x = Vector((1, 0, 0)).cross(z)
        x.normalize(); y = z.cross(x); F = Matrix((x, y, z)).transposed().to_4x4(); s.block((0, 0, 0), (w, d, n), m, bevel, taper=taper, grain=2, M=M @ Matrix.Translation((a+b)/2) @ F @ R('Z', roll)); return M @ Matrix.Translation(a) @ F
    def tube(s, pts, r, m, sides=8, M=Id, closed=False):
        P = [Vector(p) for p in pts]; b = bmesh.new(); rows = []; up = None; sides = sides if not s.lod else max(4, sides//2); r = r if callable(r) else (lambda t, q=r: q)
        for i, p in enumerate(P):
            d = (P[(i+1) % len(P)] if closed or i < len(P)-1 else p)-(P[i-1] if closed or i else p); d.normalize(); up = d.orthogonal().normalized() if up is None else (up-d*up.dot(d)).normalized(); q = d.cross(up); k = r(i/max(1, len(P)-1)); rows.append([b.verts.new(p+(up*cos(tau*j/sides)+q*sin(tau*j/sides))*k) for j in range(sides)])
        pairs = list(zip(rows, rows[1:]))+([(rows[-1], rows[0])] if closed else [])
        for a, c in pairs:
            for j in range(sides): b.faces.new((a[j], a[(j+1) % sides], c[(j+1) % sides], c[j]))
        if not closed: b.faces.new(rows[0][::-1]); b.faces.new(rows[-1])
        s.take(b, m, M)
    def prism(s, pts, t, m, bevel=.01, M=Id, smooth=False):
        """outline in the XZ plane, extruded from y=0 to y=-t"""
        b = bmesh.new(); area = sum(p[0]*q[1]-q[0]*p[1] for p, q in zip(pts, pts[1:]+pts[:1])); pts = pts if area > 0 else pts[::-1]
        f = [b.verts.new((x, -t, z)) for x, z in pts]; k = [b.verts.new((x, 0, z)) for x, z in pts]; n = len(pts); b.faces.new(f); b.faces.new(k[::-1])
        for i in range(n): j = (i+1) % n; b.faces.new((f[j], f[i], k[i], k[j]))
        b.normal_update()
        if not s.lod and bevel > 0: bmesh.ops.bevel(b, geom=b.edges[:], offset=bevel, segments=1, affect='EDGES', profile=.5, clamp_overlap=True)
        s.take(b, m, M, smooth=smooth)
    def gem(s, c, h, r, m=C, sides=6, M=Id, low=.30, high=.62, both=True, wob=.10, flat=1.):
        """faceted crystal: girdle with two shoulders; u picks a facet column, v runs from root to tip"""
        q = s.r; ph = q.random()*6; b = bmesh.new(); J = [q.uniform(1-wob, 1+wob) for _ in range(sides)]
        def ring(k, z, tw=0): return [b.verts.new((cos(ph+tau*(i+tw)/sides)*r*k*J[i], sin(ph+tau*(i+tw)/sides)*r*k*J[i]*flat, z*h+(q.uniform(-.02, .02)*h if wob else 0))) for i in range(sides)]
        rings = [ring(.55 if both else .80, .10 if both else 0), ring(1, low), ring(.94, high), ring(.52, .84)]; top = b.verts.new((q.uniform(-.1, .1)*r*wob*8, q.uniform(-.1, .1)*r*wob*8, h)); F = []
        for a, e in zip(rings, rings[1:]):
            for i in range(sides):
                j = (i+1) % sides; F += [b.faces.new((a[i], a[j], e[j])), b.faces.new((a[i], e[j], e[i]))] if i % 2 else [b.faces.new((a[i], a[j], e[i])), b.faces.new((a[j], e[j], e[i]))]
        for i in range(sides): b.faces.new((rings[-1][i], rings[-1][(i+1) % sides], top))
        if both:
            bot = b.verts.new((0, 0, 0))
            for i in range(sides): b.faces.new((rings[0][(i+1) % sides], rings[0][i], bot))
        else: b.faces.new(rings[0][::-1])
        b.normal_update(); W = M @ Matrix.Translation(c); k = s.slot(m)
        for f in b.faces:
            nf = s.bm.faces.new([s.bm.verts.new(W @ v.co) for v in f.verts]); nf.material_index = k; nf.smooth = False; u = (q.randrange(8)+.5)/8
            cx = f.calc_center_median(); t = Vector((-f.normal.y, f.normal.x, 0)); t = t.normalized() if t.length > 1e-4 else Vector((1, 0, 0))
            for l, v in zip(nf.loops, f.verts): l[s.uv].uv = (u+max(-.055, min(.055, (v.co-cx).dot(t)/r*.05)), min(.99, max(.01, v.co.z/h)))
        b.free()
    def strip(s, a, b, w, m=G, t=.006, M=Id, up=(0, -1, 0)): s.bar(a, b, w, t, m, 0, M=M, up=up)
    def pane(s, w, h, M, m=L):
        """flat rectangle in XZ facing -Y with 0-1 UVs"""
        k = s.slot(m); P = [(-w/2, 0, -h/2), (w/2, 0, -h/2), (w/2, 0, h/2), (-w/2, 0, h/2)]; f = s.bm.faces.new([s.bm.verts.new(M @ Vector(p)) for p in P]); f.material_index = k; f.smooth = False
        for l, q in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))): l[s.uv].uv = q
    def frame(s, w, h, t, d, m, bevel=.01, M=Id):
        """picture frame in XZ centred on the origin, front at y=-d, with mitred corners"""
        for i, (x, z, a, b) in enumerate(((0, h/2-t/2, w, 0), (0, -h/2+t/2, w, 0), (-w/2+t/2, 0, h, 90), (w/2-t/2, 0, h, 90))):
            o = w/2 if i < 2 else h/2; s.prism([(-o, -t/2), (o, -t/2), (o-t, t/2), (-o+t, t/2)] if False else [(-o+t/2, -t/2), (o-t/2, -t/2), (o-t/2, t/2), (-o+t/2, t/2)] if i < 2 else [(-o-t/2+t, -t/2), (o-t+t/2, -t/2), (o-t+t/2, t/2), (-o-t/2+t, t/2)], d, m, bevel, M @ T(x, 0, z) @ R('Y', b))
        for x in (-1, 1):
            for z in (-1, 1): s.block((x*(w/2-t/2), -d/2-.004, z*(h/2-t/2)), (t*1.12, d+.012, t*1.12), m, bevel, M=M)
    def diamond(s, w, h, t, m, bevel=.008, M=Id): s.prism([(-w/2, 0), (0, -h/2), (w/2, 0), (0, h/2)], t, m, bevel, M)
    def dentils(s, half, z, y, n, size, m, M=Id):
        for q in range(4):
            for i in range(n): s.block((-half+(i+.5)*2*half/n, -y, z), size, m, .006, M=M @ R('Z', 90*q))
def harden_all(o): harden(o); return o
PROPS = {}
def prop(lods=2, seed=1):
    def w(f): PROPS[f.__name__] = (f, lods, seed); return f
    return w

# ================================================================ crystal pedestal: 1.21 wide, crystal tip at 3.33
@prop()
def CrystalPedestal(b):
    b.block((0, 0, .055), (1.16, 1.16, .11), S, .022); b.block((0, 0, .145), (1.07, 1.07, .07), D, .012); b.block((0, 0, .215), (1.02, 1.02, .08), S, .025)
    b.block((0, 0, .66), (.80, .80, .84), S, .0)
    for q in range(4):
        M = R('Z', 90*q)
        b.block((.42, -.42, .66), (.15, .15, .84), S, .018, M=M)                                          # corner piers with capitals and flutes
        for z, w in ((.285, .19), (1.035, .19)): b.block((.42, -.42, z), (w, w, .075), S, .014, M=M)
        for z in (.35, .965): b.block((.42, -.42, z), (.168, .168, .022), Z, .005, M=M)
        if not b.lod:
            for k in (-.034, 0, .034): b.block((.42+k, -.4955, .66), (.013, .008, .46), D, 0, M=M); b.block((.4955, -.42+k, .66), (.008, .013, .46), D, 0, M=M)
        P = M @ T(0, -.40, .66); b.block((0, .004, 0), (.66, .02, .74), D, .0, M=P); b.frame(.68, .74, .06, .045, S, .010, P); b.frame(.555, .615, .018, .030, Z, .004, P)
        b.diamond(.34, .47, .040, S, .012, P); b.diamond(.255, .355, .050, Z, .006, P); b.diamond(.195, .275, .046, D, .0, P); b.gem((0, -.012, -.115), .23, .066, C, 6, P, low=.45, high=.55, wob=0, flat=.55)
        for x in (-1, 1):
            for z in (-1, 1):
                b.strip((x*.205, -.024, z*.225), (x*.10, -.024, z*.225), .014, M=P); b.strip((x*.205, -.024, z*.225), (x*.205, -.024, z*.10), .014, M=P); b.rivet((x*.31, -.049, z*.34), (0, -1, 0), .013, Z, P)
                if not b.lod: b.diamond(.045, .06, .032, Z, .004, P @ T(x*.155, 0, z*.17))
    for z, w, h, m, e in ((1.105, .98, .06, S, .02), (1.155, 1.06, .05, D, .006), (1.215, 1.20, .075, S, .022), (1.268, 1.13, .035, Z, .008), (1.315, 1.06, .065, S, .02)): b.block((0, 0, z), (w, w, h), m, e)
    b.dentils(.49, 1.155, .555, 9, (.062, .05, .044), S)
    if not b.lod:
        for q in range(4):
            for x in (-.42, 0, .42): b.rivet((x, -.565, 1.268), (0, -1, 0), .013, I, R('Z', 90*q))
    # octagonal stepped crown
    f = pi/8; b.lathe([(.53, 1.345), (.53, 1.40), (.505, 1.425), (.455, 1.43), (.455, 1.475), (.43, 1.50), (.385, 1.505), (.385, 1.56), (.36, 1.585), (.30, 1.59)], S, 8, phase=f, rad=None)
    b.lathe([(.462, 1.434), (.474, 1.44), (.474, 1.466), (.462, 1.472)], Z, 8, phase=f); b.lathe([(.392, 1.512), (.402, 1.518), (.402, 1.546), (.392, 1.552)], Z, 8, phase=f)
    for i in range(8):
        a = tau*i/8; M = R('Z', math.degrees(a)); b.strip((-.085, -.4945, 1.386), (.085, -.4945, 1.386), .016, M=M); b.rivet((0, -.4425, 1.453), (0, -1, 0), .012, I, M)
    # bronze cradle with curved claws
    b.lathe([(.295, 1.585), (.31, 1.60), (.31, 1.655), (.285, 1.675), (.262, 1.68), (.262, 1.70), (.285, 1.715), (.285, 1.745), (.25, 1.765), (.17, 1.765), (.14, 1.72)], Z, 28)
    b.lathe([(.235, 1.765), (.235, 1.772)], G, 28)
    for i in range(6):
        a = tau*(i+.5)/6; M = R('Z', math.degrees(a)); b.tube([(0, -.265, 1.69), (0, -.315, 1.77), (0, -.305, 1.87), (0, -.262, 1.95), (0, -.215, 1.985)], lambda t: .026*(1-.72*t), Z, 8, M); b.rivet((0, -.306, 1.628), (0, -1, 0), .018, I, M)
    b.gem((0, 0, 1.70), 1.64, .205, C, 7, low=.26, high=.60, wob=.08)
    for i, (a, h, r, t) in enumerate(((20, .62, .062, 17), (95, .44, .050, 25), (150, .70, .064, 14), (215, .40, .046, 27), (268, .56, .058, 19), (325, .36, .044, 30))): b.gem((0, 0, 0), h, r, C, 6, R('Z', a) @ T(0, -.10, 1.74) @ R('X', t), both=False, low=.3, high=.62)

# ================================================================ wall lantern: wall plane y=0, lamp centre 0.51 out
@prop()
def WallLantern(b):
    b.prism([(-.14, -.25), (-.10, -.29), (.10, -.29), (.14, -.25), (.14, .19), (.09, .25), (0, .285), (-.09, .25), (-.14, .19)], .035, I, .010); b.prism([(-.095, -.21), (-.07, -.24), (.07, -.24), (.095, -.21), (.095, .16), (.06, .20), (0, .225), (-.06, .20), (-.095, .16)], .058, I, .008)
    for x, z in ((-.115, -.23), (.115, -.23), (-.115, .15), (.115, .15), (0, .245)): b.rivet((x, -.036, z), (0, -1, 0), .015)
    b.lathe([(.062, 0), (.062, .012), (.05, .022), (.05, .03), (.034, .042), (.02, .044)], Z, 16, T(0, -.055, -.12) @ R('X', 90))
    b.diamond(.075, .11, .078, Z, .008, T(0, 0, -.005))
    b.bar((0, -.04, .16), (0, -.60, .16), .046, .058, I, .010); b.bar((0, -.04, .192), (0, -.60, .192), .022, .010, Z, .003)       # arm, brass cap, collars, scroll brace
    for y in (.10, .30, .56): b.block((0, -y, .16), (.066, .030, .078), Z, .007)
    b.lathe([(.020, 0), (.030, .012), (.034, .034), (.022, .055), (.008, .080)], Z, 10, T(0, -.60, .16) @ R('X', 90))
    n = 22 if not b.lod else 9; b.tube([(0, -.05-.36*(i/(n-1)), -.16+.29*sin(i/(n-1)*pi/2)) for i in range(n)], .016, I, 8)
    b.tube([(0, -.335-.052*cos(a)*(1-a/9.5), .062+.052*sin(a)*(1-a/9.5)) for a in [i*7.6/(n-1) for i in range(n)]], .010, Z, 6); b.tube([(0, -.115-.045*cos(a+2.4)*(1-a/9.5), -.045+.045*sin(a+2.4)*(1-a/9.5)) for a in [i*7.2/(n-1) for i in range(n)]], .009, Z, 6)
    O = T(0, -.51, 0)
    for i in range(3): b.tube([(cos(tau*j/12)*.020, 0, .108-i*.044+sin(tau*j/12)*.031) for j in range(12)], .0068, I, 6, O @ R('Z', 90*(i % 2)), closed=True)
    b.lathe([(.012, -.055), (.028, -.045), (.028, -.020), (.012, -.010)], Z, 12, O)
    q = pi/4; s2 = math.sqrt(2)                                                                        # stepped flared roof on four sides
    b.lathe([(.045*s2, -.050), (.060*s2, -.070), (.066*s2, -.095), (.105*s2, -.118), (.112*s2, -.140), (.172*s2, -.168), (.228*s2, -.182), (.232*s2, -.200), (.205*s2, -.210)][::-1], I, 4, O, phase=q)
    b.lathe([(.196*s2, -.232), (.214*s2, -.228), (.214*s2, -.206), (.196*s2, -.202)], Z, 4, O, phase=q)
    for k in range(4):
        M = O @ R('Z', 90*k); b.bar((.232, -.232, -.196), (.050, -.050, -.066), .016, .012, Z, .003, M=M); b.lathe([(.014, 0), (.018, .010), (.010, .026), (.003, .040)], Z, 8, M @ T(.228, -.228, -.192))
        for z, r in ((-.24, .024), (-.345, .019), (-.425, .023), (-.505, .019), (-.655, .024)): b.lathe([(r*.72, -.012), (r, -.005), (r, .005), (r*.72, .012)], Z, 10, M @ T(.180, -.180, z))
        b.lathe([(.0125, -.675), (.0125, -.225)], I, 8, M @ T(.180, -.180, 0))
        b.pane(.335, .43, M @ T(0, -.168, -.447))
        for x in (-.062, .062): b.block((x, -.176, -.447), (.011, .012, .43), I, .003, M=M)
        for z in (-.34, -.555): b.block((0, -.177, z), (.335, .013, .011), I, .003, M=M)
        b.diamond(.082, .115, .020, Z, .004, M @ T(0, -.166, -.447)); b.diamond(.044, .066, .024, L, 0, M @ T(0, -.166, -.447))
        if not b.lod:
            for x in (-.11, 0, .11): b.rivet((x, -.216, -.216), (0, -1, 0), .008, I, M); b.rivet((x, -.216, -.693), (0, -1, 0), .008, Z, M)
    for z, w, h, m in ((-.675, .40, .028, Z), (-.700, .435, .040, I), (-.732, .36, .028, I), (-.752, .27, .018, Z)): b.block((0, 0, z), (w, w, h), m, .007, M=O)
    b.lathe([(.060, -.760), (.052, -.785), (.028, -.800), (.032, -.818), (.018, -.840), (.004, -.862)][::-1], Z, 12, O)

# ================================================================ wall crystal panel: 1.12 x 1.20, wall plane y=0
@prop()
def CrystalPanel(b):
    b.block((0, -.02, 0), (1.06, .06, 1.14), D, 0); b.frame(1.14, 1.22, .155, .13, S, .020); b.frame(.90, .98, .060, .185, S, .014); b.frame(.80, .88, .022, .150, Z, .005)
    if not b.lod:
        for i in range(9):                                                                              # carved dentils between the two mouldings
            for z in (-1, 1): b.block((-.36+i*.09, -.145, z*.515), (.045, .03, .030), S, .006)
            for x in (-1, 1): b.block((x*.475, -.145, -.36+i*.09), (.030, .03, .045), S, .006)
    for x in (-1, 1):
        for z in (-1, 1):
            M = T(x*.49, -.138, z*.53); b.lathe([(.058, 0), (.058, .014), (.046, .024), (.040, .024), (.034, .012), (.022, .014), (.018, .034), (.006, .040)], Z, 14, M @ R('X', 90))
    k = 24 if not b.lod else 8
    for i in range(k):                                                                                  # sunburst cut into the recess
        a = tau*(i+.5)/k; r0, r1 = .30, min(.365/max(abs(cos(a)), 1e-3), .405/max(abs(sin(a)), 1e-3)); b.bar((cos(a)*r0, -.056, sin(a)*r0), (cos(a)*r1, -.056, sin(a)*r1), .018, .018, S if i % 2 else Z, .005, taper=1.7, up=(0, -1, 0))
    b.diamond(.62, .80, .075, S, .014); b.diamond(.53, .70, .098, Z, .010); b.diamond(.45, .60, .100, D, 0)
    h, w, y = .275, .200, .10; K = b.slot(C); q = [(0, h), (w, 0), (0, -h), (-w, 0)]; inner = [(x*.52, z*.52) for x, z in q]                                     # brilliant-cut diamond: table, crown and side facets
    def tri(pts, u):
        v = [Vector((x, -d, z)) for x, z, d in pts]; n = (v[1]-v[0]).cross(v[2]-v[0]); v = v if n.y < 0 else v[::-1]; f = b.bm.faces.new([b.bm.verts.new(p) for p in v]); f.material_index = K; f.smooth = False
        for l, p in zip(f.loops, v): l[b.uv].uv = ((u+.5)/8+p.x/w*.05, .5+p.z/h*.48)
    for i in range(4):
        a, c = q[i], q[(i+1) % 4]; ia, ic = inner[i], inner[(i+1) % 4]; m = ((a[0]+c[0])/2, (a[1]+c[1])/2); im = ((ia[0]+ic[0])/2*1.12, (ia[1]+ic[1])/2*1.12)
        tri([(*a, y), (*m, y), (*ia, y+.085)], i); tri([(*m, y), (*im, y+.075), (*ia, y+.085)], i+3); tri([(*m, y), (*c, y), (*ic, y+.085)], i+5); tri([(*m, y), (*ic, y+.085), (*im, y+.075)], i+2); tri([(*ia, y+.085), (*im, y+.075), (0, 0, y+.105)], i+1); tri([(*im, y+.075), (*ic, y+.085), (0, 0, y+.105)], i+4)
    for x, z in ((0, .305), (0, -.305), (.225, 0), (-.225, 0)): b.bar((x*1.12, -.095, z*1.10), (x*.80, -.158, z*.84), .040, .020, Z, .006, taper=.45, up=(0, -1, 0)); b.rivet((x*1.16, -.099, z*1.12), (0, -1, 0), .014, I)
    for x in (-1, 1):
        for z in (-1, 1): b.gem((x*.285, -.050, z*.33-.045), .09, .026, C, 6, wob=0, low=.45, high=.55, flat=.7); b.strip((x*.352, -.052, z*.392), (x*.352, -.052, z*.24), .010); b.strip((x*.352, -.052, z*.392), (x*.24, -.052, z*.392), .010)

# ================================================================ holding gate, 3 m opening; the moving part and the fixed part are separate meshes
@prop(1)
def GateMoving(b):
    bars = [-1.28+.32*i for i in range(9)]
    for x in bars:
        b.lathe([(.036, .60), (.036, 2.96)], I, 10, T(x, 0, 0))
        for z in (.98, 1.32, 1.98, 2.32, 2.60): b.lathe([(.037, -.028), (.052, -.016), (.052, .016), (.037, .028)], Z if z in (1.32, 2.32) else I, 12, T(x, 0, z))
        b.lathe([(.040, 0), (.052, .02), (.034, .05), (.022, .09), (.004, .15)][::-1], I, 8, T(x, 0, .17) @ R('X', 180))
    for z in (.70, 1.65, 2.90):                                                                          # riveted straps either side of the bars
        for s in (-1, 1):
            b.block((0, s*.062, z), (2.82, .030, .115), I, .008); b.block((0, s*.080, z), (2.80, .008, .030), Z, .003)
            for x in bars: b.rivet((x, s*.077, z+.037), (0, s, 0), .013); b.rivet((x, s*.077, z-.037), (0, s, 0), .013)
    for i in range(8):                                                                                   # quatrefoil links between the bars
        x = -1.12+.32*i
        for z in (1.14, 2.14): b.tube([(x+cos(a)*(.088+.030*abs(cos(2*a))), 0, z+sin(a)*(.088+.030*abs(cos(2*a)))) for a in [tau*j/24 for j in range(24)]], .0135, I, 6, closed=True); b.diamond(.050, .072, .036, Z, .005, T(x, .018, z))
    b.block((0, 0, .335), (2.82, .10, .56), I, .012)
    for s in (0, 180):
        M = R('Z', s); b.frame(2.80, .56, .075, .085, I, .010, M @ T(0, 0, .335))
        for x in (-.94, 0, .94):
            P = M @ T(x, -.052, .335); b.frame(.76, .36, .028, .020, Z, .004, P); b.block((0, -.006, 0), (.66, .02, .26), I, .02, M=P)
            for a in (-1, 1): b.bar((-.30, -.018, -.10*a), (.30, -.018, .10*a), .034, .016, I, .004, M=P, up=(0, -1, 0))
            b.diamond(.15, .19, .040, Z, .010, P); b.diamond(.085, .11, .048, I, .006, P)
            for u in (-1, 1):
                for v in (-1, 1): b.rivet((u*.345, -.021, v*.145), (0, -1, 0), .012, I, P)
        for i in range(12): b.rivet((-1.32+.24*i, -.087, .092), (0, -1, 0), .017, Z, M); b.rivet((-1.32+.24*i, -.087, .578), (0, -1, 0), .017, Z, M)
        P = M @ T(0, -.095, 1.65); b.lathe([(.21, 0), (.21, .022), (.185, .036), (.165, .036), (.155, .022), (.135, .022), (.125, .040), (.05, .046)], I, 28, P @ R('X', 90)); b.lathe([(.180, .034), (.180, .042), (.168, .042), (.168, .034)], Z, 28, P @ R('X', 90))    # lock medallion
        b.diamond(.13, .18, .062, Z, .010, P); b.gem((0, -.052, -.055), .11, .032, C, 6, P, wob=0, low=.45, high=.55, flat=.6)
        for i in range(8): a = tau*i/8; b.rivet((cos(a)*.197, -.027, sin(a)*.197), (0, -1, 0), .011, Z, P)
@prop(1)
def GateFixed(b):
    for s in (-1, 1):
        for d in (-1, 1): b.block((s*1.46, d*.125, 1.50), (.085, .05, 3.00), I, .008); b.block((s*1.46, d*.155, 1.50), (.040, .012, 2.96), Z, .003)
        b.block((s*1.485, 0, 1.50), (.035, .22, 3.00), I, .004); b.block((s*1.46, 0, .10), (.13, .37, .20), I, .016); b.block((s*1.46, 0, .225), (.11, .34, .045), Z, .008)
        for i in range(9):
            for d in (-1, 1): b.rivet((s*1.46, d*.150, .42+i*.30), (0, d, 0), .017, I)
        for z in (.95, 1.95): b.block((s*1.46, 0, z), (.10, .345, .07), I, .010); b.block((s*1.46, 0, z), (.105, .352, .022), Z, .004)
    b.block((0, 0, 3.03), (3.00, .40, .20), I, .014)
    for d in (0, 180):
        M = R('Z', d); b.block((0, -.205, 3.105), (2.96, .03, .032), Z, .006, M=M); b.block((0, -.205, 2.952), (2.96, .03, .028), Z, .006, M=M)
        for i in range(7): b.block((-1.26+.42*i, -.206, 3.03), (.05, .022, .125), I, .006, M=M); b.rivet((-1.26+.42*i, -.218, 3.03), (0, -1, 0), .014, Z, M)
        for x, r, n in ((-.21, .068, 12), (.21, .068, 12), (-.63, .058, 10), (.63, .058, 10)):              # small gear train
            P = M @ T(x, -.200, 3.03) @ R('X', 90); b.lathe([(r*.80, 0), (r*.80, .028), (r*.66, .034), (r*.52, .022), (r*.30, .022), (r*.26, .046), (r*.10, .050)], Z, 20, P)
            for k in range(n): b.block((r*.88, 0, .014), (r*.26, r*.24, .026), Z, .003, M=P @ R('Z', 360*k/n))

# ================================================================ guardian statue, 4.06 m
@prop(2, 5)
def GuardianStatue(b):
    for z, w, d, h, m in ((.07, 1.86, 1.56, .14, S), (.165, 1.74, 1.44, .05, D), (.27, 1.70, 1.40, .16, S), (.375, 1.60, 1.30, .05, Z), (.46, 1.56, 1.26, .12, S)): b.block((0, 0, z), (w, d, h), m, .022 if m == S else .008)
    b.frame(1.02, .150, .022, .020, Z, .005, T(0, -.70, .27)); b.block((0, -.705, .27), (.96, .016, .10), D, 0)
    if not b.lod:
        for i in range(17):                                                                              # carved letters on the name plate
            x = -.44+i*.055; k = b.r.randrange(4); b.block((x, -.715, .27), (.008, .012, .062), Z, 0)
            if k != 0: b.block((x+.011, -.715, .27+(k-2)*.022), (.022, .012, .009), Z, 0)
            if k == 3: b.block((x+.022, -.715, .27), (.008, .012, .05), Z, 0)
    for s in (-1, 1):
        for q in (0, 1): b.rivet((s*.80, -.701 if not q else .701, .27), (0, -1 if not q else 1, 0), .022)
        F = T(s*.33, .02, .52) @ R('Z', -5*s)                                                           # sabaton
        b.block((0, -.06, .035), (.36, .72, .07), D, .012, M=F); b.block((0, .16, .13), (.32, .30, .20), S, .030, M=F)
        for i in range(5): b.block((0, -.06-.082*i, .150-.018*i), (.335-.016*i, .125, .17-.024*i), S, .020, rot=(rad(11), 0, 0), M=F); b.block((0, -.115-.082*i, .150-.017*i), (.30-.016*i, .012, .018), Z, .003, rot=(rad(11), 0, 0), M=F)
        b.block((0, -.415, .062), (.24, .085, .095), Z, .022, taper=.75, M=F)
        G_ = T(s*.33, .06, 0); b.block((0, 0, 1.06), (.30, .33, .64), S, .035, taper=1.12, M=G_)            # greave: ridge, side fins, fluting
        b.prism([(-.115, -.30), (.115, -.30), (.150, .22), (0, .36), (-.150, .22)], .055, S, .014, G_ @ T(0, -.150, 1.05)); b.block((0, -.212, 1.04), (.030, .030, .50), Z, .008, rot=(0, 0, rad(45)), M=G_)
        for x in (-1, 1):
            b.block((x*.075, -.207, 1.00), (.018, .012, .34), D, 0, M=G_)
            for i in range(3): b.block((x*.168, .02, .90+i*.15), (.030, .25-.02*i, .11), S, .012, rot=(0, rad(8*x), 0), M=G_); b.rivet((x*.186, -.06, .90+i*.15), (x, 0, 0), .014, Z, G_)
        for z, w in ((.735, .385), (.79, .355)): b.block((0, 0, z), (w, w+.02, .05), S if w > .37 else Z, .012, M=G_)
        K = G_ @ T(0, -.10, 1.43); b.block((0, .10, 0), (.31, .30, .16), D, .02, M=K); b.prism([(-.17, 0), (-.09, -.15), (.09, -.15), (.17, 0), (.09, .15), (-.09, .15)], .13, S, .022, K); b.diamond(.17, .21, .155, Z, .012, K); b.diamond(.095, .12, .175, S, .010, K)
        for x in (-1, 1): b.prism([(0, -.06), (x*.13, -.11), (x*.16, .02), (x*.10, .13), (0, .07)], .04, S, .012, K @ T(x*.135, .04, 0) @ R('Z', 52*x)); b.rivet((x*.172, .10, 0), (x, 0, 0), .032, Z, K)
        b.block((0, .02, 1.76), (.36, .38, .56), S, .035, taper=1.1, M=G_)                                 # thigh plates
        for i in range(3): b.block((0, -.172-.010*i, 1.60+.13*i), (.335+.015*i, .055, .165), S, .016, rot=(rad(-8), 0, 0), M=G_)
        for x in (-1, 1): b.rivet((x*.125, -.212, 1.64), (0, -1, 0), .016, Z, G_)
        # side skirt of overlapping lames
        H = T(s*.44, .02, 2.20) @ R('Y', -17*s)
        for i in range(4): b.block((s*(.030-.004*i), 0, -.085-.115*i), (.055, .50-.035*i, .150), S, .016, M=H); b.block((s*(.060-.004*i), 0, -.147-.115*i), (.010, .47-.035*i, .016), Z, .003, M=H)
        for i in range(4):
            for y in (-1, 1): b.rivet((s*(.060-.004*i), y*(.20-.016*i), -.055-.115*i), (s, 0, 0), .015, Z, H)
        for y in (-1, 1):                                                                                 # front and back hip plates
            P = T(s*.255, y*.27, 2.19) @ (R('Z', 180) if y > 0 else Id) @ R('X', 9 if y < 0 else 9); b.prism([(-.165, 0), (.165, 0), (.180, -.30), (.02, -.47), (-.165, -.33)], .050, S, .014, P); b.prism([(-.115, -.055), (.115, -.055), (.128, -.275), (.018, -.385), (-.115, -.30)], .062, D, .0, P); b.diamond(.135, .18, .080, Z, .010, P @ T(0, 0, -.19)); b.diamond(.075, .105, .092, S, .008, P @ T(0, 0, -.19))
            for x in (-.135, .135): b.rivet((x, -.052, -.03), (0, -1, 0), .015, Z, P)
    b.block((0, .02, 2.10), (.62, .46, .30), D, .02)
    b.prism([(-.115, 0), (.115, 0), (.135, -.62), (0, -.76), (-.135, -.62)], .040, S, .010, T(0, -.300, 2.20) @ R('X', 5)); b.prism([(-.085, -.05), (.085, -.05), (.100, -.59), (0, -.695), (-.100, -.59)], .048, D, 0, T(0, -.300, 2.20) @ R('X', 5))          # tabard
    for i, z in enumerate((-.16, -.34, -.52)): b.diamond(.11, .13, .062, Z, .008, T(0, -.300, 2.20) @ R('X', 5) @ T(0, 0, z))
    b.block((0, 0, 2.285), (.86, .62, .13), S, .022); b.block((0, 0, 2.285), (.875, .635, .035), Z, .008); b.lathe([(.125, 0), (.125, .03), (.10, .045), (.085, .03), (.05, .03)], Z, 20, T(0, -.31, 2.285) @ R('X', 90)); b.diamond(.10, .12, .055, S, .010, T(0, -.31, 2.285))
    for i in range(4): b.block((0, .01, 2.40+.085*i), (.70+.035*i, .47+.02*i, .115), S, .020); b.block((0, -.236-.012*i, 2.365+.085*i), (.60+.035*i, .020, .014), Z, .003)     # segmented waist
    b.block((0, .02, 2.98), (.92, .54, .54), S, .055, taper=1.06)                                        # chest
    for s in (-1, 1):
        P = T(s*.235, -.262, 3.00) @ R('Z', -9*s) @ R('X', -6); b.prism([(-.205, -.20), (.10*s if s > 0 else -.205, -.24), (.205, -.16), (.205, .17), (.12, .225), (-.12, .225), (-.205, .17)] if False else [(-.20, -.17), (0, -.235), (.20, -.17), (.205, .16), (.11, .22), (-.11, .22), (-.205, .16)], .065, S, .018, P); b.prism([(-.14, -.115), (0, -.165), (.14, -.115), (.145, .11), (-.145, .11)], .075, S, .010, P)
        b.strip((-.10*s, -.079, .06), (.10*s, -.079, .06), .014, M=P); b.strip((.10*s, -.079, .06), (.10*s, -.079, -.07), .014, M=P); b.strip((-.10*s, -.079, .06), (-.04*s, -.079, -.05), .014, M=P)
        for z in (-.13, .15): b.rivet((s*.165, -.067, z), (0, -1, 0), .017, Z, P)
        for i in range(4): b.block((s*.475, .03, 2.80+.085*i), (.035, .30, .050), D if i % 2 else S, .008)
    b.diamond(.15, .24, .10, Z, .014, T(0, -.262, 3.03)); b.gem((0, -.355, 2.96), .14, .038, C, 6, wob=0, low=.45, high=.55, flat=.6)
    b.block((0, .305, 2.98), (.62, .07, .50), S, .020); b.lathe([(.33, 3.225), (.34, 3.25), (.31, 3.31), (.245, 3.37), (.235, 3.40), (.20, 3.41)], S, 20, rad=lambda a, z: 1 if abs(sin(a)) > .7 else 1.04); b.lathe([(.322, 3.283), (.334, 3.290), (.330, 3.306), (.312, 3.312)], Z, 20)
    for s in (-1, 1):                                                                                     # four-lame shoulders
        P = T(s*.64, .02, 3.20) @ R('Y', 20*s)
        b.block((0, 0, 0), (.54, .64, .15), S, .040, taper=.86, M=P); b.block((-s*.01, 0, .095), (.36, .46, .07), S, .025, taper=.8, M=P)
        for i in range(4): b.block((s*(.085+.040*i), 0, -.105-.085*i), (.42-.055*i, .66-.045*i, .105), S, .020, taper=.95, M=P @ R('Y', 5*s*i)); b.block((s*(.085+.040*i)+s*(.212-.0275*i), 0, -.145-.085*i), (.012, .60-.045*i, .020), Z, .004, M=P @ R('Y', 5*s*i))
        for y in (-1, 1):
            b.block((0, y*.326, -.035), (.50, .012, .022), Z, .004, M=P); b.diamond(.12, .15, .020, Z, .008, P @ (Id if y < 0 else R('Z', 180)) @ T(0, -.312, .012))
            for x in (-.19, .19): b.rivet((x, y*.312, .025), (0, y, 0), .020, Z, P)
        b.block((s*.05, 0, .17), (.055, .44, .12), S, .016, taper=.7, M=P); b.gem((0, 0, 0), .20, .038, C, 6, P @ T(s*.05, 0, .20), both=False, low=.35, high=.62)
        A, E, W = Vector((s*.71, .04, 3.02)), Vector((s*.74, -.10, 2.50)), Vector((s*.30, -.53, 2.68))       # arm
        b.bar(A, E, .23, .25, D, .02); M = b.bar(A.lerp(E, .30), A.lerp(E, .92), .285, .30, S, .030, taper=1.06)
        for i in range(2): b.bar(A.lerp(E, .42+.26*i), A.lerp(E, .50+.26*i), .305, .32, Z, .008)
        b.lathe([(.10, -.17), (.145, -.15), (.155, 0), (.145, .15), (.10, .17)], S, 14, T(*E) @ R('Y', 90)); b.lathe([(.06, 0), (.085, .012), (.075, .045), (.03, .07)], Z, 12, T(*E) @ R('Y', 90*s) @ T(0, 0, .155)); b.bar(E+Vector((0, .10, -.02)), E+Vector((s*.02, .27, -.05)), .10, .13, S, .020, taper=.25)
        M = b.bar(E.lerp(W, .16), E.lerp(W, .93), .215, .225, S, .028, taper=.80); 
        for t in (.22, .52, .86): b.bar(E.lerp(W, t), E.lerp(W, t+.055), .255-.055*t, .265-.055*t, Z, .008)
        for t in (.33, .64): b.bar(E.lerp(W, t), E.lerp(W, t+.15), .250-.055*t, .260-.055*t, S, .014)
        H = T(s*.205, -.60, 2.715); b.block((0, 0, 0), (.17, .21, .105), S, .026, rot=(0, rad(-16*s), rad(16*s)), M=H)          # cupped hand and fingers
        for i in range(4):
            y = -.085+.052*i; p = [Vector((-s*.055, y, .02)), Vector((-s*.125, y*.88, .055)), Vector((-s*.150, y*.76, .125)), Vector((-s*.128, y*.66, .185))]
            for j in range(3): b.bar(p[j], p[j+1], .042-.003*j, .044-.003*j, S, .010, M=H)
        b.bar((0, -.10, .03), (-s*.07, -.165, .10), .045, .048, S, .011, M=H); b.bar((-s*.07, -.165, .10), (-s*.10, -.150, .17), .038, .040, S, .010, M=H)
    b.gem((0, -.60, 2.70), .66, .150, C, 7, low=.34, high=.58, wob=.06)
    for i in range(4): a = 45+90*i; b.tube([(0, 0, 0), (0, -.09, .02), (0, -.125, .09), (0, -.115, .17)], lambda t: .017*(1-.6*t), Z, 6, T(0, -.60, 2.72) @ R('Z', a))
    # helm
    H = T(0, -.02, 3.64); b.block((0, .02, 0), (.40, .46, .46), S, .070, taper=.80, M=H); b.block((0, .02, .235), (.30, .36, .06), S, .025, taper=.7, M=H)
    for s in (-1, 1):
        P = H @ T(s*.098, -.200, -.045) @ R('Z', 24*s); b.prism([(-.105, -.215), (.105, -.150), (.110, .080), (-.105, .080)] if s > 0 else [(-.105, -.150), (.105, -.215), (.105, .080), (-.110, .080)], .045, S, .012, P); b.prism([(-.095, .115), (.110, .115), (.100, .235), (-.075, .275)] if s > 0 else [(-.110, .115), (.095, .115), (.075, .275), (-.100, .235)], .050, S, .012, P)
        b.block((0, -.012, .097), (.205, .020, .036), G, 0, M=P); b.block((0, -.050, .078), (.215, .018, .018), Z, .004, M=P); b.block((0, -.054, .120), (.215, .022, .022), Z, .005, M=P)
        for i in range(4): b.block((s*(-.045+.036*i), -.046, -.045), (.012, .012, .085-.008*i), D, 0, M=P)
        for z in (.045, -.105): b.rivet((s*.082, -.046, z), (0, -1, 0), .010, Z, P)
        b.lathe([(.075, 0), (.075, .022), (.055, .038), (.03, .038)], Z, 14, H @ T(s*.190, .03, .03) @ R('Y', 90*s))
        for i in range(4): b.prism([(0, 0), (.055, .02), (.050+.018*i, .17+.055*i), (.018, .13+.045*i)], .026, S, .007, H @ T(s*.205, .02+.050*i, .02) @ R('Z', 90 if s > 0 else 90) @ R('X', 10*s) @ R('Y', 10+10*i))
    b.bar((0, -.275, -.205), (0, -.262, .235), .030, .035, Z, .008, M=H, up=(0, -1, 0))
    for i in range(9): a = rad(-52+15.5*i); b.block((0, .02+sin(a)*.235, .02+cos(a)*.290), (.042, .072, .145 if i % 2 else .115), S if i % 2 else Z, .010, rot=(-a, 0, 0), M=H)
    # stone cloak with folds
    n, m = (30, 26) if not b.lod else (12, 8); g = bmesh.new(); V = {}
    for side in (0, 1):
        for i in range(n+1):
            for j in range(m+1):
                u, v = i/n*2-1, j/m; z = 3.22-2.55*v; wd = .44+.30*v+.03*sin(v*7); fold = (.030+.055*v)*cos(u*pi*5.0+.7*sin(v*4))+.018*v*cos(u*pi*13+v*3); y = .375+.20*v**.55-.15*u*u*(1-.55*v)+fold*.7+.055*sin(pi*min(1, v*1.6))
                V[side, i, j] = g.verts.new((u*wd, y-(.035 if side else 0), z+(.045*abs(cos(u*pi*2.5))*v if j == m else 0)))
    for i in range(n):
        for j in range(m): g.faces.new((V[0, i, j], V[0, i, j+1], V[0, i+1, j+1], V[0, i+1, j])[::-1]); g.faces.new((V[1, i, j], V[1, i, j+1], V[1, i+1, j+1], V[1, i+1, j]))
    for i in range(n): g.faces.new((V[0, i, m], V[1, i, m], V[1, i+1, m], V[0, i+1, m])[::-1]); g.faces.new((V[0, i, 0], V[0, i+1, 0], V[1, i+1, 0], V[1, i, 0])[::-1])
    for j in range(m): g.faces.new((V[0, 0, j], V[1, 0, j], V[1, 0, j+1], V[0, 0, j+1])[::-1]); g.faces.new((V[0, n, j], V[0, n, j+1], V[1, n, j+1], V[1, n, j])[::-1])
    bmesh.ops.recalc_face_normals(g, faces=g.faces[:]); b.take(g, S)
    for s in (-1, 1): b.lathe([(.075, 0), (.075, .03), (.055, .045), (.03, .05)], Z, 16, T(s*.32, .30, 3.24) @ R('X', -70))

# ================================================================ final shrine (7.2 x 6.4 m). The hanging crystal keeps its own object
@prop(1, 8)
def FinalShrine(b):
    def slabs(z, w, d, h, n, k):                                                                          # cut-stone platform
        b.block((0, 0, z), (w-.08, d-.08, h*.96), D, 0)
        for y in (-1, 1):
            for i in range(n): b.block((-w/2+(i+.5)*w/n, y*(d/2-.20), z), (w/n-.014, .40, h), S, .020, jitter=.003)
        for x in (-1, 1):
            for i in range(k): b.block((x*(w/2-.20), -d/2+.40+(i+.5)*(d-.8)/k, z), (.40, (d-.8)/k-.014, h), S, .020, jitter=.003)
        nx, ny = n-1, k
        for i in range(nx):
            for j in range(ny): b.block((-w/2+.40+(i+.5)*(w-.8)/nx, -d/2+.40+(j+.5)*(d-.8)/ny, z-.006), ((w-.8)/nx-.012, (d-.8)/ny-.012, h), S, .014, jitter=.003)
    slabs(.16, 7.22, 3.04, .32, 11, 4); slabs(.45, 6.82, 2.63, .27, 10, 4)
    for y in (-1, 1): b.block((0, y*1.33, .335), (6.90, .03, .030), Z, .006); 
    for i in range(23): b.strip((-3.1+i*.2818-.09, -1.3205, .46), (-3.1+i*.2818+.09, -1.3205, .46), .022)
    for s in (-1, 1):
        P = T(s*2.70, 0, 0)
        for z, w, h, m, e in ((.655, 1.30, .14, S, .025), (.745, 1.20, .05, Z, .010), (.90, 1.14, .27, S, .022), (1.06, 1.20, .055, Z, .010), (1.15, 1.26, .13, S, .028), (1.245, 1.10, .07, S, .020)): b.block((0, 0, z), (w, w, h), m, e, M=P)
        for q in range(4): M = P @ R('Z', 90*q); b.frame(.80, .20, .024, .022, Z, .005, M @ T(0, -.57, .90)); b.diamond(.20, .15, .035, Z, .010, M @ T(0, -.57, .90)); b.gem((0, -.60, .865), .07, .030, C, 6, M, wob=0, low=.45, high=.55, flat=.6)
        b.block((0, 0, 3.08), (.66, .66, 3.62), S, 0, M=P)                                                 # shaft: corner colonnettes, rune panels, glowing channel
        for q in range(4):
            M = P @ R('Z', 90*q); b.lathe([(.090, 1.28), (.090, 1.36), (.066, 1.39), (.066, 4.74), (.090, 4.78), (.090, 4.88)], S, 14, M @ T(.375, -.375, 0), rad=lambda a, z: 1-.09*(cos(a*7) > .3) if 1.4 < z < 4.7 else 1)
            for z in (1.40, 2.20, 3.08, 3.96, 4.72): b.lathe([(.068, -.028), (.088, -.016), (.088, .016), (.068, .028)], Z, 14, M @ T(.375, -.375, z))
            F = M @ T(0, -.33, 0); b.frame(.56, 3.36, .070, .070, S, .012, F @ T(0, 0, 3.08)); b.frame(.415, 3.22, .024, .080, Z, .005, F @ T(0, 0, 3.08)); b.block((0, -.012, 3.08), (.38, .02, 3.18), D, 0, M=F); b.block((0, -.030, 3.08), (.085, .014, 3.08), G, 0, M=F)
            for x in (-1, 1): b.block((x*.062, -.034, 3.08), (.022, .032, 3.10), Z, .005, M=F)
            for i in range(9):
                z = 1.76+i*.33; b.block((0, -.040, z), (.165, .030, .045), Z, .008, M=F)
                for x in (-1, 1):
                    k = b.r.randrange(3); u = x*.130; b.block((u, -.026, z+.165), (.012, .012, .13), Z, 0, M=F)
                    if k: b.block((u+x*.016, -.026, z+.165+(k-1.5)*.05), (.034, .012, .012), Z, 0, M=F)
                    else: b.diamond(.045, .055, .030, Z, .004, F @ T(u, 0, z+.165))
        for z, w, h, m, e in ((4.92, 1.00, .07, S, .018), (4.975, 1.08, .045, Z, .010), (5.05, 1.18, .11, S, .026), (5.13, 1.26, .05, D, .006), (5.205, 1.34, .10, S, .026)): b.block((0, 0, z), (w, w, h), m, e, M=P)
        b.dentils(.60, 5.13, .635, 8, (.085, .04, .045), S, P)
        for q in range(4):                                                                               # acanthus leaves under the capital
            for i in range(4): b.tube([(-.36+i*.24, -.50, 4.62), (-.36+i*.24, -.545, 4.72), (-.36+i*.24, -.60, 4.80), (-.36+i*.24, -.655, 4.815), (-.36+i*.24, -.665, 4.78)], lambda t: .040*(1-.62*t), Z if i % 2 else S, 7, P @ R('Z', 90*q) @ T(0, .06, .06))
    cx, cz, r0, r1 = 0, 3.10, 2.54, 3.20                                                                  # arch: 15 voussoirs with bronze ribs, meeting the capitals
    lim = math.asin(min(1, 2.70/2.87)); N = 15; a0, a1 = rad(47), rad(133)
    def P2(a, r): return (cos(a)*r*1.18, cz+sin(a)*r*.99)
    for i in range(N):
        u, v = a0+(a1-a0)*i/N, a0+(a1-a0)*(i+1)/N; g = .006; big = i == N//2; k0, k1 = (r0-.10, r1+.16) if big else (r0, r1+(.05 if i % 2 else 0)); d = 1.30 if big else (1.16 if i % 2 else 1.10)
        b.prism([P2(u+g, k0), P2(v-g, k0), P2(v-g, k1), P2(u+g, k1)], d, S, .026, T(0, d/2, 0))
        if not big:
            m = (u+v)/2; w = .055
            for f in (0, 180): b.prism([P2(m+w, k0+.13), P2(m-w, k0+.13), P2(m-w, k1-.13), P2(m+w, k1-.13)] if f == 0 else [P2(pi-m+w, k0+.13), P2(pi-m-w, k0+.13), P2(pi-m-w, k1-.13), P2(pi-m+w, k1-.13)], .022, Z if i % 2 else D, .006, R('Z', f) @ T(0, -d/2+.002, 0)); c = P2(m if f == 0 else pi-m, (k0+k1)/2); b.diamond(.10, .14, .036, S if i % 2 else Z, .008, R('Z', f) @ T(c[0], -d/2+.002, c[1]))
        for f in (-1, 1): b.prism([P2(u+g, r0-.045), P2(v-g, r0-.045), P2(v-g, r0+.012), P2(u+g, r0+.012)], .06, Z, .008, T(0, f*.44+.03, 0)); 
        b.prism([P2(u+g*2, r0-.022), P2(v-g*2, r0-.022), P2(v-g*2, r0+.01), P2(u+g*2, r0+.01)], .10, G, 0, T(0, .05, 0))
    c = P2(pi/2, (r0+r1)/2)
    for f in (0, 180): M = R('Z', f) @ T(0, -.65, c[1]); b.diamond(.40, .58, .05, Z, .014, M); b.diamond(.30, .44, .062, D, 0, M); b.gem((0, -.055, -.16), .32, .095, C, 6, M, wob=0, low=.45, high=.55, flat=.55)
    # crystal cradles, joined to console and keystone
    b.lathe([(.60, 1.92), (.60, 1.99), (.54, 2.03), (.46, 2.03), (.46, 2.09), (.42, 2.13), (.42, 2.20), (.36, 2.25), (.24, 2.25)], S, 24); b.lathe([(.465, 2.045), (.485, 2.055), (.485, 2.08), (.465, 2.09)], Z, 24); b.lathe([(.425, 2.145), (.445, 2.155), (.445, 2.185), (.425, 2.195)], Z, 24); b.lathe([(.32, 2.250), (.32, 2.262)], G, 24)
    b.lathe([(.15, 5.27), (.30, 5.30), (.36, 5.36), (.36, 5.44), (.30, 5.50), (.24, 5.52), (.24, 5.66)], Z, 24)
    for i in range(6): M = R('Z', 60*i+30); b.tube([(0, -.36, 2.18), (0, -.46, 2.32), (0, -.44, 2.52), (0, -.33, 2.72), (0, -.24, 2.80)], lambda t: .042*(1-.7*t), Z, 8, M); b.tube([(0, -.28, 5.40), (0, -.36, 5.26), (0, -.33, 5.08), (0, -.22, 4.93)], lambda t: .036*(1-.7*t), Z, 8, M)
    # console
    b.block((0, .09, .69), (2.12, 1.40, .22), S, .030); b.block((0, .09, .815), (2.02, 1.30, .04), Z, .008); b.block((0, .09, 1.25), (1.90, 1.18, .86), S, .030); b.block((0, .09, 1.705), (2.02, 1.30, .06), Z, .010); b.block((0, .09, 1.80), (2.12, 1.40, .14), S, .032); b.block((0, .09, 1.895), (1.60, 1.24, .06), S, .018)
    for x in (-1, 1):
        for y in (-1, 1): b.block((x*.94, .09+y*.58, 1.25), (.16, .16, .84), S, .022); b.block((x*.94, .09+y*.58, 1.25), (.172, .172, .05), Z, .008)
        F = T(x*.62, -.50, 1.25); b.frame(.44, .72, .050, .045, S, .010, F); b.block((0, -.008, 0), (.36, .02, .64), D, 0, M=F)
        for i in range(5): b.block((0, -.026, -.24+i*.12), (.30, .030, .055), I, .008, rot=(rad(24), 0, 0), M=F)
        S2 = T(x*.955, .09, 1.25) @ R('Z', 90*x); b.frame(.90, .72, .050, .035, S, .010, S2); b.diamond(.36, .46, .040, Z, .012, S2); b.diamond(.25, .33, .050, S, .010, S2)
    F = T(0, -.50, 1.30); b.frame(.66, .92, .085, .115, Z, .014, F); b.frame(.50, .76, .035, .085, I, .008, F); b.block((0, -.03, 0), (.46, .04, .70), D, 0, M=F); b.diamond(.30, .50, .075, Z, .010, F); b.gem((0, -.070, -.20), .40, .095, C, 6, F, wob=0, low=.45, high=.55, flat=.5)
    for x in (-1, 1):
        for z in (-1, 1): b.rivet((x*.287, -.120, z*.417), (0, -1, 0), .026, I, F); b.strip((x*.19, -.052, z*.31), (x*.19, -.052, z*.14), .016, M=F); b.strip((x*.19, -.052, z*.31), (x*.09, -.052, z*.31), .016, M=F)
        # power conduits from the console to the pillars
        for z in (1.44, 1.92):
            pts = [(x*1.02, 0, z-.10), (x*1.20, 0, z-.10), (x*1.38, 0, z-.04), (x*1.60, 0, z), (x*1.82, 0, z+.04), (x*2.02, 0, z+.10), (x*2.26, 0, z+.10)]; b.tube(pts, .062, Z, 12); b.tube([(p[0], -.066, p[2]) for p in pts], .015, G, 6)
            for i in (1, 3, 5): p = pts[i]; b.lathe([(.064, -.040), (.090, -.028), (.090, .028), (.064, .040)], I, 14, T(*p) @ R('Y', 90)); [b.rivet((p[0], -.090*cos(t), p[2]+.090*sin(t)), (0, -cos(t), sin(t)), .012, Z) for t in (-.8, 0, .8)]
        for y in (-1, 1): b.lathe([(.10, .585), (.10, .64), (.075, .67), (.075, .78), (.10, .80), (.10, .84), (.03, .86)], Z, 14, T(x*3.18, y*1.10, 0)); b.gem((x*3.18, y*1.10, .84), .30, .065, C, 6, both=False, low=.35, high=.62)

@prop(1, 9)
def ShrineCrystal(b):
    """hanging crystal: 2.84 tall, origin at its centre"""
    b.gem((0, 0, -1.42), 2.84, .70, 'PropShrineCrystal', 8, low=.40, high=.60, wob=.04)

# ================================================================ encounter floor circles, 0.14 high like the originals
def circle(name, Rm, n, seed):
    def f(b):
        k = Rm/2.75; e = 72 if Rm < 4 else 96
        b.lathe([(Rm, -.02), (Rm, .055), (Rm-.03, .075), (Rm-.30, .080)], S, e, rad=lambda a, z: 1); b.lathe([(Rm-.30, .078), (Rm-.32, .055), (Rm-.36, .055), (Rm-.38, .085)], D, e)
        def ring(r0, r1, z, cnt, m, gap=.012, bevel=.010, h=.07, off=0, sub=4):
            for i in range(cnt):
                a0 = tau*(i+off)/cnt+gap/r1; a1 = tau*(i+1+off)/cnt-gap/r1; A = [a0+(a1-a0)*j/sub for j in range(sub+1)]
                b.prism([(cos(a)*r0, sin(a)*r0) for a in A]+[(cos(a)*r1, sin(a)*r1) for a in A[::-1]], h, m, bevel, T(0, 0, z-h) @ R('X', 90) @ R('Z', 0) if False else Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, z-h), (0, 0, 0, 1))))
        r = Rm-.38; ring(r-.42*k**.5, r, .100, n, S); r -= .42*k**.5; b.lathe([(r+.005, .070), (r-.012, .106), (r-.052, .106), (r-.070, .070)], Z, e); r -= .070
        g0 = r; ring(r-.10, r-.01, .088, n*2, G, gap=.045, bevel=0, h=.03, sub=3); b.lathe([(r, .070), (r-.12, .070)], D, e); r -= .12; b.lathe([(r+.005, .070), (r-.010, .104), (r-.036, .104), (r-.050, .070)], Z, e); r -= .050
        w = (r-.62*k)*.52; ring(r-w, r, .112, n//2*2, S, off=.5, sub=6); rm = r-w/2                       # rune stones
        for i in range(n):
            a = 360*(i+1)/n; M = R('Z', a) @ T(rm, 0, .112) @ R('Z', 90); s = min(1.5, w*.9); q = b.r.randrange(4)
            b.block((0, 0, 0), (.022*s, .30*s, .014), G, 0, M=M)
            for x, y, dx, dy in (((.05, .08, .10, .022), (-.05, -.05, .10, .022)), ((.05, .13, .10, .022), (.05, 0, .10, .022)), ((-.05, .13, .10, .022), (.05, -.13, .10, .022)), ((-.05, .05, .10, .022), (.05, .05, .10, .022), (0, -.15, .16, .022)))[q]: b.block((x*s, y*s, 0), (dx*s, dy*s, .014), G, 0, M=M)
        r -= w; b.lathe([(r+.005, .070), (r-.012, .118), (r-.050, .118), (r-.065, .070)], Z, e); r -= .065; ring(.40*k, r-.01, .108, 8, S, off=.5, sub=6)
        for i in range(8):
            M = R('Z', 45*i); b.block(((.62*k+r)/2, 0, .108), (r-.66*k, .045, .012), G, 0, M=M); b.block(((.62*k+r)/2, 0, .104), (r-.60*k, .085, .012), Z, .003, M=M)
            for x in (.25, .75): b.rivet((.62*k+(r-.62*k)*x, .11*k, .108), (0, 0, 1), .018, Z, R('Z', 45*i+22.5) if False else M)
        c = .62*k; b.lathe([(c+.03, .070), (c+.03, .116), (c, .128), (c-.05, .128), (c-.06, .110), (0, .110)], S, 32); b.lathe([(c-.075, .110), (c-.075, .126), (c-.10, .126), (c-.10, .110)], Z, 32)
        F = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, .104), (0, 0, 0, 1))); b.diamond((c-.10)*1.90, (c-.10)*1.45, .030, Z, .006, F); b.diamond((c-.10)*1.62, (c-.10)*1.20, .034, G, 0, F); b.diamond((c-.10)*.95, (c-.10)*.70, .037, Z, .004, F); b.diamond((c-.10)*.70, (c-.10)*.50, .040, G, 0, F)
        b.lathe([(Rm-.40, .069), (0, .069)][::-1], D, e)
    f.__name__ = name; PROPS[name] = (f, 1, seed)
circle('FloorCircle_55', 2.75, 16, 3); circle('FloorCircle_70', 3.5, 20, 4); circle('FloorCircle_120', 6.0, 24, 5)

if __name__ == '__main__':
    info = {}; os.makedirs(ROOT+'/Exports', exist_ok=True); X = 0
    for name, (fn, lods, seed) in PROPS.items():
        if ONLY and name not in ONLY: continue
        objs = []
        for l in range(lods): b = Prop(l, seed); fn(b); o = b.done(f'{name}_LOD{l}'); bmesh_ok = o.data.validate(); harden(o); objs.append(o)
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in objs]; bpy.context.view_layer.objects.active = objs[0]
        bpy.ops.export_scene.fbx(filepath=f'{ROOT}/Exports/{name}.fbx', use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='OFF', use_tspace=False, bake_anim=False, add_leaf_bones=False)
        d = objs[0].dimensions; info[name] = [tris(o) for o in objs]; lo = [min(v.co[i] for v in objs[0].data.vertices) for i in range(3)]; hi = [max(v.co[i] for v in objs[0].data.vertices) for i in range(3)]; print('BUILT', name, info[name], 'min', [round(v, 2) for v in lo], 'max', [round(v, 2) for v in hi])
        for o in objs[1:]: o.hide_render = o.hide_viewport = True
        objs[0].location.x = X+d.x/2; X += d.x+.6
    sys.path.insert(0, HERE)
    if '--render' in sys.argv or True:
        import importlib.util; sp = importlib.util.spec_from_file_location('common', os.path.join(HERE, '../../CharacterDetailKit/Scripts/common.py')); cm = importlib.util.module_from_spec(sp); sp.loader.exec_module(cm)
        for m in bpy.data.materials:
            n = next((x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'), None)
            if n and m.name in (C, G, L, 'PropShrineCrystal'): n.inputs['Emission Color'].default_value = (*COL[m.name], 1); n.inputs['Emission Strength'].default_value = .8 if m.name == C else 2
            if n and m.name in (Z, I): n.inputs['Metallic'].default_value = .85; n.inputs['Roughness'].default_value = .38
        cam = cm.studio((760, 760)); show = [o for o in bpy.data.objects if o.type == 'MESH' and o.name.endswith('_LOD0')]
        for o in show:
            loc = o.location.copy(); o.location = (0, 0, 0)
            for q in show: q.hide_render = q is not o
            bpy.context.view_layer.update(); n = o.name[:-5]; k = max(o.dimensions)/2
            for l in [q for q in bpy.data.objects if q.type == 'LIGHT']:
                if 'e0' not in l: l['e0'] = l.data.energy; l['p0'] = list(l.location)
                l.location = Vector(l['p0'])*k; l.data.energy = l['e0']*k*k
            cm.shoot(cam, [o], 205 if 'Floor' not in n else 200, f'{ROOT}/Previews/{n}.png', 1.25, pitch=12 if 'Floor' not in n else 42)
            if n in ('GuardianStatue', 'WallLantern'): cm.shoot(cam, [o], 155 if n == 'WallLantern' else 20, f'{ROOT}/Previews/{n}_2.png', 1.25)
            o.location = loc
        for q in show: q.hide_render = False
    if not ONLY: bpy.ops.wm.save_as_mainfile(filepath=ROOT+'/Source/SkybreakPropDetail.blend')
