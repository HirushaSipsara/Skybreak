"""Second sound set: recordings in layers. Usage: layers.py <out folder> [name filter]
Sources: CC0 recordings (see recordings.py), and takes of earshot's designs (MIT, github.com/leonxlnx/earshot, commit 613c867), which
are learned from public-domain recordings. The first set (effects.py) is only used as an accent for crystal and energy.
Set SOUND_WORK to the work folder that holds wav/; earshot must be installed. Music stays with music.py.
Writes sources.json beside the out folder: which source is used by which sound. Afterwards run ImportSounds.cs in Unity."""
import sys, os, hashlib
import numpy as np
from scipy import signal as sg
from scipy.io import wavfile
HERE=os.path.dirname(os.path.abspath(__file__)); BASE=os.environ.get('SOUND_WORK',os.path.dirname(HERE)); KIT=os.environ.get('SOUND_KIT',HERE)
sys.path.insert(0,KIT); sys.argv_saved=sys.argv; sys.argv=['x','.']
from kit import *
import effects as old
sys.argv=sys.argv_saved
WAV=os.path.join(BASE,'wav'); CACHE=os.path.join(BASE,'cache'); os.makedirs(CACHE,exist_ok=True)
BANK={}; USED={}; NOW=[None]
def sound(count,target,loop=False,stereo=False):
    def deco(fn): BANK[fn.__name__]=(fn,count,target,loop); return fn
    return deco
# ---------------------------------------------------------------- sources
def level(x):
    w=min(len(x),int(.05*SR)); e=np.convolve(x*x,np.ones(w)/w,'valid'); return np.sqrt(e.max()+1e-12)
def cut(x,a,b,fin=.002,fout=.03):
    x=x[int(a*SR):int(b*SR) if b else None].copy(); i,o=min(len(x)//2,int(fin*SR)),min(len(x)//2,int(fout*SR))
    if i: x[:i]*=np.linspace(0,1,i)
    if o: x[-o:]*=np.linspace(1,0,o)**1.5
    return x
def bend(x,semi):
    if not semi: return x
    k=2**(semi/12); return np.interp(np.arange(0,len(x)-1,k),np.arange(len(x)),x)
def norm(x): return x/level(x)
def start(x,db=-26):
    m=np.abs(x); q=np.where(m>m.max()*10**(db/20))[0]; return x[max(0,q[0]-int(.002*SR)):] if len(q) else x
def note_use(k): USED.setdefault(k,set()).add(NOW[0])
def e(id,s=0,a=0,b=None,semi=0,out=.05,raw=False,**kw):
    """a take of an earshot design, starting at its first sound"""
    key=hashlib.md5(f'{id}|{s}|{sorted(kw.items())}'.encode()).hexdigest(); p=os.path.join(CACHE,key+'.npy'); note_use('earshot '+id)
    if os.path.exists(p): x=np.load(p)
    else:
        from earshot import sounds
        y,_=sounds.render(id,seed=s,check=False,**kw); x=np.asarray(y,float); x=x if x.ndim==1 else x.mean(1); np.save(p,x.astype(np.float32)); 
    x=x.astype(float); x=x if raw else start(x); return norm(bend(cut(x,a,b,.001,out),semi))
_w={}
def w(name,a=0,b=None,semi=0,out=.05,fin=.002):
    note_use('freesound '+name.split('_')[1])
    if name not in _w:
        sr,x=wavfile.read(os.path.join(WAV,name+'.wav')); x=x/32768.; _w[name]=x if x.ndim==1 else x.mean(1)
    return norm(bend(cut(_w[name],a,b,fin,out),semi))
def syn(fn,r,i=0): return norm(np.asarray(fn(r,i),float))      # a quiet accent from the first sound set
def lay(*parts,d=None):
    """(signal, start seconds, dB) layers"""
    y=mix(*[(x,s,10**(g/20)) for x,s,g in parts])
    if d: y=np.concatenate([y,np.zeros(max(0,int(d*SR)-len(y)))])
    return y
def crest(x): 
    k=int(.01*SR); return np.argmax(np.convolve(x*x,np.ones(k),'same'))/SR
def at(x,t,db): return (x,max(0,t-crest(x)),db)                # loudest moment lands at t
def shape(x,pts): return x*np.interp(np.linspace(0,1,len(x)),np.linspace(0,1,len(pts)),pts)
def fall(x,t): return x*np.exp(-np.arange(len(x))/SR/t)
def rise(x,d,p=2.0):
    """the sound turned round and drawn into a build-up of d seconds"""
    y=x[::-1]; y=y[-int(d*SR):] if len(y)>=int(d*SR) else np.concatenate([np.zeros(int(d*SR)-len(y)),y]); return norm(y*np.linspace(0,1,len(y))**p)
def stretch(x,k):
    """longer or shorter without a change of pitch"""
    n=1024; h=n//4; W=np.hanning(n); m=int(len(x)*k); out=np.zeros(m+n*2); g=np.random.RandomState(4); x=np.concatenate([x,np.zeros(n*2)]); o=0
    while o<m:
        i=int(o/k); i=min(max(0,i+g.randint(-h//2,h//2)),len(x)-n); out[o:o+n]+=x[i:i+n]*W; o+=h
    return norm(out[:m])
def hold(x,d,s=5):
    """a steady texture of any length from a short one"""
    g=np.random.RandomState(s); n=min(len(x),int(.35*SR)); h=n//4; W=np.hanning(n); out=np.zeros(int(d*SR)+2*n)
    for o in range(0,int(d*SR)+n,h): i=g.randint(0,max(1,len(x)-n)); out[o:o+n]+=x[i:i+n]*W
    return norm(out[n:n+int(d*SR)])
def loop(x,d,f=1.0):
    n,k=int(d*SR),int(f*SR); y=x[:n+k].copy(); c=np.linspace(0,1,k); y[:k]=y[:k]*np.sqrt(c)+y[n:n+k]*np.sqrt(1-c); return norm(y[:n])
def ringmod(x,f,mixing=.5): return norm(x*(1-mixing)+mixing*x*np.sin(2*np.pi*f*T(len(x)/SR+.01)[:len(x)])*1.4)
def comb(x,ms,g=.6):
    k=int(ms*SR/1000); b=np.array([1.]); a=np.zeros(k+1); a[0]=1; a[k]=-g; return norm(sg.lfilter(b,a,np.concatenate([x,np.zeros(int(.12*SR))])))
def small(x): return bp(x,380,6200)                          # through a little loudspeaker
def far(x,f=1500): return norm(lp(x,f))
def sub(x,f=140): return norm(lp(x,f,3))
def top(x,f=2500): return norm(hp(x,f))
def zap(i=0,semi=0): return w('gun_264779',.12,.36,semi)
STEPS=[(.04,.40),(1.19,1.55),(1.81,2.12),(2.99,3.26),(4.19,4.50),(4.79,5.10),(5.39,5.68),(6.00,6.26)]
def stone(i): a,b=STEPS[i%len(STEPS)]; return w('step_677069',a,b)
def glassy(r,i,semi=0): return norm(lay((e('glass/break',i,0,.9,semi),0,0),(e('ice/crack',i,0,.7,semi*.5),0,-1)))
# ---------------------------------------------------------------- Arc
@sound(6,-24)
def arc_walk(r,i): return lay((stone(i),0,0),(e('step/concrete',i,0,.35,-1),0,-3),(top(e('step/tile',i,0,.3)),0,-14),(e('leather/grab',i,0,.25),.02,-20),(sub(e('dumbbell/place',i,0,.2)),0,-12))
@sound(6,-20.5)
def arc_run(r,i): return lay((stone(i+3),0,0),(e('step/concrete',i+2,0,.3,-2),0,0),(e('step/pebbles',i,0,.22),.01,-14),(top(e('keys/bunch',i,0,.2)),.03,-26),(sub(e('dumbbell/place',i,0,.22)),0,-6))
@sound(3,-14)
def arc_land(r,i): return room(lay((e('land/concrete',i,0,.5,-2),0,0),(e('heavy_drop/floor',i,0,.5),0,-5),(stone(i),.02,-5),(e('step/pebbles',i,0,.4),.03,-12),(e('belt/buckle',i,0,.25),.02,-20)),.08,.8)
@sound(2,-21)
def arc_jump(r,i): return lay((stone(i+1),0,-2),(e('cloth/flag',i,0,.35),.02,-3),(e('whoosh/airy',i,0,.45,2),0,-6),(e('leather/grab',i,0,.2),0,-12))
@sound(2,-15)
def arc_boost(r,i): return room(lay((e('fire/whoosh',i,0,.6,2),0,0),(hp(e('rocket/launch',i,.4,1.0,3),220),0,-6),(e('spray_can/spray',i,0,.35),0,-12),(sub(e('explosion/near',i,0,.4)),0,-14),(top(e('spray_can/spray',i,0,.4)),0,-14),(syn(old.arc_boost,r,i),0,-10)),.12,.9)
@sound(3,-14)
def arc_hurt(r,i): return room(lay((e('punch/body',i,0,.4,-2),0,0),(e('metal/drop',i,0,.3,-3),0,-10),(zap(i,-3),0,-9),(e('brake_drum/hit',i,0,.25,-5),0,-13),(sub(e('heavy_drop/floor',i,0,.3)),0,-4)),.08,.7)
@sound(1,-19)
def heartbeat(r,i): return lp(lay((e('heart/beat',0,0,.75),0,0),(syn(old.heartbeat,r),0,-5)),700)
SHOTS=[(0,.28),(1.0,1.33),(1.94,2.2),(2.96,3.24),(3.92,4.25)]
@sound(5,-11.5)
def rifle(r,i):
    a,b=SHOTS[i]; crack=w('gun_541818',a,b,-1); air=e('gunshot/rifle',i,0,.5,-2); k=r.uniform(-.6,.6)
    y=lay((fall(crack,.07),0,-1),(fall(air,.12),0,-4),(fall(w('gun_450768',0,.6,2+k),.16),0,-3),(fall(w('gun_466867',0,.45,-4+k),.10),0,-9),(fall(sub(e('explosion/near',i,0,.4),190),.08),0,-4),(top(w('gun_94118',.03,.2,3)),.075,-16),(fall(top(air,1800),.05),0,-11),(far(e('explosion/far',i,0,.9),1200),.05,-17))
    return drive(room(y*.5,.10,1.1,3600),1.3)
@sound(1,-19)
def reload_out(r,i): return room(lay((w('gun_94119',.03,.18,-2),0,-2),(w('gun_678456',.03,.56,-2),.03,-4),(e('can/open',0,0,.35),.05,-13),(e('gun/reload',0,0,.4),.22,0),(e('drawer/wood',1,0,.25,3),.2,-16)),.06,.5)
@sound(1,-17)
def reload_in(r,i): return room(lay((w('gun_94118',.02,.2,-3),0,0),(e('gun/reload',1,0,.5),.02,-3),(e('lock/latch',0,0,.25,-3),.14,-4),(sub(e('dumbbell/place',0,0,.2)),0,-6),(w('gun_678455',.5,1.1,2),.18,-13),(syn(old.reload_in,r),0,-17)),.06,.6)
@sound(3,-22)
def hit_confirm(r,i): return lay((top(e('glass/tap',i,0,.10,2-i),1500),0,0),(top(e('clip/snap',i,0,.06)),0,-6),(e('knuckles/crack',i,0,.06),0,-9))
@sound(1,-17)
def kill_confirm(r,i): return room(lay((e('anvil/strike',0,0,.6,3),0,-5),(e('glass/break',1,0,.5,-2),0,-6),(e('heavy_drop/floor',0,0,.3),0,0),(syn(old.kill_confirm,r),0,-9)),.12,.9)
# ---------------------------------------------------------------- interface: small real switches and stone
@sound(3,-28)
def ui_move(r,i): return lay((e('switch/small',i,0,.12,1),0,0),(e('tap/fingertip',i,0,.15),0,-4),(top(e('glass/tap',i,0,.2)),0,-18))
@sound(1,-18)
def ui_select(r,i): return room(lay((e('switch/lamp',0,0,.3,-2),0,0),(sub(e('dumbbell/place',1,0,.25)),0,-2),(e('note/harp',0,0,1.4,pitch='D5') if HAS('note/harp') else syn(old.ui_select,r),.01,-11)),.15,1.1)
@sound(6,-32)
def ui_type(r,i): return lay((e('keyboard/mechanical',i,0,.09,1),0,0),(e('typewriter/key',i,0,.08,2),0,-9))
@sound(1,-20)
def ui_page(r,i): return room(lay((e('page/turn',0,0,.6),0,0),(e('whoosh/low',0,0,.7),0,-7),(e('book/shut',0,0,.3,-3),.34,-5)),.12,1.0)
def harp(ns,step,decay=.0): return lay(*[(e('note/harp',k,0,2.6,pitch=n),k*step,-.5*k) for k,n in enumerate(ns)]) if HAS('note/harp') else None
@sound(1,-18)
def objective(r,i): return room(lay((harp(['D4','A4','D5'],.15),0,0),(syn(old.objective,r),0,-3),(e('timpani/hit',0,0,1.4),0,-4),(top(e('cymbal/orchestral',0,0,1.4),3500),.02,-24)),.22,1.8)
@sound(1,-18)
def lock_seal(r,i): return room(lay((e('lock/latch',1,0,.4,-5),0,0),(e('gate/metal',0,0,.7,-3),0,-4),(sub(e('heavy_drop/floor',0,0,.5)),.02,-1),(e('chain/rattle',0,0,.5),.05,-14)),.2,1.4)
@sound(1,-14)
def lock_open(r,i): return room(lay((e('lock/key',0,0,.5,-4),0,-3),(e('switch/industrial',1,0,.4,-5),.12,-1),(e('heavy_drop/floor',1,0,.8,-3),.18,0),(e('gate/metal',1,0,1.0,-4),.2,-5),(harp(['A4','E5','A5'],.13),.22,-7),(sub(e('explosion/far',0,0,1.2)),.18,-3)),.24,1.9)
@sound(1,-13)
def victory(r,i): return room(lay((harp(['D4','A4','D5','F#5','A5','D6'],.17),0,-2),(e('timpani/hit',1,0,2.5),0,-1),(e('roll/timpani',0,0,1.2),0,-13),at(e('cymbal/orchestral',0,0,3.4),1.0,-9),(e('timpani/hit',2,0,2.5,5),1.0,0),(e('brass/low',0,0,2.6,0),1.0,-8),(syn(old.victory,r),0,-10)),.28,2.4)
@sound(1,-14)
def defeat(r,i): return room(lay((e('bass_drum/orchestral',0,0,2.2),0,0),(e('gong/hit',0,0,3.4,-5),0,-5),(e('brass/low',1,0,2.8,-3),.05,-5),(sub(e('explosion/far',1,0,2)),0,-3),(syn(old.defeat,r),0,-9)),.28,2.4)
# ---------------------------------------------------------------- Relay: a small machine with a voice
@sound(1,-26,True)
def relay_hover(r,i): return loop(lay((hold(bp(e('hard_drive/spin',0),150,5000),5.2),0,0),(hold(bp(e('drill/electric',0,.2,1.0,-7),120,1800),5.2,3),0,-9),(hold(top(e('blow/puff',0)),5.2,8),0,-18)),4)
def droid(x,i): return room(lay((norm(small(drive(x,1.4))),0,0),(comb(norm(small(x)),3.1,.5),0,-9),(e('camera/shutter',i,0,.12,4),0,-19),(small(e('drill/electric',i,.1,.32,7)),.02,-22)),.05,.5)
@sound(6,-24)
def relay_chirp(r,i): return droid(syn(old.relay_chirp,r,i),i)
@sound(1,-20)
def relay_alert(r,i): return droid(syn(old.relay_alert,r),1)
@sound(1,-20)
def relay_hurt(r,i): return room(lay((droid(syn(old.relay_hurt,r),2),0,-3),(zap(0,2),0,-4),(e('can/drop',0,0,.4),.01,-3)),.06,.5)
@sound(4,-18)
def relay_shot(r,i): return room(lay((fall(w('gun_214990',[.28,2.19,4.46,2.19][i],[.66,2.65,4.83,2.65][i],[0,0,0,2][i]),.14),0,0),(fall(e('cap_gun/shot',i,0,.25),.05),0,-3),(fall(w('gun_440146',.06,.6,4),.09),0,-6),(sub(e('punch/body',i,0,.2)),0,-7)),.12,.8)
@sound(1,-17)
def relay_heal(r,i): return room(lay((harp(['C5','E5','G5','C6','E6'],.085),0,-6),(e('swell/air',0,0,1.4),0,-10),(top(e('glass/cheers',0,0,.8),2500),.3,-17),(syn(old.relay_heal,r),0,2)),.2,1.7)
# ---------------------------------------------------------------- Vault hound: an animal inside a machine
SNARL=[(32.13,33.70),(36.67,38.39),(38.69,39.75)]
def beast(x,f=93): return norm(lay((x,0,0),(ringmod(x,f,.9),0,-9),(comb(x,2.3,.55),0,-10)))
@sound(3,-17.5)
def hound_growl(r,i): return room(lay((beast(w('roar_620563',*SNARL[i],3),70),0,0),(w('roar_489901',.4,1.9,2+i),0,-7),(e('bear/growl',i,0,1.4),0,-15),(small(hold(e('drill/electric',i,.2,.9,-9),1.2)),0,-24)),.07,.8)
@sound(3,-13)
def hound_bark(r,i): return room(lay((e('dog/bark',[3,2,0][i],0,.5,-2),0,0),(beast(e('dog/bark',[3,2,0][i],0,.5,-2),120),0,-10),(w('roar_487513',.2,.6,3),0,-12)),.10,.9)
@sound(2,-12.5)
def hound_lunge(r,i): return room(lay((beast(w('roar_487513' if i else 'roar_489901',.15,.95,4),110),0,0),(e('dog/bark',i+2,0,.4,-5),.03,-4),(e('whoosh/heavy',i,0,.7),.08,-5),(e('trap/snap',i,0,.2),.42,-6)),.12,1.0)
@sound(1,-14)
def hound_down(r,i): return room(lay((shape(beast(w('roar_487513',.2,1.6,1)),[1,1,.6,.2,0]),0,-1),(e('metal/drop',0,0,.9,-4),.38,0),(e('heavy_drop/floor',0,0,.6),.36,-1),(zap(0,-4),.4,-9),(e('chain/rattle',1,0,.7),.45,-11)),.14,1.2)
@sound(1,-16)
def hound_hurt(r,i): return room(lay((beast(e('dog/small',0,0,.4,-3),150),0,0),(e('brake_drum/hit',0,0,.3,3),0,-5),(zap(0,3),0,-10)),.08,.7)
@sound(6,-26)
def hound_step(r,i): return lay((e('step/tile',i,0,.2,2),0,0),(e('nail/drop',i,0,.08,-7),.004,-11),(top(e('dice/throw',i,0,.08)),.012,-16),(sub(e('tap/fingertip',i,0,.1),300),0,-6))
# ---------------------------------------------------------------- Disruptor: walking siege machine
def motor(i,d,semi): return norm(shape(hold(bp(e('drill/electric',i,.15,1.0,semi),120,5000),d,i),[0,1,.95,.9,0]))
@sound(5,-17.5)
def disruptor_step(r,i): return room(lay((e('dumbbell/place',i,0,.5,-5),0,0),(e('car_door/slam',i,0,.4,-4),0,-3),(e('metal/drop',i,0,.3,-6),0,-10),(sub(e('explosion/far',i,0,.5)),0,-5),(motor(i,.2,-6),.08,-19),(e('step/pebbles',i,0,.3),.02,-14)),.1,.9)
@sound(3,-28)
def disruptor_servo(r,i): return motor(i,[.3,.42,.25][i],[-4,-6,-2][i])
@sound(1,-14)
def disruptor_charge(r,i):
    d=1.4; u=np.linspace(0,1,int(d*SR)); buzz=hold(w('gun_93979',5.6,9.8),d); return lay((buzz*u**2.6,0,-2),(rise(e('pass/jet',0,0,3),d,2.6),0,-4),(rise(e('cymbal/reverse',0)[::-1],d,1.2),0,-9),(syn(old.disruptor_charge,r)[:len(u)],0,-5),(top(hold(zap(),d))*u**2,0,-15))
@sound(2,-10.5)
def disruptor_pulse(r,i): return drive(room(lay((e('explosion/near',i,0,1.4,1),0,0),(w('gun_160880',0,1.5,-2+i),0,-3),(e('thunder/crack',i,0,1.2),0,-5),(zap(i,-2),0,-5),(sub(e('bass_drum/orchestral',i,0,.8)),0,-1),(top(w('gun_93979',1.31,2.24)),.02,-14))*.45,.18,1.5),1.3)
@sound(1,-18)
def disruptor_alert(r,i): return room(lay((shape(e('ship_horn/blast',0,.1,.75,5),[0,1,1,.7,0]),0,0),(motor(1,.45,-3),0,-9),(syn(old.disruptor_alert,r),0,0)),.15,1.1)
@sound(3,-16)
def metal_hurt(r,i): return room(lay((e('anvil/strike',i,0,.35,-4),0,-4),(e('brake_drum/hit',i,0,.35,-2),0,0),(top(e('grinder/angle',i,.3,.6)),0,-16),(e('punch/body',i,0,.2),0,-5)),.09,.8)
@sound(1,-13)
def disruptor_down(r,i):
    d=1.2; m=hold(e('drill/electric',0,.2,1),d*1.0); n=len(m); f=np.linspace(1,.18,n); wind=norm(np.interp(np.cumsum(f),np.arange(n),m)*np.linspace(1,.3,n)); return room(lay((wind,0,-7),(zap(0,-5),.05,-8),(zap(0,-1),.4,-11),(e('explosion/near',2,0,1.2),.75,-1),(e('metal/drop',2,0,1.0,-6),.76,-2),(e('car_door/slam',0,0,.5,-6),.75,0),(e('glass/break',3,0,.7,-5),.9,-15)),.16,1.5)
# ---------------------------------------------------------------- Crystal warden
@sound(1,-28,True)
def warden_hum(r,i): return lay((syn(old.warden_hum,r),0,0),(loop(hold(bp(e('gong/hit',0,.5,3.5,7),200,3000),5.2),4),0,-4))
@sound(1,-18)
def warden_charge(r,i): return lay((rise(glassy(r,1,3),.9,1.6),0,0),(rise(e('swell/gong',0,0,1.6,7)[::-1],.9,1.2),0,-4),(syn(old.warden_charge,r)[:int(.9*SR)],0,-4))
@sound(3,-14)
def warden_shot(r,i): return room(lay((e('ice/crack',i,0,.5,2),0,0),(fall(w('gun_466867',0,.48,1+i),.12),0,-3),(e('glass/tap',i,0,.8,4),0,-8),(sub(e('punch/body',i,0,.3)),0,-4)),.16,1.2,5200)
@sound(1,-19)
def warden_alert(r,i): return room(lay((e('glass/tap',0,0,1.0,3),0,0),(e('glass/tap',1,0,1.0,8),.13,-1),(syn(old.warden_alert,r),0,0)),.18,1.3,5200)
@sound(4,-15)
def crystal_hit(r,i): return room(lay((e('ice/crack',[0,2,0,2][i],0,.4,3+i),0,0),(fall(e('glass/break',i,0,.5,3),.14),0,-5),(e('hammer/nail',i,0,.15,-2),0,-10)),.09,.9,5200)
@sound(1,-11)
def crystal_shatter(r,i): i=i%3; return room(lay((e('glass/break',i,0,1.6,-3),0,0),(e('glass/break',i+1,0,1.4,2),.02,-3),(e('ice/crack',i,0,1.0,-5),0,-2),(e('explosion/near',i,0,1.2),0,-3),(sub(e('bass_drum/orchestral',0,0,.8)),0,-2)),.18,1.8,5200)
# ---------------------------------------------------------------- Rift Warden
@sound(5,-12)
def boss_step(r,i): return room(lay((e('heavy_drop/floor',i,0,.9,-6),0,0),(e('explosion/far',i,0,1.2,-2),0,-4),(e('metal/drop',i,0,.5,-10),.01,-9),(e('step/pebbles',i,0,.5,-5),.04,-9),(e('hammer/drop',i,0,.4,-7),0,-5),(motor(i,.4,-11),.16,-21)),.18,1.6,3400)
@sound(2,-10)
def boss_cannon(r,i): return drive(room(lay((w('gun_194312',0,1.8,-2-i),0,0),(e('explosion/near',i,0,1.6,-2),0,-1),(w('gun_160880',0,1.6,-5),0,-5),(sub(e('bass_drum/orchestral',1,0,1)),0,0))*.45,.2,1.8),1.3)
@sound(3,-12)
def boss_slash(r,i): return room(lay(at(e('sword/swing',i,0,.8,-4),.25,0),at(e('whoosh/heavy',i,0,1.0,-3),.25,-2),(e('sword/draw',i,0,.8,-3),.12,-9),at(e('whoosh/plank',i,0,.6,-5),.26,-5),(sub(e('explosion/far',i,0,.5)),.2,-9)),.16,1.3)
@sound(2,-12)
def boss_teleport(r,i):
    if i==0: return room(lay((rise(e('thunder/crack',0,0,1.4),.85,1.6),0,-1),(rise(w('gun_160880',0,1.6,3),.85,1.4),0,-4),(e('explosion/near',0,0,1.0),.82,-1),(glassy(r,1,2),.82,-9),(syn(old.boss_teleport,r,0),0,-10)),.2,1.7)
    return room(lay((e('thunder/crack',1,0,1.4,2),0,-1),(e('explosion/near',1,0,1.2,-1),0,0),(w('gun_152322',0,1.0,3),0,-9),(glassy(r,2,1),.02,-8),(syn(old.boss_teleport,r,1),0,-11)),.2,1.7)
def roar(semi,a=0,b=None): return w('roar_347410',.26,3.6,semi)
@sound(1,-9.5)
def boss_armbreak(r,i): return drive(room(lay((e('explosion/near',2,0,1.8),0,0),(e('metal/drop',0,0,1.4,-7),.02,-2),(e('car_door/slam',1,0,.6,-7),0,-1),(e('glass/break',0,0,1.4,-2),.05,-6),(e('chain/rattle',0,0,1.4,-4),.3,-12),(e('tree/fall',0,.3,2.0),.1,-9),(w('roar_620563',7.28,9.3,-3),.18,-3))*.45,.2,2.0),1.3)
@sound(1,-10.0)
def boss_core(r,i): return room(lay((rise(e('gong/hit',0,0,2),.9,1.4),0,-5),(rise(e('cymbal/orchestral',0,0,2),.9,1.8),0,-11),(e('gong/hit',1,0,3.2,-4),.9,-1),(e('explosion/near',0,0,1.4,-2),.9,0),(glassy(r,0,-1),.92,-7),(syn(old.boss_core,r),0,-3)),.22,2.2)
@sound(1,-8.5)
def boss_slam(r,i): return drive(room(lay((e('explosion/near',0,0,2.0,-4),0,0),(e('heavy_drop/floor',0,0,1.4,-7),0,0),(e('hammer/drop',0,0,.5,-6),0,-5),(e('tree/fall',0,.5,2.2,-3),.06,-10),(e('thunder/roll',0,0,2.4,-2),.05,-9),(e('step/pebbles',2,0,.6,-6),.1,-9),(sub(e('bass_drum/orchestral',0,0,1.6,-3)),0,1))*.42,.22,2.2,3400),1.3)
@sound(1,-11)
def boss_roar(r,i): return drive(room(lay((shape(w('roar_487513',.08,2.05,-5),[1,1,.9,.5,0]),0,0),(shape(w('roar_620563',17.59,20.14,-3),[1,1,.8,0]),.04,-2),(w('roar_489901',.19,2.4,-5),.06,-3),(w('roar_328538',.56,4.2),0,-7),(ringmod(w('roar_620563',11.73,14.08,-4),55,.7),.03,-10),(far(e('explosion/far',0,0,1.6)),0,-9))*.45,.24,2.4,3600),1.3)
def awaken(r):
    d=4.6; n=int(d*SR); u=np.linspace(0,1,n); end=np.minimum(1,(1-u)*9); f=lambda x:np.concatenate([x,np.zeros(n)])[:n]
    return lay((f(syn(old.boss_awaken,r)),0,0),(f(hold(e('roll/timpani',0),d))*u**2*end,0,-7),(f(hold(e('brass/low',0,.2,2.4),d,2))*u**1.5*end,0,-6),(f(w('roar_399361',1.64,6.3))*(.3+.7*u)*end,0,-7),(f(rise(e('cymbal/orchestral',0,0,3),d,2.4))*end,0,-7))
@sound(1,-16)
def boss_awaken(r,i): return awaken(r)
@sound(1,-8)
def boss_down(r,i): return drive(room(lay((shape(w('roar_620563',3.63,6.88,-6),[1,1,.7,.35,0]),0,-1),(e('explosion/near',1,0,2.0,-3),.1,0),(e('metal/drop',1,0,1.4,-9),.15,-4),(e('tree/fall',0,.2,3.0,-4),.2,-8),(e('heavy_drop/floor',2,0,1.2,-6),.95,2),(sub(e('bass_drum/orchestral',0,0,1.6,-3)),.95,0),(e('glass/break',2,0,1.6,-3),1.0,-8),(e('thunder/roll',1,0,3),.2,-9))*.45,.22,2.4),1.3)
# ---------------------------------------------------------------- the vault
@sound(1,-15)
def gate_move(r,i): return room(lay((shape(hold(e('garage_door/open',0,.3,2.5,-3),1.5),[.4,1,1,1,.7]),0,0),(e('chain/rattle',0,0,1.5,-3),0,-3),(shape(hold(e('step/pebbles',1,0,.5,-6),1.5),[.3,1,1,1,.4]),0,-8),(sub(hold(e('thunder/roll',0,.2,2.5),1.5)),0,-5)),.16,1.5)
@sound(1,-12)
def gate_stop(r,i): return room(lay((e('gate/metal',0,0,1.0,-5),0,-1),(e('heavy_drop/floor',0,0,1.0,-5),0,0),(e('car_trunk/slam',0,0,.6,-5),0,-2),(e('step/pebbles',3,0,.6,-3),.05,-11),(sub(e('explosion/far',2,0,1)),0,-2)),.2,1.7)
@sound(5,-16)
def crate_hit(r,i): return room(lay((e('knock/hollow',i,0,.35,-4),0,0),(e('drawer/wood',i,0,.35,-4),0,-3),(e('land/wood',i,0,.4,-2),0,-2),(e('hammer/drop',i,0,.2),0,-13),(e('twigs/snap',i,0,.2,-4),.005,-12)),.07,.7)
@sound(2,-22)
def crate_drag(r,i): return norm(lay((shape(hold(e('saw/wood',i,.1,1.0,-9),.6),[0,1,1,.7,0]),0,-3),(shape(hold(e('broom/sweep',i,0,.6,-6),.6),[0,1,1,.8,0]),0,0),(e('door/creak',i,0,.5,-6),.03,-10)))
@sound(1,-22)
def crate_pick(r,i): return lay((e('knock/hollow',1,0,.2,-1),.02,-3),(e('cloth/rustle',0,0,.35),0,0),(e('drawer/wood',2,0,.2),0,-4))
@sound(1,-19)
def crate_throw(r,i): return lay((e('whoosh/plank',0,0,.5,-1),0,0),(e('cloth/flag',0,0,.3),0,-7),(e('knock/hollow',2,0,.15),0,-9))
DRIPS=[(1.82,4.0),(4.83,6.5),(8.31,9.8),(10.76,12.2),(6.64,7.44)]
@sound(6,-23)
def drip(r,i): return room(lay((e('water/plop',[2,2,1,2,3,2][i],0,.4,[0,4,5,8,6,-3][i]),0,0),(syn(old.drip,r,i),0,-5)),.30,2.0,5200)
@sound(3,-20)
def cave_shift(r,i): return room(lay((shape(far(e('thunder/roll',1,.1+.4*i,3.6+.4*i,-4),700),[0,.6,1,.7,0]),0,0),(shape(e('tree/fall',i,.4,2.4,-7),[0,1,.7,.4,0]),.5,-14),(e('step/pebbles',i,0,.6,-3),1.2,-13),(e('hammer/drop',i,0,.3,-9),1.0,-15)),.35,2.6,2800)
@sound(1,-30,True)
def torch(r,i): return loop(bp(e('fire/camp',0,0,None,raw=True,dur=8),90,9000),5)
@sound(1,-30,True)
def crystal_sing(r,i): return lay((syn(old.crystal_sing,r),0,0),(loop(hold(bp(e('gong/hit',2,.8,4,12),500,5000),10),8),0,-7))
# ---------------------------------------------------------------- the aurora bloom and his crystal form
@sound(6,-23)
def bloom_tinkle(r,i): return room(lay((top(e('glass/tap',i,0,.6,5+i),1200),0,0),(top(e('ice/cubes',i,0,.4,3),2000),.03,-5),(syn(old.bloom_tinkle,r,i),0,-7)),.10,.9,6500)
@sound(1,-27,True)
def bloom_hum(r,i): return lay((syn(old.bloom_hum,r),0,0),(loop(hold(bp(e('gong/hit',1,.8,4,3),150,2500),10),8),0,-4))
@sound(1,-14)
def crystal_charge(r,i): return lay((rise(glassy(r,0,1),.86,1.4),0,0),(rise(e('swell/cymbal',0)[::-1],.86,1.0),0,-6),(top(hold(e('ice/cubes',0),.86))*np.linspace(0,1,int(.86*SR))**2,0,-9),(syn(old.crystal_charge,r)[:int(.86*SR)],0,-6))
@sound(4,-12)
def crystal_shot(r,i): return room(lay((e('swish/fast',i,0,.4,-1),0,0),(e('whoosh/stick',i,0,.45,1),0,-2),(fall(e('glass/break',i,0,.6,4),.16),0,-3),(fall(e('ice/crack',i,0,.4,5),.08),0,-7),(e('crossbow/shot',i,0,.25),0,-9),(sub(e('punch/body',i,0,.3)),0,-6),(syn(old.crystal_shot,r,i),0,-8)),.12,1.1,5600)
@sound(1,-13)
def petal_rise(r,i): return room(lay((rise(e('whoosh/spin',0,0,1.4),1.05,.8),0,-2),(top(shape(hold(e('glass/cheers',0),1.05),[.2,.6,1,1])),0,-6),(rise(e('swell/gong',0,0,2,5)[::-1],1.05,1),0,-5),(harp(['D5','F5','A5','D6','F6'],.12),.1,-9),(syn(old.petal_rise,r),0,0)),.18,1.5,6200)
@sound(3,-13)
def petal_shot(r,i): return room(lay((e('swish/fast',i,0,.4),0,0),(e('whoosh/stick',i+1,0,.4,3),0,-3),(syn(old.petal_shot,r,i),0,-4),(e('sword/cut',i,0,.5,3),0,-5),(e('glass/tap',i,0,.6,6),.01,-5),(e('arrow/hit',i,0,.2),0,-9)),.14,1.2,6000)
@sound(1,-11)
def rift_crack(r,i): return room(lay(at(e('whoosh/heavy',0,0,.8),.32,-4),(e('explosion/near',2,0,1.0,-1),.45,-1),(e('ice/crack',2,0,1.0,-7),.45,0),(e('hammer/drop',1,0,.4,-6),.45,-4),(shape(hold(e('ice/crack',1,0,.8,-3),.55),[.3,.6,1]),.46,-5),(shape(hold(e('tree/fall',0,.5,2,-2),.55),[.4,.8,1]),.46,-9),(syn(old.rift_crack,r),0,-12)),.18,1.7,4600)
@sound(4,-12)
def spike_burst(r,i): return room(lay((e('ice/crack',i,0,.7,-4),0,0),(e('glass/break',i,0,.8,-4),0,-4),(e('explosion/near',i,0,.6,1),0,-4),(e('step/pebbles',i,0,.4,-4),.03,-8)),.13,1.3,5000)
@sound(2,-11.5)
def crystal_sweep(r,i): return room(lay((syn(old.crystal_sweep,r,i),0,-4),(e('sword/draw',i,0,.5,2),.04,-9),at(e('sword/swing',i,0,.7,-2),.70,0),at(e('whoosh/heavy',i+1,0,.9),.69,-1),(e('glass/tap',i,0,.8,1),.69,-8),(e('ice/crack',i,0,.4),.70,-7),d=1.1),.16,1.5,5600)
@sound(3,-13.5)
def crystal_break(r,i): return room(lay((e('glass/break',i,0,.9,3),0,0),(e('bulb/burst',i,0,.4),0,-3),(e('ice/crack',i,0,.4,5),0,-4)),.10,1.0,5600)
# ---------------------------------------------------------------- the Sunlance
@sound(4,-12)
def lance_shot(r,i): return drive(room(lay((fall(hp(w('gun_440146',.06,.9,1+.4*i),180),.16),0,0),(fall(w('gun_232936',[.21,3.04,4.85,8.55][i],[.9,3.9,5.8,9.2][i],3),.12),0,-3),(fall(w('gun_541818',*SHOTS[i],2),.05),0,-5),(fall(sub(e('explosion/near',i,0,.4),180),.07),0,-12),(syn(old.lance_shot,r,i),0,-6),(e('glass/tap',i,0,.4,7),0,-10),(fall(top(e('ice/crack',i,0,.3,5)),.07),0,-9))*.5,.12,1.1,4800),1.2)
@sound(1,-12.5)
def seed_fall(r,i): return room(lay((shape(hold(e('fire/whoosh',0),1.95),[.2,.6,1]),0,-3),(harp(['D6','A5','F#5','D5','A4','F#4'],.27),.1,-9),(rise(e('cymbal/orchestral',0,0,2),1.9,2),0,-12),(e('heavy_drop/floor',1,0,.8),1.9,-1),(glassy(r,2,2),1.9,-5),(e('gong/hit',0,0,2.4,3),1.9,-6),(syn(old.seed_fall,r),0,0)),.2,2.0,6000)
@sound(1,-11)
def lance_grow(r,i): return room(lay((shape(hold(e('ice/crack',0,0,1.2,1),.95),[.3,.6,1]),0,-3),*[(e('ice/crack',k,0,.2,k),.06+.11*k,-6+.5*k) for k in range(8)],(rise(e('swell/cymbal',0)[::-1],.95,1.2),0,-7),(e('gun/reload',0,0,.4),.9,-6),(e('explosion/near',1,0,1.0,2),.95,-3),(e('gong/hit',1,0,2.4,5),.95,-5),(harp(['D4','F#4','A4','D5'],.02),.95,-3),(syn(old.lance_grow,r),0,-4)),.18,1.9,6000)
@sound(1,-17)
def lance_ready(r,i): return room(lay((harp(['D5','F#5','A5','D6'],.075),0,-6),(top(e('glass/tap',0,0,.8,7)),.22,-9),(syn(old.lance_ready,r),0,2)),.18,1.5,6500)
@sound(1,-10)
def lance_beam(r,i):
    n=int(1.25*SR); u=np.linspace(0,1,n); body=np.clip(u*30,0,1)*np.clip((1-u)*6,0,1); g=lambda x:np.concatenate([x,np.zeros(n)])[:n]*body
    return drive(room(lay((rise(e('fire/whoosh',1),.35,1.5),0,-5),(rise(e('swell/air',0),.35,1),0,-6),(e('explosion/near',0,0,1.0,1),.35,-1),(g(norm(hp(w('gun_152322',.2,3.0,5),160))),.35,-1),(g(hold(w('gun_550379',2.0,5.8,4),1.4)),.35,-5),(g(hold(e('rocket/launch',0,.5,2.5,3),1.4)),.35,-4),(g(top(hold(w('gun_93979',5.6,9.8,3),1.4))),.35,-10),(syn(old.lance_beam,r),0,-6),(e('gong/hit',1,0,2,5),1.5,-9))*.42,.16,1.7,5600),1.25)
# ---------------------------------------------------------------- the scene of the flower: his transformation, beat by beat
CLIMB,ENTER,EXIT,SHUT,BURST,DROP,LAND,END=1.9,2.95,5.15,7.2,8.8,10.75,11.2,14.1
@sound(1,-7.5)
def bloom_scene(r,i):
    d=END+1.4; n=int(d*SR); base=old.bloom_scene(seed('bloom_scene',0),0)[:n]; base=base/level(base.mean(1))
    before=lay((shape(hold(e('swell/air',0),ENTER),[.1,.4,1]),0,-8),(rise(e('thunder/roll',0,0,4),ENTER,1),0,-6),(e('explosion/near',0,0,1.4),ENTER,-3),(shape(hold(e('fire/whoosh',0),EXIT-ENTER),[1,.7,1]),ENTER,-5),(shape(hold(e('pass/jet',0),EXIT-ENTER),[.6,1,1]),ENTER,-8),(e('gong/hit',0,0,4,-3),EXIT,-4),(e('explosion/far',0,0,2),EXIT,-3),(shape(hold(top(e('glass/cheers',0)),SHUT-EXIT),[1,.6,.3]),EXIT,-14),
        *[(e('ice/crack',k,0,.4,-5+k*.5),SHUT+.15+1.15*(k/9)**.8,-9+.7*k) for k in range(9)],(rise(e('cymbal/orchestral',0,0,3),BURST-.12-SHUT,1.6),SHUT,-6),(rise(glassy(r,0,-2),BURST-.12-SHUT,2),SHUT,-6))
    cutoff=int((BURST-.12)*SR); before=before[:cutoff+int(.05*SR)]; before[cutoff:]*=np.linspace(1,0,len(before)-cutoff)
    after=lay((crystal_shatter(r,0)/level(crystal_shatter(r,0)),BURST,3),(e('glass/break',2,0,2,-1),BURST+.05,-3),(e('explosion/near',1,0,2.2,-3),BURST,3),(e('gong/hit',1,0,4,0),BURST,-5),at(e('whoosh/heavy',0,0,1.0,-3),LAND-.06,-2),(norm(boss_slam(r,0)),LAND,4),(glassy(r,1,-2),LAND+.02,-6))
    x=lay((before,0,-3),(after,0,-1),d=d)[:n]; y=base*10**(-5/20); left=x+.22*sg.fftconvolve(x,cave(2.4,5200,11))[:n]; right=x+.22*sg.fftconvolve(x,cave(2.4,5200,12))[:n]
    y=y+np.stack([left,right],1); k=int(1.2*SR); y[-k:]*=np.linspace(1,0,k)[:,None]**2; return y
# ---------------------------------------------------------------- the air of the cave
@sound(1,-33,True)
def cave_wind(r,i):
    a=loop(lp(w('cave_530161',44,70),1600),20,3); b=loop(w('cave_512513',2,30),20,3); c=loop(lp(w('cave_512513',8,32),2600),20,3); q=loop(hp(w('cave_530161',80,106),90),20,3); return np.stack([a*.6+b*.5,q*.6+c*.5],1)
# more air and less mud where a layer is dark by nature (dB below 220 Hz, above 1.4 kHz)
TILT={'arc_walk':(-4,3),'boss_roar':(-5,10),'boss_awaken':(-5,7),'boss_down':(-5,7),'boss_slam':(-1,4),'gate':(-2,2),'cave_shift':(-2,3),'hound_growl':(-6,7),'defeat':(-3,2),'disruptor_step':(-3,7),'disruptor_pulse':(-3,8),'boss_cannon':(-2,2),'rifle':(-3,5),'lance_shot':(-6,6),'lance_beam':(-6,8),'arc_boost':(-5,6),'arc_hurt':(-3,6),'relay_shot':(-2,8),'crate_hit':(-1,7),'boss_armbreak':(-4,5),'boss_step':(-2,6),'disruptor_alert':(-4,6),'hound_bark':(0,5),'boss_teleport':(-2,4),'lock_open':(-4,5),'boss_slash':(-4,2),'crystal_sweep':(-3,4),'crystal_shot':(-4,3),'boss_core':(-1,5),'arc_run':(-2,6),'arc_jump':(0,6)}
PROMPT={'ui_move','ui_select','ui_type','reload_in','reload_out','hit_confirm','kill_confirm','rifle','lance_shot','relay_shot','warden_shot','arc_walk','arc_run','arc_land','arc_hurt','boss_cannon','crystal_hit','crystal_break','metal_hurt','crate_hit','hound_step','disruptor_step','boss_step'}   # must sound at once
_has=None
def HAS(id):
    global _has
    if _has is None:
        from earshot.sounds import registry
        try: registry.get('note/harp'); _has={'note/harp'}
        except Exception as x: print('no note/harp:',x); _has=set()
    return id in _has
if __name__=='__main__':
    OUT=sys.argv[1]; F=sys.argv[2] if len(sys.argv)>2 else ''; os.makedirs(OUT,exist_ok=True); bad=0; done=0
    for name,(fn,count,target,lp_) in BANK.items():
        if F and not any(f in name for f in F.split(',')): continue
        NOW[0]=name
        for i in range(count):
            try:
                x=np.asarray(fn(seed(name,i),i),float)
                for k,v in TILT.items():
                    if name.startswith(k) and x.ndim==1: x=tilt(x,*v)
                if lp_:      # filters run round the seam, so that the end still meets the beginning
                    k=len(x); y=finish(np.concatenate([x,x,x]),target,0,False); x=y[k:2*k]
                else:
                    if name in PROMPT: x=start(x,-14)
                    x=finish(x,target,.012,True); k=int(.0015*SR); x[:k]=(x[:k].T*np.linspace(0,1,k)).T
                save(os.path.join(OUT,f'{name}_{i+1}.wav' if count>1 else f'{name}.wav'),x); done+=1
            except Exception as ex: bad+=1; print('FAIL',name,i,type(ex).__name__,str(ex)[:200])
    print('rendered',done,'failed',bad)
    import json; p=os.path.join(OUT,'..','sources.json'); q=json.load(open(p)) if os.path.exists(p) else {}
    for k,v in USED.items(): q[k]=sorted(set(q.get(k,[]))|v)
    json.dump(q,open(p,'w'),indent=1,sort_keys=True)
