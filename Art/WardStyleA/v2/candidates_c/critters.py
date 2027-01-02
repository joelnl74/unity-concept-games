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
WARM=[(222,200,174),(192,167,145),(152,126,116),(108,82,88),(70,48,62)]
TO=dict(zip(BONE,WARM))
def warm(im,more={}):
    a=np.array(im)
    for p,q in {**TO,**more}.items(): a[(a[...,:3]==p).all(2)&(a[...,3]>0)]=(*q,255)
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
    elif end=='paw':
        for i,j,c in((0,-1,0),(1,-1,1),(-1,0,0),(0,0,0),(1,0,1),(2,0,2),(-1,1,1),(1,1,0),(3,1,1)): put(x+i,y+j,t[c])
    elif end=='foot':
        for i,j,c in((-1,0,1),(0,0,0),(1,0,1),(2,0,2)): put(x+i,y+j,t[c])
    elif end=='grip':
        for i,j,c in((0,0,0),(1,0,0),(0,1,1),(1,1,1),(2,1,2)): put(x+i,y+j,t[c])
    return lay(im,p)
# ---------------------------------------------------------------- runner, cell 24x32, lowest row of pixels 30
SK=["..hwwh.",".hwwwwh","mhwwwhh","mhhkkhk","dmhkkhk",".dmhhhh","..mkhk."]; SKE=SK[:3]+["mhhkkhk","dmhkehk"]+SK[5:]
BITE=["..hwwh...",".hwwwwh..","mhwwwwhh.","mhhwkkwk.","dmhhekhh.",".dmhhhhh.","..dmkkkk.","..dmrkk..","..dmkkkh.","...mhhhm."]
FR=["..hwwwh..",".hwwwwhm.","hwwwwwhhm","hwkkwkkhm","hhkkhkkmm",".mhhkhhm.","..hkhkm..","...hhm..."]; FRE=FR[:3]+["hweeweehm","hhkehkemm"]+FR[5:6]+["..kkkkk..","..hkhkm..","...hhm..."]
BK=["..hwwwh..",".hwwwhhm.","hwwwwhhmm","hwwhhhhmm","hhhhhhmmd","mhhhhmmmd",".mhhmmmd.","..mhmmd.."]
CHEST=["hwhkwhm","kkhwmkk","hwhkwhm","kkhhmkk",".hhkhm.","..mhd.."]
def cell(im,w,x=None,base=31):
    b=im.getbbox(); im=im.crop(b); o=new(w,32); x=(w-im.width)//2 if x is None else x; o.paste(im,(x,base+1-im.height)); return o
def edge_(a): return Image.fromarray(a)
CLOAK=[[".......1111....",".....11112222..","...1111122222..","..1111132222233",".11112222322233","1112222223222333","1222232222322333","32223.22232.333.","2232..2232..23..","33.2..232...3...","3..3...3........"],
       [".......1111....",".....11112222..","...1111122222..","..111132222223.",".11112222322233",".11222222322333","122223222232333.","32223.222322.33.","2232..2232..23..","3.33..23....3...","3......3........"],
       ["......1111.....","....11112222...","..11111222222..",".1111322222222.","111122223222223","112222222322333","122232222232333","3223.22223.233.","232..2232..23..","33.3..23...3...","3......3......."],
       ["..........111..","........111222.","......11112222.","....1111122222.","..11113222222..",".1112222322233.","1122222223233..","12232.222.333..","2232..232..3...","33.3...3......."]]
def horns(im,x0,y0,R,xs):
    """curved spikes that stand on the outline of the back and point backward"""
    for i in xs:
        y=y0+[r[i]!='.' for r in R].index(True); im=grid(im,["w..",".hm"],x0+i-1,y-2); im=grid(im,["m"],x0+i,y,False)
    return im
def rside(k):
    """long low body, one torn cloak with a ragged hem, one long near arm; the far limbs stay dark"""
    o=new(24,34); far=('d','D','D'); farm=('m','d','D')
    if k==3:
        o=limb(o,((13,19),(16,24),(15,29)),far,'paw'); o=limb(o,((6,23),(4,26),(2,29)),far,'foot'); o=grid(o,CLOAK[3],1,14); o=horns(o,1,14,CLOAK[3],(2,5))
        o=limb(o,((6,23),(9,26),(6,29)),NEAR,'foot'); o=grid(o,BITE,14,9); return cell_(grid(limb(o,((12,17),(7,14),(8,7)),NEAR,None),['.w..w..','.h.w..w','whwh.h.','.hhhhm.','..hmm..'],6,2))
    u=[0,-1,1][k]; A=[((12,18),(10,23),(13,29)),((12,17),(11,23),(13,29)),((12,19),(15,24),(19,29))][k]; B=[((15,20),(17,24),(19,28)),((14,19),(17,23),(16,28)),((11,21),(10,25),(9,28))][k]
    L=[((5,23),(7,25),(3,29)),((5,22),(8,25),(6,29)),((4,23),(5,26),(2,29))][k]; M=[((7,24),(9,26),(8,28)),((5,23),(4,26),(3,28)),((8,24),(7,26),(5,28))][k]
    o=limb(o,B,farm,'paw'); o=limb(o,M,far,'foot'); o=grid(o,CLOAK[k],1,15+u); o=horns(o,1,15+u,CLOAK[k],[(2,5,8,11),(2,5,8,11),(1,4,7,10)][k])
    o=limb(o,L,NEAR,'foot'); o=grid(o,SK,[14,14,15][k],[14,13,15][k]); return cell_(limb(o,A,NEAR,'paw'))
def rfront(k,back=False):
    o=new(24,34); hot=k==3; u=[0,-1,0,-3][k]; l,r=[(0,-1),(0,0),(-1,0),(0,0)][k]
    fl,fr=((8,24),(5,27),(6,30+r)),((15,24),(18,27),(17,30+l))
    if hot: fl,fr=(((9,25),(5,27),(5,30)),((14,25),(18,27),(18,30))) if not back else (((8,23),(5,26),(6,30)),((15,23),(18,26),(17,30)))
    la,ra=((6,18+u),(3,23+u),(4,28+(0 if not l else -2))),((17,18+u),(20,23+u),(19,28+(0 if not r else -2)))
    if hot: la,ra=((7,18),(4,13),(3,5)),((16,18),(19,13),(20,5)); u=-5 if not back else -3
    hump=["....w..w..w.....","...wm.wm.wm.w...","..w.22211222m...","..1111111222233.",".11111122222233.","1111122222222333","1112222222223333","112222222222333 ","12232......32333","2232........3233","23.3........3.33","3............3.."]
    hump=[r.replace(' ','3') for r in hump]
    o=limb(o,fl,FAR if not back else NEAR,'foot'); o=limb(o,fr,FAR,'foot')
    if hot and not back: o=grid(o,CHEST,8,20)
    if not back:
        o=grid(o,hump,4,11+u); o=limb(o,la,NEAR,'claw' if hot else 'hand'); o=limb(o,ra,('h','m','d'),'claw' if hot else 'hand'); o=grid(o,FRE if hot else FR,7,17+u); return cell_(o)
    o=limb(o,la,NEAR,'claw' if hot else 'hand'); o=limb(o,ra,('h','m','d'),'claw' if hot else 'hand')
    B=["......kwk2......","...111hwmk22....",".11112kdkk2223..","11112khwmmk2233.","1112k2kdkk322333","11222khwmkk22333","122232kdkk322333","2232.khwmmk23.33","23.3.2kdk32.3.33","3..3..kwk...3..3"]
    o=grid(o,BK,7,12+u); return cell_(grid(o,B,4,17+u))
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
def bomb(im,cx,cy,r=8,hot=False,lit=0,fuse=True,side=1):
    """an iron ball with flat faces: broad bands across it; the fuse is two pixels thick and bends away from the figure"""
    p=new(*im.size)
    for y in range(-r,r+1):
        for x in range(-r,r+1):
            if x*x+y*y>(r+.25)**2 or not(0<=cx+x<im.width and 0<=cy+y<im.height): continue
            s=(x+y)/r; rim=(x+1)**2+(y+1)**2>(r+.25)**2; c='5' if s<-.95 else '6' if s<-.22 else '7' if s<.62 or rim else '8'
            p.putpixel((cx+x,cy+y),(*C['6' if c=='5' and (x-y)%5==0 else c],255))
    o=lay(im,p)
    if fuse:
        x,y=cx+side*round(r*.62),cy-round(r*.78); g=new(*im.size)
        for X,Y,c in((x,y,'t'),(x+1,y,'t'),(x+1,y-1,'t'),(x+2,y-1,'t'),(x+2,y-2,'t')):
            if 0<=X<im.width and 0<=Y<im.height: g.putpixel((X,Y),(*C[c],255))
        o=lay(o,g); F=[[".F.","Ffw",".Ff"],["F..","fwF","Ff."],[".fF","Fwf",".F."]][lit] if not hot else ["F.f.F",".fwf.","fwwwf",".fwf.","F.f.F"]; o=grid(o,F,x+(2 if not hot else 1),y-(5 if not hot else 6),False)
    return o
SKS=["...hwwwh...",".hwwwwwwhh.",".wwwwwwwwhm","hwwwwwwwhhh","hhwwwwhkkhh","mhhwwhhkkhk","dmhhhhhhhkh",".dmmhhhhhhh","..ddkmhkhk.","....dmhhhm."]
SKF=["...hwwwh...",".hwwwwwhhm.",".wwwwwwwhm.","hhkkhwhkkhm","hkkkhhhkkkm","mhkkhkhkkhd",".mhhkhkhhd.","..hhhhhhm..","..hkhkhkm..","...mhhhm..."]
SKB=["...hwwwh...",".hwwwwwhhm.",".wwwwwwhhm.","hwwwwwhhhmm","hhwwhhhhhmm","hhhhhhhhmmd","mhhhhhhmmmd",".mhhhhmmmd.","..mmhhmmd..","...dmhmd..."]
def shade(R):
    """one tone darker along the lower right of the skull"""
    o=[]
    for i,r in enumerate(R):
        q=list(r); k=[j for j,c in enumerate(q) if c in 'hm']
        for j in k[-2 if i<7 else -3:] if i>2 else []: q[j]={'h':'m','m':'d'}[q[j]]
        o.append(''.join(q))
    return o
SKS,SKF,SKB=[shade(R) for R in(SKS,SKF,SKB)]
RIB=["hhhwhhm","hkkwkkm",".hhwhm.","hkkwkkm",".hhwhm.","..hhm.."]
def bside(k):
    o=new(32,34); hot=k==3; u=[-1,-2,-1,0][k]
    near,far=[(((11,22),(10,26),(6,30)),((14,22),(17,26),(16,30))),(((12,21),(14,26),(12,30)),((13,21),(11,25),(7,27))),(((13,22),(16,26),(15,30)),((12,22),(10,26),(6,29))),(((11,24),(9,27),(8,30)),((14,24),(16,27),(16,30)))][k]
    side=["hhhwhm.","hkkkhhm","hhhwwhm","hkkkhhm","hhhhhm.",".hhhmd."]
    o=limb(o,far,FAR,'foot')
    if hot:
        o=limb(o,((14,18),(18,17),(20,13)),FAR,None); o=grid(o,side,9,18); o=limb(o,near,NEAR,'foot'); o=bomb(o,21,10,6,True); o=grid(o,[r.replace('kk','ek',1) if i==5 else r for i,r in enumerate(SKS)],5,8); return cell_(limb(o,((11,20),(14,22),(20,17)),NEAR,'grip'))
    o=grid(o,side,9,17+u); o=limb(o,near,NEAR,'foot'); o=bomb(o,21,19+u,7,False,k); o=grid(o,SKS,6,6+u); o=limb(o,((11,18+u),(10,22+u),(15,24+u)),NEAR,None); return cell_(grid(o,['w.w.','hwhw','.hhm'],16,22+u))
def bfront(k,back=False):
    o=new(32,34); hot=k==3; u=[0,-1,0,0][k]; l,r=[(0,-2),(0,0),(-2,0),(0,0)][k]; s=1 if hot else 0
    L,R=((13,24),(11-s,27),(11-s,30+l)),((18,24),(20+s,27),(19+s,30+r)); D=('h','m','d')
    if hot: L,R=((13,26),(10,28),(10,30)),((18,26),(21,28),(20,30))
    if hot:
        # the whole ball stands clear above the skull, the knees bend under it
        L,R=((13,26),(10,27),(9,30)),((18,26),(21,27),(21,30)); o=limb(o,L,NEAR,'foot'); o=limb(o,R,D,'foot'); o=grid(o,["hhhwhhm","hkkwkkm","hhhwhhm",".hkwkm.","..hhm.."],12,21)
        o=bomb(o,15,7,6,False,1,False); o=grid(o,["..t","tt."],20,3); o=grid(o,["F.f.F",".fwf.","fwwwf",".fwf.","F.f.F"],23,0,False)
        o=limb(limb(o,((11,22),(5,19),(6,11)),NEAR,None),((20,22),(26,19),(24,11)),D,None); S=SKB if back else [r.replace('kkk','kek') if i==4 else r for i,r in enumerate(SKF)]; o=grid(o,S[:2]+S[3:],10,12)
        o=grid(o,["ww.","hwh",".hm"],7,8); return cell_(grid(o,[".hh","hmm","md."],21,8))
    if back:
        # seen from behind the ball is carried to one side, so that it stays one round shape with its fuse
        o=bomb(o,19,18+u,8,False,k); o=limb(o,L,NEAR,'foot'); o=limb(o,R,D,'foot'); o=grid(o,RIB,10,17+u); o=limb(o,((9,18+u),(7,21+u),(7,23+u),(9,25+u)),NEAR,None); o=limb(o,((16,18+u),(19,23+u),(25,22+u)),('h','m','d'),None); o=grid(o,["h.h","hhm",".md"],25,20+u); return cell_(grid(o,SKB,8,6+u))
    L,R=((12,24),(10,27),(10,30+l)),((19,24),(21,27),(20,30+r)); o=limb(o,L,NEAR,'foot'); o=limb(o,R,D,'foot')
    o=bomb(o,16,21+u,7,False,k); o=grid(o,["..hwmdhhm..","hh.......md"],11,13+u); o=grid(o,SKF,11,3+u)
    o=limb(o,((9,16+u),(7,19+u),(7,21+u),(9,24+u)),NEAR,None); o=limb(o,((22,16+u),(24,19+u),(24,21+u),(22,24+u)),D,None)
    return cell_(grid(grid(o,["w.w.","hwhw",".hhm"],9,24+u),["h.h.","mhmh",".mmd"],19,24+u))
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
    def heap(R,x,y,sk,arm,leg):
        o=new(24,34); o=limb(o,leg,NEAR,'foot'); o=grid(o,R,x,y); o=horns(o,x,y,R,(2,5,8)); o=grid(o,SK,*sk); return cell_(limb(o,arm,NEAR,'hand'))
    F=["....11112...","..11112222..",".1111222223.","11112222223.","1122222233..","223222323...","3.33.33.3..."]
    P=[heap(F,3,19,(15,20),((13,22),(13,26),(18,29)),((5,25),(7,27),(3,30))),heap(F[1:],3,22,(15,22),((12,25),(14,28),(19,30)),((4,27),(5,29),(1,30))),heap(F[2:],3,25,(16,24),((11,28),(12,30),(14,30)),((4,29),(3,30),(1,30)))]
    return [S0,cell_(a)]+P
def bfall():
    S0=bfront(0).crop((4,0,28,32)); a=new(24,34); a=limb(a,((6,20),(2,18),(3,14)),NEAR,'grip'); a=limb(a,((8,27),(6,29),(4,30)),NEAR,'foot'); a=grid(a,SKF,4,8); a=bomb(a,12,24,6,False,0)
    b=new(24,34); b=limb(b,((6,26),(7,29),(5,30)),NEAR,'foot'); b=grid(b,["hhhm","kmmk","hhm.","kmk."],3,24); b=bomb(b,16,25,5,False,1); b=grid(b,SKS,1,14)
    def heap(y,lit):
        o=new(24,34); o=bomb(o,16,25,5,False,lit); o=limb(o,((1,30),(4,30)),FAR,None); o=grid(o,SKS[:9],1,y); o=limb(o,((9,30),(13,30)),NEAR,None); return grid(grid(o,['h.h.','mhmh'],14,29),['wh.','.hm'],19,29)
    return [S0]+[cell_(i) for i in(a,b,heap(20,0),heap(21,1))]
COOL={BONE[2]:(146,123,126),BONE[3]:(98,78,98),BONE[4]:(62,46,68)}          # the bomber's bone has cooler shadows
def sheet(w,fs,name):
    o=new(w*len(fs[0]),32*len(fs))
    for r,R in enumerate(fs):
        for c,f in enumerate(R): o.paste(warm(f,COOL if 'Bomber' in name else {}),(c*w,r*32))
    o.save(f'{OUT}/{name}.png',optimize=True); return o
if __name__=='__main__':
    os.makedirs(OUT,exist_ok=True); E=[rside(k) for k in range(4)]; a=sheet(24,[[rfront(k) for k in range(4)],[west(i,RAMPS) for i in E],E,[rfront(k,True) for k in range(4)]],'Runner')
    E=[bside(k) for k in range(4)]; b=sheet(32,[[bfront(k) for k in range(4)],[west(i,RAMPS) for i in E],E,[bfront(k,True) for k in range(4)]],'Bomber')
    c=sheet(24,[rfall()],'RunnerFall'); d=sheet(24,[bfall()],'BomberFall')

