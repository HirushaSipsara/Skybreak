"""Synthesis toolkit: struck-object models, shaped noise, granular debris, formant voices, cave reflections, loudness control."""
import numpy as np
from scipy import signal as sg
from scipy.io import wavfile
SR=48000
def T(d): return np.arange(int(d*SR))/SR
def rng(s): return np.random.RandomState(abs(hash(str(s)))%2**31 if not isinstance(s,int) else s)
def seed(name,i=0):
    v=2166136261
    for c in f'{name}:{i}'.encode(): v=((v^c)*16777619)&0x7fffffff
    return np.random.RandomState(v)
def bp(x,lo,hi,order=2): return sg.sosfilt(sg.butter(order,[lo,min(hi,SR*.49)],'band',fs=SR,output='sos'),x,axis=0)
def lp(x,f,order=2): return sg.sosfilt(sg.butter(order,min(f,SR*.49),'low',fs=SR,output='sos'),x,axis=0)
def hp(x,f,order=2): return sg.sosfilt(sg.butter(order,f,'high',fs=SR,output='sos'),x,axis=0)
def exp(d,decay,attack=.0008):
    t=T(d); return np.minimum(1,t/max(attack,1e-5))*np.exp(-t/decay)
def hump(d,peak=.3,power=1.5):
    t=np.linspace(0,1,int(d*SR)); return np.where(t<peak,np.sin(np.pi*.5*np.clip(t/peak,0,1))**power,np.clip(np.cos(np.pi*.5*np.clip((t-peak)/(1-peak),0,1)),0,1)**power)
def sweep(d,f0,f1,curve=5): 
    t=T(d); f=f1+(f0-f1)*np.exp(-curve*t/d); return np.sin(2*np.pi*np.cumsum(f)/SR)
def glide(freqs): return np.sin(2*np.pi*np.cumsum(freqs)/SR)
def saw(freqs,n=24):
    ph=2*np.pi*np.cumsum(freqs)/SR; out=np.zeros(len(freqs))
    for k in range(1,n+1): out+=np.sin(ph*k)/k*(freqs*k<SR*.45)
    return out*.6
def modal(d,modes,r=None,spread=.0):
    t=T(d); out=np.zeros(len(t))
    for f,dec,a in modes:
        if r is not None: f*=1+r.uniform(-spread,spread); dec*=1+r.uniform(-.25,.25); a*=1+r.uniform(-.35,.35)
        out+=a*np.sin(2*np.pi*f*t+(r.uniform(0,6.28) if r is not None else 0))*np.exp(-t/dec)
    k=int(.0006*SR); out[:k]*=np.linspace(0,1,k); return out
def mix(*parts):
    """parts: (signal, start seconds, gain)"""
    parts=[(x,max(0,s),g) for x,s,g in parts]
    n=max(int(s*SR)+len(x) for x,s,_ in parts); out=np.zeros(n)
    for x,s,g in parts: i=int(s*SR); out[i:i+len(x)]+=x*g
    return out
def grit(d,r,rate,lo,hi,env,size=.004,tone=0):
    """many tiny grains: gravel, sand, rubble, sparks"""
    n=int(d*SR); out=np.zeros(n+SR); e=env if callable(env) else (lambda u:np.interp(u,np.linspace(0,1,len(env)),env))
    for _ in range(r.poisson(rate*d)):
        u=r.rand(); g=e(u)
        if g<=.001: continue
        l=int(size*SR*r.uniform(.4,2)); x=r.randn(l)*np.exp(-np.linspace(0,6,l))
        if tone: x=x*(1-tone)+tone*2*np.sin(2*np.pi*r.uniform(lo,hi)*np.arange(l)/SR)*np.exp(-np.linspace(0,5,l))
        i=int(u*n); out[i:i+l]+=x*g*r.pareto(2.6)*.5
    return bp(out[:n],lo,hi)
def noise(d,r,lo,hi,order=2): return bp(r.randn(int(d*SR)),lo,hi,order)
def moving_band(x,centres,q=1.2,block=256):
    """a band-pass whose centre frequency moves, for whooshes and scrapes"""
    n=len(x); f=np.interp(np.arange(0,n,block)/n,np.linspace(0,1,len(centres)),centres); w=sg.windows.hann(block*2,sym=False); out=np.zeros(n+block*2); X=np.concatenate([x,np.zeros(block*2)])
    for i,c in enumerate(f):
        seg=X[i*block:i*block+block*2]*w; F=np.fft.rfft(seg); fr=np.fft.rfftfreq(block*2,1/SR); H=np.exp(-.5*(np.log2(np.maximum(fr,20)/c)*q)**2*2); out[i*block:i*block+block*2]+=np.fft.irfft(F*H)
    return out[:n]
def drive(x,g): return np.tanh(x*g)/np.tanh(g)
def formant(x,fs,bw=.12): 
    out=np.zeros(len(x))
    for f,a in fs: out+=a*bp(x,f*(1-bw),f*(1+bw))
    return out
_ir={}
def cave(d=1.1,bright=3800,s=5,pre=.012):
    k=(d,bright,s,pre)
    if k in _ir: return _ir[k]
    r=rng(s); n=int(d*SR); t=T(d); ir=np.zeros(n)
    for lo,hi,dec,a in((90,400,d*.42,1.),(400,1200,d*.36,.8),(1200,bright,d*.24,.55),(bright,bright*2.2,d*.12,.25)): ir+=bp(r.randn(n),lo,hi)*np.exp(-t/dec*2.2)*a
    ir*=np.clip((t-pre)/.03,0,1)
    for _ in range(9): i=int(r.uniform(pre,.09)*SR); ir[i]+=r.choice([-1,1])*r.uniform(1.5,4)*np.exp(-i/SR/.05)
    ir/=np.sqrt((ir**2).sum()); _ir[k]=ir; return ir
def room(x,wet=.18,d=1.1,bright=3800,tail=None):
    y=sg.fftconvolve(x,cave(d,bright)); out=y*wet*1.0; out[:len(x)]+=x; n=int((tail or d)*SR)+len(x); out=out[:n]; f=int(.06*SR); out[-f:]*=np.linspace(1,0,f)**2; return out
def tilt(x,low=0,high=0,f_low=220,f_high=1400):
    """Balance: dB below f_low and above f_high, with gentle slopes."""
    n=len(x); F=np.fft.rfft(x,n*2); f=np.maximum(np.fft.rfftfreq(n*2,1/SR),1); g=low/(1+(f/f_low)**2.2)+high/(1+(f_high/f)**2.2); return np.fft.irfft(F*10**(g/20),n*2)[:n]
def loud(x):
    m=x if x.ndim==1 else x.mean(1); y=hp(m,190,1); w=int(.05*SR); y=np.concatenate([y,np.zeros(w)]); e=np.convolve(y*y,np.ones(w)/w,'valid'); return 10*np.log10(e.max()+1e-12)
def finish(x,target=-16,fade=.01,trim=True):
    x=np.asarray(x,float); x=x-x.mean(0); x=hp(x,24)
    if trim and x.ndim==1:
        a=np.abs(x); q=np.where(a>a.max()*.0025)[0]; x=x[max(0,q[0]-24):q[-1]+int(.02*SR)] if len(q) else x
    n=int(fade*SR)
    if n: x[-n:]=(x[-n:].T*np.linspace(1,0,n)).T
    x=x*10**((target-loud(x))/20); p=np.abs(x).max()
    if p>.82: x=np.where(np.abs(x)>.6,np.sign(x)*(.6+.35*np.tanh((np.abs(x)-.6)/.35)),x)
    return x
def save(path,x): wavfile.write(path,SR,(np.clip(x,-.98,.98)*32767+np.random.RandomState(1).uniform(-.5,.5,x.shape)).astype(np.int16))
