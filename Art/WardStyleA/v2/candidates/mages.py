"""python mages.py [out] : idle, walk and cast sheets of the four mages, drawn over the cleaned poses in figures/models/Mages; without [out] it writes into final/"""
import os,sys
import numpy as np
from PIL import Image
from paint import grow,over,pad,rows,ascii
INK=(18,10,26); H=os.path.dirname(os.path.abspath(__file__)); SRC=os.path.join(H,'..','figures','models','Mages',''); OUT=sys.argv[1] if len(sys.argv)>1 else os.path.join(H,'figures')
g=lambda f:Image.open(f).convert('RGBA')
COL=('blue','green','orange','violet')
SKIN={'blue':(236,206,196),'green':(232,172,124),'orange':(158,98,56),'violet':(240,204,190)}
W1={'blue':(190,118,78),'green':(184,110,66),'orange':(214,150,84),'violet':(186,114,80)}; W2={'blue':(128,76,56),'green':(122,68,46),'orange':(150,92,50),'violet':(120,68,58)}
CREAM={'blue':(252,238,206),'green':(252,240,190),'orange':(252,218,150),'violet':(252,236,200)}; GOLD={'blue':((226,184,126),(188,140,88)),'green':((232,190,100),(186,136,62)),'orange':((246,198,96),(210,150,58)),'violet':((240,194,104),(200,144,68))}
BOOT={'blue':((74,54,68),(48,35,48)),'green':((78,60,56),(50,38,40)),'orange':((86,52,54),(56,34,42)),'violet':((90,54,80),(58,36,56))}
# canonical places per guide: eyes (x of both, y), hat buckle (x,y), belt buckle
EYES={'blue_S':(11,14,13),'blue_E':(16,18,13),'blue_walk':(15,17,13),'blue_cast':(15,17,13),'green_S':(9,12,13),'green_E':(15,17,12),'green_walk':(14,16,12),'green_cast':(14,16,12),
 'orange_S':(8,12,14),'orange_E':(15,17,12),'orange_walk':(14,16,12),'orange_cast':(14,16,12),'violet_S':(11,14,14),'violet_E':(17,19,14),'violet_walk':(17,19,13),'violet_cast':(16,18,14)}
HAT={'blue_S':(12,7),'blue_E':(15,7),'blue_walk':(14,7),'blue_cast':(14,7),'green_S':(11,7),'green_E':(14,6),'green_walk':(14,6),'green_cast':(14,6),'orange_S':(10,8),'orange_E':(15,6),'orange_walk':(14,7),'orange_cast':(14,7),
 'violet_S':(13,8),'violet_E':(17,8),'violet_walk':(16,7),'violet_cast':(16,8)}
BELT={'blue_E':(15,22),'green_E':(15,21),'violet_E':(17,21),'blue_S':(12,22),'green_S':(11,22),'violet_S':(13,21),'blue_cast':(14,22),'green_cast':(12,20),'violet_cast':(14,21)}
def warm(a): r,gg,b=[a[...,i].astype(int) for i in range(3)]; return (a[...,3]>0)&(r>gg)&(gg>=b-12)&(r-b>12)&(r>60)
def light(a): return (a[...,3]>0)&(a[...,:3].astype(int).min(-1)>150)
def dark(im):
    a=np.array(im); m=(a[...,3]>0)&(a[...,:3].max(-1)<36); a[m,:3]=INK; return Image.fromarray(a)
def face(im,k):
    a=np.array(im); m=light(a); m[:10]=0; m[17:]=0; a[m,:3]=INK; im=Image.fromarray(a); e0,e1,y=EYES[k]
    for x in(e0,e1):
        for t in(0,1): im.putpixel((x,y+t),(*CREAM[k.split('_')[0]],255))
    return im
BAND={'blue':(118,74,58),'green':(112,64,44),'orange':(78,48,54),'violet':(100,60,76)}
def nogold(im,c,x,y):
    '''the guide's blurred buckle becomes hat band, and hat above and below the band'''
    a=np.array(im)
    for j in range(max(0,y-4),y+4):
        for i in range(x-4,x+5):
            r,gg,b,al=[int(v) for v in a[j,i]]
            if al and 185<r<232 and 140<gg<190 and 70<b<125:
                if abs(j-y)<=1: a[j,i,:3]=BAND[c]
                else:
                    for t in range(1,6):
                        q=a[j,max(0,i-t)]; u=[int(v) for v in q]
                        if u[3] and max(u[:3])>150 and not(185<u[0]<232 and 140<u[1]<190 and 70<u[2]<125): a[j,i,:3]=q[:3]; break
                    else: a[j,i,:3]=BAND[c]
    return Image.fromarray(a)
def buckle(im,x,y,c,wide=True):
    """an open ring: pale gold round a dark middle"""
    G,g_=GOLD[c]; R=['GGG','GkG','gGg'] if wide!='side' else ['GG','gg']; x+=wide=='side'
    for j,r in enumerate(R):
        for i,q in enumerate(r): im.putpixel((x-1+i,y-1+j),(*(INK if q=='k' else G if q=='G' else g_),255))
    return im
def nohand(im,c,x0,y0=17):
    """takes the small hand and wand away: outside the robe they go, inside they become shadow"""
    a=np.array(im); r,gg,b=[a[...,i].astype(int) for i in range(3)]; m=light(a)|((a[...,3]>0)&(r>95)&(r-b>25)&(gg>60)&(gg>b) if c!='orange' else (a[...,3]>0)&(r>120)&(gg>80)&(b>48)&(r-gg<90)); m[:y0]=0; m[:,:x0]=0; m[28:]=0
    a[m]=(*INK,255); h=a[...,3]>0; d=h&(a[...,:3].max(-1)<46)                       # edge pixels that no longer touch the robe go too
    robe=h&~d
    near=grow(robe,True); z=d&~near; z[:y0]=0; z[:,:x0]=0; z[27:]=0; a[z]=0; return Image.fromarray(a)
def wand(im,c,hx,hy,dx,dy,n=5,arm=None,over_robe=False):
    """hand of 2x2 pixels and a thin two-tone wand from it. dx,dy: direction per step"""
    n=max(4,n-2); p=Image.new('RGBA',im.size); L=max(abs(dx),abs(dy))
    for t in range(1,n+1):
        x=int(round(hx+.5+dx*(t+.6)/L)); y=int(round(hy+.5+dy*(t+.6)/L))
        if 0<=x<im.width and 0<=y<im.height: p.putpixel((x,y),(*(W1[c] if t<n else W2[c]),255))
        u,v=(x+1,y) if abs(dy)>abs(dx) else (x,y+1)          # the half at the hand is two pixels thick
        if t<=n//2 and 0<=u<im.width and 0<=v<im.height and p.getpixel((u,v))[3]==0: p.putpixel((u,v),(*W2[c],255))
    a=np.array(im); m=np.array(p)[...,3]>0; e=grow(m)&~m; out=e&((a[...,3]==0)|over_robe); a[out]=(*INK,255); a[m]=np.array(p)[m]
    h=np.zeros_like(m); h[hy:hy+2,hx:hx+2]=1; e=grow(h)&~h&~m; a[e&(a[...,3]==0)]=(*INK,255); a[h]=(*SKIN[c],255); a[hy+1,hx+1]=(*[int(v*.82) for v in SKIN[c]],255); return Image.fromarray(a)
BC='blue'
def boots(im,xs,y,lit=(1,0),wide=4,up=(0,0)):
    o=Image.new('RGBA',im.size)
    for x,l,u in sorted(zip(xs,lit,up),key=lambda q:q[1]):
        c,d=BOOT[BC] if l else (BOOT[BC][1],(36,24,36))
        for j in range(-4,3):
            for i in range(-1,wide+1):
                X,Y=x+i,y+j-u
                if not(0<=X<im.width and 0<=Y<im.height): continue
                if j in(0,1) and 0<=i<wide: o.putpixel((X,Y),(*(c if j==0 else d),255))
                elif j==2 and 0<=i<wide or j in(0,1) : o.putpixel((X,Y),(*INK,255))
                elif j<0 and 0<=i<wide-1: o.putpixel((X,Y),(*INK,255))
    return o
def cutlegs(im,y): a=np.array(im); m=(a[...,:3].max(-1)<75); m[:y]=0; a[m]=0; return Image.fromarray(a)
def frame(im,ax,bot,x=32,foot=56):
    o=Image.new('RGBA',(64,64)); o.paste(im,(x-ax,foot-bot),im); return o
def despeck(im):
    '''single dark pixels hanging outside the figure'''
    a=np.array(im); m=a[...,3]>0; col=m&(a[...,:3].max(-1)>40); near=grow(col,True); z=m&~near&(np.pad(m,1)[:-2,1:-1].astype(int)+np.pad(m,1)[2:,1:-1]+np.pad(m,1)[1:-1,:-2]+np.pad(m,1)[1:-1,2:]<=1); a[z]=0; return Image.fromarray(a)
def lift(im):
    '''the blue robe a little lighter, so that it stands clear of the violet floor'''
    a=np.array(im).astype(int); m=(a[...,3]>0)&(a[...,2]>a[...,0]+40); a[m,0]=a[m,0]*112//100+3; a[m,1]=a[m,1]*114//100+4; a[m,2]=np.minimum(a[m,2]*105//100+2,240); return Image.fromarray(a.astype('uint8'))
def strip(L):
    L=[despeck(f) for f in L]; return strip_(L)
def strip_(L): o=Image.new('RGBA',(64*len(L),64)); [o.paste(f,(i*64,0)) for i,f in enumerate(L)]; return o
def sink(im,y,n=1):
    """everything above row y one pixel lower"""
    o=im.copy(); o.paste((0,0,0,0),(0,0,im.width,y)); u=im.crop((0,0,im.width,y)); o.alpha_composite(u,(0,n)); return o
def hem(im,y,s):
    return rows(im,(0,y,im.width,im.height),lambda v:s if v>=y+2 else (s if s and v>=y+1 else 0)) if s else im
def tones(im,c):
    '''three tones of the robe, dark to light'''
    a=np.array(im); q=a[17:28]; q=q[q[...,3]>0][:,:3].astype(int); q=q[((q.max(1)-q.min(1))>50)&(q.argmax(1)=={'blue':2,'green':1,'orange':0,'violet':2}[c])&((q[:,2]<60)|(c!='orange'))]; l=q@np.array([.3,.59,.11]); o=np.argsort(l); return [tuple(int(v) for v in q[o[int(len(o)*t)]]) for t in(.08,.45,.9)]
def flare(im,y0,left,right=0):
    '''the hem widens: every row below y0 is stretched a little further out'''
    a=np.array(im); o=a.copy(); H=np.where((a[...,3]>0).any(1))[0].max()
    for y in range(y0,H+1):
        x=np.where(a[y,:,3]>0)[0]; 
        if not len(x): continue
        t=(y-y0+1)/(H-y0+1); l,r=x.min(),x.max(); L=max(0,l-round(left*t)); R=min(a.shape[1]-1,r+round(right*t)); o[y]=0
        for X in range(L,R+1): o[y,X]=a[y,min(r,l+int((X-L)*(r-l+1)/(R-L+1)))]
        o[y,L]=o[y,R]=(*INK,255)
    return Image.fromarray(o)
def tidy(im,c,T):
    '''grey shadows at neck and hat band get the colour of the figure'''
    a=np.array(im); r,gg,b=[a[...,i].astype(int) for i in range(3)]; gr=(a[...,3]>0)&(a[...,:3].max(-1)<90)&(a[...,:3].max(-1)>36)&(abs(r-b)<16); n=gr.copy(); n[:16]=0; n[28:]=0
    if c=='green': a[n,:3]=(36,62,28)
    h=gr.copy(); h[14:]=0; h[:7]=0
    if c=='orange': a[h,:3]=(92,52,54); z=(a[...,3]>0)&(b-r>6)&(a[...,:3].max(-1)<110); a[z,:3]=INK
    if c=='violet': z=(a[...,3]>0)&(r>gg+18)&(b-r<22)&(r<118)&(r>70); z[14:]=0; a[z,:3]=(122,72,80)
    return Image.fromarray(a)
def sleeve(im,x,y,T,long=6):
    '''one hanging sleeve with a dark opening'''
    a=np.array(im)
    for v in range(y+5,28):
        q=np.where(a[v,:,3]>0)[0]
        for u in range(q.min()+1,q.max()):
            if a[v,u,:3].max()<60: a[v,u,:3]=T[0] if u<x+2 or v<y+8 else T[1]
    im=Image.fromarray(a); P={'k':INK,'1':T[0],'2':T[1],'3':T[2]}
    ascii(im,x,y,["..kkkk..",".k2333k.",".k2333k.",".k23333k","k223333k","k223333k","kk12333k",".kkk122k","...kkkk."],P); return im
# walking: cape, sleeve, belt and swinging skirt as on the walking figure of the reference
WALK=["........kk2222kk....", ".......k2233332kk...", "......k223333333k...", ".....k22233333333k..", "....kbb2223333333k..", "...k2bbbb122333333k.", "..k2222bbbb1123333k.", ".k2222222bbbGG1133k.", "k2222222221bGgbbb1k.", "k222333221112223332k", ".kk222333211222333k.", "...kkkk2221122233k..", ".......kkkkkkkkkk..."]
# the side cast: one robe with long folds
ROBE=["......k22333k.....", ".....kbbbbbGGk....", "....k222333Ggk....", "....k2223312233k..", "...k22233112233k..", "...k222331122333k.", "..k2223331122333k.", ".k222233311222333k", ".kkkkkkkkkkkkkkkkk"]
TOE=["kkkk..","k112kk","k1222k","k1122k",".k11k.","..kk.."]; HEEL=[".kkkkk",".k112k","k1122k","k122k.","k22k..",".kk..."]; FLAT=[".kkkk.",".k11k.","k1122kk","k11222k","kkkkkkk"]
def stride(size,cx,i):
    """two boots in turn: heel down in front, flat under the body, pushing off behind, lifted through"""
    S_=[(TOE,5,0),(FLAT,3,0),(FLAT,-1,0),(HEEL,-6,0),(HEEL,-5,2),(FLAT,0,2)]; o=Image.new('RGBA',size)
    for lit,j in((0,(i+3)%6),(1,i)):
        R,dx,up=S_[j]; c,d=BOOT[BC] if lit else (BOOT[BC][1],(36,24,36)); x=cx+dx; y=32-len(R)-up
        for v in range(24,y+2):
            for u in range(3): o.putpixel((min(max(x+1+u+(1 if R is HEEL else 0),0),size[0]-1),v),(*INK,255))
        ascii(o,x,y,R,{'k':INK,'1':d,'2':c})
    return o
M=3    # margin round the masters
def make(c):
    global BC; BC=c; R={}; G=lambda k:dark(pad(g(SRC+f'{c}_{k}.png'),M,M,14,M))
    def parts(k,x0,belt=True):
        i=pad(g(SRC+f'{c}_{k}.png'),0,0,14,2); i=dark(nohand(i,c,x0)); i=face(i,f'{c}_{k}') if f'{c}_{k}' in EYES else i
        if f'{c}_{k}' in HAT: i=buckle(nogold(i,c,*HAT[f'{c}_{k}']),*HAT[f'{c}_{k}'],c)
        if f'{c}_{k}' in BELT: i=buckle(nogold(i,c,*BELT[f'{c}_{k}']),*BELT[f'{c}_{k}'],c,'side' if k=='E' else True)
        return tidy(i,c,None)
    # ---- front
    S=parts('S',16); T=tones(S,c); bot=31; ax=10
    HS={'blue':(18,22),'green':(18,22),'orange':(17,24),'violet':(18,22)}[c]
    cx={'blue':12,'green':11,'orange':10,'violet':12}[c]
    if c=='green': S=flare(S,25,1,1)
    bare=cutlegs(S,29); gx=0
    gx=0
    def s_(l,r,b,hm,w=(3,-3),hd=(0,0),n=6):
        o=Image.new('RGBA',S.size); o=over(o,boots(S,(cx-5,cx+1),29,(1,1),4,(l,r))); u=hem(bare,24,hm); u=pad(u.crop((0,0,u.width,u.height-2)),0,2,0,0) if 0 else u
        if b>0: u=sink(u,26)
        o=over(o,u)
        if hd[0]: ascii(o,HS[0]-3+gx,HS[1]-3+(1 if b>0 else 0),['.kkkk.','k2332k','k1233k','.k123k','..kkk.'],{'k':INK,'1':T[0],'2':T[1],'3':T[2]})
        return wand(o,c,HS[0]+hd[0],HS[1]+hd[1]+(1 if b>0 else 0),*w,n)
    fr=lambda i,a=ax,b=32:frame(i,a,b)
    R['idle_S']=[fr(s_(0,0,0,0)),fr(s_(0,0,0,0,hd=(0,-1))),fr(s_(0,0,1,0)),fr(s_(0,0,1,0,hd=(0,1)))]
    R['walk_S']=[fr(s_(*q)) for q in((0,1,1,0),(0,2,0,1),(0,1,0,1),(1,0,1,0),(2,0,0,-1),(1,0,0,-1))]
    R['cast_S']=[fr(s_(0,0,1,0,(3,4),(2+gx,2+gx),6)),fr(s_(0,0,0,0,(3,4),(2+gx,1+gx),6)),fr(s_(0,0,0,0,(4,0),(1,0),5))]
    # ---- back: the wand in the same hand, so now on the left
    i=pad(g(SRC+f'{c}_N.png'),8,0,6,2); N=tidy(dark(i),c,None); cn={'blue':20,'green':18,'orange':18,'violet':19}[c]; 
    if c=='orange':
        for x,y0,y1,col in((cn-5,20,26,INK),(cn+5,20,26,INK),(cn-2,22,29,T[0]),(cn+2,21,29,T[0]),(cn-3,23,29,T[2]),(cn+1,23,29,T[2])):
            for y in range(y0,y1):
                if N.getpixel((x,y))[3]: N.putpixel((x,y),(*col,255))
        N=flare(N,26,1,1)
    bareN=cutlegs(N,29)
    HN={'blue':(9,23),'green':(8,23),'orange':(8,23),'violet':(9,23)}[c]
    def n_(l,r,b,hm,w=(-3,-3),hd=(0,0),n=6,base=None,cc=None,h=None):
        q=cutlegs(base,29) if base is not None else bareN; k=cc or cn; o=over(Image.new('RGBA',q.size),boots(q,(k-5,k+1),29,(1,1),4,(l,r))); u=hem(q,24,hm)
        if b>0: u=sink(u,26)
        H=h or HN; return wand(over(o,u),c,H[0]+hd[0],H[1]+hd[1]+(1 if b>0 else 0),*w,n)
    fn=lambda i:frame(i,cn,32)
    R['idle_N']=[fn(n_(0,0,0,0)),fn(n_(0,0,0,0,hd=(0,-1))),fn(n_(0,0,1,0)),fn(n_(0,0,1,0,hd=(0,1)))]
    R['walk_N']=[fn(n_(*q)) for q in((0,1,1,0),(0,2,0,1),(0,1,0,1),(1,0,1,0),(2,0,0,-1),(1,0,0,-1))]
    k=COL.index(c); q=g(SRC+f'mcN_{k}.png'); b=q.getbbox(); q=q.crop(b); a=np.array(q); m=warm(a)|light(a); m[:,8:]=0; a[m]=0; a[:16,:7]=0; r=warm(a)|light(a); r[:,:22]=0; r[:22]=0
    a[r]=(*INK,255) if c!='orange' else (*T[1],255)
    q=tidy(dark(Image.fromarray(a)),c,None); cN=q.width-N.getbbox()[2]+N.getbbox()[0]; q=pad(q,4,0,4,2); ccN=cn-N.getbbox()[0]+4+cN
    R['cast_N']=[frame(n_(0,0,1,0,(-1,-4),n=6,base=q,cc=ccN,h=(9,15)),ccN,32),frame(n_(0,0,0,0,(-2,-4),n=6,base=q,cc=ccN,h=(9,15)),ccN,32),fn(n_(0,0,0,0,(-2,-4),(-1,-1)))]
    # ---- side
    E=parts('E',15); ce={'blue':12,'green':11,'orange':10,'violet':14}[c]; HE={'blue':(17,23),'green':(17,22),'orange':(17,22),'violet':(19,22)}[c]; 
    if c in('violet','green'): E=sleeve(E,ce-5 if c=='violet' else ce-4,18,T)
    bareE=cutlegs(E,28)
    def e_(b,hm,w=(3,-3),hd=(0,0),n=6,front=False,hh=HE):
        o=over(Image.new('RGBA',E.size),boots(E,(ce-3,ce+2),29,(1,0),4)); u=hem(bareE,24,hm)
        if b>0: u=sink(u,26)
        return wand(over(o,u),c,hh[0]+hd[0],hh[1]+hd[1]+(1 if b>0 else 0),*w,n,over_robe=front)
    fe=lambda i:frame(i,ce,32)
    K=pad(g(SRC+f'{c}_walk.png'),6,0,12,4); K=dark(K); EYES['w']=(EYES[c+'_walk'][0]+6,EYES[c+'_walk'][1]+6,EYES[c+'_walk'][2]); a=np.array(K); cutv=17 if c=='violet' else 16; a[cutv:]=0
    m=light(a); m[:10]=0; a[m,:3]=INK; K=Image.fromarray(a); hx,hy=HAT[c+'_walk']; K=nogold(K,c,hx+6,hy); K=buckle(K,hx+6,hy,c)
    for x in EYES['w'][:2]:
        for t in(0,1): K.putpixel((x,EYES['w'][2]+t),(*CREAM[c],255))
    K=tidy(K,c,None); x0={'blue':7,'green':7,'orange':7,'violet':9}[c]; kw=x0+9; HK=(x0+17,22)
    P_={'.':INK,'k':INK,'1':T[0],'2':T[1],'3':T[2],'b':BAND[c] if c!='orange' else T[0],'G':GOLD[c][0] if c!='orange' else T[0],'g':GOLD[c][1] if c!='orange' else T[0]}
    def w_(i,front=False,hh=None):
        b=[1,0,0,1,0,0][i]; up=cutv-16; o=stride(K.size,kw-2,i); t=Image.new('RGBA',K.size); ascii(t,x0,15+b,WALK,P_)
        t=flare(t,23+b,[0,1,2,0,1,2][i],[1,0,0,0,0,1][i]); t=rows(t,(x0+6,26+b,K.width,29+b),lambda y:[0,1,0,-1,0,1][i]) if 0 else t; o=over(o,t); o=over(o,K,0,b-up); H=hh or HK
        return wand(o,c,H[0],H[1]-1+b,3,-3,6,over_robe=front)
    fk=lambda i:frame(i,kw,32)
    A=parts('cast',18,True); a=np.array(A); hb=A.getbbox()[3]; da=32-hb
    HC={'blue':(23,16),'green':(22,15),'orange':(21,15),'violet':(22,17)}[c]; a[HC[1]-3:HC[1]+4,HC[0]+1:]=0; A=pad(Image.fromarray(a),0,da,0,0); cc={'blue':12,'green':11,'orange':11,'violet':14}[c]; HC=(HC[0],HC[1]+da)
    if c=='green':
        for x,y in((19,8),(20,8),(18,9),(19,9)): A.putpixel((x,y+da),(*T[2],255))
    if c=='violet':
        a=np.array(A); k=a[...,3]>0; col=(a[...,:3].max(-1)>60)
        for y in range(19+da,28+da):
            for x in range(5,19):
                if k[y,x] and not col[y,x] and x!=15 and col[y,max(0,x-3):x].any() and col[y,x+1:x+4].any(): a[y,x,:3]=T[0] if (x+y)%3==0 else T[1]
        A=buckle(Image.fromarray(a),14,21+da,c)
    a=np.array(A); a[20:,:cc+4]=0; a[25:]=0; A=Image.fromarray(a); ascii(A,cc-9,20,ROBE,P_); bareA=A; bx={'blue':(4,15),'green':(2,13),'orange':(4,14),'violet':(6,16)}[c]
    def c_(b,w,front=False):
        o=over(boots(A,(cc-7,cc+3),29,(1,0),4),sink(bareA,26) if b else bareA); return wand(o,c,HC[0],HC[1]+b,*w,6,over_robe=front)
    fc=lambda i:frame(i,cc,32)
    for d,f in(('E',False),('W',True)):
        m=(lambda L:[i.transpose(0) for i in L]) if f else (lambda L:L); sh=(lambda L:L)
        # seen from the other side the hand with the wand is the near one: it lies over the robe
        hh=(HE[0]-3,HE[1]) if f else HE; hk=(HK[0]-2,HK[1]) if f else HK
        R['idle_'+d]=m([fe(e_(0,0,front=f,hh=hh)),fe(e_(0,0,hd=(0,-1),front=f,hh=hh)),fe(e_(1,0,front=f,hh=hh)),fe(e_(1,0,hd=(0,1),front=f,hh=hh))])
        R['walk_'+d]=m([fk(w_(i,f,hk)) for i in range(6)])
        R['cast_'+d]=m([fc(c_(1,(4,-1),f)),fc(c_(0,(4,-2),f)),fe(e_(0,0,(4,-2),(1,-2),6,f,hh))])
    os.makedirs(f'{OUT}/mage_{c}',exist_ok=True)
    for k,L in R.items(): (lift(strip(L)) if c=='blue' else strip(L)).save(f'{OUT}/mage_{c}/{k}.png',optimize=True)
if __name__=='__main__':
    for c in COL: make(c)
    for c in COL:
        o=Image.new('RGB',(64*6*4,12*40*4),(58,58,84)); y=0
        for d in 'SENW':
            for k in('idle','walk','cast'):
                i=g(f'{OUT}/mage_{c}/{k}_{d}.png').crop((0,20,64*6,60)); i=i.resize((i.width*4,160),0); o.paste(i,(0,y),i); y+=160
        o.save(f'v/mg_{c}.png')
