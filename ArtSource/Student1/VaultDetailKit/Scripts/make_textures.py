"""Tileable PBR textures for the Vault detail kit (numpy only, original work, fixed seeds).
BaseColor alpha holds smoothness (URP Lit: Smoothness Source = Albedo Alpha).  python make_textures.py"""
import numpy as np, os
from PIL import Image
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Textures')

def fbm(n, beta, seed, sx=1., sy=1., lo=1):
    r = np.random.default_rng(seed); f = np.fft.fft2(r.standard_normal((n, n)))
    fy = np.fft.fftfreq(n)[:, None] * n * sy; fx = np.fft.fftfreq(n)[None] * n * sx
    k = np.sqrt(fx*fx + fy*fy); k[0, 0] = 1; a = np.where(k < lo, 0, k ** (-beta/2)); a[0, 0] = 0
    v = np.real(np.fft.ifft2(f*a)); return (v - v.mean()) / v.std()

def worley(n, cells, seed, wx=None, wy=None):
    r = np.random.default_rng(seed); p = r.random((cells, cells, 2)); y, x = np.mgrid[0:n, 0:n] / n
    if wx is not None: x = (x + wx) % 1; y = (y + wy) % 1
    cx = np.floor(x*cells).astype(int); cy = np.floor(y*cells).astype(int)
    f1 = np.full((n, n), 9.); f2 = f1.copy(); ident = np.zeros((n, n))
    ids = r.random((cells, cells))
    for j in (-1, 0, 1):
        for i in (-1, 0, 1):
            a = (cx+i) % cells; b = (cy+j) % cells
            d = np.hypot(cx+i+p[b, a, 0]-x*cells, cy+j+p[b, a, 1]-y*cells)
            near = d < f1; f2 = np.where(near, f1, np.minimum(f2, d)); ident = np.where(near, ids[b, a], ident); f1 = np.where(near, d, f1)
    return f1, f2, ident

def norm(v): lo, hi = np.percentile(v, [.5, 99.5]); return np.clip((v-lo)/(hi-lo), 0, 1)
def blur(v, s):
    n = v.shape[0]; f = np.fft.fftfreq(n)*n; g = np.exp(-2*(np.pi*s/n)**2*(f[:, None]**2+f[None]**2)); return np.real(np.fft.ifft2(np.fft.fft2(v)*g))

def save(name, h, rgb, smooth, strength):
    n = h.shape[0]
    dx = (np.roll(h, -1, 1)-np.roll(h, 1, 1))*strength*n/1024; dy = (np.roll(h, -1, 0)-np.roll(h, 1, 0))*strength*n/1024
    N = np.dstack([-dx, dy, np.ones_like(h)]); N /= np.linalg.norm(N, axis=2, keepdims=True)
    Image.fromarray((np.clip(N*.5+.5, 0, 1)*255).astype('uint8')).save(f'{OUT}/{name}_Normal.png')
    cav = np.clip(1 + (h - blur(h, n/64))*1.6, .45, 1.25)[..., None]
    Image.fromarray((np.clip(np.dstack([rgb*cav, smooth]), 0, 1)*255).astype('uint8')).save(f'{OUT}/{name}_BaseColor.png')

def mix(a, b, t): return np.array(a)*(1-t[..., None]) + np.array(b)*t[..., None]

def rock(n=2048):
    wx, wy = fbm(n, 3.2, 1)*.018, fbm(n, 3.2, 2)*.018
    f1, f2, ids = worley(n, 7, 3, wx, wy); g1, g2, idb = worley(n, 19, 4, wx, wy)
    crack = np.clip((f2-f1)*7, 0, 1); small = np.clip((g2-g1)*5, 0, 1)
    strata = norm(fbm(n, 2.6, 5, .22, 1.)); base = norm(fbm(n, 2.5, 6)); fine = norm(fbm(n, 1.5, 7, lo=24))
    h = .34*base + .22*ids + .1*idb + .16*strata + .12*np.sqrt(crack) + .07*np.sqrt(small) + .09*fine
    rgb = mix((.27, .29, .30), (.47, .47, .45), norm(.6*base+.4*strata)); rgb = mix((.0, .0, .0), (1, 1, 1), np.ones((n, n)))*rgb*(.86+.28*ids[..., None])
    mineral = np.clip((norm(fbm(n, 2.8, 8))-.62)*3, 0, 1)*.5; rgb = rgb*(1-mineral[..., None]) + np.array((.20, .33, .35))*mineral[..., None]
    save('VaultRock', h, rgb*(.8+.2*np.sqrt(crack))[..., None], .16+.16*norm(base), 9)

def masonry(n=1024):
    base = norm(fbm(n, 2.4, 11)); fine = norm(fbm(n, 1.2, 12, lo=20)); pits = np.clip((norm(fbm(n, 1.7, 13, lo=9))-.24)*7, 0, 1)
    vein = np.abs(fbm(n, 3.0, 14)); vein = np.clip(vein*9, 0, 1)
    h = .4*base + .22*fine + .26*pits + .12*vein
    rgb = mix((.44, .43, .40), (.64, .62, .56), base)*(.82+.18*pits)[..., None]*(.88+.12*vein)[..., None]
    save('VaultMasonry', h, rgb, .14+.1*base, 6)

def wood(n=1024):
    warp = fbm(n, 3.4, 21, 3., 1.)*.02; y = np.mgrid[0:n, 0:n][0]/n
    ring = .5+.5*np.sin(2*np.pi*(7*(y+warp))+fbm(n, 2.6, 22, 6., 1.)*1.1)
    grain = norm(fbm(n, 1.5, 23, 22., 1., lo=6)); broad = norm(fbm(n, 2.6, 24, 5., 1.)); split = np.clip((norm(fbm(n, 1.9, 25, 26., 1., lo=5))-.16)*8, 0, 1)
    h = .3*ring + .4*grain + .12*broad + .3*split
    rgb = mix((.155, .092, .055), (.40, .25, .145), .45*ring+.35*grain+.2*broad)*(.4+.6*split)[..., None]
    save('VaultWood', h, rgb, .15+.16*grain, 7)

def cloth(n=512):
    y, x = np.mgrid[0:n, 0:n]/n; k = 64
    weave = .5+.25*np.sin(2*np.pi*k*x)*np.sign(np.sin(np.pi*k*y))+.25*np.sin(2*np.pi*k*y); wear = norm(fbm(n, 2.4, 31))
    save('VaultCloth', .5*weave+.5*wear*.3, np.repeat((.62+.38*wear)[..., None], 3, 2)*(.95+.05*weave)[..., None], .08+0*x, 1.5)

def crystal(w=128, h=256):
    r = np.random.default_rng(41); col = np.repeat(r.uniform(.34, 1., 16), w//16)[None]; v = 1-np.arange(h)[:, None]/h      # v = 1 at the tip
    band = .55+.45*np.clip(np.abs(v-.42)*2.4, 0, 1); body = (.30+.75*v**1.6)*band*col; streak = 1+.12*np.sin(v*41+np.repeat(r.random(16)*6, w//16)[None])
    Image.fromarray((np.clip(np.repeat((body*streak)[..., None], 3, 2), 0, 1)*255).astype('uint8')).save(f'{OUT}/VaultCrystal_Glow.png')

rock(); crystal(); masonry(); wood(); cloth(); print(os.listdir(OUT))
