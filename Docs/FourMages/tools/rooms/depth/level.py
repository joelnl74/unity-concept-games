"""More depth for a whole floor, from its painted picture and its walk map: level.py <before.png> <walk.png> <out.png> <plan.json>
Walls become blocks with a lit top and a dark front, edges stand on arches, back walls with room above them get a second storey, and walls throw shadows on the floor."""
import numpy as np, sys, json
from PIL import Image
from scipy.ndimage import gaussian_filter, binary_dilation, binary_closing, minimum_filter
from stone import *
src,wk,out,plan=sys.argv[1:5]; PL=json.load(open(plan)); G=np.array(Image.open(src).convert('RGB')); H,W=G.shape[:2]; a=np.dstack([G.astype(float),np.full((H,W),255.)]); Y,X=np.mgrid[:H,:W]; w=np.array(Image.open(wk))>0; T=14; CAP=np.array([95,75,110])
strip=np.abs(G.astype(int)-CAP).max(-1)<18; olive=(G[...,1]>G[...,0]*1.03)&(G[...,1]>G[...,2]*1.05)&(G[...,1]>44)
mauve=(G[...,0]>50)&(G[...,2]>G[...,0])&(G[...,0]>G[...,1]*1.12)&(G[...,2]<135)   # the same wall top in a darker stone
for p in PL['pools']: mauve[p[1]-28:p[3]+28,p[0]-28:p[2]+28]=False
def runs(b,least):
    d=np.diff(np.concatenate([[0],b.astype(int),[0]])); return [(int(p),int(q)) for p,q in zip(np.where(d==1)[0],np.where(d==-1)[0]) if q-p>=least]
TOP=[(y+1,p,q) for y in range(H-1) for p,q in runs(w[y+1]&~w[y],24)]; BOT=[(y+1,p,q) for y in range(H-1) for p,q in runs(w[y]&~w[y+1],24)]
LEFT=[(x+1,p,q) for x in range(W-1) for p,q in runs(w[:,x+1]&~w[:,x],24)]; RIGHT=[(x+1,p,q) for x in range(W-1) for p,q in runs(w[:,x]&~w[:,x+1],24)]
def plain(q,least=18):
    """parts of a strip that are bare wall, not a gable or a door in front of it"""
    return runs(whole(q.mean(1)>.72),least)
def whole(b,gap=5): return binary_closing(np.pad(b,gap),np.ones(gap))[gap:-gap]
void=np.array(G[4,4],float); room=binary_dilation(w,iterations=1)
out_=np.zeros((H,W),bool)
def onto(t,x,y,keep=None):
    th,tw=t.shape[:2]; y0=max(0,-y); t=t[y0:]; y+=y0; th=t.shape[0]; m=t[...,3]>0
    if keep is not None: m=m&~keep[y:y+th,x:x+tw]
    a[y:y+th,x:x+tw][m]=t[m]; out_[y:y+th,x:x+tw]|=m
solid=binary_dilation(strip,iterations=1)|room
solid_=np.zeros((H,W),bool)
for x0,y0,x1,y1 in PL['keep']: solid_[y0:y1,x0:x1]|=np.abs(G[y0:y1,x0:x1].astype(int)).sum(-1)>150
for g in PL['gables']:                     # the gable of a landmark stands in front of the storey
    x0,x1,tip,sh,bot=g; cx=(x0+x1)/2; line=tip+np.abs(X-cx)/((x1-x0)/2)*(sh-tip); solid_|=(X>=x0)&(X<x1)&(Y>=line-1)&(Y<bot)
# 1. the edges below stand on arches; they sink into the dark in flat steps
def bays(y,x0,x1,want):
    """middles and widths of whole arches, only where no side wall stands in front"""
    free=~(solid|solid_)[y+6:y+44,max(x0,0):x1].any(0); o=[]
    for p,q in runs(free,30):
        n=max(1,round((q-p)/want)); bw=(q-p)/n; o+=[(int(p+bw*(i+.5)),min(bw,want*1.15)) for i in range(n)]
    return o
def depths(t,h,foot):
    """what you see through an arch: dark purple, darker lower down, never a hole"""
    yy=np.arange(len(t))[:,None]+0*t[...,0]; c=np.select([(yy<foot*.42)[...,None],(yy<foot*.72)[...,None]],[S[1]*1.28,S[1]*1.06],S[1]*.88); t[h]=np.dstack([c,np.full(h.shape,255.)])[h]
def niches(y,x0,x1,deep,seed):
    """the same arches inside the building: closed, whole, with a sill"""
    wd=x1-x0; h=np.zeros((deep,wd),bool); t=np.zeros((deep,wd,4)); put(t,~h,courses(deep,wd,seed,3)); foot=deep-9
    for i,(cx,bw) in enumerate(bays(y,x0,x1,56)): half=int(bw*.30); rise=min(int(half*1.25),max(8,deep-30)); arch(t,cx,9+rise,half,rise,foot,ring=5,inner=4,base=4,seed=seed+i,hole=h)
    depths(t,h,foot); t[foot:foot+3]=(*S[5]*.9,255); t[foot+3:foot+5]=(*S[1],255); t[:4,:,:3]*=.6; t[...,:3]*=.84; onto(t,x0,y,keep=solid|solid_)
def under(y,x0,x1,deep,seed):
    wd=x1-x0; h=np.zeros((deep,wd),bool); t=np.zeros((deep,wd,4)); put(t,~h,courses(deep,wd,seed,3)); foot=int(deep*.70)
    for i,(cx,bw) in enumerate(bays(y,x0,x1,62)): half=int(bw*.32); rise=min(int(half*1.3),foot-26); arch(t,cx,12+rise,half,rise,foot,ring=6,inner=5,base=4,seed=seed+i,hole=h)
    depths(t,h,foot); t[foot:foot+3]=(*S[5]*1.1,255); t[foot+3:foot+5]=(*S[1],255)
    yy=np.arange(deep)[:,None]+noise(deep,wd,26,seed,3)*8-4; f=np.select([yy<deep*.40,yy<deep*.58,yy<deep*.76,yy<deep*.86,yy<deep*.94],[1,.80,.60,.36,.16],0)[...,None]; t[...,:3]=t[...,:3]*f*.86+void*(1-f*.86); t[f[...,0]==0]=0; t[:4,:,:3]*=.6; onto(t,x0,y,keep=solid|solid_)
for y,x0,x1,d in PL['under']: under(y+T+6,x0-T,x1+T,d,y+x0)
for y,x0,x1,d in PL['niches']: niches(y+T+6,x0,x1,d,y+x0)
# 2. a second storey where there is room above the back wall
def storey(x0,x1,y1,hgt,seed,skip=()):
    wd=x1-x0; t=np.zeros((hgt,wd,4)); h=np.zeros((hgt,wd),bool); r=np.random.default_rng(seed); ty,tx=np.mgrid[:hgt,:wd]; top=np.zeros(wd,int); x=0
    while x<wd: q=int(r.integers(12,20)); top[x:x+q]=int(r.integers(5,14))+(int(r.integers(6,20)) if r.random()<.22 else 0); x+=q
    for k in range(6): top[k*7:k*7+7]=np.maximum(top[k*7:k*7+7],hgt*.52-k*hgt*.09); top[wd-k*7-7:wd-k*7]=np.maximum(top[wd-k*7-7:wd-k*7],hgt*.60-k*hgt*.10)
    m=ty>=top[None]; put(t,m,courses(hgt,wd,seed,3)); n=max(1,round(wd/50)); bw=wd/n
    for i in range(n): arch(t,int(bw*(i+.5)),int(hgt*.50),int(bw*.32),int(hgt*.27),hgt-9,ring=6,inner=3,base=4,seed=seed+i,hole=h,tracery=True)
    for i in range(n+1):
        cx=int(np.clip(bw*i,4,wd-5)); m=(np.abs(tx-cx)<5)&(ty>=top[None]+4); c=np.where((tx-cx<-3)[...,None],S[6],np.where((tx-cx<2)[...,None],S[5],S[3])); c=np.where((ty%10==9)[...,None],S[1],c); put(t,m,c); h&=~m; m=(np.abs(tx-cx)<7)&(np.abs(ty-int(hgt*.46))<3); put(t,m,np.where((ty<int(hgt*.46)-1)[...,None],S[7],S[4])); h&=~m
    cut=ty<top[None]; lo=noise(hgt,wd,18,seed+3); t[h]=np.dstack([*(np.broadcast_to(c_,(hgt,wd)) for c_ in (void*1.15+np.array([6,5,16]))),np.full((hgt,wd),255)])[h]; k=h&(lo>.56); t[k]=(*(void*1.3+np.array([14,11,32])),255); t[cut]=0
    t[...,:3]*=np.linspace(.70,1.0,hgt)[:,None,None]; t[hgt-3:,:,:3]*=.6; onto(t,x0,y1-hgt,keep=solid_)
    b=np.zeros((hgt+24,wd+6,4)); x=0
    while x<wd-4:
        q=min(int(r.integers(11,18)),wd-x); block(b,x+1,int(top[min(x+q//2,wd-1)])+14-int(r.integers(0,4)),q,5,6,5,seed*9+x) if r.random()<.84 else None; x+=q
    onto(b,x0-1,y1-hgt-16,keep=solid_)
for x0,x1,y1,hg,sd in PL['storey']: storey(x0,x1,y1,hg,sd)
# 3. walls of single blocks
def column_of(x,y0,y1,wd,seed,t=7):
    q=np.random.default_rng(seed); y=y0
    while y<y1-6:
        h=int(q.integers(13,23)); low=q.random()<.18; h=y1-y-4 if y1-y-h-4<12 else h; top_=max(3,min(h,y1-y-4)); block(a,x+int(q.integers(-1,2)),y+(1 if low else 0),wd,top_,4,t-(1 if low else 0),seed*50+y); e=y+(1 if low else 0)+top_-1; a[e:e+1,x+1:x+wd-1,:3]=S[t+1]; y+=h+4
def row_of(x0,x1,y,front,seed,t=7,top=8):
    q=np.random.default_rng(seed); x=x0
    while x<x1-5:
        bw=min(int(q.integers(12,20)),x1-x); bw=x1-x if x1-x-bw<7 else bw; block(a,x,y-int(q.integers(0,3)),bw,top,front,t,seed*70+x); x+=bw
def face(x,y0,y1,left):
    c=courses(y1-y0,4,int(x),3,9,20,21)*(np.array([.9,.85,.8,.55]) if left else np.array([.55,1.05,1.1,1.1]))[None,:,None]; a[y0:y1,x:x+4,:3]=c
for y,x0,x1 in TOP:                         # the cap of a back wall; over a door it lies higher
    free=np.zeros(W,bool); free[max(0,x0-T):x1+T]=True
    for g in PL['gables']: free[g[0]:g[1]]&=not(g[2]<y-60<g[4]+60)
    for o in range(40,100):
        for p,q in runs(whole(strip[y-o-T+1:y-o-1].mean(0)>.9)&free,30):
            p=x0 if 0<p-x0<44 and free[x0:p].all() else p; q=x1 if 0<x1-q<44 and free[q:x1].all() else q; row_of(p,q,y-T-o,8,y+p); free[p:q]=False     # up to the side walls
def low_end(x,y1): return y1-58 if w[min(y1+5,H-1),x] else y1+T       # a side wall stops above the front of a back wall, torches hang there
for x,y0,y1 in LEFT:
    for p,q in plain(mauve[:,x-T:x-1]):
        p,q=max(p,y0-T-46),min(q,low_end(x-7,y1))
        if q-p>=18: column_of(x-T,p,q,T-2,x+p); f0,f1=max(p,y0),min(q,y1); f1>f0 and face(x-4,f0,f1,True)
for x,y0,y1 in RIGHT:
    for p,q in plain(mauve[:,x+1:x+T]):
        p,q=max(p,y0-T-46),min(q,low_end(x+7,y1))
        if q-p>=18: column_of(x+1,p,q,T-2,x+p); f0,f1=max(p,y0),min(q,y1); f1>f0 and face(x,f0,f1,False)
for y,x0,x1 in BOT:
    for p,q in runs(whole(mauve[y+2:y+T-1].mean(0)>.5,35),16):
        p,q=max(p,x0-T),min(q,x1+T)
        if q-p>=16: row_of(p,q,y+1,9,y+p,top=7)
for y,x0,x1 in PL['caps']: row_of(x0,x1,y,8,y+x0)
front=np.zeros((H,W),bool)                # door arches and the cask stand in front of a wall top
for cx,hw,crown,spring,foot in PL['arches']: front|=(Y<foot)&(np.abs(X-cx)<hw)&((Y>=spring)|(((X-cx)/hw)**2+((Y-spring)/(spring-crown))**2<1))
for x0,y0,x1,y1 in PL['warm']: front|=(X>=x0)&(X<x1)&(Y>=y0)&(Y<y1)&(G[...,0]>G[...,2]*1.08)
a[...,:3][front]=G[front]
keep=olive&~room; a[...,:3][keep]=G[keep]*1.08
# 4. shadows: the light comes from the upper left, so a left wall throws one as wide as it is high
sh=np.ones((H,W,3)); dark=(.66,.64,.75); half_=(.83,.81,.89)
def shade(m,k): sh[m&w]=np.minimum(sh[m&w],k)
for x,y0,y1 in LEFT:
    if y1-y0<40: continue
    low=any(abs(x-p[2])<26 and p[1]<y1 and p[3]>y0 for p in PL['pools']); wd=7 if low else 26; soft=(Y>=y0+(X-x)*.9-5)&(Y<y1+(X-x)*.35+4)&(X>=x)&(X<x+wd); shade(soft,half_); slope=(Y>=y0+(X-x)*.9+2)&(Y<y1+(X-x)*.35); shade((X>=x)&(X<x+wd)&slope,dark); shade((X>=x+wd)&(X<x+wd+7)&slope,half_)
for y,x0,x1 in TOP:
    if x1-x0<60: shade((Y>=y)&(Y<y+5)&(X>=x0)&(X<x1),half_); continue
    shade((Y>=y)&(Y<y+12)&(X>=x0)&(X<x1),dark); shade((Y>=y+12)&(Y<y+18)&(X>=x0)&(X<x1),half_)
def thrown(pic,fx,fy,flip,kx=.50,ky=.34):
    al=np.array(Image.open(pic).convert('RGBA'))[...,3]>0; al=al[:,::-1] if flip else al; h_,w_=al.shape; foot=np.where(al)[0].max(); al=al[:foot+1]; o=np.zeros((H,W),bool); x0=int(round(fx-w_/2))
    yy=(Y-(fy-4)); up=np.clip(yy/ky,0,foot); sy=(foot-up).round().astype(int); sx=(X-x0-up*kx).round().astype(int); ok=(yy>=0)&(yy<foot*ky)&(sx>=0)&(sx<w_); o[ok]=al[sy[ok],sx[ok]]; return binary_closing(o,iterations=2)
for o in json.load(open('objs.json'))[PL['floor']]:
    if o['off'] or o['n'].split(' ')[0] in('brazier','candles','candelabra','chest_locked'): continue      # fire throws none, a chest opens
    shade(thrown(o['pic'],W/2+o['x']*16,H/2-o['y']*16,o['flip']),dark)
glow=w&(gaussian_filter(G[...,0].astype(float),5)>gaussian_filter(G[...,2].astype(float),5)*.93); sh[glow]=np.maximum(sh[glow],.84)
for o in json.load(open('objs.json'))[PL['floor']]:
    if not o['off'] and o['n'].split(' ')[0]=='brazier':
        e=np.hypot(X-W/2-o['x']*16,(Y-H/2+o['y']*16)*1.3)
        for rad,v in((58,.84),(40,.93)): k=w&(e<rad); sh[k]=np.maximum(sh[k],v)      # a fire takes the shadow away
lit=G.max(-1)>118                                        # what shines itself stays
a[...,:3]*=np.where(lit[...,None]&w[...,None],np.maximum(sh,.85),sh)
# 5. pictures in the floor are cut into the stone, and a few slabs sank
warm=w&(G[...,0]>G[...,2]*.98)&(G[...,0]>66)
for x0,y0,x1,y1 in PL['cut']:
    R=(X>=x0)&(X<x1)&(Y>=y0)&(Y<y1); i=warm&R; up=np.roll(i,-1,0)&~i; dn=np.roll(i,1,0)&~i; a[...,:3][up]*=.70; a[...,:3][dn]*=1.18
q=np.random.default_rng(4); far_=minimum_filter(w.astype('uint8'),9)>0; near=~(minimum_filter(w.astype('uint8'),95)>0); flat=np.abs(G.astype(float)-np.array([40,37,70])).max(-1)<26
for gy in range(0,H-16,16):
    for gx in range(0,W-16,16):
        R=(slice(gy+1,gy+15),slice(gx+1,gx+15))
        if far_[R].all() and near[gy+8,gx+8] and flat[R].mean()>.97 and np.ptp(G[R].astype(int).sum(-1))<60 and G[R][...,0].mean()<46 and q.random()<.10: a[R][...,:3]*=.92; a[gy+1,gx+1:gx+15,:3]*=.70; a[gy+2:gy+15,gx+1,:3]*=.76; a[gy+14,gx+2:gx+15,:3]*=1.32; a[gy+2:gy+15,gx+14,:3]*=1.2
# 6. basins: the water lies lower, the rim has a lit inner side and throws a shadow on it
for x0,y0,x1,y1 in PL['pools']:
    y0-=10; d=19; c=courses(d,x1-x0,y0,4,6,14,24); a[y0:y0+d,x0:x1,:3]=c*np.select([np.arange(d)<7,np.arange(d)<13],[1.0,.82],.62)[:,None,None]; a[y0+d,x0:x1,:3]=np.array([92,120,190]); a[y0+d+1:y0+d+6,x0:x1,:3]*=.58; a[y0+d+1:y1,x0:x0+5,:3]*=.62
    a[y0-14:y0-12,x0-14:x1+14,:3]*=1.14; a[y1+18:y1+20,x0-10:x1+14,:3]*=.8
Image.fromarray(np.clip(a[...,:3],0,255).round().astype('uint8')).save(out)
