"""The crowned warden with the bell hammer. PixelLab drew the poses from one chosen picture; this takes the chosen frames and cleans them:
our palette, one place for feet and body in every frame, no loose pixels, closed outline. Frames are in src/boss_frames.
"""
from pathlib import Path
from PIL import Image
F=Path(__file__).resolve().parent/'boss_frames'
H=lambda s:tuple(int(s[i:i+2],16) for i in(0,2,4))
O=H('1a1226'); PALB=[H(c) for c in '1a1226 2b2a40 3d3c55 4f4a63 6f6678 a79fae d9d0c4 f3ead6 5a3b3a 5a2a2e d6a848 6b5a5e b89f7c'.split()]
def near(p): return min(PALB,key=lambda c:2*(c[0]-p[0])**2+4*(c[1]-p[1])**2+3*(c[2]-p[2])**2)
def load(name):
    im=Image.open(F/(name+'.png')).convert('RGBA'); g={}
    for y in range(im.height):
        for x in range(im.width):
            p=im.getpixel((x,y))
            if p[3]>127: g[(x,y)]=near(p)
    return g
def parts(g,diag=True):
    N=[(a,b) for a in(-1,0,1) for b in(-1,0,1) if (a or b) and (diag or not(a and b))]; left=set(g); out=[]
    while left:
        st=[left.pop()]; c=set(st)
        while st:
            x,y=st.pop()
            for a,b in N:
                k=(x+a,y+b)
                if k in left: left.remove(k); c.add(k); st.append(k)
        out.append(c)
    return out
def clean(g,small=40):
    for c in parts(g,False):
        if len(c)<small: [g.pop(k) for k in c]
    for _ in range(2):      # a pixel nobody shares a colour with takes the colour around it
        n=dict(g)
        for (x,y),v in g.items():
            if any(g.get((x+a,y+b))==v for a in(-1,0,1) for b in(-1,0,1) if a or b): continue
            q=[g[k] for k in((x-1,y),(x+1,y),(x,y-1),(x,y+1)) if k in g]
            r=[c for c in q if c!=O] or q
            if r: n[(x,y)]=max(r,key=r.count)
        g=n
    for (x,y) in [k for k,v in g.items() if v==O]:      # dark crumbs on the outside of the outline
        nb=sum((x+a,y+b) in g for a,b in((1,0),(-1,0),(0,1),(0,-1)))
        if nb<=1: g.pop((x,y))
    return g
def outline(g):
    # the old outer line goes, what hung on it goes too, then one even line of 1 px
    for _ in range(1):
        g={k:v for k,v in g.items() if v!=O or all((k[0]+a,k[1]+b) in g for a,b in((1,0),(-1,0),(0,1),(0,-1)))}
    for c in parts(g,False):
        if len(c)<7: [g.pop(k) for k in c]
    n=dict(g)
    for (x,y),v in g.items():
        if v!=O:
            for a,b in((1,0),(-1,0),(0,1),(0,-1)):
                if (x+a,y+b) not in g: n[(x+a,y+b)]=O
    return n
def place(g,dx,dy,w,h):
    im=Image.new('RGBA',(w,h),(0,0,0,0)); lost=0
    for (x,y),v in g.items():
        X,Y=x+dx,y+dy
        if 0<=X<w and 0<=Y<h: im.putpixel((X,Y),v+(255,))
        else: lost+=1
    return im,lost
SHIFT={'start_south':(0,0),'start_north':(0,0),'start_west':(0,0),'slamA_south':(-18,-14),'slamB_south':(-14,-14),'call_south':(-4,-10),'slamB_north':(-6,-10),'call_north':(-14,-10),'walk_west':(0,-10),'slamC_west':(-4,-12),'slamB_west':(-8,-14),'callC_west':(-2,-12),'fallA_south':(-12,-10),'fallB_south':(-14,-12)}
FOOT=86                                   # lowest row of the figure in the start picture
CX={'south':-9,'north':-7,'west':-7}      # brings the middle of the body to the middle of the cell
RED=H('e0203a')
def frame(name,small=40):
    """chosen PixelLab frame in the coordinates of the start picture, cleaned"""
    clip=name if name.startswith('start') else name.rsplit('_',1)[0]; dx,dy=SHIFT[clip]
    g={(x+dx,y+dy):v for (x,y),v in load(name).items()}
    return clean({k:v for k,v in g.items() if k[1]<FOOT},small)
def bob(g,at,n=1):
    """upper body n px lower; the legs take it up"""
    return {**{k:v for k,v in g.items() if k[1]>at},**{(x,y+n):v for (x,y),v in g.items() if y<=at-n+1}}
def lift(g,x0,x1,y0,n,bottom=85):
    """one boot n px off the ground"""
    o={k:v for k,v in g.items() if not(x0<=k[0]<=x1 and k[1]>=y0)}
    for (x,y),v in g.items():
        if x0<=x<=x1 and y>=y0+n: o[(x,y-n)]=v
    return o
def head(g,to,src='start_west',box=(37,22,53,44)):
    """skull and crown of the standing figure, so that the face stays visible"""
    s=frame(src); x0,y0,x1,y1=box
    o=dict(g)
    for (x,y),v in s.items():
        if x0<=x<=x1 and y0<=y<=y1 and not(y>=38 and x>=47): o[(x+to[0],y+to[1])]=v
    return o
def rub(g,*boxes):
    return {k:v for k,v in g.items() if not any(a<=k[0]<=c and b<=k[1]<=d for a,b,c,d in boxes)}
def eyes(g,pts,extra={}):
    g={**extra,**g}
    for p in pts: g[p]=RED
    return g
def pose(d,k):
    if d=='south':
        s=frame('start_south')
        if k==0: return lift(bob(s,66),35,46,77,2)
        if k==1: return s
        if k==2: return lift(bob(s,66),50,62,77,2)
        if k==3: return eyes(frame('slamA_south_03'),[(x+9,y+7) for x in(35,36,41,42) for y in(29,30)])
        if k==4: return rub(frame('slamB_south_08'),(20,68,30,86))
        if k==5: return frame('call_south_04')
    if d=='north':
        s=frame('start_north')
        if k==0: return lift(bob(s,62),32,44,81,2)
        if k==1: return s
        if k==2: return lift(bob(s,62),51,59,81,2)
        if k==3: return frame('slamB_north_04')
        if k==4: return frame('slamB_north_08')
        if k==5: return frame('call_north_04')
    if d=='west':
        if k==0: return rub(frame('walk_west_03'),(20,70,27,80),(20,28,33,36))
        if k==1: return frame('start_west')
        if k==2: return frame('walk_west_05')
        if k==3: return eyes(head(frame('slamC_west_06'),(-3,-1),box=(37,22,53,41)),[(x+7,y+7) for x in(34,35) for y in(27,28)],{(x+7,y+7):H('5a2a2e') for x,y in((26,32),(27,31),(27,32),(28,31))})
        if k==4: return head(frame('slamB_west_08'),(-6,7))
        if k==5: return head(rub(frame('callC_west_06'),(64,16,65,23),(70,70,82,75)),(-3,0))
def bone(g,x0,y0,x1,y1,l='d9d0c4',d='a79fae'):
    q={}; n=max(abs(x1-x0),abs(y1-y0))
    for i in range(n+1):
        x,y=round(x0+(x1-x0)*i/n),round(y0+(y1-y0)*i/n); q[(x,y)]=H(l); q[(x,y+1)]=H(d)
    for x,y in((x0,y0),(x1,y1)):
        for a,b in((-1,-1),(0,-1),(1,-1),(-1,2),(0,2),(1,2),(-1,0),(1,1)): q[(x+a,y+b)]=H(l if b<=0 else d)
    o=dict(g)
    for (x,y) in q:
        for a,b in((1,0),(-1,0),(0,1),(0,-1)):
            if (x+a,y+b) in o: o[(x+a,y+b)]=O
    o.update(q); return o
DIMB={H(a):H(b) for a,b in(('f3ead6','a79fae'),('d9d0c4','a79fae'),('a79fae','6f6678'),('6f6678','4f4a63'),('4f4a63','3d3c55'),('3d3c55','2b2a40'),('d6a848','b89f7c'),('b89f7c','6b5a5e'),('6b5a5e','5a3b3a'),('5a3b3a','5a2a2e'))}
def fall(k):
    if k==0: return frame('fallB_south_02')
    if k==1: return {p:(H('5a2a2e') if v in(H('d9d0c4'),H('f3ead6'),H('a79fae')) and p[0]<=34 and p[1]>=58 and p[1]<=68 else v) for p,v in frame('fallB_south_03').items()}
    if k==2: return frame('fallA_south_05',60)
    if k==3: return frame('fallA_south_06',60)
    g=frame('fallA_south_08',60)
    g=bone(g,16,80,30,82); g=bone(g,33,77,41,82); g=bone(g,62,80,74,82)
    return g if k==4 else {p:DIMB.get(v,v) for p,v in g.items()}
def flip(im): return im.transpose(Image.FLIP_LEFT_RIGHT)
def boss_sheets():
    S=Image.new('RGBA',(480,320),(0,0,0,0))
    for r,d in enumerate(('south','west','east','north')):
        for k in range(6):
            b='west' if d=='east' else d
            im,lost=place(outline(pose(b,k)),CX[b],79-FOOT,80,80)
            if lost: print('boss',d,k,'pixels outside the cell:',lost)
            S.paste(flip(im) if d=='east' else im,(k*80,r*80))
    f=[fall(k) for k in range(6)]; Z=Image.new('RGBA',(576,80),(0,0,0,0))
    for k,g in enumerate(f):
        im,lost=place(outline(g),-1,79-FOOT,96,80); Z.paste(im,(k*96,0))
        if lost: print('fall',k,'pixels outside the cell:',lost)
    return {'Boss':(S,80,80),'BossFall':(Z,96,80)}
