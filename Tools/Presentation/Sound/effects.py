"""Every one-shot and short loop. Usage: effects.py <folder> [name filter]"""
import sys, os
from scipy import signal as sg
from kit import *
OUT=sys.argv[1] if len(sys.argv)>1 else '.'; F=sys.argv[2] if len(sys.argv)>2 else ''
BANK={}
def sound(count,target,loop=False):
    def deco(fn): BANK[fn.__name__]=(fn,count,target,loop); return fn
    return deco
STONE=[(410,.012,.5),(870,.008,.45),(1530,.006,.4),(2480,.005,.3),(3900,.003,.2)]
# ------------------------------------------------------------------ Arc
def boot(r,weight,speed):
    heel=mix((sweep(.09,r.uniform(135,165),r.uniform(52,64),6)*exp(.09,.022),0,1.0*weight),(noise(.05,r,180,900)*exp(.05,.010),0,.55*weight),(modal(.05,STONE,r,.12),0,.30),(noise(.02,r,1800,6000)*exp(.02,.003,.0003),0,.20))
    toe=mix((sweep(.06,r.uniform(170,210),80,6)*exp(.06,.013),0,.5*weight),(noise(.04,r,500,2600)*exp(.04,.008),0,.35),(modal(.04,STONE,r,.15),0,.16))
    gap=.075 if speed==0 else .034; sand=grit(.16,r,520,2600,9500,lambda u:np.sin(np.pi*min(1,u*1.3))**1.4,.0028)
    cloth=noise(.2,r,650,2800)*hump(.2,.4,2); gear=modal(.09,[(2140,.016,.5),(3270,.011,.35),(5080,.008,.25)],r,.2)
    return room(mix((heel,.004,1),(toe,gap+r.uniform(-.008,.008),.8),(sand,.01,.16+.10*speed),(cloth,0,.05+.05*speed),(gear,gap+.02,.035+.03*speed*r.rand())),.10,.7,3000)
@sound(6,-25)
def arc_walk(r,i): return boot(r,.85,0)
@sound(6,-21.5)
def arc_run(r,i): return boot(r,1.15,1)
@sound(3,-16)
def arc_land(r,i):
    return room(mix((sweep(.22,130,38,6)*exp(.22,.06),0,1.3),(boot(r,1.3,1),0,.7),(boot(r,1.1,1),.028,.6),(grit(.35,r,420,1500,8000,lambda u:(1-u)**2,.004),.01,.28),(modal(.12,[(980,.02,.4),(1760,.02,.4),(2900,.014,.3)],r,.12),.02,.13),(noise(.25,r,300,1600)*hump(.25,.2,2),0,.16)),.16,.9)
@sound(2,-22)
def arc_jump(r,i):
    return room(mix((moving_band(r.randn(int(.28*SR)),[500,1500,900])*hump(.28,.25,2),0,.5),(boot(r,.7,1),0,.6),(modal(.08,[(2300,.012,.4),(3500,.010,.3)],r,.1),.03,.10)),.08,.6)
@sound(2,-17)
def arc_boost(r,i):
    whoosh=moving_band(r.randn(int(.5*SR)),[700,3200,1100,380],1.0)*exp(.5,.13,.012); tone=(glide(np.interp(T(.4),[0,.05,.4],[180,520,240]))+.5*glide(np.interp(T(.4),[0,.05,.4],[272,790,362])))*exp(.4,.10,.01)
    return room(mix((whoosh,0,1.3),(drive(tone,2),0,.30),(sweep(.16,150,45,5)*exp(.16,.05),0,.8),(grit(.3,r,250,3000,10000,lambda u:(1-u),.002,.7),0,.12)),.2,1.0)
@sound(3,-15)
def arc_hurt(r,i):
    return room(mix((drive(sweep(.2,170,46,6)*exp(.2,.05),2),0,1),(noise(.09,r,250,1400)*exp(.09,.02),0,.8),(modal(.35,[(620,.05,.4),(1130,.07,.35),(1910,.05,.3),(3010,.03,.2)],r,.1),.003,.34),(grit(.25,r,300,2500,9000,lambda u:(1-u)**2,.002,.5),.01,.25)),.12,.8)
@sound(1,-20)
def heartbeat(r,i):
    b=lambda f:lp(drive(sweep(.22,f,38,5)*exp(.22,.055,.006),1.6),240); return mix((b(92),0,1),(b(76),.21,.7))
@sound(5,-12.5)
def rifle(r,i):
    d=.34; click=noise(.012,r,1500,12000)*exp(.012,.0018,.0001)
    punch=drive(sweep(.2,r.uniform(205,230),50,7)*exp(.2,.045,.0006),2.6); thump=drive(noise(.12,r,120,800)*exp(.12,.022),2)
    f=np.interp(T(d),[0,.012,.05,.12,d],[3300,1900,720,330,210])*r.uniform(.96,1.04); plasma=glide(f+f*.55*np.sin(2*np.pi*np.cumsum(f*1.51)/SR)*np.exp(-T(d)/.03))*exp(d,.05,.0006)
    air=moving_band(r.randn(int(d*SR)),[6500,2600,1100,700],1.1)*exp(d,.055,.0005)
    bolt=mix((modal(.07,[(1720,.010,.5),(2690,.012,.45),(4210,.008,.35),(6100,.005,.2)],r,.05),0,1),(noise(.02,r,2000,8000)*exp(.02,.003),0,.5))
    dry=mix((click,0,.55),(punch,0,1.05),(thump,0,.75),(plasma,.001,.42),(air,0,.70),(bolt,.052,.16),(bolt[::1],.088,.09))
    return drive(room(drive(dry,1.5),.30,1.35,3400),1.1)
@sound(1,-21)
def reload_out(r,i):
    latch=lambda g:mix((modal(.08,[(940,.012,.6),(1810,.016,.5),(3100,.010,.4),(5200,.006,.2)],r,.08),0,g),(noise(.02,r,1500,7000)*exp(.02,.004),0,.5*g))
    hiss=moving_band(r.randn(int(.5*SR)),[5200,3000,1800],1.2)*hump(.5,.12,1.6); down=glide(np.interp(T(.45),[0,.45],[1150,240]))*exp(.45,.16,.01)
    return room(mix((latch(1),0,1),(hiss,.05,.32),(down,.04,.10),(noise(.14,r,500,2200)*hump(.14,.5,2),.16,.22),(latch(.8),.28,1),(sweep(.08,190,90)*exp(.08,.02),.28,.5)),.10,.7)
@sound(1,-19)
def reload_in(r,i):
    slam=mix((drive(sweep(.12,210,70,6)*exp(.12,.026),2),0,1),(modal(.12,[(520,.02,.6),(1140,.018,.5),(2030,.016,.4),(3700,.009,.3)],r,.05),0,.8),(noise(.03,r,900,6000)*exp(.03,.005),0,.5))
    f=np.interp(T(.55),[0,.4,.55],[260,1320,1400]); up=(glide(f)+.4*glide(f*1.5)+.25*glide(f*2.01))*hump(.55,.75,1.4)
    return room(mix((slam,0,1),(modal(.06,[(2100,.012,.5),(3300,.010,.4)],r,.05),.13,.4),(up,.12,.16),(grit(.4,r,120,4000,11000,lambda u:u,.002,.8),.2,.10)),.12,.8)
@sound(3,-23)
def hit_confirm(r,i):
    b=[2350,2640,2090][i]; return mix((modal(.12,[(b,.018,.7),(b*1.52,.014,.5),(b*2.31,.008,.3)],r,.01),0,1),(noise(.01,r,3000,11000)*exp(.01,.002,.0001),0,.5))
@sound(1,-19)
def kill_confirm(r,i): return room(mix((modal(.5,[(1175,.09,.6),(1760,.11,.5),(2637,.07,.3),(3520,.05,.2)],r,.0),0,1),(modal(.5,[(1568,.10,.6),(2349,.10,.4),(4698,.03,.15)],r,.0),.07,.8),(sweep(.15,160,50)*exp(.15,.04),0,.8)),.2,1)
# ------------------------------------------------------------------ interface
@sound(3,-29)
def ui_move(r,i): b=[1480,1580,1400][i]; return room(mix((modal(.12,[(b,.022,.6),(b*2.76,.010,.3),(b*5.4,.004,.12)],r,.01),0,1),(modal(.03,STONE,r,.1),0,.35)),.15,.8)
@sound(1,-19)
def ui_select(r,i): return room(mix((sweep(.12,190,68,6)*exp(.12,.03),0,.9),(modal(.06,STONE,r,.05),0,.5),(modal(.8,[(784,.16,.5),(1175,.20,.45),(1568,.12,.3),(3140,.05,.12)],r,.0),.015,.42)),.25,1.3)
@sound(6,-33)
def ui_type(r,i): b=r.uniform(2300,3800); return mix((modal(.045,[(b,.006,.6),(b*1.63,.004,.35)],r,.02),0,1),(modal(.02,STONE,r,.2),0,.45),(noise(.006,r,3000,12000)*exp(.006,.001,.0001),0,.3))
@sound(1,-21)
def ui_page(r,i): return room(mix((moving_band(r.randn(int(.5*SR)),[300,900,2600],1.0)*hump(.5,.7,2),0,.5),(modal(.9,[(587,.2,.4),(880,.24,.4),(1319,.18,.25)],r,0),.32,.35),(sweep(.2,120,52)*exp(.2,.06),.34,.6)),.25,1.4)
@sound(1,-18)
def objective(r,i): 
    n=lambda f:modal(1.4,[(f,.30,.6),(f*2,.2,.25),(f*2.76,.10,.2),(f*5.4,.04,.08)],r,0); return room(mix((n(587.3),0,.7),(n(880),.14,.8),(n(1174.7),.30,.55),(lp(sweep(.9,73,73)*hump(.9,.2,1.5),200),0,.9)),.35,1.9)
@sound(1,-19)
def lock_seal(r,i): return room(mix((modal(.2,[(230,.05,.7),(480,.04,.5),(1040,.03,.4)],r,.02),0,1),(sweep(.18,120,46)*exp(.18,.05),0,1),(modal(1.2,[(659,.22,.4),(988,.26,.4),(1976,.10,.2)],r,0),.05,.5),(grit(.4,r,200,1500,7000,lambda u:(1-u)**2,.004),.02,.2)),.3,1.6)
@sound(1,-15)
def lock_open(r,i):
    n=lambda f:modal(2,[(f,.42,.6),(f*2,.25,.25),(f*2.76,.12,.15)],r,0); return room(mix((drive(sweep(.5,95,34,4)*exp(.5,.16),2),0,1.2),(grit(1.1,r,420,400,5000,lambda u:(1-u)**1.5,.008),.03,.7),(n(440),.18,.5),(n(659.3),.30,.5),(n(880),.42,.5),(n(1318.5),.58,.35)),.35,2.2)
@sound(1,-14)
def victory(r,i):
    out=[]; 
    for k,(f,t) in enumerate([(293.7,0),(440,.16),(587.3,.32),(740,.50),(880,.70),(1174.7,.95)]): out.append((modal(3.2,[(f,.7,.6),(f*2,.4,.3),(f*3,.2,.14),(f*2.76,.12,.10)],r,0),t,.55))
    pad=sum(saw(np.full(int(4*SR),f*(1+dt)),14) for f in(146.8,220,293.7,370) for dt in(-.003,.003)); pad=lp(pad,1500)*hump(4,.25,1.2); return room(mix(*out,(pad,0,.07),(sweep(1,70,36)*exp(1,.3),0,1)),.4,2.6)
@sound(1,-15)
def defeat(r,i):
    f=np.interp(T(2.6),[0,2.6],[1,.52]); a=sum(saw(k*f*(1+dt),12) for k in(146.8,174.6,207.7) for dt in(-.004,.004)); return room(mix((lp(a,900)*exp(2.6,.9,.02),0,.22),(drive(sweep(1.4,80,26,4)*exp(1.4,.45),2),0,1.2),(grit(1.5,r,60,2000,8000,lambda u:1-u,.003,.6),0,.2),(noise(.4,r,100,500)*exp(.4,.1),0,.5)),.4,2.4)
# ------------------------------------------------------------------ Relay
@sound(1,-27,True)
def relay_hover(r,i):
    d=4; t=T(d); w=lambda k,p:np.sin(2*np.pi*k*t/d+p); f=lambda b:2*np.pi*(b*t)+w(3,0)*1.1+w(7,1)*.5
    x=np.sin(f(110))*.6+np.sin(f(220))*.34+np.sin(f(331))*.2+np.sin(f(440))*.10+np.sin(f(882))*.035*(1+w(5,2)); air=loopnoise(d,r,700,3600)*(.8+.2*w(12,0)); return x*(1+.12*w(24,0))+air*.32
def chirp(r,notes,d=.11):
    parts=[]; t=0
    for f0,f1,l in notes:
        u=np.linspace(0,1,int(l*SR)); f=f0*(f1/f0)**(u**.7)*(1+.012*np.sin(2*np.pi*38*u*l)); x=np.sin(2*np.pi*np.cumsum(f)/SR+1.3*np.sin(2*np.pi*np.cumsum(f*2.0)/SR)*(.4+.6*(1-u))); parts.append((x*hump(l,.18,.9),t,.8)); t+=l*r.uniform(.85,1.25)
    return room(lp(mix(*parts),6500),.10,.7)
@sound(6,-24)
def relay_chirp(r,i):
    P=[[(880,1320,.09),(1320,1180,.12)],[(1040,1560,.07),(1560,1040,.07),(1240,1660,.11)],[(700,1050,.14)],[(1400,1050,.08),(1050,1400,.13)],[(930,930,.06),(1240,1240,.06),(1860,1860,.10)],[(1180,760,.17)]]; return chirp(r,P[i])
@sound(1,-20)
def relay_alert(r,i): return chirp(r,[(1560,1960,.06),(1560,1960,.06),(1960,2340,.10)])
@sound(1,-21)
def relay_hurt(r,i): return room(mix((chirp(r,[(1900,620,.20)]),0,.8),(modal(.2,[(760,.03,.6),(1490,.03,.5),(2400,.02,.3)],r,.05),0,.5),(grit(.25,r,300,3000,10000,lambda u:1-u,.002,.6),0,.4)),.1)
@sound(4,-20)
def relay_shot(r,i):
    d=.22; f=np.interp(T(d),[0,.02,.09,d],[2900,1700,620,420])*r.uniform(.94,1.06); return room(mix((glide(f+f*.3*np.sin(2*np.pi*np.cumsum(f*2)/SR))*exp(d,.04,.0008),0,.7),(noise(.08,r,1500,7000)*exp(.08,.012,.0003),0,.5),(sweep(.09,260,90)*exp(.09,.022),0,.7)),.2,1)
@sound(1,-18)
def relay_heal(r,i):
    out=[(modal(1.6,[(f,.32,.6),(f*2,.22,.25),(f*3.01,.10,.12)],r,0),.075*k,.5) for k,f in enumerate([523.3,659.3,784,1046.5,1318.5,1568])]; sh=grit(1.2,r,90,4000,11000,lambda u:np.sin(np.pi*u),.004,.9); pad=(np.sin(2*np.pi*261.6*T(1.4))+.6*np.sin(2*np.pi*392*T(1.4)))*hump(1.4,.3,1.3); return room(mix(*out,(sh,.1,.10),(pad,0,.18)),.35,1.9)
# ------------------------------------------------------------------ Vault hound: machine animal
def throat(r,d,pitch,env,F,rough=1):
    n=int(d*SR); u=np.linspace(0,1,n); jit=lp(r.randn(n),28)*26; f=np.interp(u,np.linspace(0,1,len(pitch)),pitch)*(1+.06*np.clip(jit,-1.5,1.5)); src=saw(f,40)*(.7+.3*np.sign(np.sin(2*np.pi*np.cumsum(f*.5)/SR)))+r.randn(n)*.34*rough*(.5+.5*np.sin(2*np.pi*np.cumsum(f)/SR))
    x=formant(src,F,.16)*1.6+lp(src,420)*.5; ring=bp(x*np.sin(2*np.pi*173*np.arange(n)/SR),200,2600)*.35; e=np.interp(u,np.linspace(0,1,len(env)),env); return drive((x+ring)*e,2.4)
@sound(3,-19)
def hound_growl(r,i):
    d=[1.3,1.0,1.55][i]; return room(throat(r,d,[62,74,66,58],[0,.7,1,.75,.9,.5,0],[(310,1),(720,.6),(1550,.3),(2700,.14)])+0*T(d),.14,.9)
@sound(3,-14)
def hound_bark(r,i):
    d=.26+.03*i; return room(mix((throat(r,d,[150,235,170,95],[0,1,.8,.35,0],[(520,1),(1150,.8),(2300,.4),(3500,.2)],1.4),0,1),(noise(.02,r,1200,7000)*exp(.02,.004),0,.3),(modal(.15,[(420,.03,.5),(930,.025,.4)],r,.1),0,.25)),.24,1.2)
@sound(2,-13.5)
def hound_lunge(r,i):
    d=.62; return room(mix((throat(r,d,[95,190,260,120],[0,.5,1,.7,0],[(480,1),(1080,.8),(2100,.5),(3300,.25)],1.8),0,1),(moving_band(r.randn(int(.5*SR)),[400,1700,700],1.1)*hump(.5,.45,2),.1,.8),(modal(.1,[(1900,.02,.5),(3100,.018,.4),(4700,.01,.3)],r,.1),.42,.45)),.2,1.1)
@sound(1,-15)
def hound_down(r,i): return room(mix((throat(r,.9,[210,150,80,42],[0,1,.7,.4,0],[(420,1),(900,.6),(1800,.3)],1),0,.9),(sweep(.3,120,40)*exp(.3,.08),.35,1),(modal(.5,[(310,.07,.5),(690,.06,.5),(1270,.05,.4),(2240,.03,.3)],r,.05),.36,.5),(grit(.7,r,160,1200,7000,lambda u:(1-u)**2,.005,.4),.38,.4)),.25,1.3)
@sound(1,-17)
def hound_hurt(r,i): return room(mix((throat(r,.22,[260,330,180],[0,1,.6,0],[(700,1),(1500,.7),(2800,.4)],1.2),0,.8),(modal(.2,[(540,.03,.6),(1230,.03,.5),(2380,.02,.3)],r,.05),0,.6)),.15)
@sound(6,-27)
def hound_step(r,i): return room(mix((modal(.05,[(1750,.005,.5),(2900,.004,.5),(4600,.003,.35)],r,.2),0,.7),(modal(.05,[(1980,.005,.5),(3300,.004,.4)],r,.2),.012,.45),(sweep(.05,190,85)*exp(.05,.012),.002,.8),(noise(.04,r,400,1800)*exp(.04,.008),.002,.4)),.08,.6)
# ------------------------------------------------------------------ Disruptor: walking siege machine
def servo(r,d,a,b): 
    f=np.interp(np.linspace(0,1,int(d*SR)),[0,.25,.8,1],[a,b,b*.94,a*.8]); x=saw(f,10)*.5+glide(f*3.02)*.25; return bp(x,180,3600)*hump(d,.25,.8)
@sound(5,-19)
def disruptor_step(r,i):
    return room(mix((drive(sweep(.2,118,42,6)*exp(.2,.05),2),0,1.1),(modal(.28,[(148,.05,.7),(322,.05,.6),(585,.045,.45),(1090,.03,.35),(2010,.018,.2)],r,.06),.002,.55),(noise(.06,r,300,2400)*exp(.06,.012),0,.5),(grit(.22,r,260,1800,7500,lambda u:(1-u)**2,.003),.01,.22),(servo(r,.17,190,310),.07,.10)),.18,1)
@sound(3,-29)
def disruptor_servo(r,i): return servo(r,[.3,.42,.25][i],[140,170,210][i],[330,270,420][i])
@sound(1,-15)
def disruptor_charge(r,i):
    d=1.4; u=np.linspace(0,1,int(d*SR)); f=90*(9**(u**1.4)); x=drive(saw(f,20)*(.6+.4*np.sin(2*np.pi*np.cumsum(8+34*u)/SR)),1.8); return mix((lp(x,2800)*u**1.2,0,.5),(moving_band(r.randn(len(u)),[400,1200,4200],1.2)*u**2,0,.8),(grit(d,r,260,2500,10000,lambda v:v**2,.002,.6),0,.5))
@sound(2,-11.5)
def disruptor_pulse(r,i):
    d=.8; f=np.interp(T(d),[0,.03,.2,d],[1700,620,150,60]); z=glide(f+f*.8*np.sin(2*np.pi*np.cumsum(f*1.37)/SR))*exp(d,.15,.001); crackle=grit(d,r,900,1800,11000,lambda u:(1-u)**2.5,.0016,.4)
    return room(mix((drive(sweep(.7,140,30,5)*exp(.7,.20,.001),2.6),0,1.3),(z,0,.55),(moving_band(r.randn(int(d*SR)),[6000,1800,500],1)*exp(d,.12,.0008),0,.9),(crackle,0,.7)),.35,1.7)
@sound(1,-20)
def disruptor_alert(r,i): return room(mix((drive(saw(np.interp(T(.5),[0,.08,.5],[90,185,160]),20),2)*hump(.5,.15,.8),0,.5),(modal(.3,[(740,.06,.4),(1110,.06,.4)],r,0),0,.4),(modal(.3,[(988,.07,.4),(1480,.06,.4)],r,0),.16,.4)),.2)
@sound(3,-17)
def metal_hurt(r,i): return room(mix((modal(.4,[(286,.05,.6),(655,.06,.6),(1210,.05,.5),(2140,.035,.35),(3620,.02,.2)],r,.12),0,1),(noise(.03,r,900,6000)*exp(.03,.005),0,.6),(sweep(.1,190,70)*exp(.1,.02),0,.6),(grit(.3,r,260,2500,10000,lambda u:(1-u)**2,.002,.7),0,.3)),.18,1)
@sound(1,-14)
def disruptor_down(r,i):
    d=1.3; f=np.interp(T(d),[0,d],[330,28]); return room(mix((lp(drive(saw(f,16),2),1600)*exp(d,.5,.005),0,.35),(drive(sweep(.5,110,30)*exp(.5,.14),2),.75,1.3),(modal(.9,[(120,.12,.7),(264,.11,.6),(498,.09,.5),(930,.07,.4),(1720,.04,.3)],r,.05),.76,.8),(grit(1.0,r,240,900,7000,lambda u:(1-u)**1.8,.006,.35),.78,.7)),.3,1.6)
# ------------------------------------------------------------------ Crystal warden
@sound(1,-29,True)
def warden_hum(r,i):
    d=4; t=T(d); w=lambda k,p:np.sin(2*np.pi*k*t/d+p); x=0
    for f,a,k in((146.75,.5,1),(293.75,.34,2),(440.25,.22,3),(880.5,.10,5),(1318.5,.07,4),(1975.25,.04,7)): x=x+a*np.sin(2*np.pi*f*t+.6*w(k,f))*(1+.5*w(k+1,f*.3))
    return x+loopnoise(d,r,1200,5200)*.09
@sound(1,-19)
def warden_charge(r,i):
    d=.9; u=np.linspace(0,1,int(d*SR)); x=sum(a*glide(f*(1+1.0*u**1.5))*(.7+.3*np.sin(2*np.pi*np.cumsum(7+26*u)/SR)) for f,a in((440,.5),(663,.4),(1108,.25),(1760,.14))); return mix((x*u**.8,0,.6),(grit(d,r,200,4000,12000,lambda v:v,.003,.9),0,.35))
@sound(3,-15.5)
def warden_shot(r,i):
    d=.5; f=np.interp(T(d),[0,.02,.12,d],[2600,2150,900,660])*r.uniform(.96,1.04); return room(mix((glide(f)*exp(d,.09,.0006),0,.5),(modal(.6,[(1318,.08,.5),(1976,.09,.4),(3136,.05,.3),(4699,.03,.2)],r,.02),0,.55),(noise(.05,r,2500,12000)*exp(.05,.007,.0002),0,.7),(drive(sweep(.15,190,58)*exp(.15,.04),2),0,.9)),.3,1.5,5200)
@sound(1,-20)
def warden_alert(r,i): return room(mix((modal(.8,[(988,.14,.5),(1482,.12,.4),(2964,.05,.2)],r,0),0,1),(modal(.8,[(1318,.16,.5),(1976,.12,.4),(3954,.05,.2)],r,0),.13,1)),.3,1.5,5200)
@sound(4,-16)
def crystal_hit(r,i): return room(mix((modal(.4,[(1430,.04,.5),(2270,.05,.5),(3380,.04,.45),(5120,.025,.3),(7300,.015,.2)],r,.10),0,1),(noise(.02,r,2500,12000)*exp(.02,.003,.0002),0,.8),(grit(.35,r,260,3500,12000,lambda u:(1-u)**2,.003,.8),.008,.55),(sweep(.09,230,80)*exp(.09,.02),0,.6)),.2,1.2,5200)
@sound(1,-12.5)
def crystal_shatter(r,i):
    return room(mix((drive(sweep(.5,130,34)*exp(.5,.13),2),0,1.2),(noise(.09,r,900,9000)*exp(.09,.015,.0003),0,1),(modal(.9,[(990,.10,.5),(1540,.12,.5),(2310,.10,.5),(3570,.07,.4),(5200,.05,.3)],r,.05),0,.9),(grit(1.6,r,330,2500,12000,lambda u:(1-u)**2,.006,.92),.03,1.1),(grit(1.2,r,120,700,3500,lambda u:(1-u)**2,.008,.3),.05,.5)),.35,2.0,5200)
# ------------------------------------------------------------------ Rift warden
@sound(5,-13)
def boss_step(r,i):
    return room(mix((drive(sweep(.6,74,26,4)*exp(.6,.17,.003),2.4),0,1.7),(drive(noise(.2,r,70,360)*exp(.2,.05,.002),2),0,.9),(modal(.6,[(92,.10,.7),(196,.09,.6),(358,.08,.45),(655,.06,.3),(1240,.03,.2)],r,.06),.004,.55),(grit(.8,r,260,500,5200,lambda u:(1-u)**2,.009),.03,.75),(servo(r,.5,62,104),.16,.12)),.30,1.9,2600)
@sound(2,-11)
def boss_cannon(r,i):
    d=.9; f=np.interp(T(d),[0,.03,.2,d],[1250,480,120,48]); return room(mix((noise(.02,r,900,9000)*exp(.02,.003,.0002),0,.8),(drive(sweep(.7,150,28,6)*exp(.7,.20,.001),3),0,1.5),(glide(f+f*.9*np.sin(2*np.pi*np.cumsum(f*.503)/SR))*exp(d,.16,.001),0,.7),(moving_band(r.randn(int(d*SR)),[5000,1400,350],.9)*exp(d,.16,.001),0,1.0),(grit(.8,r,400,1500,9000,lambda u:(1-u)**2,.003,.4),.02,.45)),.38,2.2)
@sound(3,-13)
def boss_slash(r,i):
    d=.6; w=moving_band(r.randn(int(d*SR)),[300,900,3600,1100],1.1)*hump(d,.42,2.2); s=glide(np.interp(T(d),[0,.25,d],[180,760,210]))*hump(d,.42,2.4); return room(mix((w,0,1.4),(drive(s,2),0,.35),(modal(.7,[(870,.12,.4),(1390,.13,.4),(2210,.10,.3),(3480,.06,.2)],r,.03),.24,.35),(sweep(.4,110,40)*hump(.4,.4,2),.06,.8)),.3,1.6)
@sound(2,-13)
def boss_teleport(r,i):
    d=1.1; u=np.linspace(0,1,int(d*SR)); up=sum(glide(f*(1+(2.2 if i==0 else -.62)*u**1.6)) for f in(110,165.6,247))*hump(d,.75 if i==0 else .12,1.5); return room(mix((up,0,.35),(moving_band(r.randn(int(d*SR)),[250,1300,5200] if i==0 else [5200,1300,220],1)*hump(d,.8 if i==0 else .1,2),0,1.1),(drive(sweep(.5,130,32)*exp(.5,.14),2),.8 if i==0 else 0,1.2),(grit(d,r,300,3000,11000,lambda v:v if i==0 else 1-v,.003,.8),0,.5)),.35,2)
@sound(1,-10.5)
def boss_armbreak(r,i): return room(mix((drive(sweep(.8,150,27)*exp(.8,.2),3),0,1.5),(noise(.12,r,500,8000)*exp(.12,.02,.0003),0,1),(modal(1.3,[(174,.16,.7),(371,.15,.6),(702,.13,.5),(1290,.10,.45),(2350,.06,.3)],r,.04),0,.9),(grit(1.8,r,300,700,9000,lambda u:(1-u)**1.8,.008,.5),.04,1.1),(throat(r,1.1,[120,180,110,60],[0,1,.8,.4,0],[(260,1),(560,.7),(1300,.4)],1.2),.12,.55)),.38,2.4)
@sound(1,-13)
def boss_core(r,i):
    d=1.8; u=np.linspace(0,1,int(d*SR)); c=sum(a*glide(f*(1+.25*u)) for f,a in((147,.5),(220,.4),(294,.35),(441,.25),(881,.14)))*hump(d,.6,1.3); return room(mix((c,0,.55),(drive(sweep(.9,90,30)*exp(.9,.25),2),.9,1.3),(modal(1.6,[(1175,.3,.4),(1760,.3,.35),(2640,.2,.25)],r,0),.95,.6),(grit(1.4,r,160,2500,11000,lambda v:v,.004,.9),0,.5)),.4,2.6)
@sound(1,-9.5)
def boss_slam(r,i): return room(mix((drive(sweep(1.1,110,22,5)*exp(1.1,.30,.001),3.4),0,1.9),(drive(noise(.35,r,60,700)*exp(.35,.08,.001),2.5),0,1.1),(noise(.03,r,1000,8000)*exp(.03,.004,.0002),0,.6),(grit(1.9,r,420,350,6500,lambda u:(1-u)**1.7,.011),.04,1.2)),.42,2.6,2600)
@sound(1,-12.5)
def boss_roar(r,i):
    d=2.4; a=throat(r,d,[48,82,96,88,60,38],[0,.7,1,.95,.7,.35,0],[(190,1),(430,.9),(980,.5),(2100,.25)],1.3); b=throat(r,d,[72,124,143,131,90,57],[0,.5,1,.9,.5,.2,0],[(260,1),(610,.7),(1400,.4)],1); return room(mix((a,0,1),(b,.03,.5),(sweep(d,60,30,2)*hump(d,.3,1),0,.8),(modal(1.6,[(233,.2,.4),(466,.16,.3),(931,.10,.2)],r,.02),.05,.35)),.42,2.8,3000)
@sound(1,-17)
def boss_awaken(r,i):
    d=4.6; u=np.linspace(0,1,int(d*SR)); f=36.7*(1+.5*u); x=lp(drive(saw(f,20)+saw(f*1.503,16)*.6+saw(f*2.01,12)*.4,1.6),900)*(u**.7)*np.minimum(1,(1-u)*7); return mix((x,0,.7),(moving_band(r.randn(len(u)),[180,400,1900],1)*u**2*np.minimum(1,(1-u)*7),0,.7),(sum(np.sin(2*np.pi*f0*T(d)) for f0 in(293.7,440,587.3))*u**2.2*np.minimum(1,(1-u)*7),0,.10))
@sound(1,-11)
def boss_down(r,i): return room(mix((throat(r,2.2,[130,110,70,40,26],[0,1,.8,.6,.3,0],[(200,1),(450,.8),(1000,.4)],1.2),0,.8),(drive(sweep(1.4,120,22)*exp(1.4,.4),3),.1,1.5),(modal(2,[(131,.24,.6),(287,.2,.6),(560,.16,.5),(1120,.12,.3)],r,.03),.1,.7),(grit(2.6,r,260,500,8000,lambda u:(1-u)**1.4,.010,.5),.15,1.1)),.4,3)
# ------------------------------------------------------------------ the vault
@sound(1,-16)
def gate_move(r,i):
    d=1.5; links=mix(*[(mix((modal(.09,[(430,.014,.6),(960,.013,.6),(1890,.010,.45),(3150,.006,.3)],r,.12),0,1),(noise(.02,r,900,6000)*exp(.02,.004),0,.4)),k*.082+r.uniform(-.008,.008),r.uniform(.6,1)) for k in range(17)]); grind=bp(r.randn(int(d*SR)),70,900)*(.6+.4*lp(r.randn(int(d*SR)),18)*9)*hump(d,.2,.6); return room(mix((links,0,.7),(drive(grind,1.5),0,.55),(grit(d,r,300,700,5000,lambda u:.8,.006),0,.35)),.3,1.8)
@sound(1,-13)
def gate_stop(r,i): return room(mix((drive(sweep(.5,96,32)*exp(.5,.13),2.4),0,1.4),(modal(.8,[(164,.10,.7),(377,.10,.6),(702,.08,.45),(1370,.05,.3)],r,.03),0,.7),(grit(.8,r,260,900,6000,lambda u:(1-u)**2,.006),.02,.6)),.36,2)
WOOD=[(182,.030,.8),(327,.026,.7),(548,.020,.5),(890,.014,.4),(1420,.009,.25)]
@sound(5,-17)
def crate_hit(r,i): return room(mix((modal(.25,WOOD,r,.12),0,1),(sweep(.12,140,58)*exp(.12,.03),0,.8),(noise(.05,r,400,3000)*exp(.05,.008),0,.45),(modal(.1,[(2100,.012,.4),(3300,.01,.3)],r,.15),.006,.12),(grit(.2,r,140,1500,7000,lambda u:(1-u)**2,.003),.01,.2)),.14,.9)
@sound(2,-23)
def crate_drag(r,i): d=.55; s=lp(r.randn(int(d*SR)),38)*7; return room(mix((bp(r.randn(int(d*SR)),180,1500)*np.clip(.5+s,0,1.4)*hump(d,.25,1),0,.8),(formant(saw(np.interp(T(d),[0,d],[72,95])*(1+.12*np.clip(s,-1,1)),30),[(330,1),(760,.5)],.2)*hump(d,.3,1.2),0,.35)),.1,.8)
@sound(1,-23)
def crate_pick(r,i): return room(mix((modal(.15,WOOD,r,.05),0,.5),(noise(.18,r,500,2400)*hump(.18,.4,2),0,.5),(sweep(.06,160,90)*exp(.06,.015),.02,.5)),.08,.6)
@sound(1,-20)
def crate_throw(r,i): return room(mix((moving_band(r.randn(int(.35*SR)),[400,1300,600],1.1)*hump(.35,.35,2),0,1),(modal(.1,WOOD,r,.05),0,.2)),.08,.6)
@sound(6,-24)
def drip(r,i):
    f=r.uniform(900,1900); d=.09; u=T(d); x=np.sin(2*np.pi*np.cumsum(f*(1+1.4*(u/d)**1.6))/SR)*exp(d,.018,.001); y=mix((x,0,1),(noise(.006,r,2500,9000)*exp(.006,.0015),0,.25)); 
    if i%2: y=mix((y,0,1),(np.interp(np.arange(int(len(y)*.8))/.8,np.arange(len(y)),y),.05+.02*i,.4))
    return room(y,.75,2.6,5200)
@sound(3,-21)
def cave_shift(r,i): return room(mix((lp(r.randn(int(3*SR)),95)*hump(3,.35,1.6)*4,0,1.1),(grit(2.6,r,40,300,3000,lambda u:np.sin(np.pi*u)**2,.012),.2,1.0),(modal(1,STONE,r,.2),r.uniform(.6,1.6),.2)),.5,3,2600)
@sound(1,-31,True)
def torch(r,i): d=5; return wrap(grit(d,r,34,900,8000,lambda u:1,.004)*2.2,d)+loopnoise(d,r,120,700)*(.35+.1*np.sin(2*np.pi*4*T(d)/d))*.6
@sound(1,-31,True)
def crystal_sing(r,i):
    d=8; t=T(d); w=lambda k,p:.5+.5*np.sin(2*np.pi*k*t/d+p); return sum(a*np.sin(2*np.pi*f*t+.8*np.sin(2*np.pi*k*t/d))*w(k,f) for f,a,k in((587.375,.4,1),(880.125,.32,2),(1174.75,.2,3),(1760.25,.12,2),(2349.5,.07,5)))
# ------------------------------------------------------------------ the aurora bloom
@sound(6,-24)
def bloom_tinkle(r,i):
    f=r.uniform(1900,3400); return room(mix((modal(.5,[(f,.07,.6),(f*1.52,.06,.5),(f*2.31,.045,.4),(f*3.17,.03,.3),(f*4.4,.018,.2)],r,.05),0,1),(noise(.012,r,3500,14000)*exp(.012,.002,.0002),0,.5),(modal(.4,[(f*1.21,.05,.5),(f*2.05,.04,.4)],r,.06),r.uniform(.05,.11),.35)),.16,1.1,6500)
@sound(1,-27,True)
def bloom_hum(r,i):
    d=8; t=T(d); w=lambda k,p:.5+.5*np.sin(2*np.pi*k*t/d+p); return sum(a*np.sin(2*np.pi*f*t+.7*np.sin(2*np.pi*k*t/d))*w(k,f) for f,a,k in((146.875,.5,1),(220.25,.35,2),(293.75,.34,1),(440.5,.2,3),(587.375,.13,2),(1174.75,.06,5)))
# The whole scene in one recording. The times are the beats of RiftBloomScene.
CLIMB,ENTER,EXIT,SHUT,BURST,DROP,LAND,END=1.9,2.95,5.15,7.2,8.8,10.75,11.2,14.1
@sound(1,-11)
def bloom_scene(r,i):
    d=END+1.4
    def span(a,b,p=1): u=np.linspace(0,1,int((b-a)*SR)); return u**p
    def choir(a,b,notes,shape):
        n=int((b-a)*SR); t=np.arange(n)/SR; out=np.zeros(n)
        for f in notes:
            for k in range(3): out+=saw(np.full(n,f*(1+(k-1)*.004))*(1+.004*np.sin(2*np.pi*(4.6+k*.3)*t+k)),14)
        return formant(out,[(420,1),(900,.7),(2500,.3)],.35)*np.interp(np.linspace(0,1,n),np.linspace(0,1,len(shape)),shape)
    def rush(a,b,bands,shape,q=1.0):
        n=int((b-a)*SR); return moving_band(r.randn(n),bands,q)*np.interp(np.linspace(0,1,n),np.linspace(0,1,len(shape)),shape)
    def bells(notes,step,decay=.5): return mix(*[(modal(decay*4,[(f,decay,.6),(f*2.01,decay*.6,.3),(f*3.02,decay*.35,.18)],r,.001),k*step,1-.03*k) for k,f in enumerate(notes)])
    up=[587.33,698.46,880,1046.5,1174.66,1396.9,1760]
    left=[
        # his light leaves
        (drive(sweep(1.0,80,34)*exp(1.0,.35),2),0,1.0),(rush(.1,ENTER,[180,420,900,2600,5200],[0,.25,.45,.9,1]),.1,1.0),(choir(.2,ENTER,(146.83,220),[0,.4,.7,1,1]),.2,.42),(bells(up,.27),.55,.10),
        # through the rift
        (drive(sweep(.9,120,30)*exp(.9,.22),2.5),ENTER,1.5),(rush(ENTER,EXIT,[700,1900,900,2600,1300,4200],[1,.75,1,.7,1,1.1],.8),ENTER,1.25),(lp(r.randn(int((EXIT-ENTER)*SR)),120)*3*(.6+.4*np.sin(2*np.pi*5.2*T(EXIT-ENTER)[:int((EXIT-ENTER)*SR)])),ENTER,1.0),
        (grit(EXIT-ENTER,r,190,2200,11000,lambda u:.35+.65*u,.004,.9),ENTER,.5),(choir(ENTER,EXIT,(146.83,174.61,220),[.6,.8,1,1]),ENTER,.40),
        # the flower wakes, then closes
        (drive(sweep(1.4,96,28)*exp(1.4,.42),2.6),EXIT,1.7),(bells([f*1.0 for f in up+[2093,2349.3]],.17,.7),EXIT+.15,.17),(choir(EXIT,BURST-.12,(146.83,220,293.66,349.23),[.2,.6,.8,.9,1.1]),EXIT,.55),(rush(EXIT,SHUT,[3000,900,500,1200],[1,.4,.3,.6]),EXIT,.6)]
    for k in range(9):    # petals locking together, faster and faster
        at=SHUT+.15+1.15*(k/9)**.8; left.append((mix((modal(.5,[(620,.06,.6),(1180,.07,.5),(2350,.05,.4),(4100,.03,.25)],r,.12),0,1),(sweep(.18,150,60)*exp(.18,.04),0,.8)),at,.32+.05*k))
    left+=[(rush(SHUT,BURST-.12,[300,600,1500,4500],[0,.3,.7,1.2]),SHUT,.9),(grit(BURST-.12-SHUT,r,240,2500,12000,lambda u:u**2.5,.004,.8),SHUT,1.1),(glide(np.geomspace(110,440,int((BURST-.12-SHUT)*SR)))*span(SHUT,BURST-.12,2),SHUT,.28)]
    left=[(x,s,g) for x,s,g in left]
    before=mix(*left); cut=int((BURST-.12)*SR); before=before[:cut+int(.05*SR)]; before[cut:]*=np.linspace(1,0,len(before)-cut)   # one held breath
    after=[
        (crystal_shatter(r,0)*1.0,BURST,2.1),(drive(sweep(1.8,130,24,5)*exp(1.8,.5,.001),3.2),BURST,2.4),(noise(.5,r,500,9000)*exp(.5,.09,.0004),BURST,1.1),(grit(2.2,r,170,2600,12000,lambda u:(1-u)**1.2,.006,.92),BURST+.1,1.0),
        (choir(BURST,DROP+.4,(146.83,220,293.66,440),[1,.9,.75,.6,.3]),BURST,.50),(bells([1174.66,1760,1396.9,2349.3,1760,2093],.23,.6),BURST+.35,.12),
        # he comes down
        (rush(DROP-.25,LAND,[600,1500,3800],[0,.6,1.3]),DROP-.25,.95),(boss_slam(r,0),LAND,2.3),(crystal_shatter(r,1),LAND+.02,.8),(modal(2.6,[(73.4,.7,.8),(146.8,.6,.6),(220,.45,.4),(440,.3,.2)],r,0),LAND,.8),(choir(LAND+.1,END+.6,(73.42,146.83,220,293.66),[0,.9,1,.7,.3,0]),LAND+.1,.42)]
    x=mix((before,0,1.55),(mix(*after),0,1),(np.zeros(int(d*SR)),0,1))[:int(d*SR)]
    a=x+.30*sg.fftconvolve(x,cave(2.6,5200,11))[:len(x)]; b=x+.30*sg.fftconvolve(x,cave(2.6,5200,12))[:len(x)]
    y=np.stack([a,b],1); n=int(1.2*SR); y[-n:]*=np.linspace(1,0,n)[:,None]**2; return y
# ------------------------------------------------------------------ crystal form (RiftCrystalFx). The rises are timed to the attack's warning.
@sound(1,-15)
def crystal_charge(r,i):
    d=.86; u=np.linspace(0,1,int(d*SR)); up=sum(glide(f*(1+.5*u**2))*a for f,a in((293.66,.5),(440,.4),(880,.25),(1318.5,.18)))*u**1.4
    return room(mix((up,0,.55),(moving_band(r.randn(int(d*SR)),[700,1600,3400,6800],.9)*u**2,0,.9),(grit(d,r,190,2600,12000,lambda v:v**1.6,.004,.92),0,.9),(drive(sweep(d,50,96)*u**2,2),0,.5)),.2,1.3,6000)
@sound(4,-12.5)
def crystal_shot(r,i):
    f=r.uniform(.94,1.08); d=.42
    return room(mix((noise(.03,r,1800,13000)*exp(.03,.006,.0002),0,1.1),(modal(.6,[(1174*f,.08,.6),(1861*f,.07,.5),(2793*f,.05,.4),(4180*f,.03,.3)],r,.03),0,.75),(moving_band(r.randn(int(d*SR)),[5200,2400,900],1)*exp(d,.10,.004),0,1.3),(drive(sweep(.22,210,52)*exp(.22,.055),2.2),0,1.3)),.24,1.5,5600)
@sound(1,-14)
def petal_rise(r,i):
    d=1.05; u=np.linspace(0,1,int(d*SR)); notes=[587.33,698.46,880,1046.5,1174.66,1396.9,1760,2093]
    bells=mix(*[(modal(.9,[(f,.22,.6),(f*2.01,.13,.3),(f*3.02,.07,.18)],r,.001),.08+.05*k,.8) for k,f in enumerate(notes)])
    return room(mix((bells,0,.5),(moving_band(r.randn(int(d*SR)),[400,900,2600,4200],.9)*hump(d,.75,1.6),0,1.1),(sum(glide(f*(1+.12*u)) for f in(146.83,220,293.66))*hump(d,.7,1.5),0,.25),(grit(d,r,150,3000,12000,lambda v:v,.004,.9),0,.5)),.3,1.8,6200)
@sound(3,-14)
def petal_shot(r,i):
    f=r.uniform(.95,1.07); d=.5
    return room(mix((moving_band(r.randn(int(d*SR)),[1500,4600,1700],1.1)*hump(d,.22,1.8),0,1.5),(modal(.7,[(880*f,.13,.5),(1760*f,.10,.4),(2637*f,.07,.3),(3960*f,.04,.2)],r,.02),.01,.7),(noise(.015,r,3000,14000)*exp(.015,.003,.0002),0,.7),(sweep(.18,170,70)*exp(.18,.04),0,.7)),.26,1.6,6000)
@sound(1,-12)
def rift_crack(r,i):
    # the arm goes up, strikes at 0.45 s, and the crack runs until it erupts at 0.95 s
    w=int(.5*SR); run=np.zeros(int(1.05*SR)); g=grit(.6,r,320,600,8000,lambda v:.4+.6*v,.006,.45); run[int(.45*SR):int(.45*SR)+len(g)]=g[:len(run)-int(.45*SR)]
    return room(mix((moving_band(r.randn(w),[300,1200,3200],1)*hump(.5,.7,2),0,1.1),(drive(sweep(.5,140,36)*exp(.5,.12),2.4),.45,1.5),(noise(.05,r,700,9000)*exp(.05,.010,.0003),.45,1),(modal(.8,[(392,.12,.6),(740,.10,.5),(1480,.07,.4),(2600,.05,.3)],r,.04),.45,.7),(run,0,1.2),(drive(sweep(.6,42,88)*np.linspace(0,1,int(.6*SR))**1.5,2),.45,.6)),.3,2.0,4600)
@sound(4,-13)
def spike_burst(r,i):
    f=r.uniform(.9,1.12)
    return room(mix((drive(sweep(.25,170,48)*exp(.25,.06),2.4),0,1.3),(noise(.05,r,600,10000)*exp(.05,.012,.0003),0,1),(modal(.6,[(620*f,.07,.6),(1180*f,.07,.5),(2350*f,.05,.4),(4100*f,.03,.25)],r,.08),0,.8),(grit(.5,r,240,1800,11000,lambda u:(1-u)**2,.005,.7),.01,.8)),.24,1.6,5000)
@sound(2,-12.5)
def crystal_sweep(r,i):
    # drawn back, then cut at 0.70 s
    d=1.1; draw=hump(.5,.6,1.6)*.5; cut=moving_band(r.randn(int(.5*SR)),[500,1500,5200,1300],1)*hump(.5,.42,2.4)
    return room(mix((moving_band(r.randn(int(.5*SR)),[400,1100],1)*draw,.02,.8),(glide(np.linspace(520,1240,int(.5*SR)))*draw,.05,.12),(cut,.48,1.8),(modal(1.0,[(784,.2,.5),(1568,.15,.4),(2352,.11,.3),(3520,.07,.2)],r,.02),.68,.55),(drive(sweep(.35,150,44)*hump(.35,.35,2),2),.55,.9),(np.zeros(int(d*SR)),0,1)),.28,1.8,5600)
@sound(3,-14.5)
def crystal_break(r,i):
    f=r.uniform(.9,1.15)
    return room(mix((noise(.04,r,1500,11000)*exp(.04,.008,.0002),0,1),(modal(.5,[(1310*f,.05,.5),(2090*f,.05,.5),(3240*f,.04,.4),(4900*f,.03,.3)],r,.08),0,.9),(grit(.6,r,300,2800,12000,lambda u:(1-u)**2,.004,.88),.005,1.0),(sweep(.1,190,70)*exp(.1,.024),0,.7)),.2,1.3,5600)
# ------------------------------------------------------------------ the Sunlance (SunlanceLook): warm major notes against his cold minor ones
SUN=[293.66,369.99,440,587.33,739.99,880,1174.66,1480]
@sound(4,-13)
def lance_shot(r,i):
    d=.36; k=r.uniform(.97,1.03); f=np.interp(T(d),[0,.01,.05,.14,d],[4100,2300,1180,700,560])*k
    ray=glide(f+f*.35*np.sin(2*np.pi*np.cumsum(f*2.01)/SR)*np.exp(-T(d)/.025))*exp(d,.055,.0006); bell=modal(.5,[(1174.66*k,.07,.6),(1480*k,.06,.4),(2349*k,.045,.35),(3520*k,.03,.2)],r,.004)
    return drive(room(mix((noise(.012,r,2000,13000)*exp(.012,.002,.0001),0,.6),(drive(sweep(.2,240,58,7)*exp(.2,.045,.0006),2.4),0,1.05),(ray,0,.55),(moving_band(r.randn(int(d*SR)),[7000,3200,1500],1.1)*exp(d,.05,.0005),0,.75),(bell,.004,.42)),.26,1.4,4600),1.1)
@sound(1,-13)
def seed_fall(r,i):
    d=2.0; u=np.linspace(0,1,int(d*SR)); fall=mix(*[(modal(.9,[(f,.25,.6),(f*2.01,.14,.3),(f*3.02,.08,.15)],r,.001),.1+.21*k,.8) for k,f in enumerate(SUN[::-1])])
    return room(mix((fall,0,.5),(moving_band(r.randn(int(d*SR)),[4200,2400,1300,700],.9)*np.sin(np.pi*u)**1.2,0,.8),(sum(glide(np.interp(u,[0,1],[f*1.5,f])) for f in(293.66,369.99,440))*u**1.5*np.clip((1-u)*8,0,1),0,.22),(modal(1.6,[(293.66,.6,.6),(440,.5,.5),(587.33,.4,.4),(1174.66,.25,.25)],r,.001),1.9,1.0),(sweep(.4,120,46)*exp(.4,.1),1.9,.9)),.34,2.4,6000)
@sound(1,-11.5)
def lance_grow(r,i):
    d=1.15; u=np.linspace(0,1,int(d*SR)); locks=mix(*[(mix((modal(.3,[(900+130*k,.04,.6),(1810+150*k,.04,.5),(3300,.03,.3)],r,.08),0,1),(noise(.02,r,2000,11000)*exp(.02,.004),0,.5)),.06+.085*k,.5+.04*k) for k in range(9)])
    chord=sum(modal(2.6,[(f,.7,.6),(f*2.01,.4,.25),(f*3.01,.25,.12)],r,.001) for f in SUN[:6])
    return room(mix((drive(sweep(.5,150,44)*exp(.5,.12),2.4),0,1.1),(locks,0,.55),(moving_band(r.randn(int(d*SR)),[500,1300,3400,7000],.9)*u**1.6,0,.9),(sum(glide(f*(.5+.5*u**.7)) for f in(293.66,440,587.33))*u**1.5,0,.24),(chord,.95,.30),(drive(sweep(.8,110,36)*exp(.8,.2),2.6),.95,1.3),(grit(.9,r,220,3200,13000,lambda v:(1-v)**1.4,.004,.9),.95,.7)),.3,2.2,6000)
@sound(1,-18)
def lance_ready(r,i):
    return room(mix(*[(modal(1.0,[(f,.28,.6),(f*2.01,.16,.3),(f*3.02,.09,.15)],r,.001),.075*k,.9) for k,f in enumerate([587.33,739.99,880,1174.66])]),.26,1.7,6500)
@sound(1,-10.5)
def lance_beam(r,i):
    # 0.35 s of breath, then 1.2 s of light (Sunlance.beamWindup, beamSeconds)
    w,b=.35,1.2; n=int(b*SR); t=np.arange(n)/SR; body=np.clip(t/.03,0,1)*np.clip((b-t)/.22,0,1); up=np.linspace(0,1,int(w*SR))
    hum=sum(saw(np.full(n,f*(1+.003*k)),18)*a for f,a in((73.42,.7),(146.83,.6),(220,.45),(293.66,.4),(369.99,.3)) for k in(-1,1)); hum=hum*(1+.25*np.sin(2*np.pi*31*t))*body
    sing=sum(np.sin(2*np.pi*f*t+.6*np.sin(2*np.pi*6*t))*a for f,a in((1174.66,.3),(1480,.2),(1760,.18),(2349,.1)))*body
    return room(mix((moving_band(r.randn(int(w*SR)),[600,1800,5200],.9)*up**2,0,1.1),(glide(np.geomspace(220,880,int(w*SR)))*up**2,0,.35),(drive(sweep(.7,170,34)*exp(.7,.16,.001),3),w,2.0),(noise(.3,r,500,9000)*exp(.3,.05,.0004),w,.9),(drive(hum*.25,2.2),w,.75),(sing,w,.32),(moving_band(r.randn(n),[2600,4200,3000,1500],.8)*body,w,.8),(grit(b,r,300,2600,12000,lambda v:.8,.004,.9),w,.6),(modal(1.6,[(293.66,.5,.6),(587.33,.4,.4),(880,.3,.3)],r,.001),w+b-.1,.5)),.3,2.0,5600)
def wrap(x,d): n=int(d*SR); y=x[:n].copy(); m=x[n:]; y[:len(m)]+=m[:n]; return y
def loopnoise(d,r,lo,hi):
    n=int(d*SR); F=np.fft.rfft(r.randn(n)); f=np.fft.rfftfreq(n,1/SR); H=1/np.sqrt(1+(lo/np.maximum(f,1))**6)/np.sqrt(1+(f/hi)**6); x=np.fft.irfft(F*H,n); return x/x.std()*.3
# Balance in dB (below 220 Hz, above 1.4 kHz): keeps weight without burying the detail small speakers can play.
TILT={'lance_shot':(-7,8),'lance_beam':(-4,5),'lance_grow':(-3,4),'seed_fall':(-3,3),'crystal_shot':(-8,7),'spike_burst':(-7,9),'rift_crack':(-6,8),'crystal_sweep':(-5,4),'crystal_charge':(-3,2),'arc_walk':(-10,13),'arc_run':(-9,12),'arc_land':(-6,9),'arc_jump':(-6,6),'arc_boost':(-3,2),'arc_hurt':(-6,8),'rifle':(-7,9),'reload':(-4,2),'hound_step':(-9,9),'hound_growl':(-5,5),'hound_bark':(-3,4),'hound_lunge':(-3,3),
'disruptor_step':(-7,10),'disruptor_pulse':(-4,6),'metal_hurt':(-3,3),'boss_step':(-5,9),'boss_cannon':(-5,8),'boss_slam':(-4,8),'boss_armbreak':(-4,7),'boss_roar':(-3,7),'boss_down':(-4,8),'boss_slash':(-3,3),'boss_teleport':(-3,2),'warden_shot':(-4,4),'relay_shot':(-3,3),
'crate_hit':(-4,8),'crate_drag':(-2,4),'gate_move':(-3,3),'gate_stop':(-4,8),'cave_shift':(-3,9),'ui_select':(-4,2),'lock':(-3,3),'objective':(-5,0)}
if __name__=='__main__':
    os.makedirs(OUT,exist_ok=True)
    for name,(fn,count,target,loop) in BANK.items():
        if F and F not in name: continue
        for i in range(count):
            x=fn(seed(name,i),i)
            for k,v in TILT.items():
                if name.startswith(k): x=tilt(np.asarray(x,float),*v)
            x=finish(x,target,0 if loop else .012,not loop)
            if loop: k=0
            save(os.path.join(OUT,f'{name}_{i+1}.wav' if count>1 else f'{name}.wav'),x)
    print('rendered',len(BANK))
