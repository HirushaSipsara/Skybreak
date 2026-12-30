"""Draws the Skybreak Rift typeface (Regular, Bold) from strokes: chamfered capitals, small capitals for lower case,
tabular figures, and a 28-letter rune alphabet at U+E000 used by the rift-code typing effect. Original work; no source font."""
import sys, os
from shapely.geometry import LineString, Polygon, box, MultiPolygon
from shapely.ops import unary_union
from shapely import affinity
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen
OUT = sys.argv[1]
O=[(1,0),(3,0),(4,1),(4,5),(3,6),(1,6),(0,5),(0,1),(1,0)]
P=[(0,0),(0,6),(3,6),(3.9,5.1),(3.9,3.5),(3,2.6),(0,2.6)]
G={
'A':[[(0,0),(1.75,6),(2.45,6),(4.2,0)],[(.75,1.8),(3.45,1.8)]],
'B':[[(0,3.1),(3,3.1),(3.75,3.8),(3.75,5.3),(3,6),(0,6),(0,0),(3.2,0),(4,.8),(4,2.3),(3,3.1)]],
'C':[[(4,4.8),(4,5),(3,6),(1,6),(0,5),(0,1),(1,0),(3,0),(4,1),(4,1.2)]],
'D':[[(0,0),(0,6),(2.7,6),(4,4.7),(4,1.3),(2.7,0),(0,0),(0,1)]],
'E':[[(3.6,6),(0,6),(0,0),(3.6,0)],[(0,3.1),(2.9,3.1)]],'F':[[(3.6,6),(0,6),(0,0)],[(0,2.9),(2.9,2.9)]],
'G':[[(4,4.8),(4,5),(3,6),(1,6),(0,5),(0,1),(1,0),(3,0),(4,1),(4,2.8),(2.3,2.8)]],
'H':[[(0,0),(0,6)],[(4,0),(4,6)],[(0,3.1),(4,3.1)]],'I':[[(0,0),(0,6)]],'J':[[(3.2,6),(3.2,1),(2.2,0),(1,0),(0,1),(0,1.5)]],
'K':[[(0,0),(0,6)],[(3.8,6),(1,3.05),(3.95,0)],[(0,3.05),(1.2,3.05)]],'L':[[(0,6),(0,0),(3.4,0)]],
'M':[[(0,0),(0,6),(.3,6),(2.5,2.6),(4.7,6),(5,6),(5,0)]],'N':[[(0,0),(0,6),(.3,6),(3.7,0),(4,0),(4,6)]],'O':[O+[(3,0)]],
'P':[P],'Q':[O+[(3,0)],[(2.3,1.8),(4.3,-.35)]],'R':[P,[(2,2.6),(4,0)]],
'S':[[(3.9,4.8),(3.9,5.1),(3,6),(.9,6),(0,5.1),(0,4),(.9,3.1),(3.1,3.1),(4,2.2),(4,.9),(3.1,0),(.9,0),(0,.9),(0,1.2)]],
'T':[[(0,6),(4.2,6)],[(2.1,6),(2.1,0)]],'U':[[(0,6),(0,1),(1,0),(3,0),(4,1),(4,6)]],'V':[[(0,6),(1.8,0),(2.4,0),(4.2,6)]],
'W':[[(0,6),(1.2,0),(1.6,0),(2.9,4.4),(4.2,0),(4.6,0),(5.8,6)]],'X':[[(0,6),(4.1,0)],[(4.1,6),(0,0)]],
'Y':[[(0,6),(2.1,2.9),(4.2,6)],[(2.1,2.9),(2.1,0)]],'Z':[[(0,6),(4,6),(4,5.6),(0,.4),(0,0),(4,0)]],
'0':[O+[(3,0)],[(1.75,2.4),(2.25,3.6)]],'1':[[(.6,4.8),(2,6),(2,0)],[(.6,0),(3.4,0)]],'2':[[(0,4.8),(0,5),(1,6),(3,6),(4,5),(4,3.9),(0,.4),(0,0),(4,0)]],
'3':[[(0,5),(1,6),(3.1,6),(3.9,5.2),(3.9,3.9),(3.1,3.1),(1.3,3.1)],[(3.1,3.1),(4,2.2),(4,.9),(3.1,0),(1,0),(0,1)]],'4':[[(3,0),(3,6),(2.7,6),(0,2),(0,1.6),(4.2,1.6)]],
'5':[[(3.8,6),(.2,6),(.2,3.5),(3,3.5),(4,2.5),(4,1),(3,0),(1,0),(0,.9)]],'6':[[(3.8,5.2),(3,6),(1,6),(0,5),(0,1),(1,0),(3,0),(4,1),(4,2.5),(3,3.5),(0,3.5)]],
'7':[[(0,6),(4,6),(4,5.5),(1.4,0)]],'8':[[(1,3.1),(.15,3.9),(.15,5.2),(1,6),(3,6),(3.85,5.2),(3.85,3.9),(3,3.1),(1,3.1),(0,2.2),(0,.9),(1,0),(3,0),(4,.9),(4,2.2),(3,3.1),(2,3.1)]],
'9':[[(.2,.8),(1,0),(3,0),(4,1),(4,5),(3,6),(1,6),(0,5),(0,3.5),(1,2.5),(4,2.5)]],
'-':[[(0,2.9),(2.2,2.9)]],'\u2013':[[(0,2.9),(3.2,2.9)]],'\u2014':[[(0,2.9),(5,2.9)]],'/':[[(0,-.4),(2.4,6.4)]],'\\':[[(2.4,-.4),(0,6.4)]],
'(':[[(1.3,6.6),(0,5.2),(0,.8),(1.3,-.6)]],')':[[(0,6.6),(1.3,5.2),(1.3,.8),(0,-.6)]],'[':[[(1.2,6.4),(0,6.4),(0,-.4),(1.2,-.4)]],']':[[(0,6.4),(1.2,6.4),(1.2,-.4),(0,-.4)]],
'<':[[(2.2,5.2),(0,3),(2.2,.8)]],'>':[[(0,5.2),(2.2,3),(0,.8)]],'+':[[(0,2.9),(3.2,2.9)],[(1.6,1.3),(1.6,4.5)]],'=':[[(0,3.8),(3,3.8)],[(0,2),(3,2)]],
'_':[[(0,-.6),(4,-.6)]],"'":[[(0,6.2),(0,4.7)]],'"':[[(0,6.2),(0,4.7)],[(1.3,6.2),(1.3,4.7)]],'!':[[(0,6),(0,2)]],'?':[[(0,5),(1,6),(2.8,6),(3.7,5.1),(3.7,4),(1.8,2.7),(1.8,1.9)]],
'%':[[(.4,0),(3.9,6)],[(.7,4),(.0,4.7),(.0,5.3),(.7,6),(1.2,5.3),(1.2,4.7),(.7,4),(.4,4.3)],[(3.7,0),(3.0,.7),(3.0,1.3),(3.7,2),(4.3,1.3),(4.3,.7),(3.7,0),(3.4,.3)]],
'&':[[(4.2,0),(1,4.2),(1,5.3),(1.7,6),(2.4,6),(3,5.3),(3,4.6),(0,2),(0,.9),(.9,0),(2.4,0),(4.1,2.2)]],'*':[[(0,3.5),(2,5.5)],[(2,3.5),(0,5.5)],[(1,3),(1,6)]],
'\u221e':[[(3,3),(1.9,4.2),(.9,4.2),(0,3.3),(0,2.6),(.9,1.7),(1.9,1.7),(4.1,4.2),(5.1,4.2),(6,3.3),(6,2.6),(5.1,1.7),(4.1,1.7),(2.6,3.4)]],
'\u2192':[[(0,3),(4,3)],[(2.4,4.8),(4.2,3),(2.4,1.2)]],'\u2190':[[(4.2,3),(.2,3)],[(1.8,4.8),(0,3),(1.8,1.2)]],
}
DOTS={'.':[(0,0)],':':[(0,.6),(0,3.8)],'\u00b7':[(0,2.7)],'\u2026':[(0,0),(1.7,0),(3.4,0)],'!':[(0,0)],'?':[(1.8,0)]}
R=[ # the rune alphabet
[[(0,0),(0,6),(2.6,4.4),(0,2.8)]],[[(0,0),(0,6)],[(0,6),(2.6,4.6)],[(0,4),(2.6,2.6)]],[[(0,6),(2.8,3),(0,0)],[(2.8,6),(2.8,0)]],[[(1.4,0),(1.4,6)],[(0,4.6),(1.4,6),(2.8,4.6)]],
[[(0,0),(0,6),(2.8,0),(2.8,6)]],[[(1.4,0),(1.4,6)],[(0,2.2),(2.8,3.8)]],[[(0,3),(1.5,6),(3,3),(1.5,0),(0,3),(.5,4)]],[[(0,0),(2.8,6)],[(2.8,0),(0,6)],[(1.4,3),(1.4,0)]],
[[(0,6),(0,2.6),(2.8,2.6),(2.8,6)],[(1.4,2.6),(1.4,0)]],[[(0,0),(0,6)],[(2.8,6),(0,3),(2.8,0)]],[[(0,6),(2.8,4.5),(0,3),(2.8,1.5),(0,0)]],[[(0,0),(1.4,6),(2.8,0)],[(1.4,3.4),(1.4,0)]],
[[(1.4,0),(1.4,6)],[(0,6),(1.4,4.2),(2.8,6)],[(0,2.6),(1.4,.8),(2.8,2.6)]],[[(0,0),(0,4),(1.4,6),(2.8,4),(2.8,0)],[(0,2),(2.8,2)]],[[(2.8,6),(0,4.6),(0,1.4),(2.8,0)],[(1,3),(2.8,3)]],[[(0,6),(2.8,6),(0,0),(2.8,0)],[(.4,3),(2.4,3)]],
[[(1.4,6),(0,4.5),(1.4,3),(2.8,4.5),(1.4,6),(1,5.6)],[(1.4,3),(1.4,0)]],[[(0,0),(0,6)],[(2.8,0),(2.8,6)],[(0,4.4),(2.8,1.6)]],[[(0,0),(2.8,3),(0,6)],[(0,3),(1.6,3)]],[[(0,1),(0,6),(2.8,5),(2.8,0)]],
[[(1.4,0),(1.4,2.4),(0,4.2),(0,6)],[(1.4,2.4),(2.8,4.2),(2.8,6)]],[[(0,0),(0,6),(1.4,4.6),(2.8,6),(2.8,0)]],[[(0,6),(1.4,3),(2.8,6)],[(0,0),(1.4,3),(2.8,0)]],[[(0,3),(1.4,1.6),(2.8,3),(1.4,4.4),(0,3),(.4,3.4)],[(1.4,4.4),(1.4,6)],[(1.4,1.6),(1.4,0)]],
[[(0,0),(0,6),(2.8,6)],[(0,3.2),(2.2,3.2),(2.2,0)]],[[(2.8,0),(2.8,6),(0,3.4),(2.8,2.2)]],[[(0,5),(2.8,6)],[(0,3),(2.8,4)],[(1.4,5.5),(1.4,0)]],[[(0,6),(0,0),(2.8,2.2)],[(0,3.6),(2.8,5.8)]]]
EM=1000; CAP=700
def outline(strokes,dots,w,scale=1.0,sw=1.0):
    st=w*sw; u=(CAP*scale-st)/6.0
    shapes=[]
    for s in strokes:
        line=LineString([(x*u,y*u) for x,y in s]); shapes.append(line.buffer(st/2,cap_style=2,join_style=2,mitre_limit=1.6))
    for x,y in dots:
        r=st*.62; shapes.append(affinity.rotate(box(x*u-r,y*u-r,x*u+r,y*u+r),45))
    g=unary_union(shapes)
    if strokes and all(-1<=y<=7 and (0<=y<=6 or abs(y-round(y))>1e-9 or y in(-.9,6.9)) for s in strokes for _,y in s) and not any(y in(-.35,-.4,6.4,6.6,-.6) for s in strokes for _,y in s):
        g=g.intersection(box(-2000,-st/2,4000,6*u+st/2))
    minx,miny,maxx,maxy=g.bounds
    # flat caps on vertical stems must reach the baseline and cap line
    return affinity.translate(g,-minx,st/2)
def quad(poly,pen):
    polys=poly.geoms if isinstance(poly,MultiPolygon) else [poly]
    for p in polys:
        p=p.simplify(.6)
        for ring,cw in [(p.exterior,True)]+[(i,False) for i in p.interiors]:
            pts=[(round(x),round(y)) for x,y in ring.coords[:-1]]
            area=sum(a[0]*b[1]-b[0]*a[1] for a,b in zip(pts,pts[1:]+pts[:1]))
            if (area>0)==cw: pts=pts[::-1]
            pen.moveTo(pts[0]); [pen.lineTo(q) for q in pts[1:]]; pen.closePath()
def extend(strokes):
    """Stems ending on the baseline or cap line get their flat ends pushed out by half a stroke."""
    out=[]
    for s in strokes:
        s=list(s)
        for end in (0,-1):
            nxt=s[1] if end==0 else s[-2]; x,y=s[end]
            if y in(0,6) and abs(nxt[1]-y)>.5:
                k=.9/abs(y-nxt[1]); s[end]=(x+(x-nxt[0])*k,y+(y-nxt[1])*k)
        out.append(s)
    return out
def build(weight,name,w):
    glyphs={}; cmap={}; adv={}
    def add(gname,code,geom,side,width=None):
        pen=TTGlyphPen(None)
        minx,_,maxx,_=geom.bounds; total=round(maxx-minx+2*side) if width is None else width
        geom=affinity.translate(geom,(total-(maxx-minx))/2-minx,0); quad(geom,pen); glyphs[gname]=pen.glyph(); adv[gname]=total
        for c in code: cmap[c]=gname
    for n,width in(('.notdef',500),('space',300)): glyphs[n]=TTGlyphPen(None).glyph(); adv[n]=width
    cmap[32]=cmap[0xa0]='space'
    for ch,strokes in G.items():
        geom=outline(extend(strokes),DOTS.get(ch,[]) ,w); side=58 if ch.isalnum() else 62
        add('u%04X'%ord(ch),[ord(ch)],geom,side,610 if ch.isdigit() else None)
        if ch.isalpha() and ch.isascii():
            add('u%04X'%ord(ch.lower()),[ord(ch.lower())],outline(extend(strokes),[],w,.77,.94),52)
    for ch,d in DOTS.items():
        if ch in G: continue
        add('u%04X'%ord(ch),[ord(ch)],outline([],d,w),66)
    add('comma',[ord(',')],affinity.translate(LineString([(40,70),(0,-120)]).buffer(w*.55,cap_style=2),0,40),66)
    add('semicolon',[ord(';')],unary_union([LineString([(40,70),(0,-120)]).buffer(w*.55,cap_style=2),affinity.translate(outline([],[(0,3.6)],w),-20,0)]),66)
    add('quoteright',[0x2019,0x2018],outline(extend(G["'"]),[],w),62)
    for i,strokes in enumerate(R): add('rune%02d'%i,[0xE000+i],outline(extend(strokes),[],w*.86),70,520)
    add('block',[0xE0FF],box(0,-40,430,CAP+40),40)
    order=['.notdef']+[g for g in glyphs if g!='.notdef']
    fb=FontBuilder(EM,isTTF=True); fb.setupGlyphOrder(order); fb.setupCharacterMap(cmap); fb.setupGlyf(glyphs)
    table=fb.font['glyf']; fb.setupHorizontalMetrics({g:(adv[g],getattr(table[g],'xMin',0) if table[g].numberOfContours else 0) for g in order})
    fb.setupHorizontalHeader(ascent=860,descent=-240)
    fb.setupNameTable({'familyName':'Skybreak Rift','styleName':weight,'uniqueFontIdentifier':'SkybreakRift-'+weight,'fullName':'Skybreak Rift '+weight,'psName':'SkybreakRift-'+weight,'version':'Version 1.0','copyright':'Drawn for Skybreak from original strokes.'})
    fb.setupOS2(sTypoAscender=860,sTypoDescender=-240,usWinAscent=900,usWinDescent=260,usWeightClass=700 if weight=='Bold' else 400,sCapHeight=CAP,sxHeight=540); fb.setupPost(); fb.save(os.path.join(OUT,name))
build('Regular','SkybreakRift-Regular.ttf',82); build('Bold','SkybreakRift-Bold.ttf',122)
print('ok')
