"""Building blocks for depth: coursed stone, pointed arches with thickness, blocks with a lit top and a dark front, distant sky. Everything on whole pixels, few colours."""
import numpy as np
from PIL import Image
S=np.array([(10,8,20),(21,17,37),(30,24,48),(42,33,62),(54,43,76),(68,54,90),(86,66,104),(110,84,122),(138,106,146),(176,136,164)],float)   # dark to lit, the mauve stone of the abbey
SKY=np.array([(44,32,92),(56,41,116),(70,52,140),(86,65,166),(104,80,190),(126,100,210)],float)*.86
SKY=(SKY*.72+SKY.mean(1,keepdims=True)*np.array([.96,.94,1.16])*.28)*.67        # calmer and darker than the fight in front of it
RUIN=np.array([(37,27,80),(45,33,96)],float)
OLIVE=[(38,34,20),(72,64,24),(112,98,32),(140,122,42)]
def noise(h,w,cell,seed,sx=1.):
    r=np.random.default_rng(seed); g=r.random((int(h/cell)+3,int(w/(cell*sx))+3))
    return np.array(Image.fromarray((g*255).astype('uint8')).resize((w,h),Image.BICUBIC)).astype(float)/255
def put(a,m,c):
    """a: RGBA picture, m: where, c: colours with the shape of a or one colour"""
    c=np.asarray(c,float); a[...,:3][m]=(c[m] if c.ndim==3 else c); a[...,3][m]=255
def courses(h,w,seed,base=4,ch=11,lo=18,hi=30,oy=0):
    """a wall seen from the front: courses with a light upper edge, a dark joint, now and then a lighter or darker block"""
    r=np.random.default_rng(seed); o=np.zeros((h,w,3)); y=-oy
    while y<h:
        x=-int(r.integers(0,hi)); 
        while x<w:
            bw=int(r.integers(lo,hi)); t=base+int(r.choice([-1,0,0,0,0,1])); y0,y1,x0,x1=max(y,0),min(y+ch,h),max(x,0),min(x+bw,w)
            if y1>y0 and x1>x0:
                o[y0:y1,x0:x1]=S[t]
                if y>=0: o[y,x0:x1]=S[t+1]
                if y+ch-2<h and y+ch-2>=0: o[y+ch-2,x0:x1]=S[t]*.84
                if y+ch-1<h: o[y+ch-1,x0:x1]=S[1]
                if x+bw-1<w and x+bw-1>=0: o[y0:y1,x+bw-1]=S[1]
                if r.random()<.25 and y+6<h and y>=0 and x>=0 and x+9<w: o[y+5,x+5:x+5+int(r.integers(2,5))]=S[t-1]
            x+=bw
        y+=ch
    return o
def arch(a,cx,spring,half,rise,foot,ring=7,inner=4,base=5,seed=0,hole=None,pier=0,tracery=False):
    """a pointed opening with a ring of wedge stones and a visible thickness. hole: array that gets True where you look through."""
    H,W=a.shape[:2]; Y,X=np.mgrid[:H,:W]; k=(rise*rise-half*half)/(2*half); R=half+k; left=X<cx; px=np.where(left,cx+k,cx-k-1); up=Y<spring
    d=np.where(up,np.hypot(X-px,Y-spring)-R,np.where(left,cx-half-X,X-(cx+half-1))); ok=Y<foot
    ang=np.where(up,np.arctan2(spring-Y,np.abs(X-px)),0)*R; seg=np.where(up,ang//8+50,(Y-spring)//9); edge=np.where(up,ang%8<1,(Y-spring)%9==8)
    r=np.random.default_rng(seed); tone=r.choice([0,0,0,1,-1],200)[np.clip(seed*7+seg.astype(int)+np.where(left,0,60),0,199)]
    lit=np.where(left,1,-1)*np.where(up,1,.6); t=np.clip(base+tone+np.round(lit*.9).astype(int),1,8)
    if pier:
        m=ok&~up&(d>=0)&(d<pier); put(a,m,courses(H,W,seed+5,base-1,9,pier,pier+1)); 
    m=ok&(d>=0)&(d<ring); c=S[t].copy(); c[edge]=S[1]; out=(d>=ring-1); c[out&left]=S[np.clip(t+2,0,8)][out&left]; c[out&~left]=S[1]; c[(d<1)]=S[2]; put(a,m,c)
    th=ok&(d<0)&(d>=-inner); q=np.where(left[...,None],S[1],S[3]); q=np.where(edge[...,None],S[1]*.8,q); put(a,th,q)          # the thickness: the right one catches the light
    m=ok&(d<-inner)
    if tracery:
        h2=(half-inner-2)/2; mull=np.zeros_like(m); k2=(h2*1.7)**2; 
        for s in(-1,1):
            c2=cx+s*(h2+1)-.5; rr=h2*1.9; kk=(rr*rr-h2*h2)/(2*h2); p2=np.where(X<c2,c2+kk,c2-kk); sp=spring-1; dd=np.where(Y<sp,np.hypot(X-p2,Y-sp)-(h2+kk),np.abs(X-c2)-h2); mull|=(dd<-.3)
        oc=np.hypot(X-cx+.5,Y-(spring-rise*.62))<half*.27; see=m&(mull|oc); bar=m&~see; put(a,bar,np.where((X<cx)[...,None],S[3],S[2])); m=see
    if hole is not None: hole|=m
    return m
def block(a,x,y,w,top,front,t=7,seed=0):
    """a loose stone: lit top with a rose front edge, dark front, darker right side. x,y: upper left of the top"""
    r=np.random.default_rng(seed); H,W=a.shape[:2]
    def R(x0,y0,x1,y1,c):
        x0,y0,x1,y1=max(x0,0),max(y0,0),min(x1,W),min(y1,H)
        if x1>x0 and y1>y0: a[y0:y1,x0:x1,:3]=c; a[y0:y1,x0:x1,3]=255
    R(x-1,y-1,x+w+1,y+top+front+1,S[0]); R(x,y,x+w,y+top,S[t]); R(x,y,x+w,y+1,S[t-1]); R(x,y+top-1,x+w,y+top,S[min(t+2,9)]); R(x,y,x+1,y+top,S[min(t+1,9)])
    R(x,y+top,x+w,y+top+front,S[t-3]); R(x+w-3,y+top,x+w,y+top+front,S[t-4]); R(x,y+top,x+1,y+top+front,S[t-2]); R(x,y+top+front-1,x+w,y+top+front,S[t-5])
    for _ in range(w*top//40+1):
        u=int(r.integers(1,max(2,w-3))); v=int(r.integers(1,max(2,top-1))); R(x+u,y+v,x+u+2,y+v+1,S[t-1])
def ivy(a,x,y,w,h,seed):
    r=np.random.default_rng(seed)
    for i in range(0,w,3):
        n=int(h*(.4+.6*r.random())); u=x+i
        for v in range(0,n,2):
            u+=int(r.integers(-1,2)); c=OLIVE[int(r.integers(1,4))] if r.random()<.75 else OLIVE[0]; a[y+v:y+v+2,u:u+2,:3]=c; a[y+v:y+v+2,u:u+2,3]=255
def sky(h,w,seed=3):
    """mist in flat steps, lighter towards the bottom"""
    n=.55*noise(h,w,34,seed,2.6)+.3*noise(h,w,15,seed+1,2.4)+.15*noise(h,w,6,seed+2,2.2); g=np.linspace(-.10,.20,h)[:,None]; v=np.clip((n-.5)*1.9+.42+g,0,.999); v=np.repeat(np.repeat(v[::2,::2],2,0),2,1)[:h,:w]
    return SKY[(v*len(SKY)).astype(int)]
def ruins(h,w,seed=7):
    """far arches and towers, one dark step and a lighter one behind it; RGBA"""
    a=np.zeros((h,w,4)); r=np.random.default_rng(seed); Y,X=np.mgrid[:h,:w]
    for lay,(c,lift) in enumerate(((RUIN[1],26),(RUIN[0],0))):
        x=-20
        while x<w:
            k=r.random(); bw=int(r.integers(70,130)); top=int(h*.30)+int(r.integers(0,40))-lift
            if k<.45:       # a row of arches
                m=(X>=x)&(X<x+bw)&(Y>=top+(X-x)//9*(1 if r.random()<.5 else 0))
                for cx in range(x+14,x+bw,24):
                    hh=8; d=np.where(Y<top+30,np.hypot(X-np.where(X<cx,cx+5,cx-5),Y-(top+30))-13,np.abs(X-cx)-hh); m&=~((d<0)&(Y<top+95))
                put(a,m,c)
            elif k<.85:     # a tower with a spire
                tw=int(r.integers(14,24)); cx=x+bw//2; m=(np.abs(X-cx)<tw/2)&(Y>top-18); m|=(np.abs(X-cx)<(Y-(top-62))*.22)&(Y<=top-18)&(Y>top-62); m|=(np.abs(X-cx)<tw/2+12)&(Y>top+38); m&=~((np.abs(X-cx)<2)&(Y>top)&(Y<top+10)); put(a,m,c)
            x+=bw+int(r.integers(6,40))
    return a
