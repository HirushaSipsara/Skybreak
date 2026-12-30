"""Hand-placed features per character. Coordinates are metres in the rest pose: x right, y forward, z up (Relay faces -y)."""
from detail import *
X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))
def organic(ch, e):
    if ch != 'Arc': return None
    n = e['renderer']
    return ('cloth', 9000, .013) if 'teal fabric' in n else ('hair', 3200, .010) if 'hair' in n else ('skin', 3600, .011) if 'skin' in n else None
def bone(e, name): return e['bones'].index(name) if name in e['bones'] else 0

# ------------------------------------------------------------------ player
def add_Arc(s, e):
    s.ready(); n = e['renderer']; C, H, Hd = bone(e, 'Chest'), bone(e, 'Hips'), bone(e, 'Head')
    if 'graphite' in n:
        for q, x0 in (('L', .155), ('R', -.155)):
            f = bone(e, 'Foot.'+q)
            for i in range(5):                                      # tread blocks and laces
                for sx in (-1, 1): s.box(Vector((x0+sx*.127, -.105+i*.075, .018)), (Y, Z*sx, X*sx), (.045, .034, .014), 'dark', f)
            for i in range(3): s.strap([(x0-.075, .118-i*.004, .238-i*.0), (x0-.04, .10-i*.045, .264), (x0+.04, .10-i*.045, .264), (x0+.075, .118, .238)], Y, .016, .007, 'trim', f)
            s.strap([(x0+math.cos(a)*.130, .02+math.sin(a)*.158, .205) for a in [math.tau*i/20 for i in range(21)]], Z, .022, .010, 'metal', f)
        for i, x in enumerate((-.15, -.075, .075, .15)): s.box(Vector((x, .166, .90)), (X, Z, Y), (.018, .085, .012), 'metal', H)
        for x in (.11, .18): s.box(Vector((x, -.172, .885)), (X, Z, -Y), (.062, .088, .045), 'dark', H); s.box(Vector((x, -.196, .915)), (X, Z, -Y), (.066, .034, .012), 'metal', H); s.bolt(Vector((x, -.201, .908)), -Y, .005, H)
        for sx in (-1, 1): s.strap([(sx*.165, .235, 1.33), (sx*.165, .205, 1.405), (sx*.165, .12, 1.432), (sx*.165, -.02, 1.437), (sx*.165, -.13, 1.420), (sx*.165, -.17, 1.36)], X, .050, .012, 'dark', C); s.box(Vector((sx*.165, .226, 1.375)), (X, Vector((0, -.35, 1)).normalized(), Vector((0, 1, .35)).normalized()), (.060, .030, .014), 'metal', C)
    if 'blue grey' in n:
        # backpack: bedroll, grab handle, side canister, hose and field antenna
        r, z, y = .052, .915, -.255; s.turn(Vector((-.19, y, z)), X, [(r*.35, 0), (r*.4, .006), (r*.6, .002), (r*.65, .008), (r*.9, .004), (r, .014), (r, .366), (r*.9, .376), (r*.65, .372), (r*.6, .378), (r*.4, .374), (r*.35, .38)], 'dark', C, 18)
        for x in (-.11, .11): s.turn(Vector((x-.014, y, z)), X, [(r*1.0, 0), (r*1.10, .002), (r*1.10, .026), (r*1.0, .028)], 'accent', C, 18)
        s.tube([(-.055, -.25, 1.395), (-.05, -.25, 1.432), (0, -.25, 1.445), (.05, -.25, 1.432), (.055, -.25, 1.395)], .009, 'dark', C, 8)
        s.turn(Vector((-.238, -.24, 1.02)), Z, [(.018, 0), (.032, .012), (.032, .20), (.020, .222), (.012, .224), (.012, .245)], ['metal', 'metal', 'metal', 'dark', 'dark', 'accent', 'accent'], C, 14)
        for z in (1.06, 1.17): s.turn(Vector((-.238, -.24, z)), Z, [(.032, 0), (.036, .002), (.036, .016), (.032, .018)], 'dark', C, 14)
        s.tube([(-.238, -.24, 1.25), (-.235, -.25, 1.33), (-.20, -.20, 1.42), (-.15, -.10, 1.455), (-.10, -.02, 1.45)], .010, 'dark', C, 8, .18, 7)
        s.turn(Vector((.185, -.27, 1.39)), Z, [(.014, 0), (.014, .03), (.006, .035), (.004, .30), (.009, .302), (.009, .325)], ['dark', 'dark', 'metal', 'metal', 'accent', 'accent', 'accent'], C, 8)
        for sx in (-1, 1):
            u = bone(e, 'UpperArm.'+('L' if sx > 0 else 'R')); s.box(Vector((sx*.465, 0, 1.36)), (Y, Z, X*sx), (.12, .07, .014), 'metal', u)
            for y in (-.045, .045): s.bolt(Vector((sx*.473, y, 1.36)), X*sx, .006, u)
    if 'orange' in n:
        s.box(Vector((-.125, .272, 1.145)), (X, Z, Y), (.085, .10, .034), 'dark', C); s.box(Vector((-.125, .293, 1.185)), (X, Z, Y), (.090, .032, .010), 'accent', C)
        s.box(Vector((.130, .275, 1.250)), (X, Z, Y), (.058, .085, .036), 'dark', C); s.turn(Vector((.150, .275, 1.29)), Z, [(.007, 0), (.006, .055), (.002, .058)], 'dark', C, 8)
        for i in range(4): s.box(Vector((.126, .295, 1.232+i*.009)), (X, Z, Y), (.034, .003, .004), 'metal', C)
        s.turn(Vector((.112, .293, 1.279)), Y, [(.006, 0), (.006, .004), (.004, .006)], 'glow', C, 8)
        for z in (1.03, 1.075): s.box(Vector((.10, .262, z)), (X, Z, Y), (.15, .020, .008), 'dark', C)

# ------------------------------------------------------------------ boss
def add_RiftWarden(s, e):
    s.ready(); n = e['renderer']; sg = -1 if n.endswith('_L') else 1
    if n == 'RW_Chest':
        C = bone(e, 'Chest')
        for q in (-1, 1):
            s.exhaust((q*.34, -.40, 2.86), (q*.16, -.42, 1), .085, .36, C, 10); s.exhaust((q*.52, -.34, 2.84), (q*.34, -.40, 1), .062, .28, C, 8)
            s.tube([(q*.16, -.52, 2.30), (q*.34, -.66, 2.38), (q*.56, -.58, 2.60), (q*.66, -.38, 2.80)], .034, 'dark', C, 10, .16, 10); s.tube([(q*.12, -.50, 2.14), (q*.34, -.62, 2.20), (q*.60, -.52, 2.42), (q*.74, -.32, 2.66)], .026, 'metal', C, 10, .12, 10)
        for z in (2.02, 2.14, 2.26, 2.38, 2.50):                      # armoured spine
            h, m = s.hit((0, -1.2, z), (0, 1, 0))
            if h: s.box(h+m*.02, (X, Z, -Y), (.17, .085, .075), 'metal', C, .3); s.cone(h+m*.05, m+Z*.4, .026, .09, 'dark', C)
    elif n.startswith('RW_Shutter'):
        b = e['bones'].index(next(k for k in e['bones'] if 'Shutter' in k and k.endswith(n[-1]))); c = (s.lo+s.hi)/2; q = 1 if c.x > 0 else -1; k = s.hi.z-s.lo.z
        for z in (.30, -.22):
            h, m = s.hit((c.x, 2, c.z+z*k), (0, -1, 0))
            if h: s.bolt(h, m, .015, b)
        for i in range(3):
            h, m = s.hit((c.x, 2, c.z+.10*k-i*.045), (0, -1, 0))
            if h: a = X-m*X.dot(m); a.normalize(); s.box(h+m*.003, (a, m.cross(a), m), (.105-i*.018, .016, .018), 'dark', b)
    elif n.startswith('RW_ChestPlate'):
        b = bone(e, 'Plate.'+n[-1]) or e['bones'].index(next(k for k in e['bones'] if 'Plate' in k and k.endswith(n[-1]))); q = 1 if (s.lo+s.hi).x > 0 else -1
        for x, z in ((.34, 2.74), (.13, 2.74), (.10, 2.34)):
            h, m = s.hit((q*x, 2, z), (0, -1, 0))
            if h: s.bolt(h, m, .017, b)
        for i in range(4):
            h, m = s.hit((q*(.235-i*.018), 2, 2.62-i*.055), (0, -1, 0))
            if h: a = X-m*X.dot(m); a.normalize(); s.box(h+m*.004, (a, m.cross(a), m), (.17-i*.022, .020, .022), 'dark', b)
    elif n in ('RW_Shin_L', 'RW_Shin_R'):
        b = bone(e, 'Shin.'+n[-1]); c = sum(s.size[b], Vector())/2
        for q in (-.09, .09): s.piston((c.x+q, -.20, .42), (c.x+q, -.15, 1.12), .030, b)
        s.tube([(c.x, -.17, 1.18), (c.x, -.29, .92), (c.x, -.28, .62), (c.x, -.15, .38)], .022, 'dark', b, 8, .18, 10)
    elif n in ('RW_Thigh_L', 'RW_Thigh_R'):
        b = bone(e, 'Thigh.'+n[-1]); c = sum(s.size[b], Vector())/2
        for q in (-.10, .10): s.piston((c.x+q, -.20, 1.16), (c.x+q, -.18, 1.64), .032, b)
    elif n in ('RW_Foot_L', 'RW_Foot_R'):
        b = bone(e, 'Foot.'+n[-1]); c = sum(s.size[b], Vector())/2
        for q in (-.13, .13): s.piston((c.x+q, -.24, .10), (c.x+q*.8, -.06, .32), .022, b)
        for i in range(6):
            for q in (-1, 1): s.box(Vector((c.x+q*.235, -.17+i*.13, .035)), (Y, Z*q, X*q), (.075, .055, .035), 'dark', b)
    elif n == 'RW_Head':
        b = bone(e, 'Head')
        for q in (-1, 1):
            h, m = s.hit((q*.8, -.02, 3.10), (-q, 0, 0))
            if h: s.turn(h-X*q*.01, X*q, [(.085, 0), (.085, .025), (.065, .035), (.050, .035), (.046, .012), (.026, .012), (.022, .045)], ['metal', 'metal', 'metal', 'dark', 'dark', 'glow', 'glow', 'glow'], b, 16); s.turn(h+Vector((q*.01, -.03, .04)), Vector((q*.10, -.35, 1)), [(.018, 0), (.018, .06), (.008, .07), (.004, .40)], 'metal', b, 8)
        for i in range(4):
            h, m = s.hit((0, .12-i*.09, 4), (0, 0, -1))
            if h: s.box(h+m*.012, (Y, X, m), (.06, .035-i*.003, .05), 'metal', b, .3)
    elif n in ('RW_Arm_L', 'RW_Arm_R'):
        u, f = bone(e, 'UpperArm.'+n[-1]), bone(e, 'Forearm.'+n[-1]); c = sum(s.size[u], Vector())/2
        for i in range(4):                                             # studs round the pauldron edge
            h, m = s.hit((sg*2.4, -.18+i*.13, 2.86), (-sg, 0, 0))
            if h: s.cone(h-m*.01, m, .034, .075, 'metal', u, 8)
        for y in (-.09, .09):
            h, m = s.hit((sg*.99, y, 3.9), (0, 0, -1))
            if h: s.turn(h-m*.02, m, [(.050, 0), (.050, .03), (.036, .036), (.030, .02), (.012, .02)], ['metal', 'metal', 'dark', 'dark', 'glow', 'glow'], u, 12)
        s.tube([(sg*.90, -.20, 2.62), (sg*1.00, -.34, 2.46), (sg*1.03, -.30, 2.30), (sg*1.00, -.14, 2.22)], .026, 'dark', u, 8, .18, 9)
    elif n == 'RW_Pelvis':
        b = bone(e, 'Pelvis')
        for q in (-1, 1): s.tube([(q*.14, -.22, 1.88), (q*.22, -.34, 1.74), (q*.26, -.32, 1.56), (q*.20, -.20, 1.42)], .026, 'dark', b, 8, .18, 9)
        for i in range(3):
            h, m = s.hit((0, 1.5, 1.42+i*.12), (0, -1, 0))
            if h: s.bolt(h, m, .022, b)

# ------------------------------------------------------------------ companion
def pre_Relay(s, e):
    if e['renderer'] in ('Relay_Body', 'Relay_Pod_L', 'Relay_Pod_R'): s.rounder(lambda f: True, 1)
    elif e['renderer'] in ('Relay_EyeRing', 'Relay_EyeLens', 'Relay_Thruster', 'Relay_Joint_L', 'Relay_Joint_R'): s.rounder(lambda f: True, 1)
def add_Relay(s, e):
    s.ready(); n = e['renderer']; c0 = Vector((0, .02, .02))
    def ray(az, el): d = Vector((math.sin(az)*math.cos(el), -math.cos(az)*math.cos(el), math.sin(el))); return c0+d*1.5, -d
    R = math.radians
    if n == 'Relay_Body':
        for q in (-1, 1):
            for a in (62, 118): s.seam([ray(R(q*a), R(t)) for t in range(-58, 74, 6)], .0024, 0)
            loop = [(150, 4), (150, 14), (150, 24), (146, 28), (136, 29), (126, 28), (123, 24), (123, 14), (123, 4), (126, 0), (136, -1), (146, 0)]; s.seam([ray(R(q*a), R(t)) for a, t in loop], .0022, 0, closed=True)
            for a, t in ((147, 3), (147, 25), (126, 3), (126, 25)):
                h, m = s.hit(*ray(R(q*a), R(t))); s.bolt(h, m, .0048, 0)
            for i in range(5):                                          # side louvres
                h, m = s.hit(*ray(R(q*90), R(28+i*6))); y = Y; s.box(h+m*.001, (y, m.cross(y), m), (.075-abs(i-2)*.006, .007, .010), 'dark', 0)
            h, m = s.hit(*ray(R(q*40), R(30))); s.turn(h-m*.006, m, [(.030, 0), (.030, .016), (.026, .022), (.021, .022), (.019, .012), (.010, .015)], ['dark', 'dark', 'dark', 'dark', 'glow', 'glow', 'glow'], 0, 18)   # lamps
            for a in (30, 40, 50):
                h, m = s.hit(*ray(R(q*a), R(-24))); s.bolt(h, m, .0050, 0, 'accent')
        s.seam([ray(R(a), R(52)) for a in range(0, 360, 10)], .0022, 0, closed=True)
        for a in range(15, 360, 30):
            h, m = s.hit(*ray(R(a), R(57))); s.bolt(h, m, .0042, 0)
        h, m = s.hit((.11, .12, 1), (0, 0, -1)); s.turn(h-m*.004, Vector((.12, .28, 1)), [(.013, 0), (.013, .014), (.005, .018), (.0032, .135), (.008, .137), (.008, .152), (.003, .156)], ['dark', 'dark', 'metal', 'metal', 'glow', 'glow', 'glow', 'glow'], 0, 10)
        for x in (-.05, -.025, 0, .025, .05):
            h, m = s.hit((x, .6, -.09), (0, -1, 0))
            if h: s.box(h+m*.002, (X, Z, Y), (.010, .050, .010), 'dark', 0)
    elif n == 'Relay_EyeRing':
        for i in range(12): a = math.tau*(i+.5)/12; s.bolt(Vector((math.cos(a)*.118, -.300, -.005+math.sin(a)*.114)), -Y, .0052, 0, 'accent')
    elif n == 'Relay_EyeLens':
        c = Vector((0, -.283, -.004)); s.turn(c, -Y, [(.066, 0), (.066, .010), (.060, .012), (.056, .010), (.056, 0)], 'dark', 0, 28); s.turn(c, -Y, [(.026, 0), (.026, .012), (.020, .016), (.008, .017)], 'dark', 0, 20)
        for i in range(6): a = math.tau*i/6; d = Vector((math.cos(a), 0, math.sin(a))); s.box(c+d*.075-Y*.004, (d, d.cross(-Y), -Y), (.022, .0035, .006), 'dark', 0)
    elif n in ('Relay_Pod_L', 'Relay_Pod_R'):
        q = 1 if n.endswith('L') else -1; c = (s.lo+s.hi)/2; h, m = s.hit((q*1, c.y, c.z), (-q, 0, 0)); s.turn(h-X*q*.012, X*q, [(.040, 0), (.040, .016), (.033, .020), (.027, .018), (.025, .008), (.012, .008), (.010, .018)], ['dark', 'dark', 'dark', 'dark', 'dark', 'accent', 'accent', 'accent'], 0, 18)
        for i in range(6): a = math.tau*(i+.5)/6; o = c+Vector((q*.5, math.cos(a)*.062, math.sin(a)*.062)); h, m = s.hit(o, (-q, 0, 0)); h and s.bolt(h, m, .0046, 0)
        s.seam([(c+Vector((0, math.cos(a), math.sin(a)))+X*q*.012, -Vector((0, math.cos(a), math.sin(a)))) for a in [math.tau*i/32 for i in range(32)]], .0022, 0, closed=True)
    elif n == 'Relay_Thruster': s.fins((0, .04, -.232), Z, .074, .108, .040, 12, 0)

# ------------------------------------------------------------------ Crystal Echo Warden
def add_EchoWarden(s, e):
    s.ready(); n = e['renderer']
    if n.startswith('Main hull'):
        b = bone(e, 'Body'); y = -.243
        s.box(Vector((0, y-.018, .17)), (X, Z, -Y), (.46, .36, .055), 'metal', b, .22); s.box(Vector((0, y-.046, .17)), (X, Z, -Y), (.40, .30, .012), 'dark', b, .2)
        for q in (-1, 1):
            s.tube([(q*.17, y-.03, .28), (q*.27, y-.08, .33), (q*.36, y-.03, .345), (q*.40, -.17, .33)], .017, 'dark', b, 8, .18, 9); s.tube([(q*.17, y-.03, .06), (q*.27, y-.07, .02), (q*.35, y-.03, .03), (q*.39, -.17, .06)], .012, 'accent', b, 8, .0, 8)
            for i in range(6): s.box(Vector((q*.158, y-.055, .07+i*.040)), (X, Vector((0, .5, 1)).normalized(), Vector((0, -1, .5)).normalized()), (.055, .022, .007), 'metal', b)
            for z in (.02, .32): s.bolt(Vector((q*.205, y-.046, z)), -Y, .009, b)
        s.exhaust((0, y-.045, .17), (0, -1, 0), .105, .075, b, 14); s.fins((0, y-.085, .17), (0, -1, 0), .030, .078, .020, 7, b, 'metal', .22); s.turn(Vector((0, y-.075, .17)), -Y, [(.034, 0), (.034, .022), (.020, .030)], 'metal', b, 14)
        s.turn(Vector((0, 0, .44)), Z, [(.15, 0), (.15, .022), (.125, .026), (.125, .036), (.14, .040), (.14, .050), (.12, .054), (.12, .064)], 'dark', b, 24)
    elif n.startswith('Blue chest'):
        b = bone(e, 'Body')
        for q in (-1, 1):
            for i in range(4):
                h, m = s.hit((q*(.245-i*.012), 1, .035+i*.024), (0, -1, 0))
                if h: s.box(h+m*.002, (X, Z, Y), (.075, .009, .012), 'dark', b)
            for x, z in ((.30, .335), (.34, .20), (.235, -.035), (.16, .385)):
                h, m = s.hit((q*x, 1, z), (0, -1, 0))
                if h: s.bolt(h, m, .009, b)
            s.seam([((q*(.20+.008*i), 1, .37-.022*i), (0, -1, 0)) for i in range(6)], .004, b)
    elif n.startswith('Core socket'):
        b = bone(e, 'Body'); c = Vector((.005, .32, .16))
        for d, r in ((X, .165), (-X, .165), (Z, .215), (-Z, .215)): s.box(c+d*r, (d.cross(Y), d, Y), (.050, .036, .030), 'metal', b, .3); s.bolt(c+d*r+Y*.014, Y, .010, b, 'accent')
    elif n.startswith('Head shell'):
        b = bone(e, 'Head')
        for q in (-1, 1): h, m = s.hit((q*.12+.01, .02, 2), (0, 0, -1)); s.box(h+m*.004, (Y, X, m), (.20, .045, .020), 'metal', b); [s.box(h+m*.014+Y*(-.06+.03*i), (Y, X, m), (.010, .034, .008), 'dark', b) for i in range(5)]
        for q in (-1, 1): h, m = s.hit((.01+q*.13, 1, .565), (0, -1, 0)); h and s.box(h+m*.002, (X, Z, Y), (.070, .008, .010), 'dark', b)
    elif n.startswith('Sensor frame'):
        q = 1 if ' L' in n else -1; b = bone(e, 'Sensor_L' if q > 0 else 'Sensor_R'); c = (s.lo+s.hi)/2
        for d in (Z, -Z): s.cone(c+d*.10+Vector((0, .02, 0)), d*1.0+X*q*.12, .020, .13, 'metal', b, 6)
        for k, a in ((.62, 38), (.62, -38), (.45, 150), (.45, 210)): d = Vector((math.cos(math.radians(a))*q, .15, math.sin(math.radians(a)))); s.turn(c+Y*.045, d, [(.016, 0), (.012, .05*k/.6), (.001, .14*k/.6)], 'glow', b, 5)
    elif n.startswith('Hover stab'): b = bone(e, 'Thruster'); s.fins((0, 0, -.235), Z, .13, .205, .085, 12, b); s.turn(Vector((0, 0, -.318)), Z, [(.135, 0), (.145, .008), (.145, .030), (.13, .036)], 'dark', b, 24)
    elif n.startswith('Claw block'):
        q = 1 if ' L' in n else -1; b = bone(e, 'Forearm_L' if q > 0 else 'Forearm_R'); c = (s.lo+s.hi)/2; s.piston(c+Vector((-q*.03, -.125, -.085)), c+Vector((-q*.03, -.105, .115)), .015, b)
        for y in (-.05, .06): h, m = s.hit(c+Vector((q, y, .02)), (-q, 0, 0)); h and s.bolt(h, m, .010, b)
    elif n.startswith('Arm joint'):
        q = 1 if ' L' in n else -1; b = bone(e, 'Forearm_L' if q > 0 else 'Forearm_R'); c = (s.lo+s.hi)/2
        for z in (-.028, 0, .028): s.turn(c+Z*z-Z*.007, Z, [(.066, 0), (.074, .003), (.074, .011), (.066, .014)], 'metal', b, 18)
    elif n.startswith('Arm upper'):
        q = 1 if ' L' in n else -1; b = bone(e, 'UpperArm_L' if q > 0 else 'UpperArm_R'); c = (s.lo+s.hi)/2; h, m = s.hit(c+Vector((q, 0, .06)), (-q, 0, 0)); s.turn(h-m*.01, m, [(.050, 0), (.050, .020), (.040, .026), (.030, .024), (.027, .010), (.014, .010)], ['metal', 'metal', 'metal', 'dark', 'dark', 'glow', 'glow'], b, 18)

# ------------------------------------------------------------------ Rift Disruptor
def add_Disruptor(s, e):
    s.ready(); n = e['renderer']; c = (s.lo+s.hi)/2
    if n == 'Torso_Mesh':
        for q in (-1, 1):
            s.tube([(q*.13, -.36, 1.40), (q*.26, -.42, 1.46), (q*.33, -.32, 1.58), (q*.32, -.14, 1.68)], .017, 'dark', 0, 8, .18, 9); s.tube([(q*.13, -.36, 1.30), (q*.27, -.38, 1.32), (q*.35, -.24, 1.42), (q*.36, -.10, 1.52)], .012, 'metal', 0, 8, 0, 8)
            s.tube([(q*.06, -.09, 1.86), (q*.095, -.10, 1.80), (q*.13, -.09, 1.76)], .011, 'dark', 0, 8, .15, 7); s.exhaust((q*.085, -.36, 1.28), (0, -1, -.35), .042, .075, 0, 8)
            for z in (1.20, 1.235, 1.27): h, m = s.hit((q*.10, 1, z), (0, -1, 0)); h and s.box(h+m*.002, (X, Z, Y), (.075, .010, .012), 'dark', 0)
        for z in (1.16, 1.20): s.turn(Vector((0, .02, z)), Z, [(.150, 0), (.158, .004), (.158, .016), (.150, .020)], 'dark', 0, 24)
    elif n.startswith('Knee_'):
        for q in (-.045, .045): s.piston((c.x+q, -.135, .24), (c.x+q, -.125, .56), .014, 0)
        s.tube([(c.x, -.12, .60), (c.x, -.185, .50), (c.x, -.18, .34), (c.x, -.11, .24)], .011, 'dark', 0, 8, .18, 9)
    elif n.startswith('Hip_'): s.piston((c.x-.05, -.140, .70), (c.x-.05, -.13, .98), .015, 0); s.piston((c.x+.05, -.140, .70), (c.x+.05, -.13, .98), .015, 0)
    elif n == 'Cannon_R_Mesh':
        a = Vector((.54, .0, 0)); s.fins(a+Z*.86, Z, .125, .158, .070, 14, 0); s.turn(a+Z*.772, -Z, [(.125, -.03), (.135, 0), (.135, .022), (.105, .026), (.095, .004), (.060, .004)], ['metal', 'metal', 'metal', 'dark', 'dark', 'glow', 'glow'], 0, 24)
        for i in range(6): t = math.tau*i/6; s.turn(a+Vector((math.cos(t)*.078, math.sin(t)*.078, .775)), -Z, [(.018, 0), (.018, .034), (.011, .034), (.010, .01)], ['metal', 'metal', 'dark', 'dark', 'glow'], 0, 10)
        s.tube([(.42, -.10, 1.18), (.38, -.17, 1.06), (.40, -.17, .94), (.46, -.12, .86)], .013, 'metal', 0, 8, .16, 9)
    elif n == 'Elbow_L_Mesh': s.piston((c.x-.0, -.085, 1.04), (c.x, -.095, 1.30), .012, 0)
    elif n.startswith('Shoulder_'):
        q = 1 if c.x > 0 else -1; s.tube([(c.x-q*.02, -.12, 1.70), (c.x+q*.02, -.20, 1.60), (c.x+q*.02, -.18, 1.48), (c.x, -.09, 1.40)], .012, 'dark', 0, 8, .18, 9)
        for y in (-.08, .08): h, m = s.hit((c.x+q*.03, y, 3), (0, 0, -1)); h and s.bolt(h, m, .013, 0)
    elif n == 'Head_Mesh':
        for i in range(4): h, m = s.hit((0, .10-i*.06, 3), (0, 0, -1)); h and s.box(h+m*.006, (Y, X, m), (.040, .030, .022), 'metal', 0, .3)
    elif n == 'Hips_Mesh':
        for q in (-1, 1): s.tube([(q*.10, -.13, 1.09), (q*.15, -.20, 1.03), (q*.13, -.17, .96)], .012, 'dark', 0, 8, .15, 7)

# ------------------------------------------------------------------ Vault Hound
def add_VaultHound(s, e):
    s.ready(); g = lambda k: bone(e, k); b, hd, jw, tl = g('Body'), g('Head'), g('Jaw'), g('Tail')
    for y in (-.45, -.36, -.27, -.03, .06, .15, .24):                    # dorsal plates
        h, m = s.hit((0, y, 2), (0, 0, -1)); k = 1-abs(y)*.5; s.loft([[h+Vector(p)*k+Z*z*k for p in ((-w, -.030+d, 0), (w, -.030+d, 0), (w*.6, .032, 0), (-w*.6, .032, 0))] for w, z, d in ((.022, -.01, 0), (.017, .035, -.012), (.006, .072, -.030))], 'metal', b)
    for q in (-1, 1):
        s.tube([(q*.16, -.47, .60), (q*.31, -.30, .585), (q*.315, .05, .565), (q*.22, .36, .60)], .017, 'dark', b, 8, .18, 14); s.tube([(q*.16, -.47, .55), (q*.30, -.28, .54), (q*.30, .05, .52), (q*.20, .36, .55)], .011, 'bronze', b, 8, 0, 12)
        s.exhaust((q*.11, -.505, .60), (0, -1, 0), .042, .055, b, 8)
        for i in range(5): s.cone((q*.070, .775+i*.045, .592), Vector((q*.12, 0, 1)), .0105, .030-.002*(i % 2)*4, 'trim', jw); s.cone((q*.078, .800+i*.045, .622), Vector((q*.10, .1, -1)), .0105, .030 if i < 4 else .052, 'trim', hd)
        s.tube([(q*.14, .50, .72), (q*.19, .60, .68), (q*.17, .72, .66)], .012, 'dark', hd, 8, .18, 8)
        for fr in ('Front', 'Rear'):
            sd = 'L' if q > 0 else 'R'; U, L, P = g(f'{fr}_{sd}_Upper'), g(f'{fr}_{sd}_Lower'), g(f'{fr}_{sd}_Paw'); lo, hi = s.size[U]; y0 = (lo.y+hi.y)/2
            s.piston((q*.27, lo.y+.02, lo.z+.10), (q*.27, lo.y+.05, hi.z-.10), .014, U)
            h, m = s.hit((q*1.5, y0+.02, .66), (-q, 0, 0)); h and [s.bolt(h+Vector((0, a, c)), m, .009, U) for a, c in ((-.035, 0), (.035, 0))]
            lo, hi = s.size[L]; s.tube([(q*.335, hi.y-.17, hi.z-.05), (q*.335, hi.y-.235, hi.z-.13), (q*.335, hi.y-.20, lo.z+.10), (q*.335, hi.y-.09, lo.z+.03)] if False else [(q*.29, lo.y+.06, hi.z-.04), (q*.27, lo.y+.12, (lo.z+hi.z)/2), (q*.29, hi.y-.10, lo.z+.04)], .010, 'bronze', L, 8, .15, 8)
            lo, hi = s.size[P]
            for x in (-.055, 0, .055): s.cone((q*.34+x, hi.y-.012, .030), (0, 1, -.35), .014, .045, 'metal', P)
    a, z = Vector((0, -.56, .79)), Vector((0, -.84, .725)); d = (z-a).normalized()
    for i in range(6): t = i/6; s.turn(a.lerp(z, t), d, [(.050-.024*t, 0), (.057-.026*t, .006), (.057-.026*t, .020), (.050-.024*t, .026)], 'metal' if i % 2 else 'dark', tl, 12)

# ------------------------------------------------------------------ third-person carbine
def add_Carbine(s, e):
    s.ready(); n = e['renderer']
    if 'teal casing' in n:
        for i in range(14):
            h, m = s.hit((0, -.17+i*.026, 1), (0, 0, -1))
            if h: s.box(h+m*.004, (X, Y, Z), (.042, .012, .012), 'dark', 0)
        for q in (-1, 1):
            for y, z in ((-.17, .0), (.13, .0), (-.03, -.03)): h, m = s.hit((q, y, z), (-q, 0, 0)); h and s.bolt(h, m, .0065, 0)
    elif 'graphite' in n:
        for i in range(6): s.turn(Vector((0, .235+i*.030, .02)), Y, [(.050, 0), (.066, .003), (.066, .011), (.050, .014)], 'metal', 0, 18)
        s.tube([(0, -.06, -.10), (0, -.045, -.145), (0, .0, -.150), (0, .015, -.10)], .0055, 'metal', 0, 8)

# ------------------------------------------------------------------ first-person rifle (LocalPlayerFeedback builds it from boxes)
RIFLE = {  # name: centre and size in the weapon's own space, Unity axes
    'Rifle receiver': ((0, .015, .09), (.16, .16, .43)), 'Rifle stock': ((0, .025, -.24), (.12, .17, .20)), 'Rifle barrel': ((0, 0, .39), (.11, .11, .29)), 'Rifle hand grip': ((0, -.10, -.02), (.09, .17, .10)),
    'Removable magazine': ((0, -.16, .16), (.09, .20, .12)), 'Magazine charge window': ((.04635, -.16, .16), (.0036, .11, .06)), 'Rifle muzzle': ((0, 0, .548), (.09, .08, .025)), 'Rifle energy rail': ((0, .105, .12), (.06, .02, .28)),
}
def rifle(s, n):
    (x, z, y), (w, h, l) = RIFLE[n]; c = Vector((x, y, z)); bolts = lambda P, d, r=.0050: [s.bolt(Vector(p), Vector(d), r, 0) for p in P]
    if n == 'Rifle receiver':
        s.box(c-Z*.004, (X, Y, Z), (.134, l, .138), 'base', 0, .16); s.base(.6); s.panels()
        for q in (-1, 1):
            s.box(Vector((q*.070, .16, .035)), (Y, Z*q, X*q), (.20, .070, .012), 'dark', 0); s.box(Vector((q*.070, -.055, .030)), (Y, Z*q, X*q), (.10, .085, .014), 'metal', 0, .3); bolts([(q*.078, -.092, .058), (q*.078, -.018, .058), (q*.078, -.092, .002), (q*.078, -.018, .002)], X*q)
            for i in range(7): s.box(Vector((q*.076, .082+i*.026, .035)), (Vector((0, 1, .35)).normalized(), Vector((0, -.35, 1)).normalized()*q, X*q), (.010, .056, .008), 'metal', 0)
            for i in range(17): s.box(Vector((q*.045, -.10+i*.0235, .087)), (X, Y, Z), (.026, .012, .016), 'dark', 0)                     # twin rails beside the energy strip
            s.box(Vector((q*.045, .088, .079)), (X, Y, Z), (.022, .40, .010), 'dark', 0)
        s.box(Vector((.077, .045, .072)), (Y, Z, X), (.090, .012, .012), 'accent', 0); s.turn(Vector((-.070, -.105, .062)), -X, [(.008, 0), (.008, .010), (.012, .012), (.012, .024), (.008, .026)], 'metal', 0, 12)
        s.box(Vector((0, -.126, .045)), (X, Z, -Y), (.100, .075, .014), 'dark', 0, .3); bolts([(q*.040, -.133, z) for q in (-1, 1) for z in (.020, .070)], -Y)
        s.turn(Vector((0, -.131, .046)), -Y, [(.020, 0), (.020, .006), (.015, .009), (.013, .004), (.006, .004)], ['metal', 'metal', 'dark', 'glow', 'glow'], 0, 18)
        s.tube([(0, .055, -.055), (0, .050, -.105), (0, .020, -.118), (0, -.004, -.108)], .0055, 'metal', 0, 8); s.box(Vector((0, .020, -.078)), (X, Y, Vector((0, .3, 1)).normalized()), (.012, .012, .046), 'accent', 0)
    elif n == 'Rifle stock':
        s.box(c+Vector((0, .015, .015)), (X, Y, Z), (.088, .165, .115), 'base', 0, .22); s.base(.6); s.panels(); s.box(c+Vector((0, .02, .076)), (X, Y, Z), (.070, .135, .016), 'metal', 0, .4)
        s.box(c+Vector((0, -.080, .000)), (X, Z, -Y), (.100, .165, .034), 'dark', 0, .3)
        for i in range(8): s.box(c+Vector((0, -.099, -.063+i*.018)), (X, Z, -Y), (.090, .008, .007), 'dark', 0)
        for q in (-1, 1): s.piston(c+Vector((q*.044, -.060, -.045)), c+Vector((q*.044, .085, -.030)), .0095, 0); bolts([c+Vector((q*.045, .060, .040)), c+Vector((q*.045, -.030, .040))], X*q)
    elif n == 'Rifle barrel':
        a = Vector((0, .246, 0)); s.turn(a, Y, [(.050, 0), (.055, .006), (.055, .030), (.046, .036), (.046, .150), (.055, .156), (.055, .176), (.040, .184), (.032, .186), (.032, .280), (.030, .288)], ['base', 'base', 'metal', 'base', 'base', 'metal', 'metal', 'metal', 'metal', 'metal', 'metal'], 0, 20)
        for i in range(10): t = math.tau*(i+.5)/10; d = Vector((math.cos(t), 0, math.sin(t))); s.box(a+Y*.093+d*.047, (Y, d.cross(Y), d), (.100, .016, .010), 'metal', 0, .3)
        for i in range(5): t = math.tau*i/5; d = Vector((math.cos(t), 0, math.sin(t))); s.box(a+Y*.093+Matrix.Rotation(.0, 3, 'Y') @ d*.0465, (Y, d.cross(Y), d), (.080, .004, .006), 'glow', 0)
        for i in range(6): s.turn(a+Y*(.198+i*.013), Y, [(.032, 0), (.042, .002), (.042, .006), (.032, .008)], 'dark', 0, 20)
    elif n == 'Rifle hand grip':
        up = Vector((0, .18, 1)).normalized(); f = Vector((0, 1, -.18)).normalized(); s.box(c, (X, f, up), (.060, .070, .160), 'base', 0, .30)
        for i in range(8): s.box(c+up*(-.058+i*.0145), (X, f, up), (.066, .076, .0075), 'dark', 0, .4)
        s.box(c-up*.078, (X, f, up), (.070, .082, .012), 'metal', 0, .3)
    elif n == 'Removable magazine':
        s.box(c+Z*.004, (X, Y, Z), (.074, .100, .176), 'base', 0, .16); s.base(.5); s.panels(); s.box(c-Z*.088, (X, Y, Z), (.088, .116, .022), 'accent', 0, .3)
        for q in (-1, 1):
            for i in range(5): s.box(c+Vector((-.038 if q < 0 else 0, q*0 if q < 0 else -.052, -.055+i*.026)), (Y, Z, -X) if q < 0 else (X, Z, -Y), (.082 if q < 0 else .058, .009, .008), 'metal', 0)
        s.box(c+X*.037, (Y, Z, X), (.074, .126, .008), 'metal', 0, .3)
    elif n == 'Magazine charge window':
        for i in range(5): s.box(c+Z*(-.042+i*.021)-X*.001, (Y, Z, X), (.052, .015, .0060), 'base', 0, .25)
    elif n == 'Rifle muzzle':
        a = Vector((0, .5355, 0)); s.turn(a, Y, [(.036, -.012), (.045, -.008), (.045, .004), (.040, .006), (.040, .014), (.045, .016), (.045, .024), (.034, .025), (.028, .006), (.012, .004)], ['metal', 'metal', 'metal', 'base', 'metal', 'metal', 'metal', 'dark', 'base', 'base', 'base'], 0, 20)
    else:
        s.box(c-Z*.002, (X, Y, Z), (.030, l, .010), 'dark', 0, .3)
        for i in range(11): s.box(c+Vector((0, -.125+i*.025, .003)), (X, Y, Z), (.020, .017, .010), 'base', 0, .3)
