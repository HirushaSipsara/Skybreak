"""Renders the carved-vault interface art as lit relief: every sprite is a height map with bronze, slate and crystal materials,
shaded with one shared light so all screens belong to the same place. Usage: make_art.py <output folder> [names...]"""
import sys, os, math
import numpy as np
from scipy import ndimage as nd
from PIL import Image, ImageDraw, ImageFont
OUT=sys.argv[1]; ONLY=set(sys.argv[2:]); SS=2
BOLD=os.path.join(OUT,'SkybreakRift-Bold.ttf'); REG=os.path.join(OUT,'SkybreakRift-Regular.ttf')
BRONZE=np.array([.40,.215,.095]); SLATE=np.array([.013,.020,.026]); STONE=np.array([.36,.39,.41]); CYAN=np.array([.16,.95,.96]); VIOLET=np.array([.66,.28,1.0]); AMBER=np.array([1.0,.55,.17])
def noise(h,w,scale,seed,octaves=4):
    r=np.random.RandomState(seed); out=np.zeros((h,w)); amp=1; tot=0
    for o in range(octaves):
        s=max(1,scale/2**o); gh,gw=int(h/s)+3,int(w/s)+3
        g=r.rand(gh,gw); yy,xx=np.mgrid[0:h,0:w]; out+=amp*nd.map_coordinates(g,[yy/s,xx/s],order=1); tot+=amp; amp*=.55
    return out/tot
def smooth(a,b,x): t=np.clip((x-a)/(b-a+1e-9),0,1); return t*t*(3-2*t)
def dist(mask): return nd.distance_transform_edt(mask)
def poly(h,w,pts):
    im=Image.new('L',(w*2,h*2),0); ImageDraw.Draw(im).polygon([(x*2,y*2) for x,y in pts],fill=255)
    return np.asarray(im.resize((w,h),Image.BOX),float)/255
def octagon(x0,y0,x1,y1,c): return [(x0+c,y0),(x1-c,y0),(x1,y0+c),(x1,y1-c),(x1-c,y1),(x0+c,y1),(x0,y1-c),(x0,y0+c)]
class Relief:
    def __init__(s,w,h):
        s.W,s.H=w,h; s.w,s.h=w*SS,h*SS; s.z=np.zeros((s.h,s.w)); s.col=np.zeros((s.h,s.w,3)); s.metal=np.zeros((s.h,s.w)); s.rough=np.full((s.h,s.w),.6); s.em=np.zeros((s.h,s.w,3)); s.a=np.zeros((s.h,s.w))
    def shape(s,pts): return poly(s.h,s.w,[(x*SS,y*SS) for x,y in pts])
    def lay(s,mask,color,height,bevel,metal=0,rough=.6,alpha=1,profile='chamfer',seed=0,grain=.0,scale=12):
        """Raise a shape above whatever is there. bevel in output pixels."""
        d=dist(mask>.5)/SS; k=np.clip(d/max(bevel,1e-3),0,1)
        if profile=='round': k=np.sqrt(np.clip(1-(1-k)**2,0,1))
        n=noise(s.h,s.w,scale*SS,seed) if grain else .5
        top=s.z+height*k+(n-.5)*grain*2
        s.z=np.where(mask>.5,top,s.z); m=mask[...,None]
        c=np.asarray(color)*(1+(n-.5)*.55 if grain else 1)[...,None] if grain else np.asarray(color)[None,None,:]
        s.col=s.col*(1-m)+c*m; s.metal=s.metal*(1-mask)+metal*mask; s.rough=s.rough*(1-mask)+rough*mask; s.a=np.maximum(s.a,mask*alpha) if height>=0 else s.a
    def cut(s,mask,depth,soft=1.0): s.z-=depth*nd.gaussian_filter(np.clip(mask,0,1),soft*SS*.5)
    def glow(s,mask,color,power=1.0,spread=0,halo=0.0):
        s.em+=mask[...,None]*np.asarray(color)*power
        if spread: s.em+=(nd.gaussian_filter(mask,spread*SS)*halo)[...,None]*np.asarray(color)
    def render(s,wear=.6,ao=.55,exposure=1.0,strength=1.0):
        z=s.z*SS*strength; gy,gx=np.gradient(z); nz=1/np.sqrt(1+gx*gx+gy*gy); nx,ny=-gx*nz,-gy*nz
        def lit(l): l=np.array(l)/np.linalg.norm(l); return np.clip(nx*l[0]+ny*l[1]+nz*l[2],0,1),l
        key,L=lit((-.45,-.75,.62)); rim,_=lit((.7,.6,.35)); out=np.zeros_like(s.col)
        h=np.array(L)+[0,0,1]; h/=np.linalg.norm(h); nh=np.clip(nx*h[0]+ny*h[1]+nz*h[2],0,1)
        blur=nd.gaussian_filter(s.z,5*SS); occ=np.clip(1-ao*np.clip((blur-s.z)/6,0,1),.25,1)
        edge=np.clip((s.z-nd.gaussian_filter(s.z,1.6*SS))*.9,0,1)*wear
        base=s.col*(1+edge[...,None]*1.6)
        diff=(.20+.95*key+.10*rim*0)[...,None]*base
        diff+=rim[...,None]*np.array([.03,.10,.12])*(.35+s.metal[...,None])
        gloss=np.clip(1-s.rough,0,1); p=6+gloss*90
        spec=(nh**p)*(.25+gloss*1.7)
        env=np.clip(-ny*.5+.5,0,1); env=smooth(.35,.95,env)*.55+smooth(.0,.3,1-env)*.10
        f0=.05*(1-s.metal)[...,None]+base*s.metal[...,None]
        out=diff*(1-.55*s.metal[...,None])+(spec*1.5+env*s.metal*.9)[...,None]*f0*1.6
        out=out*occ[...,None]*exposure+s.em
        out=out/(1+np.clip(out-.8,0,None)*.6); out=np.clip(out,0,1)**(1/2.0)
        e=np.clip(s.em.max(-1),0,1); a=np.clip(np.maximum(s.a,e),0,1)
        rgba=np.dstack([out*a[...,None],a]).reshape(s.H,SS,s.W,SS,4).mean((1,3)); al=np.clip(rgba[...,3:],1e-4,1); rgb=rgba[...,:3]/al
        # keep colour under transparent pixels, so bilinear filtering never picks up a dark fringe
        hole=rgba[...,3]<.004
        if hole.any() and not hole.all():
            idx=nd.distance_transform_edt(hole,return_distances=False,return_indices=True); rgb=rgb[idx[0],idx[1]]
        return Image.fromarray((np.dstack([np.clip(rgb,0,1),rgba[...,3]])*255+.5).astype('uint8'),'RGBA')
def text_mask(w,h,txt,font,size,cx,cy,track=0):
    f=ImageFont.truetype(font,int(size*SS)); im=Image.new('L',(w*SS,h*SS),0); d=ImageDraw.Draw(im)
    widths=[d.textlength(c,font=f) for c in txt]; total=sum(widths)+track*SS*(len(txt)-1); x=cx*SS-total/2
    for c,wd in zip(txt,widths): d.text((x,cy*SS),c,font=f,fill=255,anchor='ls'); x+=wd+track*SS
    return np.asarray(im,float)/255
def crystal(r,pts,color,seed=0,power=.55,facets=None,lit=True,height=9):
    m=r.shape(pts); r.lay(m,np.asarray(color)*(.30 if lit else .10)+(.0 if lit else .015),height,min(9,height),0,.12,1)
    P=np.array(pts,float); c=P.mean(0); yy,xx=np.mgrid[0:r.h,0:r.w]; yy=yy/SS; xx=xx/SS
    ang=np.arctan2(yy-c[1],xx-c[0]); rs=np.random.RandomState(seed); shade=np.zeros((r.h,r.w)); A=np.arctan2(P[:,1]-c[1],P[:,0]-c[0]); o=np.argsort(A); A=A[o]
    idx=np.searchsorted(A,ang)%len(A); lum=rs.rand(len(A))*.8+.35; shade=lum[idx]
    if lit:
        d=dist(m>.5)/SS; core=np.clip(d/max(d.max(),1),0,1)
        r.em+=(m*shade*(.35+.9*core**1.3)*power)[...,None]*np.asarray(color)+(m*np.clip(core-.55,0,1)*power*.9)[...,None]
    else: r.em+=(m*shade*.05)[...,None]*np.asarray(color)
def runes_along(w,h,items,size):
    im=Image.new('L',(w*SS,h*SS),0)
    f=ImageFont.truetype(BOLD,int(size*SS))
    for ch,x,y,rot in items:
        g=Image.new('L',(int(size*SS*2),)*2,0); ImageDraw.Draw(g).text((size*SS,size*SS*1.0),ch,font=f,fill=255,anchor='mm'); g=g.rotate(rot,Image.BICUBIC)
        im.paste(255,(int(x*SS-size*SS),int(y*SS-size*SS)),g)
    return np.asarray(im,float)/255
ART={}
def art(fn): ART[fn.__name__]=fn; return fn
def rivet(r,x,y,rad): yy,xx=np.mgrid[0:r.h,0:r.w]; m=((xx/SS-x)**2+(yy/SS-y)**2<rad*rad).astype(float); r.lay(m,BRONZE*1.15,rad*.9,rad,1,.32,1,'round')
def slab(r,x0,y0,x1,y1,c,rim,fill_alpha=.9,color=BRONZE,depth=3.2,seed=3):
    outer=r.shape(octagon(x0,y0,x1,y1,c)); r.lay(outer,color,depth+1.5,2.6,1,.40,1,grain=.35,scale=7,seed=seed)
    k=rim*.42; inner=r.shape(octagon(x0+rim,y0+rim,x1-rim,y1-rim,max(1,c-k)))
    r.z=np.where(inner>.5,r.z-depth-1.2,r.z); n=noise(r.h,r.w,26*SS,seed+9)*.6+noise(r.h,r.w,5*SS,seed+4)*.4
    m=inner[...,None]; r.col=r.col*(1-m)+SLATE*(.75+n[...,None]*.7)*m; r.metal*=1-inner; r.rough=r.rough*(1-inner)+.72*inner; r.z+=np.where(inner>.5,(n-.5)*1.1,0)
    r.a=r.a*(1-inner)+fill_alpha*inner; return inner
@art
def button():
    r=Relief(320,112); slab(r,4,10,316,102,16,5,.88); 
    for x in(4,316): crys=[(x-0,56-15),(x+(11 if x<9 else -11),56),(x,56+15)]
    return r.render()
@art
def button_glow():
    w,h=320,112; r=Relief(w,h); m=r.shape(octagon(8,14,312,98,14)); d=dist(m>.5)/SS
    e=np.exp(-d/9)*(m>.5); r.em+=e[...,None]*.9; r.em+=(np.exp(-dist(m<=.5)/SS/3)*(m<=.5)*.5)[...,None]; r.a=e*0
    im=np.asarray(r.render(),float); a=im[...,3]/255; return Image.fromarray(np.dstack([np.full((h,w,3),255.),a*255]).astype('uint8'),'RGBA')
@art
def panel():
    n=288; r=Relief(n,n); slab(r,10,10,n-10,n-10,30,5,.93)
    c=64
    for sx in(0,1):
        for sy in(0,1):
            f=lambda x,y:(n-x if sx else x,n-y if sy else y)
            pts=[f(*p) for p in[(4,40),(40,4),(c+26,4),(c+16,17),(46,17),(17,46),(17,c+16),(4,c+26)]]; r.lay(r.shape(pts),BRONZE*1.1,5,3,1,.34,1,grain=.3,seed=sx*2+sy)
            x,y=f(29,29); crystal(r,[(x-8,y),(x,y-8),(x+8,y),(x,y+8)],CYAN,seed=sx+sy*2,power=.6,height=6)
            for q in((14,72),(72,14)): x,y=f(*q); rivet(r,x,y-0,3.2)
    return r.render()
@art
def plate():
    n=160; r=Relief(n,n); slab(r,4,4,n-4,n-4,16,3.6,.80,depth=2.4); return r.render()
@art
def key():
    r=Relief(112,80); m=r.shape(octagon(4,4,108,76,10)); r.lay(m,STONE*.30,9,7,0,.62,1,grain=.4,seed=5); i=r.shape(octagon(13,11,99,65,7)); r.lay(i,STONE*.42,-2.4,3,0,.7,1,grain=.3,seed=8); return r.render()
@art
def gem_on():
    r=Relief(64,64); crystal(r,[(32,4),(52,24),(46,46),(32,60),(18,46),(12,24)],CYAN,seed=4,power=.8,height=10); return r.render()
@art
def gem_off():
    r=Relief(64,64); crystal(r,[(32,4),(52,24),(46,46),(32,60),(18,46),(12,24)],np.array([.35,.55,.62]),seed=4,lit=False,height=10); return r.render(exposure=1.25)
@art
def shard_on():
    r=Relief(36,64); crystal(r,[(19,3),(31,16),(26,52),(15,61),(5,46),(9,14)],np.array([.85,1,1]),seed=2,power=.75,height=8); return r.render()
@art
def shard_off():
    r=Relief(36,64); crystal(r,[(19,3),(31,16),(26,52),(15,61),(5,46),(9,14)],np.array([.35,.5,.56]),seed=2,lit=False,height=8); return r.render(exposure=1.2)
@art
def bar_frame():
    r=Relief(320,64); slab(r,3,8,317,56,14,6,.92,depth=3.4,seed=6)
    for x in(3,317): s=1 if x<9 else -1; r.lay(r.shape([(x,32),(x+s*13,19),(x+s*24,32),(x+s*13,45)]),BRONZE*1.2,4,3,1,.3,1)
    return r.render()
@art
def bar_fill():
    w,h=512,40; r=Relief(w,h); rs=np.random.RandomState(8); x=-20
    r.a[:]=1; r.col[:]=.1
    while x<w+20:
        nx=x+rs.randint(16,38); t=rs.randint(-9,10); r.lay(r.shape([(x,-2),(nx,-2),(nx+t,h+2),(x+t,h+2)]),np.ones(3)*(.32+rs.rand()*.22),4+rs.rand()*3,5,0,.18,1); r.em+=r.shape([(x,-2),(nx,-2),(nx+t,h+2),(x+t,h+2)])[...,None]*(.10+rs.rand()*.22); x=nx
    yy=np.linspace(0,1,r.h)[:,None]; r.em+=(np.exp(-((yy-.5)/.24)**2)*.28)[...,None]; im=np.asarray(r.render(),float); im[...,3]=255; return Image.fromarray(im.astype('uint8'),'RGBA')
def emblem(kind,color):
    n=176; r=Relief(n,n); c=n/2; ring=lambda k:[(c+k*math.cos(math.radians(a)),c+k*math.sin(math.radians(a))) for a in range(-90,270,60)]
    r.lay(r.shape(ring(84)),BRONZE*1.05,8,5,1,.36,1,grain=.4,seed=2); r.lay(r.shape(ring(70)),SLATE*1.3,-6,3,0,.7,1,grain=.3,seed=3); r.lay(r.shape(ring(60)),BRONZE*.55,2,2,1,.5,1); r.lay(r.shape(ring(56)),SLATE*.9,-2.4,2,0,.75,1)
    for a in range(-90,270,60): rivet(r,c+77*math.cos(math.radians(a)),c+77*math.sin(math.radians(a)),4)
    if kind=='health': pts=[[(c-34,c-10),(c-20,c-28),(c-3,c-20),(c-2,c+34)],[(c+34,c-10),(c+20,c-28),(c+3,c-20),(c+2,c+34)]]
    elif kind=='ammo': pts=[[(c-22,c+28),(c-28,c-6),(c-18,c-30),(c-10,c-4),(c-12,c+28)],[(c-7,c+30),(c-9,c-14),(c,c-40),(c+9,c-14),(c+7,c+30)],[(c+22,c+28),(c+28,c-6),(c+18,c-30),(c+10,c-4),(c+12,c+28)]]
    for i,p in enumerate(pts): crystal(r,p,color,seed=i+3,power=.72,height=9)
    r.em+=(nd.gaussian_filter(sum(r.shape(p) for p in pts),9*SS)*.35*(r.shape(ring(56))))[...,None]*np.asarray(color)
    return r.render()
@art
def emblem_health(): return emblem('health',CYAN)
@art
def emblem_ammo(): return emblem('ammo',CYAN)
@art
def frieze():
    w,h=1024,40; r=Relief(w,h); r.a[:]=1; r.col[:]=SLATE*.6; full=np.ones((r.h,r.w)); yy=(np.mgrid[0:r.h,0:r.w][0])/SS
    for y0,y1 in((0,6),(34,40)): r.lay(((yy>=y0)&(yy<y1)).astype(float),BRONZE,3,2,1,.4,1)
    items=[(chr(0xE000+(i*11+3)%28),16+i*32,20,0) for i in range(32)]; m=runes_along(w,h,items,19); r.cut(m,2,1); r.col=r.col*(1-m[...,None])+BRONZE*.8*m[...,None]; r.metal=np.maximum(r.metal,m); return r.render()
@art
def runering():
    n=1024; r=Relief(n,n); c=n/2; yy,xx=np.mgrid[0:r.h,0:r.w]; yy=yy/SS-c; xx=xx/SS-c; rad=np.hypot(xx,yy); ang=np.degrees(np.arctan2(yy,xx))%360
    def band(a,b,col,hgt,bev,metal=1,rough=.4,cut=None,alpha=1):
        m=((rad>a)&(rad<b)); m=m if cut is None else m&cut; r.lay(m.astype(float),col,hgt,bev,metal,rough,alpha,grain=.4,seed=int(a))
    band(400,500,SLATE*1.6,5,4,0,.7,alpha=.96); band(486,506,BRONZE,8,5); band(394,408,BRONZE,7,4); band(330,338,BRONZE*.9,5,3,cut=(ang%45)>6)
    items=[]; k=36
    for i in range(k):
        a=i*360/k; t=math.radians(a)
        if abs((a%45)-22.5)>5: items.append((chr(0xE000+(i*5+1)%28),c+447*math.cos(t),c+447*math.sin(t),-a-90))
    m=runes_along(n,n,items,44); r.cut(m,4,1); r.em+=m[...,None]*CYAN*.62; r.em+=(nd.gaussian_filter(m,7*SS)*.34*(rad<500)*(rad>396))[...,None]*CYAN
    for i in range(8):
        a=math.radians(i*45+22.5); t=(math.cos(a),math.sin(a)); q=(-t[1],t[0]); P=lambda u,v:(c+t[0]*u+q[0]*v,c+t[1]*u+q[1]*v)
        r.lay(r.shape([P(388,-20),P(512,-26),P(512,26),P(388,20)]),BRONZE*1.1,8,5,1,.34,1,grain=.3,seed=i); crystal(r,[P(470,0),P(449,-11),P(424,0),P(449,11)],CYAN,seed=i,power=.7,height=7)
    return r.render()
@art
def logo():
    w,h=1500,430; r=Relief(w,h); txt='SKYBREAK'; base=318; m=text_mask(w,h,txt,BOLD,268,w/2-8,base,track=2)
    rs=np.random.RandomState(12)
    # letters are thick slabs: a dark extruded side behind, a bronze edge, a chiselled stone face
    side=np.zeros_like(m)
    for i in range(0,17): side=np.maximum(side,nd.shift(m,(i*SS,i*.35*SS),order=1))
    r.lay(side,BRONZE*.22,2,2,1,.55,1,grain=.5,seed=1); r.lay(nd.binary_dilation(m>.5,iterations=3*SS).astype(float),BRONZE*1.05,7,3.5,1,.33,1,grain=.45,seed=2)
    face=nd.binary_erosion(m>.5,iterations=int(1.5*SS)).astype(float); r.lay(face,STONE*.98,9,9,0,.58,1,grain=1.3,scale=22,seed=3)
    n2=noise(r.h,r.w,60*SS,21); r.col*=(1+(n2-.5)*.6*face)[...,None]
    # one rift tears through the word from upper right to lower left, with branches
    yy,xx=np.mgrid[0:r.h,0:r.w]; yy=yy/SS; xx=xx/SS
    im=Image.new('L',(r.w,r.h),0); d=ImageDraw.Draw(im); wide=Image.new('L',(r.w,r.h),0); dw=ImageDraw.Draw(wide)
    def tear(p,q,width,depth):
        pts=[p]; n=max(3,int(math.dist(p,q)/24)); nx,ny=-(q[1]-p[1]),q[0]-p[0]; L=math.hypot(nx,ny)
        for i in range(1,n): t=i/n; j=rs.uniform(-1,1)*15; pts.append((p[0]+(q[0]-p[0])*t+nx/L*j,p[1]+(q[1]-p[1])*t+ny/L*j))
        pts.append(q)
        for i,(a,b) in enumerate(zip(pts,pts[1:])):
            k=1-.75*abs(2*(i+.5)/n-1)**2 if depth==0 else 1-(i/n)*.85
            d.line([(a[0]*SS,a[1]*SS),(b[0]*SS,b[1]*SS)],fill=255,width=max(1,int(width*k*SS))); dw.line([(a[0]*SS,a[1]*SS),(b[0]*SS,b[1]*SS)],fill=255,width=max(1,int((width*k+9)*SS)))
            if depth<2 and rs.rand()<(.55 if depth==0 else .35):
                an=math.atan2(b[1]-a[1],b[0]-a[0])+rs.choice([-1,1])*rs.uniform(.5,1.2); ln=rs.uniform(35,110)*(1 if depth==0 else .5); tear(b,(b[0]+math.cos(an)*ln,b[1]+math.sin(an)*ln),width*.5,depth+1)
    tear((w*.965,h*.10),(w*.55,h*.52),11,0); tear((w*.55,h*.52),(w*.05,h*.80),10,0); tear((w*.72,h*.30),(w*.86,h*.86),6,1); tear((w*.34,h*.66),(w*.20,h*.12),6,1)
    crack=np.asarray(im,float)/255; edge=np.asarray(wide,float)/255; inside=(side>.5)
    r.cut(edge*face,5,3); r.cut(crack*inside,14,1)
    hot=nd.gaussian_filter(crack,.6*SS)*inside; r.em+=hot[...,None]*np.array([.62,1.25,1.25]); r.em+=(nd.gaussian_filter(crack,3.5*SS)*.8*inside)[...,None]*CYAN*.55; r.em+=(nd.gaussian_filter(crack,16*SS)*.8*inside)[...,None]*CYAN*.35
    r.em+=(nd.gaussian_filter(crack,3*SS)*.55*(~inside))[...,None]*CYAN*.6*(nd.gaussian_filter(inside.astype(float),14*SS))[...,None]
    # crystals grow out of the wound
    for x,y,s,a in((1318,112,44,.35),(1296,132,28,-.35),(1346,140,24,.95),(806,232,30,-.35),(842,240,22,.4),(150,330,30,-.5),(188,338,22,.25),(507,316,22,.35)):
        ca,sa=math.cos(a),math.sin(a); q=lambda u,v:(x+u*ca+v*sa*1,y+u*sa*-1*-1-v*ca); crystal(r,[q(0,s*1.5),q(s*.32,s*.7),q(s*.28,-s*.5),q(0,-s*.7),q(-s*.3,-s*.45),q(-s*.34,s*.75)],CYAN,seed=int(x),power=.75,height=10)
    img=r.render(wear=.9,exposure=1.12)
    g=np.clip(r.em.max(-1)+nd.gaussian_filter(crack,9*SS)*.8,0,1).reshape(h,SS,w,SS).mean((1,3))
    Image.fromarray(np.dstack([np.full((h,w),120),np.full((h,w),255),np.full((h,w),250),g*255]).astype('uint8'),'RGBA').save(os.path.join(OUT,'logo_glow.png'))
    return img
@art
def hit_arc():
    n=512; yy,xx=np.mgrid[0:n,0:n]; yy=yy-n/2+.5; xx=xx-n/2+.5; rad=np.hypot(xx,yy)/(n/2); ang=np.degrees(np.arctan2(xx,-yy)); a=np.exp(-((rad-.80)/.035)**2)*smooth(0,1,1-np.abs(ang)/34)+np.exp(-((rad-.80)/.12)**2)*.35*smooth(0,1,1-np.abs(ang)/40)
    return Image.fromarray(np.dstack([np.full((n,n,3),255.),np.clip(a,0,1)*255]).astype('uint8'),'RGBA')
@art
def tick():
    r=Image.new('RGBA',(32*4,64*4),(255,255,255,0)); d=ImageDraw.Draw(r); d.polygon([(40,8),(88,8),(76,248),(52,248)],fill=(255,255,255,255)); return r.resize((32,64),Image.LANCZOS)
for name,fn in ART.items():
    if ONLY and name not in ONLY: continue
    fn().save(os.path.join(OUT,name+'.png')); print(name)
