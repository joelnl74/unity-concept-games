"""python critters.py <out folder>: runner and bomber with their falls. The side views of the runner start from small traced frames that are not in the repository (folder in the variable CRITTERS); everything else is drawn here."""
import os,sys
import numpy as np
from PIL import Image
INK=(18,10,26)
BONE=[(226,207,189),(199,178,162),(160,137,130),(112,87,97),(72,50,66)]; CLOTH=[(99,89,128),(79,69,108),(58,47,84),(38,28,54)]; IRON=[(146,142,164),(106,102,124),(77,71,94),(54,46,69)]; FIRE=[(255,202,84),(236,138,42),(150,66,34)]
def edge(im):
    """closed one pixel dark outline"""
    a=np.pad(np.array(im),((1,1),(1,1),(0,0))); col=(a[...,3]>0)&(a[...,:3].sum(2)>70); p=np.pad(col,1); n=p[:-2,1:-1]|p[2:,1:-1]|p[1:-1,:-2]|p[1:-1,2:]; z=n&~col; a[z]=(*INK,255); m=a[...,3]>0; a[m&~col&~n]=0; return Image.fromarray(a).crop(Image.fromarray(a).getbbox())
HERE=os.path.dirname(os.path.abspath(__file__)); SRC=os.environ.get('CRITTERS',os.path.join(HERE,'critters'))
def traced(*t):
    """a frame of the study, already reduced to our palette at game size"""
    return Image.open(SRC+'/%s_%s_%s_%s_%s.png'%t).convert('RGBA')
OUT=sys.argv[1] if len(sys.argv)>1 else 'out1'
WARM=[(240,214,196),(216,178,163),(178,138,134),(130,98,110),(84,60,78)]          # the bone of the skeleton
MAROON=[(136,58,80),(106,44,66),(76,34,52),(48,25,40)]                              # the cape of the brute
STEEL=[(158,144,154),(108,97,114),(76,67,84),(46,39,53)]                            # the ball of the brute
TO=dict(zip(BONE+CLOTH[:4]+IRON[:4],WARM+MAROON+STEEL))
def warm(im):
    a=np.array(im)
    for p,q in TO.items(): a[(a[...,:3]==p).all(2)&(a[...,3]>0)]=(*q,255)
    return Image.fromarray(a)
C={'k':INK,'w':BONE[0],'h':BONE[1],'m':BONE[2],'d':BONE[3],'D':BONE[4],'1':CLOTH[0],'2':CLOTH[1],'3':CLOTH[2],'4':CLOTH[3],'5':IRON[0],'6':IRON[1],'7':IRON[2],'8':IRON[3],'f':FIRE[0],'F':FIRE[1],'r':FIRE[2],'t':(84,62,58),'e':(244,152,44)}
NEAR,FAR=('w','h','m'),('m','d','D')
new=lambda w=32,h=34:Image.new('RGBA',(w,h))
def grow(m): o=m.copy(); o[1:]|=m[:-1]; o[:-1]|=m[1:]; o[:,1:]|=m[:,:-1]; o[:,:-1]|=m[:,1:]; return o
def lay(im,p):
    a,q=np.array(im),np.array(p); m=q[...,3]>0; a[grow(m)&~m]=(*INK,255); a[m]=q[m]; return Image.fromarray(a)
def grid(im,R,x,y,line=True):
    p=new(*im.size)
    for j,r in enumerate(R):
        for i,c in enumerate(r):
            if c!='.' and 0<=x+i<im.width and 0<=y+j<im.height: p.putpixel((x+i,y+j),(*C[c],255))
    if line: return lay(im,p)
    o=im.copy(); o.alpha_composite(p); return o
def limb(im,pts,t=NEAR,end='hand',wide=True):
    """two bones two pixels thick, light on the left, a knob at the joint, then hand or foot"""
    p=new(*im.size); W,H=im.size
    def put(x,y,c):
        if 0<=x<W and 0<=y<H: p.putpixel((x,y),(*C[c],255))
    for a,b in zip(pts,pts[1:]):
        n=max(abs(b[0]-a[0]),abs(b[1]-a[1]),1); steep=abs(b[1]-a[1])>=abs(b[0]-a[0])
        for i in range(n+1):
            x,y=round(a[0]+(b[0]-a[0])*i/n),round(a[1]+(b[1]-a[1])*i/n); put(x,y,t[0] if i<n*.6 else t[1]); wide and (put(x+1,y,t[2]) if steep else put(x,y+1,t[2]))
    x,y=pts[-1]
    if end=='hand':
        for i,j,c in((-1,0,1),(0,0,0),(1,0,1),(2,0,2),(-2,1,0),(0,1,0),(2,1,0)): put(x+i,y+j,t[c])
    elif end=='claw':
        for i,j,c in((-1,0,1),(0,0,0),(1,0,1),(-2,-1,0),(0,-1,0),(2,-1,1)): put(x+i,y+j,t[c])
    elif end=='foot':
        for i,j,c in((-1,0,1),(0,0,0),(1,0,1),(2,0,2)): put(x+i,y+j,t[c])
    elif end=='grip':
        for i,j,c in((0,0,0),(1,0,0),(0,1,1),(1,1,1),(2,1,2)): put(x+i,y+j,t[c])
    return lay(im,p)
# ---------------------------------------------------------------- runner, cell 24x32, lowest row of pixels 30
SK=["..hwwh.",".hwwwwh","mhwwwhh","mhhkkhk","dmhkkhk",".dmhhhh","..mkhk."]; SKE=SK[:3]+["mhhkkhk","dmhkehk"]+SK[5:]
BITE=["..hwwh...",".hwwwwh..","mhwwwwhh.","mhhwkkwk.","dmhhekhh.",".dmhhhhh.","..dmkkkk.","..dmrkk..","..dmkkkh.","...mhhhm."]
FR=["..hwwwh..",".hwwwwhm.","hwwwwwhhm","hwkkwkkhm","hhkkhkkmm",".mhhkhhm.","..hkhkm..","...hhm..."]; FRE=FR[:3]+["hweeweehm","hhkehkemm"]+FR[5:6]+["..kkkkk..","..hkhkm..","...hhm..."]
BK=["..hwwwh..",".hwwwhhm.","hwwwhhhmm","hhhhhhmmd","mhhhhmmdd",".mmmmmdd."]
def spikes(p,x0,x1,step=3):
    """the traced spine is a pale bar at this size: take it off and set separate curved spikes on the cloth"""
    a=np.array(p); bone={BONE[i] for i in range(5)}; cl=set(CLOTH)
    for x in range(x0,x1+1):
        ys=[y for y in range(a.shape[0]) if tuple(int(v) for v in a[y,x,:3]) in cl and a[y,x,3]]
        if not ys: continue
        t=ys[0]; a[:t,x]=0
    q=Image.fromarray(a); tops={}
    for x in range(x0,x1+1):
        c=[y for y in range(a.shape[0]) if a[y,x,3]]
        if c: tops[x]=c[0]
    for x in range(x0+1,x1+1,step):
        if x in tops:
            t=tops[x]
            for X,Y,c in((x,t,'m'),(x,t-1,'h'),(x-1,t-2,'w')):
                if 0<=X<q.width and Y>=0: q.putpixel((X,Y),(*C[c],255))
    return edge(q)
def cell(im,w,x=None,base=31):
    b=im.getbbox(); im=im.crop(b); o=new(w,32); x=(w-im.width)//2 if x is None else x; o.paste(im,(x,base+1-im.height)); return o
def edge_(a): return Image.fromarray(a)
def rside(k):
    T=[(0,0,6.5,5.4),(1,2,6.2,5.4),(1,3,7.4,5.4),(3,2,6.8,5.2)][k]; im=edge(traced('crawler',*T)); p=new(im.width+3,im.height+5); p.paste(im,(1,4)); x,y=[(14,3),(13,5),(14,6),(13,2)][k]; a=np.array(p)
    a[:y+(9 if k==3 else 7),x+(3 if k==3 else 4):x+12]=0; p=Image.fromarray(a); p=spikes(p,*[(5,13),(4,12),(6,13),(6,13)][k]); q=new(p.width+4,p.height+4); q.paste(p,(0,4)); d=q.height-p.height
    sx=[15,14,15,14][k]; sy=[6,8,10,3][k]; q=grid(q,["kk","kk"],sx,sy+4,False)
    if k==3:
        q2=new(q.width+2,q.height); q2.paste(q,(0,0)); q=q2; h=q.height; a=np.array(q); a[h-14:h-4,17:]=0; q=main(edge_(a)); h=q.height
        q3=new(q.width,h+10); q3.paste(q,(0,10)); q=grid(q3,BITE,13,sy+10); q=limb(q,((12,h-4),(8,h-8),(9,h-14)),NEAR,None); q=grid(q,["w..w..w","hw.w.wh",".hwwwh.","..hhm.."],6,h-17); return cell(main(q),24)
    if k==0: q=limb(q,((18,q.height-7),(21,q.height-4)),('m','d','D'),None)
    return cell(main(grid(q,SK,sx,sy)),24)
def rfront(k,back=False):
    o=new(24,34); hot=k==3; u=[0,-1,0,-3][k]; l,r=[(0,-1),(0,0),(-1,0),(0,0)][k]
    fl,fr=((8,24),(5,27),(6,30+r)),((15,24),(18,27),(17,30+l))
    if hot: fl,fr=(((9,25),(5,27),(5,30)),((14,25),(18,27),(18,30))) if not back else (((8,23),(5,26),(5,30)),((15,23),(18,26),(18,30)))
    la,ra=((6,18+u),(3,23+u),(4,28+(0 if not l else -2))),((17,18+u),(20,23+u),(19,28+(0 if not r else -2)))
    if hot: la,ra=((7,18),(4,13),(3,5)),((16,18),(19,13),(20,5)); u=-5 if not back else -3
    hump=["....w..w..w....","...wm.wm.wm....","...2111122......","..211111222.....",".21111122223...","2111122222333..","2112222223334..","2122322233344..","2.233.223.344..","..3.3..3...4..."]
    hump=["......w..w......","...w.wm.wm.w....","..wm2111122wm...","..2111112222....",".211111222223...",".2111222222333..","21112222223334..","21222322233344..","2.233.223.334.4.","..3.....3...4..."]
    o=limb(o,fl,FAR if not back else NEAR,'foot'); o=limb(o,fr,FAR,'foot')
    if hot and not back: o=grid(o,RIB,8,20)
    if not back:
        o=grid(o,hump,4,11+u); o=limb(o,la,NEAR,'claw' if hot else 'hand'); o=limb(o,ra,('h','m','d'),'claw' if hot else 'hand'); o=grid(o,FRE if hot else FR,7,17+u); return cell_(o)
    o=limb(o,la,NEAR,'claw' if hot else 'hand'); o=limb(o,ra,('h','m','d'),'claw' if hot else 'hand'); o=grid(o,BK,7,10+u)
    B=["....1122222...","..1wkhwk2223..",".112kmdk2223..","112wkhwk322233","1121kmdk332234","213wkhwk233234","2133kmdk332344","2.3wkhwk33.34.","2.3.kmdk.3.4.4","..3..kk...3..."]
    o=grid(o,B,5,15+u); return cell_(o)
def main(im):
    a=np.array(im); m=a[...,3]>0; best=None; seen=np.zeros_like(m)
    for y,x in zip(*np.where(m)):
        if seen[y,x]: continue
        q=np.zeros_like(m); q[y,x]=True
        while True:
            n=grow(q)&m
            if (n==q).all(): break
            q=n
        seen|=q
        if best is None or q.sum()>best.sum(): best=q
    a[~best]=0; return Image.fromarray(a)
def cell_(o): return o.crop((0,0,o.width,32))
# ---------------------------------------------------------------- bomber, cell 32x32
def bomb(im,cx,cy,r=7,hot=False,lit=0,fuse=True,side=1):
    """an iron ball with flat faces: broad bands across it, a warm edge below, a short thick fuse"""
    p=new(*im.size); k=r*1.42
    for y in range(-r,r+1):
        for x in range(-r,r+1):
            if abs(x)+abs(y)>k or not(0<=cx+x<im.width and 0<=cy+y<im.height): continue
            s=(x+y)/r; c='5' if s<-.95 else '6' if s<-.22 else '7' if s<.62 else '8'
            if c=='5' and (x-y)%5==0: c='6'
            p.putpixel((cx+x,cy+y),(*C[c],255))
            if s>.95 and (abs(x+1)+abs(y)>k or abs(x)+abs(y+1)>k or x==r or y==r) and (x-y)%4: p.putpixel((cx+x,cy+y),(132,82,66,255))
    o=lay(im,p)
    if fuse:
        x,y=cx+side*round(r*.55),cy-round(r*.85); g=new(*im.size)
        for X,Y,c in((x,y,'t'),(x+1,y,'t'),(x+1,y-1,'t'),(x+2,y-1,'t')):
            if 0<=X<im.width and 0<=Y<im.height: g.putpixel((X,Y),(*C[c],255))
        o=lay(o,g); F=[["..F.","FfwF",".Ff."],[".F..","FfwF","..F."],["F..F",".fwf",".FF."]][lit] if not hot else ["F.f.F",".fwf.","fwwwf",".fwf.","F.f.F"]; o=grid(o,F,x+(2 if not hot else 1),y-(4 if not hot else 6),False)
    return o
SKS=["...hwwwh..","..hwwwwwh.",".hwwwwwhhm","hhwwwwwhhm","mhhwwwhhhh","mmhhhhkkhk","dmmhhhkkhk",".dmmhhwhkh","..ddmhhhhm","....mkhkh."]
SKF=["..hwwwhm..",".hwwwwwhm.","hwwwwwwhhm","hwwwwwhhhm","hhwwhhhhmm","hkkhhhkkhd","hkkhkhkkmd",".mhhkhhmd.","..hhhhhd..","..hkhkhd.."]
SKB=["..hwwwhm..",".hwwwwhhm.","hwwwwhhhmm","hwwwwhhhmm","hhwwhhhmmd","mhhhhhmmdd","mmhhmmmddD",".DdmmmddD.","..kmhmdk..","...khdk..."]
RIB=["hhhkwhm","kkhwmkk","hhkwkhm","kkhhmkk",".hhkhm.","..mhd.."]
def bside(k):
    """leans back against the weight; the near arm runs down across the bomb"""
    o=new(32,34); hot=k==3; u=[0,-1,0,0][k]
    near,far=[(((9,25),(11,27),(5,30)),((12,25),(15,27),(14,30))),(((10,24),(12,27),(10,30)),((12,24),(14,26),(13,28))),(((10,25),(13,27),(13,30)),((11,25),(10,27),(5,29))),(((9,25),(8,27),(7,30)),((12,25),(14,27),(14,30)))][k]
    side=["hhwhm.","hkkkhm","whhwkm","hkkkhm",".hhhd.",".khmk."]
    o=limb(o,far,FAR,'foot')
    if hot:
        o=limb(o,((13,18),(17,17),(18,14)),FAR,None); o=grid(o,side,7,18); o=limb(o,near,NEAR,'foot'); o=bomb(o,20,10,6,True); o=grid(o,[r.replace('hhkkhk','hhkehk') if i==5 else r for i,r in enumerate(SKS)],4,8); return cell_(limb(o,((9,19),(11,22),(18,17)),NEAR,'grip'))
    o=grid(o,side,7,17+u); o=limb(o,near,NEAR,'foot'); o=bomb(o,19,19+u,7,False,k); o=grid(o,SKS,4,6+u); return cell_(limb(o,((8,18+u),(9,22+u),(15,25+u)),NEAR,'grip'))
def bfront(k,back=False):
    o=new(32,34); hot=k==3; u=[0,-1,0,0][k]; l,r=[(0,-2),(0,0),(-2,0),(0,0)][k]; s=1 if hot else 0
    L,R=((13,24),(11-s,27),(11-s,30+l)),((18,24),(20+s,27),(19+s,30+r)); D=('h','m','d')
    if back and not hot: o=bomb(o,16,19+u,8,False,k)
    o=limb(o,L,NEAR,'foot'); o=limb(o,R,D,'foot')
    if hot:
        o=grid(o,RIB,12,20); o=bomb(o,15,7,6,False,1,False); o=grid(o,["..t","tt."],20,3); o=grid(o,["F.f.F",".fwf.","fwwwf",".fwf.","F.f.F"],23,0,False); o=limb(o,((10,23),(5,18),(7,9)),NEAR,'grip'); o=limb(o,((21,23),(26,18),(23,9)),D,'grip')
        return cell_(grid(o,SKB if back else [r.replace('hkkkhhhkkkm','hkekhhhkekm') if i==5 else r for i,r in enumerate(SKF)],10,14))
    o=grid(o,RIB,13,17+u)
    if back:
        o=limb(o,((11,18+u),(8,21+u),(8,24+u)),NEAR,'grip'); o=limb(o,((20,18+u),(23,21+u),(22,24+u)),D,'grip'); return cell_(grid(o,SKB,11,6+u))
    o=grid(o,SKF,11,5+u); o=bomb(o,16,21+u,7,False,k); o=limb(o,((9,17+u),(6,21+u),(10,25+u)),NEAR,'grip'); return cell_(limb(o,((22,17+u),(25,21+u),(20,25+u)),D,'grip'))
def west(im,ramps):
    """mirrored, with every ramp turned back to light on the left"""
    a=np.array(im)[:,::-1].copy()
    for R in ramps:
        rk={C[c]:i for i,c in enumerate(R)}
        for y in range(a.shape[0]):
            run=[]
            for x in range(a.shape[1]+1):
                v=rk.get(tuple(int(q) for q in a[y,x,:3])) if x<a.shape[1] and a[y,x,3] else None
                if v is not None: run.append((x,v))
                elif run:
                    for (X,_),v2 in zip(run,sorted(q for _,q in run)): a[y,X,:3]=C[R[v2]]
                    run=[]
    return Image.fromarray(a)
RAMPS=('whmdD','1234','5678')
def rfall():
    S0=rfront(0); a=new(24,34); u=5
    a=limb(a,((6,23),(2,26),(3,30)),NEAR,'hand'); a=limb(a,((17,23),(20,26),(20,30)),('h','m','d'),'hand'); a=grid(a,["...w..w..w...",".wm2111122wm.","21111122222223","21112222223333","2122322233344.","2.233.223.34.."],5,18); a=grid(a,FR,7,21)
    L=[cell(edge(traced('crawler',*t)),24) for t in((5,2,7.6,5.6),(5,4,7.6,5.4),(5,5,7.4,5.2))]; P=[]
    for im,(x,y) in zip(L,((14,22),(15,23),(15,24))): P.append(cell_(grid(im.crop((0,0,24,34)),SK,x+1,y+1)))
    return [S0,cell_(a)]+P
def bfall():
    S0=bfront(0).crop((4,0,28,32)); a=new(24,34); a=limb(a,((6,20),(2,18),(3,14)),NEAR,'grip'); a=limb(a,((8,27),(6,29),(4,30)),NEAR,'foot'); a=grid(a,SKF,4,8); a=bomb(a,12,24,6,False,0)
    b=new(24,34); b=limb(b,((6,26),(7,29),(5,30)),NEAR,'foot'); b=grid(b,["hhhm","kmmk","hhm.","kmk."],3,24); b=bomb(b,16,25,5,False,1); b=grid(b,SKS,1,14)
    def heap(y,lit):
        o=new(24,34); o=bomb(o,16,25,5,False,lit); o=limb(o,((1,30),(4,30)),FAR,None); o=grid(o,SKS[:9],1,y); return limb(o,((9,30),(13,30)),NEAR,None)
    return [S0]+[cell_(i) for i in(a,b,heap(20,0),heap(21,1))]
def sheet(w,fs,name):
    o=new(w*len(fs[0]),32*len(fs))
    for r,R in enumerate(fs):
        for c,f in enumerate(R): o.paste(warm(f),(c*w,r*32))
    o.save(f'{OUT}/{name}.png',optimize=True); return o
if __name__=='__main__':
    os.makedirs(OUT,exist_ok=True); E=[rside(k) for k in range(4)]; a=sheet(24,[[rfront(k) for k in range(4)],[west(i,RAMPS) for i in E],E,[rfront(k,True) for k in range(4)]],'Runner')
    E=[bside(k) for k in range(4)]; b=sheet(32,[[bfront(k) for k in range(4)],[west(i,RAMPS) for i in E],E,[bfront(k,True) for k in range(4)]],'Bomber')
    c=sheet(24,[rfall()],'RunnerFall'); d=sheet(24,[bfall()],'BomberFall')

