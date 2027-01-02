"""The floor of the Bell court drawn as if it lies down: rows of tiles get lower towards the back, the circle of the bell is an oval.
persp.py <out> <lean>: lean 0 keeps the long joints upright, .25 lets them come together towards the back."""
import numpy as np, sys
from PIL import Image
from scipy.ndimage import median_filter, binary_dilation, gaussian_filter
out,lean=sys.argv[1],float(sys.argv[2])
G=np.array(Image.open('ground_before.png').convert('RGBA')); X0,X1,Y0,Y1=1297,1663,257,560; g=G[Y0:Y1,X0:X1,:3].astype(float); H,W=g.shape[:2]; Y,X=np.mgrid[:H,:W]; CX,CY=1480-X0,424-Y0
L=g@np.array([.3,.59,.11]); base=np.median(g.reshape(-1,3),0)
warm=(g[...,0]>g[...,2]*.98)&(g[...,0]>62); ring=np.hypot(X-CX,Y-CY)<90; ink=warm&ring
slab=(X>1560-X0)&(X<1624-X0)&(Y>384-Y0)&(Y<432-Y0)
q=g.copy(); q[binary_dilation(ink,iterations=2)&ring]=base; M=np.stack([median_filter(q[...,i],9) for i in range(3)],-1)
# things that lie on the floor stay as they are: moss, rubble, bones
green=(g[...,1]>g[...,2]*1.02)&~ring; bright=(L>L.mean()+22)&(np.abs(L-M@np.array([.3,.59,.11]))>16)&~ring; red=(g[...,0]>g[...,2]*1.15)&(g[...,0]>58)&~ring&(np.abs(g-M).max(-1)>10)
shaft=(M@np.array([.3,.59,.11])>base@np.array([.3,.59,.11])*1.12); glow=M[...,0]>M[...,2]*.92; rub=binary_dilation(bright&~shaft&~glow,iterations=2)&~shaft&~glow; things=green|rub|(red&~glow)
barx=np.array([L[:,(X[0]+X0)%16==k].mean() for k in range(16)]).argsort()[:2]; bary=np.array([L[(Y[:,0]+Y0)%16==k].mean() for k in range(16)]).argsort()[:2]; bars=shaft&(L<M@np.array([.3,.59,.11])*.9)&~np.isin((X+X0)%16,barx)&~np.isin((Y+Y0)%16,bary)&(Y<75)&(X<160)
near=(X<9)|(X>W-9)|(Y<9)|(Y>H-7)|((Y<103)&(X<0)); ratio=M/base; dev=np.abs(ratio-1).max(-1); ratio[(dev<.16)&~near]=1
area=(X>1556-X0)&(X<1628-X0)&(Y>380-Y0)&(Y<436-Y0); ratio[area]=1; things&=~area
# the light of the two fires lies flat as well, in four even steps
for fx,fy,rx,ry_ in((1403,319,36,17),(1562,319,36,17),(1353,556,20,8)):
    d=np.hypot((X+X0-fx)/rx,(Y+Y0-fy)/ry_); old=(d<2)&(M[...,2]<base[2]*1.28); ratio[old]=1; things&=~((d<1.75)&~(g[...,1]>g[...,0]*1.02))
    for lim,c in((1.05,(1.3,1.13,.95)),(.80,(1.75,1.36,.85)),(.56,(2.35,1.7,.76)),(.32,(2.9,2.05,.68))): m=d+((X+Y)%2)*.15+((X//2+Y//2)%2)*.05<lim+.06; ratio[m]=np.maximum(ratio[m],c)
# the grid
k=25; t=np.linspace(16.4,7.9,k); rows=[H-int(round(v)) for v in np.concatenate([[0],np.cumsum(t*H/t.sum())])]
rows=np.array(rows[::-1]); row=np.searchsorted(rows,Y,side='right')-1; ry=Y-rows[row]; rh=rows[row+1]-rows[row]
s=1-lean*(H-Y)/H; TW=24; u=(X-CX)/s+TW*40+TW/2; col=np.floor(u/TW).astype(int); left=np.floor((np.roll(u,1,1))/TW)!=col; left[:,0]=False; right=np.roll(left,-1,1); right[:,-1]=False; after=np.roll(left,1,1); after[:,0]=False
r=np.random.default_rng(6); tone=r.choice([.90,.95,1.,1.,1.,1.04,1.09],size=(len(rows)+2,90))[row,col]; hue=r.choice([0,0,0,1],size=(len(rows)+2,90))[row,col]
f=base*tone[...,None]; f=f+hue[...,None]*np.array([3,-1,3]); f=np.where((ry==1)[...,None]|after[...,None],f*1.10,f); f=np.where((ry==rh-1)[...,None],f*.88,f); joint=(ry==0)|left
f[joint]=base*.70
# wear: chipped corners, a few cracks, sunk slabs near the walls only
chip=(r.random((len(rows)+2,90))<.10)[row,col]&(ry<3)&(after|np.roll(after,1,1)); f[chip]=base*.74
n=gaussian_filter(r.random((H,W)),(.6,1.4)); f*=np.where(n>.72,.93,1)[...,None]
edge=np.minimum.reduce([X,W-X,Y*1.0,H-Y]); sunk=((r.random((len(rows)+2,90))<.16)[row,col])&(edge<62); f=np.where(sunk[...,None]&~joint[...,None],f*.90,f); f=np.where((sunk&(ry==1))[...,None],f*.72,f); f=np.where((sunk&(ry==rh-1))[...,None],f*1.45,f)
def crack(x,y,n,dx):
    for i in range(n):
        if 0<=y<H and 0<=x<W: f[y,x]=base*.62; y+1<H and f.__setitem__((y+1,x),f[y+1,x]*1.06)
        x+=dx if r.random()<.75 else -dx; y+=int(r.random()<.42)
for c in((40,226,26,1),(300,236,24,-1),(330,70,18,-1),(214,268,22,1),(70,64,16,1)): crack(*c)
f=f*ratio; f[bars]*=.72
# the circle of the bell, lying down
C=[np.array(c,float) for c in((66,50,52),(84,64,56),(104,80,62))]; K=.60; yy=(Y-CY)/K; Rr=np.hypot(X-CX,yy); th=np.arctan2(yy,X-CX); pen=np.zeros((H,W),int)
def circ(rad,wd,k):
    # one even pixel line: a pixel belongs when the oval runs through it
    d=Rr-rad; gr=np.hypot((X-CX)/np.maximum(Rr,1),yy/np.maximum(Rr,1)/K); m=np.abs(d)/gr<wd/2; pen[m]=np.maximum(pen[m],k)
circ(104,1.5,3); circ(94,1.1,2); circ(61,1.5,3); circ(56,1.1,2); circ(20,1.5,3)
for i in range(28):                                                          # marks between the two outer lines
    t=(i+.5)*np.pi/14; x0,y0=np.cos(t)*94,np.sin(t)*94*K; x1,y1=np.cos(t)*104,np.sin(t)*104*K
    for v in np.linspace(0,1,24): pen[int(round(CY+y0+(y1-y0)*v)),int(round(CX+x0+(x1-x0)*v))]=3
for i in range(8):                                                           # eight rays; the long ones on the axes
    t=i*np.pi/4; a0,a1=(20,94) if i%2==0 else (61,94)
    for v in np.linspace(0,1,260): d=a0+(a1-a0)*v; pen[int(round(CY+np.sin(t)*d*K)),int(round(CX+np.cos(t)*d))]=np.maximum(pen[int(round(CY+np.sin(t)*d*K)),int(round(CX+np.cos(t)*d))],2)
    d=77; x0,y0=CX+np.cos(t)*d,CY+np.sin(t)*d*K; m=(np.abs(X-x0)/8+np.abs(Y-y0)/5); w=(m<=1)&(m>.72); pen[(m<.72)]=0; pen[w]=3; pen[(m<.72)&((np.abs(X-x0)<.6)|(np.abs(Y-y0)<.6))]=2
bell=["......###......",".....#####.....","....#######....","....#######....","...#########...","..###########..",".#############.",".......#......."]
for j,l in enumerate(bell):
    for i,c in enumerate(l):
        if c=='#': pen[CY-4+j,CX-7+i]=3
worn=gaussian_filter(r.random((H,W)),3); worn=(worn-worn.min())/(worn.max()-worn.min()); worn[Rr<32]=0; pen[(worn>.66)&(pen>1)]-=1; pen[(worn>.84)]=0
for k in(1,2,3): m=pen==k; f[m]=C[k-1]*np.where(joint,.66,1)[m][:,None]*np.clip(ratio[m],.8,1.5)
# the two grave slabs, lower than before, and everything that lies on the floor
sl=G[386:430,1562:1622,:3].astype(float); n=26; y=396-Y0; x=1598-X0
for v in range(n):
    src=sl[int(v*43/(n-1))]; sc=1-lean*(H-(y+v))/H; sb=1-lean*(H-(y+n))/H
    for u in range(-2,64):
        xs=int(round(CX+(x+u-CX)*sc/sb)); 
        if 0<=u<60 and 0<=xs<W: f[y+v,xs]=src[u]
f[things&~slab]=g[things&~slab]
# a row of long stones where the straight floor of the passages begins
from stone import S as ST
def sill(x0,x1,y0,y1,up):
    """a worn step of long stones: lit edge towards the light, dark edge and a thin shadow on the other side"""
    p=y0 if up else x0; e=y1 if up else x1
    while p<e-3:
        d=int(r.integers(17,27)); q_=min(p+d,e); q_=e if e-q_<9 else q_; c=ST[4]*float(r.choice([.88,.95,1.,1.04])); A=(slice(p,q_),slice(x0,x1)) if up else (slice(y0,y1),slice(p,q_)); f[A]=c
        if up: f[p:q_,x0]=ST[6]; f[p,x0:x1]=c*1.22; f[q_-1,x0:x1]=ST[1]; f[p:q_,x1-1]=ST[2]
        else: f[y0,p:q_]=ST[6]; f[y1-3:y1,p:q_]=ST[3]*.92; f[y1-1,p:q_]=ST[1]; f[y0:y1,q_-1]=ST[1]
        for _ in range(2): u=int(r.integers(2,10)); v=int(r.integers(2,max(3,min(12,q_-p-3)))); yy_,xx_=(p+v,x0+u%(x1-x0-4)+2) if up else (y0+2+u%4,p+v); f[yy_,xx_:xx_+2]=c*.82
        p=q_
    if up: f[y0:y1,x1:x1+3]*=.72
    else: f[y0-1,x0:x1]*=.72
sill(0,13,0,96,True); sill(1391-X0,1489-X0,H-11,H,False)
N=G.copy(); N[Y0:Y1,X0:X1,:3]=np.clip(f,0,255).round().astype('uint8'); Image.fromarray(N).save(out)
Image.fromarray(N).convert('RGB').crop((1190,240,1690,600)).resize((1500,1080),0).save(out[:-4]+'_look.png'); print(np.diff(rows),barx,bary)
