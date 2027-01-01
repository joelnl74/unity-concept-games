"""Draws every sheet of this pass and checks it. Needs Pillow.

python build.py <output folder> <folder with the current game sheets>
"""
import sys; from pathlib import Path; HERE=Path(__file__).resolve().parent; sys.path.insert(0,str(HERE))
from PIL import Image,ImageDraw
from bomber import *; from cast import castframes,cast; from swing import swingframes; from mages import WHO
import kit
OUT=Path(sys.argv[1]); ART=Path(sys.argv[2]); OUT.mkdir(parents=True,exist_ok=True)
old=lambda n: Image.open(ART/(n+'.png')).convert('RGBA')
out={}; cell={}
def add(n,im,w,h): out[n]=im; cell[n]=(w,h)
for i,who in enumerate(WHO,1):
    s=sheet(castframes(who),who); add(f'Mage{i}Cast',s,32,32)
    m=old(f'Mage{i}')
    for r in range(4):
        held=s.crop((32,r*32,64,r*32+32)); assert held.getbbox()[0]>=4 and held.getbbox()[2]<=28,(who,r,held.getbbox())
        m.paste(held.crop((4,0,28,32)),(72,r*32))
    add(f'Mage{i}',m,24,32)
add('SkeletonSwing',sheet(swingframes()),40,36)
add('Archer',sheet(archframes()),32,32); add('ArcherFall',sheet([[archfall(k) for k in range(5)]]),24,32)
keep=PAL['h']; PAL['h']='7a3a44'; add('Archer_b',sheet(archframes()),32,32); add('ArcherFall_b',sheet([[archfall(k) for k in range(5)]]),24,32); PAL['h']=keep
add('Bomber',sheet(bombframes()),32,32); add('BomberFall',sheet([[bombfall(k) for k in range(5)]]),24,32)
add('Arrow',G("1 1 ii;1 11 ll;2 2 hllllllllllll;3 1 ii;3 11 kk",16,5).outlined().img(),16,5)
try:
    from boss import boss_sheets
    for n,(im,w,h) in boss_sheets().items(): add(n,im,w,h)
except ImportError: pass
allowed={rgb(v) for v in kit.PAL.values()}|{rgb(v) for r in RAMP.values() for v in r}|{rgb('7a3a44')}
for n,im in out.items():
    im.save(OUT/(n+'.png')); w,h=cell[n]; p=im.load(); bad=set(); lone=0
    for y in range(im.height):
        for x in range(im.width):
            a=p[x,y]
            if a[3]==0: continue
            if a[3]!=255 or a[:3] not in allowed: bad.add(a)
            cx,cy=x//w*w,y//h*h
            if all(not(cx<=x+i<cx+w and cy<=y+j<cy+h) or p[x+i,y+j][3]==0 for i in(-1,0,1) for j in(-1,0,1) if i or j): lone+=1
    bb=[im.crop((x,y,x+w,y+h)).getbbox() for y in range(0,im.height,h) for x in range(0,im.width,w)]
    print(f'{n:14} {im.size} cell {w}x{h} feet {sorted({b[3]-1 for b in bb})} top {min(b[1] for b in bb)} sides {min(b[0] for b in bb)}-{max(b[2]-1 for b in bb)} off-palette {len(bad)} alone {lone}')
FLOOR=(43,42,64,255)
def cells(im,w,h,r,cs,W,H):
    o=[]
    for c in cs:
        t=Image.new('RGBA',(W,H),(0,0,0,0)); t.paste(im.crop((c*w,r*h,c*w+w,r*h+h)),((W-w)//2,H-h)); o.append(t)
    return o
def strip(rows,W,H,name,gap=8,sc=4):
    """rows: list of rows, each a list of groups, each a list of cells"""
    wid=max(sum(len(g)*W+gap for g in r) for r in rows); o=Image.new('RGBA',(wid,len(rows)*(H+4)),FLOOR)
    for j,r in enumerate(rows):
        x=0
        for g in r:
            for t in g: o.alpha_composite(t,(x,j*(H+4)+2)); x+=W
            x+=gap
    o.resize((o.width*sc,o.height*sc),0).save(OUT/name)
import mages,enemies   # the acting pose before this pass, drawn again from the earlier scripts
OLD={**{f'Mage{i}':sheet(mages.frames(w),w) for i,w in enumerate(WHO,1)},'Skeleton':sheet(enemies.eframes('Skeleton'))}
mo,mn=[],[]
for i in range(1,5):
    a,b=OLD[f'Mage{i}'],out[f'Mage{i}Cast']
    for rs in((0,1),(2,3)):
        mo.append([cells(a,24,32,r,(0,3,3,3,2),32,32) for r in rs]); mn.append([cells(a,24,32,r,(0,),32,32)+cells(b,32,32,r,(0,1,2),32,32)+cells(a,24,32,r,(2,),32,32) for r in rs])
strip(mo,32,32,'_cast_old.png'); strip(mn,32,32,'_cast_new.png')
a,b=OLD['Skeleton'],out['SkeletonSwing']
strip([[cells(a,24,32,r,(0,3,3,3,3,2),40,36)] for r in range(4)],40,36,'_swing_old.png'); strip([[cells(a,24,32,r,(0,),40,36)+cells(b,40,36,r,range(4),40,36)+cells(a,24,32,r,(2,),40,36)] for r in range(4)],40,36,'_swing_new.png')
# all sheets, 4x, labelled, in rows
names=[n for n in out if not n.startswith('Arrow')]+['Arrow']; names.sort(key=lambda n:(out[n].height,n)); LIM=600; x=y=rowh=0; pos={}
for n in names:
    w,h=out[n].size
    if x and x+w>LIM: x=0; y+=rowh+10; rowh=0
    pos[n]=(x,y); x+=w+10; rowh=max(rowh,h)
V=Image.new('RGBA',(LIM,y+rowh+10),FLOOR)
for n in names: V.alpha_composite(out[n],(pos[n][0],pos[n][1]+8))
V=V.resize((V.width*4,V.height*4),0); D=ImageDraw.Draw(V)
for n in names: D.text((pos[n][0]*4+4,pos[n][1]*4+14),f'{n}  {cell[n][0]}x{cell[n][1]}',fill=(255,241,184,255))
V.save(OUT/'_sheet.png'); print('sheet',V.size)
