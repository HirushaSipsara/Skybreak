"""Tileable PBR surface sets (original work, numpy only, fixed seeds).   python make_surfaces.py [NAME ...]
  <name>_Base    colour, mostly neutral so the material's own tint still decides the hue
  <name>_Normal  OpenGL normal
  <name>_Mask    R metallic, G ambient occlusion, A smoothness (URP Lit: used as both metallic and occlusion map)
Also derives matching maps for the two characters that use a texture sheet, and glow maps for crystal and lamp glass."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); _s = open(os.path.join(HERE, '../../VaultDetailKit/Scripts/make_textures.py'), encoding='utf-8').read().split('def mix(')[0]
exec(compile(_s, 'make_textures.py', 'exec')); OUT = os.path.abspath(os.path.join(HERE, '..', 'Textures')); PROJ = os.path.abspath(os.path.join(HERE, '../../../..')); os.makedirs(OUT, exist_ok=True)
from PIL import ImageFilter
mix = lambda a, b, t: np.array(a)*(1-t[..., None])+np.array(b)*t[..., None]
step = lambda v, lo, hi: np.clip((v-lo)/(hi-lo), 0, 1)
png = lambda a, n: Image.fromarray((np.clip(a, 0, 1)*255+.5).astype('uint8')).save(f'{OUT}/{n}.png')
def normal(h, k):
    n = h.shape[0]; dx = (np.roll(h, -1, 1)-np.roll(h, 1, 1))*k*n/1024; dy = (np.roll(h, -1, 0)-np.roll(h, 1, 0))*k*n/1024; N = np.dstack([-dx, dy, np.ones_like(h)]); return N/np.linalg.norm(N, axis=2, keepdims=True)*.5+.5
def out(name, h, rgb, metal, smooth, k, ao=1.6):
    one = np.ones_like(h); occ = np.clip(1+(h-blur(h, h.shape[0]/70))*ao, .35, 1); png(rgb, name+'_Base'); png(normal(h, k), name+'_Normal'); png(np.dstack([metal*one, occ, 0*one, np.clip(smooth*one, 0, 1)]), name+'_Mask')
def lines(n, seed, count, amp=.012, width=1.1, lo=.05, hi=.4, tilt=.35):
    """long thin scratches, wrapped so the texture tiles"""
    r = np.random.default_rng(seed); v = np.zeros((n, n))
    for _ in range(count):
        x, y, L, a = r.random()*n, r.random()*n, r.uniform(lo, hi)*n, r.normal(0, tilt)+(np.pi/2 if r.random() < .25 else 0); t = np.arange(int(L)); c = r.uniform(-1, 1)*amp; px = x+np.cos(a)*t; py = y+np.sin(a)*t+c*t*t/n; w = r.uniform(.35, 1)*np.sin(np.pi*(t+.5)/len(t))**.5
        v[py.astype(int) % n, px.astype(int) % n] = np.maximum(v[py.astype(int) % n, px.astype(int) % n], w)
    return np.clip(blur(v, width)*width*2.6, 0, 1)
N = 1024
def PaintedMetal():
    a, f, b = norm(fbm(N, 2.6, 101)), norm(fbm(N, 1.4, 102, lo=20)), norm(fbm(N, 2.2, 103, lo=3)); sc = lines(N, 104, 260); chip = np.maximum(step(b*.62+f*.38, .70, .745), step(sc, .55, .8)*step(a, .35, .6)); dirt = step(norm(fbm(N, 2.8, 105)), .52, .95)*.5
    h = .10*f*(1-chip)+.10*a-.55*blur(chip, 1.2)-.12*sc; rgb = mix((.90, .90, .90), (.60, .60, .60), a*.45+.1*f)*(1-.34*dirt[..., None])*(1-.10*sc[..., None]); rgb = rgb*(1-chip[..., None])+np.array((.42, .41, .40))*(.75+.5*f[..., None])*chip[..., None]; out('PaintedMetal', h, rgb, .08+.85*chip, .56-.22*dirt-.10*f-.14*sc+.10*chip, 4.5)
def ForgedIron():
    g1, g2, _ = worley(N, 15, 111, fbm(N, 3, 112)*.012, fbm(N, 3, 113)*.012); dent = np.clip(g1, 0, 1); f = norm(fbm(N, 1.5, 114, lo=16)); a = norm(fbm(N, 2.6, 115)); rust = step(norm(fbm(N, 2.2, 116, lo=3))*.7+f*.3, .60, .80); sc = lines(N, 117, 160)
    h = .42*dent+.10*f+.10*a-.05*sc-.06*rust; rgb = mix((.92, .93, .96), (.58, .59, .62), .55*a+.35*(1-dent)); rgb = rgb*(1-.65*rust[..., None])+np.array((.62, .32, .16))*(.6+.5*f[..., None])*.65*rust[..., None]+.10*sc[..., None]; out('ForgedIron', h, rgb, .92-.62*rust, .60-.34*rust-.14*f+.06*sc, 3.4)
def BrushedAlloy():
    r = np.random.default_rng(121); br = norm(fbm(N, 1.1, 121, 34., .8, lo=8)); a = norm(fbm(N, 2.6, 122)); sc = lines(N, 123, 240, tilt=.8); smudge = step(norm(fbm(N, 2.7, 124)), .45, .95)
    out('BrushedAlloy', .20*br-.18*sc+.05*a, mix((.95, .95, .95), (.70, .71, .73), .5*br+.35*a)*(1-.12*smudge[..., None])+.06*sc[..., None], .94-.06*smudge, .66-.12*br-.20*smudge-.05*sc, 2.0, 1.)
def AgedBronze():
    g1, _, _ = worley(N, 13, 131, fbm(N, 3, 132)*.02, fbm(N, 3, 133)*.02); f = norm(fbm(N, 1.5, 134, lo=14)); a = norm(fbm(N, 2.6, 135)); p = step(norm(fbm(N, 2.3, 136, lo=2))*.72+f*.28, .54, .80); sc = lines(N, 137, 200)
    h = .26*np.clip(g1, 0, 1)+.12*f+.10*a+.05*p-.08*sc; rgb = mix((1, .97, .92), (.62, .54, .46), .55*a+.25*f); rgb = rgb*(1-.72*p[..., None])+np.array((.34, .62, .52))*(.65+.5*f[..., None])*.72*p[..., None]+np.array((.10, .08, .05))*sc[..., None]; out('AgedBronze', h, rgb, .95-.70*p, .70-.40*p-.12*f, 3.2)
def Polymer():
    g1, _, _ = worley(N, 96, 141); a = norm(fbm(N, 2.6, 142)); f = norm(fbm(N, 1.2, 143, lo=40)); sc = lines(N, 144, 130); rub = step(a, .55, .95)
    out('Polymer', .30*(1-np.clip(g1, 0, 1))+.10*f-.18*sc, mix((.96, .96, .96), (.74, .74, .74), .7*a+.2*f)+.10*sc[..., None], .0, .34+.18*rub-.08*f-.08*sc, 2.0, .9)
def Fabric():
    y, x = np.mgrid[0:N, 0:N]/N; k = 88; w1 = np.abs(np.sin(np.pi*k*x)); w2 = np.abs(np.sin(np.pi*k*y)); over = (np.floor(x*k)+np.floor(y*k)) % 2; weave = np.where(over > 0, w1**.6*(.55+.45*w2), w2**.6*(.55+.45*w1)); a = norm(fbm(N, 2.6, 151)); f = norm(fbm(N, 1.0, 152, lo=50)); crease = 1-step(np.abs(fbm(N, 2.8, 153, lo=2)), 0, .35)
    out('Fabric', .34*weave+.10*f+.20*a-.16*crease, mix((.96, .96, .96), (.62, .62, .62), .55*a+.25*(1-weave)+.1*f)*(1-.12*crease[..., None]), 0, .16+.10*weave-.05*a, 3.0, 1.1)
def Skin():
    g1, g2, _ = worley(N, 74, 161, fbm(N, 2.4, 162)*.004, fbm(N, 2.4, 163)*.004); a = norm(fbm(N, 2.5, 164)); f = norm(fbm(N, 1.6, 165, lo=10)); pore = np.clip(g1*1.5, 0, 1); red = step(a, .5, 1)
    out('Skin', .14*pore+.07*step(g2-g1, 0, .4)+.04*f, mix((.99, .95, .93), (.86, .74, .70), .55*red+.25*f)*(.94+.06*pore[..., None]), 0, .40+.08*f-.06*pore, 1.8, .8)
def Hair():
    s1, s2 = norm(fbm(N, 1.2, 171, .7, 30., lo=6)), norm(fbm(N, 2.0, 172, .8, 14., lo=3)); a = norm(fbm(N, 2.6, 173))
    out('Hair', .34*s1+.42*s2, mix((.52, .50, .48), (1.12, 1.05, .98), .55*s1+.45*s2)*(.85+.25*a[..., None]), 0, .36+.24*s1, 5.0, 1.4)
def CarvedLimestone():
    a, f = norm(fbm(N, 2.5, 181)), norm(fbm(N, 1.3, 182, lo=18)); pits = step(norm(fbm(N, 1.7, 183, lo=9)), .13, .27); vein = step(np.abs(fbm(N, 3, 184)), 0, .07); chis = norm(fbm(N, 1.4, 185, 3., 16., lo=6)); stain = step(norm(fbm(N, 2.7, 186)), .50, .92); moss = step(norm(fbm(N, 2.3, 187, lo=2))*.7+.3*f, .68, .84)
    h = .30*a+.16*f+.28*pits+.16*vein+.12*chis; rgb = mix((.98, .96, .90), (.66, .66, .63), .5*a+.3*f)*(.76+.24*pits[..., None])*(.80+.20*vein[..., None]); rgb = rgb*(1-.30*stain[..., None]*np.array((.7, .9, 1.)))
    rgb = rgb*(1-.45*moss[..., None])+np.array((.36, .44, .30))*(.6+.6*f[..., None])*.45*moss[..., None]; out('CarvedLimestone', h, rgb, 0, .30+.10*a-.14*f-.10*moss-.08*(1-pits)+.06*stain, 6.0)
def Bone():
    a, f = norm(fbm(N, 2.5, 191)), norm(fbm(N, 1.4, 192, 1., 5., lo=14)); cr = step(np.abs(fbm(N, 2.6, 193, lo=3)), 0, .05); pits = step(norm(fbm(N, 1.6, 194, lo=14)), .10, .22)
    out('Bone', .2*a+.12*f+.24*cr+.2*pits, mix((1, .97, .88), (.60, .50, .38), .6*a+.25*(1-pits))*(.70+.30*cr[..., None]), 0, .34-.12*f, 4.5)
def Crystal():
    """8 facet columns; v runs root to tip. Base = body colour, Glow = light inside the stone (brightest at the heart, dark at the facet edges)"""
    h_, w_ = 1024, 1024; y, x = np.mgrid[0:h_, 0:w_]; v = 1-y/h_; u = x/w_*8; c = np.floor(u).astype(int); fu = u-c; r = np.random.default_rng(201); amp = r.uniform(.62, 1., 8)[c]; ph = r.random(8)[c]*7
    n1, n2 = norm(fbm(1024, 2.4, 202, 1., 3.)), norm(fbm(1024, 1.8, 203, lo=8)); vein = 1-step(np.abs(fbm(1024, 2.7, 204, 1., 2., lo=2)), 0, .12); fr = 1-step(np.abs(np.sin(v*9+ph+fu*2.4+n1*2)), 0, .06)
    heart = np.exp(-((v-.40)/.30)**2); edge = np.clip(np.minimum(fu-.05, .95-fu)/.14, 0, 1)**.6; g = (.30+.95*heart)*amp*(.62+.38*edge)*(.72+.55*n1)+.42*vein*heart+.20*fr; g *= .55+.45*step(v, 0, .12); png(np.repeat(np.clip(g/1.55, 0, 1)[..., None], 3, 2), 'Crystal_Glow')
    png(np.repeat((.55+.35*n1*amp+.30*vein+.2*fr)[..., None], 3, 2), 'Crystal_Base'); hh = .5*n1+.10*n2+.35*vein+.35*fr; one = np.ones((h_, w_)); png(normal(hh, 2.2), 'Crystal_Normal'); png(np.dstack([0*one, one, 0*one, .93-.22*vein-.10*n2]), 'Crystal_Mask')
def LampGlass():
    """0-1 pane: hot flame core low in the middle, falling off to deep amber at the frame; bubbled hand-made glass"""
    n = 512; y, x = np.mgrid[0:n, 0:n]/n; v = 1-y; s = fbm(n, 2.4, 211)*.03; d = np.hypot((x-.5+s)*1.25, (v-.40)*.80); core = np.exp(-(d/.17)**2); halo = np.exp(-(d/.42)**2); rim = np.clip(np.minimum(np.minimum(x, 1-x), np.minimum(v, 1-v))/.10, 0, 1)**.7; g1, _, _ = worley(n, 18, 212); bub = 1-.22*np.exp(-(g1/.22)**2)
    rgb = (np.array((1., .30, .045))*(.18+.50*halo)[..., None]+np.array((1., .62, .20))*(.55*halo**2)[..., None]+np.array((1., .88, .58))*(.75*core)[..., None])*(rim*bub)[..., None]; png(rgb/1.15, 'LampGlass_Glow'); png(mix((.30, .15, .05), (.95, .62, .28), halo), 'LampGlass_Base'); h = .5*np.exp(-(g1/.25)**2)+.3*norm(fbm(n, 2.2, 213)); png(normal(h, 3.5), 'LampGlass_Normal'); one = np.ones((n, n)); png(np.dstack([0*one, one, 0*one, .88-.1*norm(fbm(n, 2, 214))]), 'LampGlass_Mask')
def Energy():
    """soft light conduit: moving-plasma look for strips, rings and inlays"""
    a = norm(fbm(512, 2.2, 221, 1., 1.)); v = 1-step(np.abs(fbm(512, 2.6, 222, lo=3)), 0, .28); png(np.repeat((.55+.25*a+.35*v)[..., None], 3, 2)/1.1, 'Energy_Glow')
def WardenSheet():
    """boss: normal, metallic, occlusion and smoothness worked out from its painted sheet"""
    A = Image.open(PROJ+'/Assets/Textures/Characters/RiftWarden/RW_WardenV2_Albedo.png').convert('RGB').resize((2048, 2048), Image.LANCZOS); a = np.asarray(A)/255.; n = 2048; L = a.mean(2); mx, mn = a.max(2), a.min(2); sat = (mx-mn)/np.maximum(mx, .02); E = np.asarray(Image.open(PROJ+'/Assets/Textures/Characters/RiftWarden/RW_WardenV2_Emission.png').convert('L').resize((2048, 2048)))/255.
    bg = L < .015; soft = lambda s: np.asarray(Image.fromarray((np.where(bg, .15, L)*255).astype('uint8')).filter(ImageFilter.GaussianBlur(s)))/255.; edge = np.clip(L-soft(9), -.3, .3); wear = step(edge, .05, .16)*(sat < .62); line = step(-edge, .035, .11)*(1-bg); tex = norm(fbm(2048, 1.5, 231, lo=24)); big = norm(fbm(2048, 2.5, 232, lo=4))
    h = .55*wear-.75*line+.05*tex; paint = step(sat, .24, .42); metal = np.clip(.90*(1-paint)+.22*paint+.7*wear, 0, 1)*(1-step(E, .1, .3)); sm = .60-.12*tex-.12*big*paint+.10*wear-.22*line; png(normal(h, 1.7), 'RiftWarden_Normal'); png(np.dstack([metal, np.clip(1-.60*line, 0, 1), 0*L, np.clip(sm, .1, .9)]), 'RiftWarden_Mask')
def HoundSheet():
    """hound: flat 4 x 2 swatches, so only metallic and smoothness vary per swatch"""
    m = np.zeros((256, 256, 4)); m[..., 1] = 1; V = {(0, 0): (.92, .62), (0, 1): (0, .7), (0, 2): (0, .7), (0, 3): (.55, .45), (1, 0): (.80, .55), (1, 1): (.25, .62), (1, 2): (.05, .52), (1, 3): (.92, .64)}
    for (r, c), (me, s) in V.items(): m[r*128:r*128+128, c*64:c*64+64, 0] = me; m[r*128:r*128+128, c*64:c*64+64, 3] = s
    png(m, 'VaultHound_Mask')
def DetailWear():
    """fine wear laid over the texture-sheet characters (URP Lit detail map: 0.5 grey = no change)"""
    f = norm(fbm(N, 1.5, 241, lo=14)); a = norm(fbm(N, 2.5, 242)); sc = lines(N, 243, 240); chip = step(norm(fbm(N, 2.1, 244, lo=5))*.65+f*.35, .72, .76); png(np.repeat(np.clip(.5+.13*(f-.5)+.20*(a-.5)+.16*sc-.16*chip, 0, 1)[..., None], 3, 2), 'DetailWear_Base'); png(normal(.12*f+.06*a-.22*sc-.35*blur(chip, 1.2), 4.0), 'DetailWear_Normal')
ALL = [PaintedMetal, ForgedIron, BrushedAlloy, AgedBronze, Polymer, Fabric, Skin, Hair, CarvedLimestone, Bone, Crystal, LampGlass, Energy, WardenSheet, HoundSheet, DetailWear]
if __name__ == '__main__':
    for f in ALL:
        if len(sys.argv) == 1 or f.__name__ in sys.argv[1:]: f()
    print(len(os.listdir(OUT)), 'maps', round(sum(os.path.getsize(f'{OUT}/{x}') for x in os.listdir(OUT))/1e6, 1), 'MB')
