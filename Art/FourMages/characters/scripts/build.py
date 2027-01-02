"""Draws the mages, skeletons, portraits, marks and the dummy of Four Mages. Needs Pillow.

Run from the repo root: py Art/FourMages/characters/scripts/build.py <output folder>
The pixels are letters in mages.py, enemies.py and rest.py; the letters are colours in kit.py.
"""
import sys,random; from pathlib import Path; W=str(Path(__file__).parent); sys.path.insert(0,W)
from rest import *
from PIL import Image
import statistics as st
O=sys.argv[1]+'/'; Path(O).mkdir(parents=True,exist_ok=True); STATUE=W+'/../../Sources/dungeon-crawl/statue_sigmund.png'
out={}
for i,w in enumerate(WHO): out['Mage%d'%(i+1)]=sheet(frames(w),w); out['Portrait%d'%(i+1)]=G(PO[w],16,16).outlined().img(w)
for n in ENEMY: out[n]=sheet(eframes(n))
for n,f in FALL.items(): out[n]=sheet([[f(k) for k in range(5)]])
for n in MK: out['Mark'+n]=mark(n).img()
out['MarkBar']=sheet([[bar(k) for k in range(12)]])
d=Image.open(STATUE).convert('RGBA'); lum=lambda c:.2126*c[0]+.7152*c[1]+.0722*c[2]
q=d.load()
for x in range(32):
    for y in range(32):
        p=q[x,y]
        if p[3]<128: q[x,y]=(0,0,0,0)
        else:
            l=lum(p); q[x,y]=rgb('1a1226' if l<32 else '3d3c55' if l<62 else '4f4a63' if l<88 else '6f6678' if l<135 else 'a79fae')+(255,)
src=d.copy(); z=src.load()
for _ in range(2):
    z=d.copy().load()
    for x in range(32):
        for y in range(32):
            if not z[x,y][3]: continue
            nb=[z[a,b] for a,b in((x+1,y),(x-1,y),(x,y+1),(x,y-1)) if 0<=a<32 and 0<=b<32 and z[a,b][3]]
            ink=[c for c in nb if c[:3]!=rgb('1a1226')]
            if z[x,y][:3]!=rgb('1a1226') and z[x,y] not in nb and ink: q[x,y]=max(set(ink),key=ink.count)
out['Dummy']=d
for n,i in out.items(): i.save(O+n+'.png')
def px(i): return [i.getpixel((x,y)) for y in range(i.height) for x in range(i.width) if i.getpixel((x,y))[3]]
for n in ['Mage1','Mage2','Mage3','Mage4','Skeleton','Runner','Brute','Dummy']:
    i=out[n]
    if n!='Dummy': w=i.width//4; i=i.crop((w,0,2*w,i.height))
    p=px(i); a=[lum(c) for c in p]; b=[lum(c) for c in p if '%02x%02x%02x'%c[:3]!='1a1226']
    print('%-9s median all %3d  without outline %3d  mean %3d  f3ead6 %.1f%%'%(n,st.median(a),st.median(b),st.mean(b),100*sum(c[:3]==rgb('f3ead6') for c in p)/len(p)))
allowed={rgb(v) for v in PAL.values()}|{rgb(v) for r in RAMP.values() for v in r}
for n,i in out.items():
    bad={c for c in px(i) if c[:3] not in allowed or c[3]!=255}; assert not bad,(n,bad)
    if n in('Mage1','Mage2','Mage3','Mage4',*ENEMY,*FALL):
        w=24 if 'Brute' not in n else 40; h=32 if 'Brute' not in n else 48
        bb=[i.crop((x,y,x+w,y+h)).getbbox() for y in range(0,i.height,h) for x in range(0,i.width,w)]
        print(n,i.size,'bottoms',{b[3] for b in bb},'tops',min(b[1] for b in bb))
# mock-up
random.seed(4)
B=Image.new('RGBA',(420,236),rgb('1c1a2b')+(255,))
for y in range(0,236,16):
    for x in range(0,420,16):
        if ((x//16)*7+(y//16)*3)%5<3: B.paste(rgb('2b2a40')+(255,),(x,y,x+15,y+15))
it=[]
def add(n,x,y,r,c):
    i=out[n]; w,h=(40,48) if n=='Brute' else (24,32); it.append((y,x,i.crop((c*w,r*h,c*w+w,r*h+h)),w,h))
M_=[('Mage1',190,120,0,1),('Mage2',236,112,2,3),('Mage3',212,160,0,3),('Mage4',166,150,1,0)]
for m in M_: add(*m)
pl=[(x,y) for _,x,y,_,_ in M_]
def spot(r,lo=26):
    for _ in range(4000):
        x,y=random.randint(14,405),random.randint(36,230)
        if all(abs(x-a)>r or abs(y-b)>r*.7 for a,b in pl) and ((x-205)**2+(y-140)**2)**.5>44: pl.append((x,y)); return x,y
    raise SystemExit('full')
def face(x,y):
    dx,dy=205-x,140-y; return (2 if dx>0 else 1) if abs(dx)>abs(dy) else (0 if dy>0 else 3)
for n,k in(('Brute',2),('Runner',6),('Skeleton',40)):
    for j in range(k):
        x,y=spot({'Brute':30,'Runner':18,'Skeleton':15}[n]); near=((x-205)**2+(y-140)**2)**.5<75
        add(n,x,y,face(x,y),3 if (near and random.random()<.6) or (n!='Skeleton' and j==0) else random.randint(0,2))
for y,x,i,w,h in sorted(it,key=lambda t:t[0]):
    for a in range(-7 if w==24 else -14,7 if w==24 else 14):
        for b in(-1,0):
            if 0<=x+a<420: B.putpixel((x+a,min(235,y+b)),rgb('0d0b14')+(255,))
    B.alpha_composite(i,(max(0,x-w//2),max(0,y-h)))
free=[]
for y,x,i,w,h in it:
    if (x,y) in [(m[1],m[2]) for m in M_] or h==48: continue
    if all((X,Y)==(x,y) or abs(X-x)>20 or not(-52<Y-y<6) for Y,X,_,_,_ in it): free.append((x,y,i.getbbox()[1]))
free=free[::max(1,len(free)//4)]
for k,n in enumerate(['Fire','Water','Storm','Earth']):
    x,y,t=free[k]; t=y-32+t
    B.alpha_composite(out['Mark'+n],(x-5,t-15)); B.alpha_composite(out['MarkBar'].crop((k*33,0,k*33+11,3)),(x-5,t-4))
B.resize((1260,708),0).save(O+'_mockup.png')
g=B.convert('L').convert('RGBA'); g.resize((840,472),0).save(W+'/grey.png')
# overview
def row(ns,sc,fn):
    V=Image.new('RGBA',(sum(out[n].width+4 for n in ns),max(out[n].height for n in ns)),rgb('2b2a40')+(255,)); x=0
    for n in ns: V.alpha_composite(out[n],(x,0)); x+=out[n].width+4
    V.resize((V.width*sc,V.height*sc),0).save(W+'/'+fn)
row(['Mage1','Mage2','Mage3','Mage4'],5,'v.png'); row(['Skeleton','Runner','Brute'],5,'e.png')
row(['SkeletonFall','RunnerFall','BruteFall'],4,'f.png')
row(['Portrait1','Portrait2','Portrait3','Portrait4','MarkFire','MarkWater','MarkStorm','MarkEarth','Dummy'],8,'p.png')


def lit(image):
    """Iron two steps lighter, with a light rim where the light from above touches it."""
    lighter = {rgb(a) + (255,): rgb(b) + (255,) for a, b in
               (("3d3c55", "4f4a63"), ("4f4a63", "6f6678"), ("6f6678", "8b8394"), ("a79fae", "c6bfcb"))}
    outline, before, after = rgb("1a1226") + (255,), image.load(), image.copy()
    for y in range(image.height):
        for x in range(image.width):
            if before[x, y] in lighter:
                edge = y > 1 and before[x, y - 1] == outline and before[x, y - 2][3] == 0
                after.putpixel((x, y), rgb("c6bfcb") + (255,) if edge else lighter[before[x, y]])
    return after


for name in ("Brute", "BruteFall"):
    lit(Image.open(f"{O}{name}.png").convert("RGBA")).save(f"{O}{name}.png")
