"""Three original loops in D minor: the menu theme, the vault bed, and a combat layer locked to the bed bar for bar.
Everything is written into a circular buffer and reverberated circularly, so each loop joins its own start exactly."""
import sys, os
from kit import *
OUT=sys.argv[1]
N=lambda m:440*2**((m-69)/12)
class Loop:
    def __init__(s,bpm,bars): s.beat=60/bpm; s.n=int(round(bars*4*s.beat*SR)); s.dry=np.zeros((s.n,2)); s.wet=np.zeros((s.n,2)); s.bars=bars
    def put(s,x,beat,gain=1,pan=0,send=.3):
        i=int(beat*s.beat*SR)%s.n; l,r=np.cos((pan+1)*np.pi/4)*1.414,np.sin((pan+1)*np.pi/4)*1.414
        st=np.stack([x*l,x*r],1) if x.ndim==1 else x; pos=(np.arange(len(st))+i)%s.n
        for a in range(0,len(st),s.n): q=slice(a,a+s.n); s.dry[pos[q]]+=st[q]*gain; s.wet[pos[q]]+=st[q]*gain*send
    def render(s,d=3.4,bright=3200,wet=.9):
        out=s.dry.copy()
        for c in(0,1):
            ir=np.zeros(s.n); k=cave(d,bright,11+c,.025); ir[:len(k)]=k; out[:,c]+=wet*np.fft.irfft(np.fft.rfft(s.wet[:,c])*np.fft.rfft(ir),s.n)
        return out
def env(d,a,r): 
    t=T(d); return np.clip(t/a,0,1)**1.3*np.clip((d-t)/r,0,1)**1.3
def pad(m,d,r,cut=900,a=1.6,rel=2.2,voices=5):
    x=np.zeros((int(d*SR),2)); t=T(d)
    for v in range(voices):
        det=1+(v-(voices-1)/2)*.0032; f=N(m)*det*(1+.0016*np.sin(2*np.pi*(.17+.05*v)*t+v)); y=saw(f,14); p=(v/(voices-1)*2-1)*.8; x[:,0]+=y*(1-p)*.5; x[:,1]+=y*(1+p)*.5
    sw=.75+.25*np.sin(2*np.pi*.11*t+r.uniform(0,6)); return np.stack([lp(lp(x[:,c],cut),cut*1.8)*sw*env(d,a,rel) for c in(0,1)],1)/voices
def choir(m,d,r,a=1.4):
    t=T(d); out=np.zeros((len(t),2))
    for v in range(4):
        f=N(m)*(1+(v-1.5)*.004)*(1+.006*np.sin(2*np.pi*(4.6+.3*v)*t+v)*np.clip(t/1.5,0,1)); src=saw(f,30); y=formant(src,[(430,1),(760,.75),(2450,.22),(3100,.10)],.13)+bp(r.randn(len(t)),2200,5200)*.02; p=(v/3*2-1)*.7; out[:,0]+=y*(1-p)*.5; out[:,1]+=y*(1+p)*.5
    return out*env(d,a,1.8)[:,None]*.5
def glass(m,r,d=2.6): f=N(m); return modal(d,[(f,.55,.6),(f*2.0,.36,.26),(f*2.76,.16,.14),(f*5.4,.07,.07),(f*8.9,.03,.03)],r,.0008)
def low(m,d): t=T(d); f=N(m); return (np.sin(2*np.pi*f*t)+.35*np.sin(2*np.pi*2*f*t)+.12*np.sin(2*np.pi*3*f*t))*env(d,.4,.8)
def boom(r,f=58,d=1.8): return drive(sweep(d,f*2.1,f*.55,6)*exp(d,.42,.002),2)+lp(r.randn(int(d*SR)),260)*exp(d,.09)*.5
def taiko(r,f=78): d=.7; return drive(sweep(d,f*2,f,9)*exp(d,.13,.001),2)*.9+bp(r.randn(int(d*SR)),180,1500)*exp(d,.022)*.5+modal(d,[(f*1.6,.09,.35),(f*2.3,.07,.25)],r,.02)
def tick(r): return modal(.08,[(3150,.010,.5),(5230,.007,.4)],r,.05)+bp(r.randn(int(.08*SR)),3500,11000)*exp(.08,.008)*.5
def bow(m,d,r):
    t=T(d); f=N(m)*(1+.003*np.sin(2*np.pi*5.4*t)); x=saw(f,26)+r.randn(len(t))*.05; return lp(formant(x,[(300,1),(650,.7),(1500,.45),(2600,.2)],.25)+lp(x,900)*.35,3600)*np.minimum(1,t/.012)*np.exp(-t/(d*.42))
def balance(x,low=-9,high=9):
    """Circular equaliser: less mud below 170 Hz, more string and bell detail above 700 Hz, so laptops can play the tune too."""
    F=np.fft.rfft(x,axis=0); f=np.maximum(np.fft.rfftfreq(len(x),1/SR),1); g=low/(1+(f/170)**2.4)+high/(1+(700/f)**2); return np.fft.irfft(F*(10**(g/20))[:,None],len(x),axis=0)
def master(x,target,eq=True):
    x=balance(x) if eq else x
    x=np.stack([hp(np.concatenate([x[:,c]]*2),28)[len(x):] for c in(0,1)],1); w=int(3*SR); q=np.concatenate([[0],np.cumsum(np.concatenate([(x**2).mean(1)]*2))]); e=np.sqrt(((q[w:]-q[:-w])/w).max()); x=x*10**(target/20)/e; return np.tanh(x*1.05)/1.02
def menu():
    L=Loop(66,12); r=seed('menu'); ch=[(50,57,65,69),(46,58,62,65),(43,55,62,70),(45,57,61,64),(50,57,62,65),(48,55,64,67)]
    for k,c in enumerate(ch):
        b=k*8
        for m in c[1:]: L.put(pad(m,8.6*L.beat,r,1000),b,.20,0,.5)
        L.put(low(c[0]-12,8.3*L.beat),b,.30,0,.1); L.put(choir(c[2]+(12 if k%2 else 0),7.6*L.beat,r),b+.3,.20,0,.9)
    for b,m in[(0,81),(1.5,77),(3,74),(4,76),(6.5,72),(8,77),(9.5,74),(11,70),(14,72),(16,74),(17.5,70),(19,67),(22,69),(24,73),(25.5,76),(27,81),(30,79),(32,77),(33.5,74),(35,69),(38,72),(40,76),(41.5,79),(43,84),(45,83),(46.5,79)]: L.put(glass(m,r),b,.17*r.uniform(.8,1.1),r.uniform(-.6,.6),1.1)
    for b in(0,16,32): L.put(boom(r),b,.55,0,.6)
    for _ in range(26): L.put(glass(r.choice([86,89,93,98]),r,1.2),r.uniform(0,48),.022,r.uniform(-.9,.9),1.4)
    return master(L.render(),-20)
ROOTS=[50,50,46,46,43,43,45,45,50,50,53,48,46,43,45,45]
def vault():
    L=Loop(92,16); r=seed('vault'); tri={50:(57,62,65),46:(58,62,65),43:(55,58,62),45:(57,61,64),53:(57,60,65),48:(55,60,64)}
    for b,m in enumerate(ROOTS):
        if b%2==0 or ROOTS[b-1]!=m:
            ln=8.8 if b+1<16 and ROOTS[b+1]==m else 4.8
            for q in tri[m]: L.put(pad(q,ln*L.beat,r,620,1.1),b*4,.17,0,.6)
            L.put(low(m-12,(ln-.4)*L.beat),b*4,.26,0,.1)
        for k in(0,2.5): L.put(low(m-12,.5*L.beat)*np.exp(-T(.5*L.beat)/.12),b*4+k,.20,0,.2)
    for b,m in[(2,74),(3.5,77),(6,76),(14,70),(15.5,74),(18,72),(26,67),(27.5,70),(30,73),(38,81),(41,77),(46,79),(50,74),(53.5,72),(57,69),(61,73)]: L.put(glass(m,r),b,.10,r.uniform(-.7,.7),1.5)
    for b in(0,32): L.put(boom(r,48,2.4),b,.42,0,.8)
    L.put(choir(62,6*L.beat,r),16,.09,-.3,1.3); L.put(choir(57,6*L.beat,r),48,.09,.3,1.3)
    return master(balance(L.render(4,2600),-9,2),-23)
def combat():
    L=Loop(92,16); r=seed('combat')
    for b,m in enumerate(ROOTS):
        o=b*4
        for k,(p,g) in enumerate([(0,1),(12,.5),(0,.7),(7,.55),(0,.9),(12,.5),(3 if m in(50,43,45) and m!=45 else 4,.6),(7,.5)]): 
            for pan in(-.5,.5): L.put(bow(m-12+p,.36*L.beat*1.4,r),o+k*.5+pan*.012,.17*g,pan,.3)
        for t,g,f in[(0,1,70),(.75,.45,92),(1.5,.8,78),(2,.55,92),(2.75,.5,92),(3,.9,70),(3.5,.5,104)]: L.put(taiko(r,f*r.uniform(.98,1.02)),o+t,.36*g,r.uniform(-.35,.35),.45)
        for k in range(16): L.put(tick(r),o+k*.25,.045*(1 if k%4==2 else .55 if k%2==0 else .3),.35*(-1)**k,.15)
        if b%4==3:
            for k in range(6): L.put(taiko(r,110-k*8),o+2.5+k*.25,.16+.04*k,(k-2.5)*.2,.5)
        if b%4==0: L.put(boom(r,52),o,.7,0,.6)
    for b,m,ln in[(0,62,6),(8,58,6),(16,55,6),(24,57,7),(32,62,6),(40,65,3.5),(44,60,3.5),(48,58,3.5),(52,55,3.5),(56,57,7)]:
        d=ln*L.beat; x=pad(m-12,d,r,1500,.5,.7,5)+pad(m-5,d,r,1300,.6,.7,5)*.7; L.put(drive(x*3,1.4),b,.15*np.clip(1,0,1),0,.6)
    return master(L.render(2.2,3200,.7),-20)
BOSS=[50,50,51,50,46,46,43,45,50,50,51,50,46,43,45,45]
def boss(layer):
    """Three loops of equal length for the Rift Warden: pulse and dread, then drums and brass, then choir and bells."""
    L=Loop(104,16); r=seed('boss',layer)
    for b,m in enumerate(BOSS):
        o=b*4
        if layer==1:
            L.put(low(m-12,3.9*L.beat),o,.17,0,.1); L.put(boom(r,46),o,.42,0,.6); L.put(boom(r,52,1.2),o+2.5,.20,0,.5)
            for k in range(8): L.put(bow(m-12+(0,0,12,0,1,0,12,7)[k],.55*L.beat,r),o+k*.5,.36*(1 if k in(0,3,6) else .6),(-1)**k*.45,.3)
            for q in(m+7,m+12): L.put(pad(q,4.6*L.beat,r,560,.8,1.4),o,.10,0,.7)
            for k in(1,3): L.put(tick(r),o+k,.07,.3,.5)
        elif layer==2:
            for t,g,f in[(0,1.1,66),(.75,.6,88),(1,.5,100),(1.5,.95,72),(2,.7,88),(2.5,.6,100),(2.75,.6,96),(3,1.05,66),(3.5,.7,88),(3.75,.55,104)]: L.put(taiko(r,f*r.uniform(.98,1.02)),o+t,.42*g,r.uniform(-.45,.45),.4)
            for k in range(16): L.put(tick(r),o+k*.25,.06*(1 if k%4==2 else .5),.4*(-1)**k,.15)
            d=(3.4 if b%2==0 else 1.8)*L.beat; x=pad(m-12,d,r,1700,.12,.7)+pad(m-5,d,r,1500,.12,.7)*.7+pad(m,d,r,1300,.12,.7)*.5; L.put(drive(x*3.4,1.6),o,.17,0,.6)
            if b%4==3:
                for k in range(8): L.put(taiko(r,118-k*7),o+2+k*.25,.18+.05*k,(k-3.5)*.2,.5)
        else:
            tri={50:(62,65,69),51:(63,67,70),46:(62,65,70),43:(62,67,70),45:(61,64,69)}[m]
            for q in tri: L.put(choir(q,4.7*L.beat,r,.35),o,.16,(q-65)*.08,.8)
            L.put(choir(tri[0]+12,4.4*L.beat,r,.5),o,.09,.3,1)
            for k in range(8): L.put(glass(tri[(0,1,2,1,0,2,1,2)[k]]+(12 if k%4 else 24),r,1.4),o+k*.5,.075,(-1)**k*.6,.8)
            if b%2==0: L.put(modal(3,[(N(38),1,.6),(N(38)*2.4,.7,.4),(N(38)*3.9,.45,.3),(N(38)*5.8,.25,.2)],r,.004),o,.30,0,.7)
    return master(L.render(2.4,3400,.7),(-20,-20,-21)[layer-1])
def wind():
    d=20; r=seed('wind'); t=T(d); out=[]
    for c in(0,1):
        x=loopnoise(d,r,60,300)*(.7+.3*np.sin(2*np.pi*2*t/d+c)); 
        for k,(f,q) in enumerate(((310,3),(520,5),(830,7))):
            n=len(t); F=np.fft.rfft(r.randn(n)); fr=np.fft.rfftfreq(n,1/SR); y=np.fft.irfft(F*np.exp(-.5*((fr-f)/(f/q/2))**2),n); y/=y.std(); x=x+y*.12*(.5+.5*np.sin(2*np.pi*(k+1)*t/d+c*1.3+k))**2/(1+k*.6)
        out.append(x)
    return master(np.stack(out,1),-31,False)
from effects import loopnoise
os.makedirs(OUT,exist_ok=True)
for name,fn in(('music_menu',menu),('music_vault',vault),('music_combat',combat),('music_boss_1',lambda:boss(1)),('music_boss_2',lambda:boss(2)),('music_boss_3',lambda:boss(3)),('cave_wind',wind)):
    if len(sys.argv)>2 and sys.argv[2] not in name: continue
    x=fn(); wavfile.write(os.path.join(OUT,name+'.wav'),32000,(np.clip(sg.resample(x,int(round(len(x)*2/3))),-.98,.98)*32767).astype(np.int16)); j=np.abs(x[0]-x[-1]).max(); print(name,round(len(x)/SR,3),'s peak',round(np.abs(x).max(),2),'join step',round(float(j),4))
