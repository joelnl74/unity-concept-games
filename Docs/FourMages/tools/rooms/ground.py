"""Edits the painted floors: stone in the mauve of our boss with a warm edge, olive ivy, a moon in a ring instead of the open book, no painted wheel."""
import numpy as np, sys, os
from PIL import Image, ImageDraw
L=np.array([.3,.59,.11])
STONE=np.array([(6,5,14),(21,17,37),(36,29,54),(50,39,71),(56,45,77),(65,51,86),(82,62,98),(104,79,116),(132,100,140),(164,126,168)],float); SL=STONE@L
OLIVE=np.array([(14,13,12),(38,34,20),(72,64,24),(112,98,32),(158,138,46),(196,172,70)],float); OL=OLIVE@L
def ramp(l,R,K): return np.stack([np.interp(l,K,R[:,i]) for i in range(3)],-1)
def recolour(a,much=.8,lift=1.):
    """same brightness for every pixel, other colour: cool stone goes mauve, green goes olive, glass, fire and gold stay"""
    f=a[...,:3].astype(float); r,g,b=f[...,0],f[...,1],f[...,2]; l=f@L; mx=f.max(-1); sat=(mx-f.min(-1))/np.maximum(mx,1)
    stone=(b>=r)&(r>=g-7)&((b-r)<34+.15*l)&(sat<.62); green=(g>r*1.05)&(g>b*1.02)
    o=f.copy(); s=ramp(l,STONE,SL); s*=(l/np.maximum(s@L,.5))[...,None]; o[stone]=f[stone]*(1-much)+s[stone]*much; v=ramp(l*1.15,OLIVE,OL); o[green]=f[green]*.2+v[green]*.8
    o=np.clip(o*lift,0,255).round().astype('uint8'); return np.dstack([o,a[...,3:]]) if a.shape[2]>3 else o
def tiles(a,box,src):
    x,y,w,h=box; a[y:y+h,x:x+w]=a[src[1]:src[1]+h,src[0]:src[0]+w].copy()
def inlay(a,cx,cy,art):
    """art: {(x,y): step 0..3}; the joints of the floor run through it, as in the sun of the Ossuary"""
    C=[(52,40,44),(70,54,50),(92,71,56),(112,87,64)]; H=a.shape[0]
    r=np.random.default_rng(3); w=np.array(Image.fromarray((r.random((16,16))*255).astype('uint8')).resize((160,160),Image.BICUBIC)).astype(float)/255; g=r.random((160,160))
    for (x,y),k in art.items():
        if k and w[y+80,x+80]*.75+g[y+80,x+80]*.35>.80: k-=1
        p=a[cy+y,cx+x,:3]; l=float(p@L); c=np.array(C[k],float); j=.62 if l<31 else 1.; a[cy+y,cx+x,:3]=(c*j*.82+p*.18).round()
def moon():
    S=8; n=150*S; im=Image.new('L',(n,n),0); d=ImageDraw.Draw(im); c=n/2; o=lambda r,w,v:d.ellipse([c-r*S,c-r*S,c+r*S,c+r*S],outline=v,width=int(w*S))
    def disc(x,y,r,v): d.ellipse([c+(x-r)*S,c+(y-r)*S,c+(x+r)*S,c+(y+r)*S],fill=v)
    o(65,1.3,2); o(60,1.3,1)
    for i in range(16):
        t=i*np.pi/8; r0=60.5; d.line([c+np.cos(t)*r0*S,c+np.sin(t)*r0*S,c+np.cos(t)*64.5*S,c+np.sin(t)*64.5*S],fill=2,width=int(1.4*S))
    disc(-6,0,45,2); disc(-6,0,43,3)
    # the face looks right out of the sickle
    sub=Image.new('L',(n,n),0); e=ImageDraw.Draw(sub); X=lambda x,y:(c+x*S,c+y*S)
    e.ellipse([c+(14-38)*S,c-38*S,c+(14+38)*S,c+38*S],fill=1); cut=np.array(sub)>0
    f=Image.new('L',(n,n),0); g=ImageDraw.Draw(f); g.polygon([X(-26,-18),X(-17,-14),X(-15,-7),X(-7,3),X(-8,6),X(-15,7),X(-11,11),X(-15,13),X(-12,17),X(-17,21),X(-20,27),X(-27,20)],fill=1); cut&=~(np.array(f)>0)
    a=np.array(im); ring=np.array(im.copy()); a[cut]=0; R=Image.new('L',(n,n),0); dr=ImageDraw.Draw(R)
    im=Image.fromarray(a); d=ImageDraw.Draw(im)
    d.line([X(-27,-5),X(-22,-3),X(-18,-5)],fill=1,width=int(1.6*S)); d.line([X(-28,-10),X(-20,-10)],fill=1,width=int(1.3*S)); d.line([X(-22,11),X(-16,10)],fill=1,width=int(1.3*S)); d.arc([c-44*S,c-36*S,c+28*S,c+36*S],120,240,fill=1,width=int(1.4*S))
    def star(x,y,r,v,k=4):
        q=[]; 
        for i in range(2*k): t=i*np.pi/k-np.pi/2; w=r if i%2==0 else r*.34; q.append(X(x+np.cos(t)*w,y+np.sin(t)*w))
        d.polygon(q,fill=v)
    star(22,-4,15,3,8); disc2=lambda x,y,r,v:d.ellipse([c+(x-r)*S,c+(y-r)*S,c+(x+r)*S,c+(y+r)*S],fill=v); disc2(22,-4,4.5,1); disc2(22,-4,3,3); star(33,-30,6,2); star(38,22,7,2); star(12,30,6,2); star(10,-34,5,2)
    a=np.array(im); out={}
    for y in range(150):
        for x in range(150):
            q=a[y*S:y*S+S,x*S:x*S+S]; k=np.bincount(q.ravel(),minlength=4); 
            if k[1:].sum()>S*S*.5: out[(x-75,y-75)]=int(k[1:].argmax()+1)-0
    return {p:min(3,v) for p,v in out.items()}
def bricks(a,x0,y0,x1,y1,cx,cy,r):
    """stone behind the wheel: courses of 11 px, as the rest of that wall"""
    rng=np.random.default_rng(4)
    Y,X=np.mgrid[y0:y1,x0:x1]; m=np.hypot(X-cx,Y-cy)<r; P=np.zeros((y1-y0,x1-x0,3),int); base=[(54,48,70),(60,54,78),(66,58,82),(70,58,78)]
    top=y0-(y0-98)%11-11
    for j,yy in enumerate(range(top,y1,11)):
        x=x0-20+(j%2)*13
        while x<x1:
            w=int(rng.integers(20,30)); c=np.array(base[rng.integers(0,4)])*1.0
            for y in range(max(yy,y0),min(yy+11,y1)):
                for xx in range(max(x,x0),min(x+w,x1)):
                    q=c.copy(); 
                    if y==yy+10 or xx==x+w-1: q=np.array((26,22,37))
                    elif y==yy or xx==x: q=c*1.16
                    elif y==yy+9: q=c*.82
                    P[y-y0,xx-x0]=q
            if rng.random()<.3 and yy>=y0 and yy+8<y1 and x>x0 and x+12<x1: P[yy+5-y0,x+8-x0:x+11-x0]=c*.7
            x+=w
    a[y0:y1,x0:x1,:3][m]=P[m]
W=dict(NorthWalk=(1664,1168),Ossuary=(1600,1200),DrownedWorks=(1888,1296))
def floor_of(n):
    """1 on the open floor, 0 on walls, from the walk map; soft over a few pixels"""
    import re
    t=re.sub(r'\n    (?=[0-9])','',open(f'g/Assets/Games/FourMages/Config/{n}.asset').read()); r=re.findall(r'(?m)^  - ([0-9]{100,})$',t); w,h=W[n]; r=r[:len(r)//2]
    m=np.array([[c!='0' for c in q] for q in r],'uint8'); i=Image.fromarray(m*255).resize((m.shape[1]*8,m.shape[0]*8),0); x=(i.width-w)//2; y=(i.height-h)//2; i=i.crop((x,y,x+w,y+h)) if i.width>=w else i
    from PIL import ImageFilter
    return np.array(i.filter(ImageFilter.BoxBlur(5))).astype(float)/255
COOL=np.array([(6,6,16),(20,20,42),(32,31,62),(44,42,80),(50,48,88),(60,57,98),(78,74,116),(104,96,134)],float); CL=COOL@L
WOOD=np.array([(8,5,12),(34,19,30),(69,40,50),(112,68,62),(158,106,82),(204,158,116)],float); DL=WOOD@L
def wood(p,much=.55):
    """red wood towards the violet brown of our pews; gold, fire and stone stay"""
    f=p[...,:3].astype(float); r,g,b=f[...,0],f[...,1],f[...,2]; l=f@L; k=(r>g*1.45)&(r>b*1.25)&(r<190)&(g<110); c=ramp(l,WOOD,DL); f[k]=f[k]*(1-much)+c[k]*much; p[...,:3]=f.round(); return p
def cooler(a,n,much=.62):
    """the floor bluer than the walls, so that wall, floor and things do not melt into one violet"""
    f=a[...,:3].astype(float); l=f@L; m=floor_of(n); sat=f.max(-1)-f.min(-1); warm=(f[...,0]>f[...,2])|(f[...,1]>f[...,2])|(f[...,2]>96); c=ramp(l,COOL,CL); c*=(l/np.maximum(c@L,.5))[...,None]; k=(m*much*~warm)[...,None]; a[...,:3]=(f*(1-k)+c*k).round(); return a
def clear(a,x,y,w,h):
    """a piece of clean floor over something small: moved by whole slabs so that the joints go on, taken where the seams fit best"""
    best=None; A=a[...,:3].astype(int)
    for dy in range(-160,161,16):
        for dx in range(-208,209,16):
            if (abs(dx)<w and abs(dy)<h): continue
            X,Y=x+dx,y+dy
            if X<8 or Y<8 or X+w>a.shape[1]-8 or Y+h>a.shape[0]-8: continue
            p=A[Y:Y+h,X:X+w]; l=p@L
            if l.max()>64 or ((p[...,0]>p[...,2])|(p[...,1]>p[...,2])).any(): continue
            s=sum(float(np.abs(u.astype(float)-v).mean()) for u,v in((A[y-1,x:x+w],A[Y-1,X:X+w]),(A[y+h,x:x+w],A[Y+h,X:X+w]),(A[y:y+h,x-1],A[Y:Y+h,X-1]),(A[y:y+h,x+w],A[Y:Y+h,X+w])))+.004*(abs(dx)+abs(dy))
            if best is None or s<best[0]: best=(s,X,Y)
    if best is None: print('no clean floor near',x,y); return
    a[y:y+h,x:x+w]=a[best[2]:best[2]+h,best[1]:best[1]+w].copy()
RUG=dict(NorthWalk=[(687,480,736,592),(1311,352,1360,558),(272,800,320,942)],Ossuary=[(686,592,736,718)],DrownedWorks=[])
WINE=np.array([(10,6,16),(26,15,32),(42,22,42),(56,30,50),(74,42,60),(98,64,76)],float); WL=np.array([6,22,32,42,54,80.])
def rug(a,n):
    """the carpets in the wine red of the banner; the gold border stays"""
    for x0,y0,x1,y1 in RUG[n]:
        p=a[y0:y1,x0:x1,:3].astype(float); l=p@L; k=(p[...,0]<p[...,2]*1.25)&(p[...,2]>=p[...,1]); k[:5]=k[-5:]=0; k[:,:4]=k[:,-4:]=0; a[y0:y1,x0:x1,:3][k]=ramp(l[k],WINE,WL).round()
POOL=dict(NorthWalk=[(762,314,934,374,1.)],Ossuary=[(650,410,774,470,1.),(650,842,758,902,1.),(820,720,926,742,1.)],DrownedWorks=[(736,552,832,912,1.5),(585,206,742,246,1.3),(986,206,1046,246,1.3),(806,206,940,210,1.4),(1257,826,1350,886,1.)])
def damp(a,n,seed=5):
    """wet slabs round the water: two hard steps darker and bluer, a few glints"""
    H,Wd=a.shape[:2]; r=np.random.default_rng(seed); N=lambda s:np.array(Image.fromarray((r.random((H//s+2,Wd//s+2))*255).astype('uint8')).resize((Wd,H),Image.BICUBIC)).astype(float)/255
    N0=N(24); z=.62*N(40)+.38*N(13); Y,X=np.mgrid[:H,:Wd]; near=np.zeros((H,Wd))
    for x0,y0,x1,y1,s in POOL[n]:
        d=np.hypot(np.maximum(np.maximum(x0-X,X-x1),0),np.maximum(np.maximum(y0-Y,Y-y1),0)*1.25); near=np.maximum(near,np.clip(1-d/(95*s),0,1))
    f=a[...,:3].astype(float); l=f@L; fl=(floor_of(n)>.97)&(l<64)&(f[...,2]>f[...,0])&(f[...,2]<100); v=z*near**.55; wet=(v>.36)&fl; deep=(v>.47)&fl
    c=ramp(l,np.array([(5,6,18),(16,20,46),(24,31,68),(34,44,92),(48,62,118)],float),np.array([7,22,34,48,66.])); f[wet]=f[wet]*.55+c[wet]*.37; lw=f@L
    # never a puddle: in the game those are a spell. The joints stay; a few broken upright glints, as on the wet slabs of the crypt
    f[deep]=f[deep]*.55+c[deep]*.33; slab=np.zeros((H,Wd),bool)
    if n=='DrownedWorks': slab[578:870,732:836]=True
    # a reflection needs a source: only the fall mirrors itself, on the slabs in front of it, weaker with the distance
    for x0,x1,y0,y1 in ([(744,824,599,664)] if n=='DrownedWorks' else []):
        x=x0
        while x<x1:
            w=int(r.integers(2,6)); long=int((y1-y0)*(.45+.55*r.random())); gap=int(r.integers(1,5))
            for q in range(long):
                e=q/(y1-y0); o=int(r.integers(-1,2)) if (q//2)%3==0 else 0; ww=max(1,round(w*(1. if (q//2)%2 else .6)))
                if (q//2)%4==3 and r.random()<.5: continue
                for u in range(ww):
                    X0=x+u+o; Y0=y0+q
                    if not x0<=X0<x1 or l[Y0,X0]<27 or not fl[Y0,X0] or (e>.45 and (X0+Y0)%2) or (e>.75 and Y0%2): continue
                    f[Y0,X0]=(50,70,132) if e<.22 and w>3 and 0<u<ww-1 else (40,54,108) if e<.55 else (35,45,94)
            x+=w+gap
    a[...,:3]=f.round(); return a
def fade(a):
    """the light of a window grows weaker towards its far end"""
    f=a[...,:3].astype(float); m=(np.abs(f-np.array((64,71,121))).max(-1)<22)&(f[...,2]>98); lab={}; H,Wd=m.shape; seen=np.zeros((H,Wd),bool)
    for y,x in zip(*np.where(m)):
        if seen[y,x]: continue
        st=[(y,x)]; seen[y,x]=True; P=[]
        while st:
            b,c=st.pop(); P.append((b,c))
            for u in range(b-2,b+3):
                for v in range(c-2,c+3):
                    if 0<=u<H and 0<=v<Wd and m[u,v] and not seen[u,v]: seen[u,v]=True; st.append((u,v))
        if len(P)<250: continue
        P=np.array(P); y0,y1=P[:,0].min(),P[:,0].max(); k=(P[:,0]-y0)/max(1,y1-y0); d=((P[:,0]*2+P[:,1])%4)/4*.12; s=np.clip(1.06-.44*np.floor((k+d)*5)/5,.6,1.06)[:,None]; g=np.array((42,40,82.))*.9; f[P[:,0],P[:,1]]=f[P[:,0],P[:,1]]*s+g*(1-np.minimum(s,1))*.9
    a[...,:3]=np.clip(f,0,255).round(); return a
LUMPS=dict(NorthWalk=[(573,732),(893,381)],Ossuary=[(573,365),(653,925)],DrownedWorks=[(589,781)])
CROSS=dict(NorthWalk=[(1104,622),(800,910)],Ossuary=[(240,446),(1232,334),(800,478),(768,926),(1296,862)],DrownedWorks=[(1392,846)])
def bones():
    i=Image.open('env/props/bones.png').convert('RGBA'); return i
SET=dict(NorthWalk=[('skull2',1260,160),('barrelwall',904,812),('gearwall',894,556)],Ossuary=[('lion2',796,604),('angelwall2',1004,140),('clock2',1356,576)],DrownedWorks=[('sluice',720,416),('pipes',1228,568),('tools',170,892)])
def piece(a,n,x,y):
    """a redrawn set piece; the wall round it stays, only what really changed is taken over"""
    from PIL import ImageFilter
    i=Image.open(f'env/boards/new_{n}.png').convert('RGB'); i=i.quantize(44,method=Image.MEDIANCUT,kmeans=2,dither=0).convert('RGB'); p=np.array(i).astype(float)
    if n=='pipes':
        r,g,b=p[...,0],p[...,1],p[...,2]; l=p@L; z=(g>b*1.12)&(l>18); B=np.array([(8,5,12),(44,26,34),(92,54,40),(148,96,52),(206,150,82),(246,208,140)],float); c=ramp(l,B,B@L); p[z]=p[z]*.38+c[z]*.62
    if n=='sluice':    # the warm edge of the blocks is rose, not yellow; less moss
        r,g,b=p[...,0],p[...,1],p[...,2]; l=p@L; X=np.arange(p.shape[1])[None,:]; z=(r>b*1.12)&((X<33)|(X>95))&(np.arange(p.shape[0])[:,None]>23)&(np.arange(p.shape[0])[:,None]<124); p[z&(l>62)]=(112,88,112); p[z&(l<=62)&(l>40)]=(84,72,78)
    if n in('barrelwall','tools'): p=wood(p)
    o=a[y:y+p.shape[0],x:x+p.shape[1],:3]; d=Image.fromarray(((np.abs(o.astype(int)-p).max(-1)>26)*255).astype('uint8')); d=d.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5)); m=np.array(d)>0; m[:3]=m[-3:]=0; m[:,:3]=m[:,-3:]=0; m[126 if n=='sluice' else 999:]=0; XX=np.arange(m.shape[1]); YY=np.arange(m.shape[0])[:,None]; m&=True if n!='sluice' else ((((XX>8)&(XX<29))|((XX>98)&(XX<121)))&(YY>37)&(YY<122))|((XX>31)&(XX<96)&(YY>18)); o[m]=p[m].round()
if __name__=='__main__':
    out=sys.argv[1]; os.makedirs(out,exist_ok=True)
    for n in('NorthWalk','Ossuary','DrownedWorks'):
        a=np.array(Image.open(f'v/gr_{n}.png').convert('RGBA'))
        if n=='NorthWalk':
            tiles(a,(640,744,148,96),(1120,744) if False else (608,616)); inlay(a,712,794,moon())
        if n=='DrownedWorks': bricks(a,818,100,926,190,872,156,54); a[117:190,830:835]=a[117:190,802:807]; a[117:190,835]=(24,18,32,255); a[117:190,829]=(24,18,32,255)
        for x,y in LUMPS[n]: clear(a,x,y,24,18)
        for x,y in CROSS[n]: clear(a,x-2,y-1,18,15)
        if n=='DrownedWorks': a[581:866,736:832,:3]=(a[581:866,736:832,:3]*.88).round()
        a=cooler(recolour(a),n); rug(a,n); damp(a,n); fade(a); b=bones()
        for k,(x,y) in enumerate(CROSS[n]): q=b.transpose(Image.FLIP_LEFT_RIGHT) if k%2 else b; v=np.array(q); m=v[...,3]>0; a[y+2:y+2+q.height,x:x+q.width][m]=v[m]
        for p in SET[n]: piece(a,*p)
        Image.fromarray(a).save(f'{out}/{n}.png')
