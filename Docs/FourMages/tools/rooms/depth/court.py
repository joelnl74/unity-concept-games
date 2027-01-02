"""Depth for the Bell court: higher back wall, side walls of blocks, arches under the edges, shadows. Writes ground_new.png (holes where the sky shows) and the things in front as parts/*.png."""
import numpy as np, os, json, sys
from PIL import Image, ImageFilter
from stone import *
FLOOR=sys.argv[1] if len(sys.argv)>1 else 'ground_before.png'       # the picture that persp.py wrote has its own sunken slabs
G=np.array(Image.open(FLOOR).convert('RGBA')); a=G.astype(float); H,W=a.shape[:2]; Y,X=np.mgrid[:H,:W]; void=np.array(Image.open('void.png').convert('L'))>0; void=np.array(Image.fromarray((void*255).astype('uint8')).filter(ImageFilter.MaxFilter(3)))>0
ok=np.zeros((H,W),bool); ok|=void; r=np.random.default_rng(8)
ok[166:262,1678:1697]=True; ok[366:560,1198:1282]=True; ok[463:575,1679:1760]=True      # dark leftovers of the old layer, and the old bells
ok&=(X>1060)&(Y<648)&~((X>1590)&(X<1704+np.array([2,9,5,13,8,16,11,18,14,20])[np.clip((Y-572)//9,0,9)])&(Y>=572))&((Y<166)|(X>1136)); ok[398:600,1136:1199]|=void[398:600,1136:1199]
# 1. everything outside becomes sky, fading into the old dark towards the other rooms
z=np.minimum(np.maximum(np.clip((1862-X)/56,0,1),np.clip((590-Y)/40,0,1)),np.minimum(np.clip((X-np.where(Y<200,1070,1128))/np.where(Y<200,110,64),0,1),np.clip((640-Y)/70,0,1))); fz=z*1.35-.18+(noise(H,W,26,77,2.2)-.5)*.55; fz=np.repeat(np.repeat(fz[::2,::2],2,0),2,1)[:H,:W]; hole=ok&(fz>.62)
a0=a.copy(); dark=np.array([20,15,36.])
for lo_,hi_,f in((.14,.30,.25),(.30,.46,.5),(.46,.62,.78)): k=ok&(fz>lo_)&(fz<=hi_); a[...,:3][k]=(dark*(1-f)+SKY[0]*f)
deep=fz>.62
def onto(t,x,y,h=None):
    """paint t over the outside only"""
    th,tw=t.shape[:2]; R=(slice(y,y+th),slice(x,x+tw)); m=(t[...,3]>0)&ok[R]; a[R][...,:3][m]=t[...,:3][m]; a[R][...,3][m]=255; hole[R][m]=False
    if h is not None: q=h&ok[R]; hole[R][q]=True
# 2. a second storey on the back wall, open to the sky, broken at the top and at its right end
t=np.zeros((110,530,4)); h=np.zeros((110,530),bool); ty,tx=np.mgrid[:110,:530]; top=np.zeros(530,int); x=0
while x<530: w=int(r.integers(12,20)); top[x:x+w]=int(r.integers(6,15)); x+=w
top[410:478]=12+(np.arange(68)//8)*9; top[478:]=109; m=(ty>=top[None])&(tx<478); put(t,m,courses(110,530,21,3))
for i,cx in enumerate(range(28,500,52)): arch(t,cx,54,18,29,97,ring=6,inner=3,base=4,seed=30+i,hole=h,pier=0,tracery=True)
for cx in range(2,500,52):                   # buttresses between the windows
    m=(np.abs(tx-cx)<5)&(ty>=top[None]+4); c=np.where((tx-cx<-3)[...,None],S[6],np.where((tx-cx<2)[...,None],S[5],S[3])); c=np.where((ty%10==9)[...,None],S[1],c); put(t,m,c); h&=~m
    m=(np.abs(tx-cx)<7)&(np.abs(ty-46)<3); put(t,m,np.where((ty<45)[...,None],S[7],S[4])); h&=~m
cut_=(ty<top[None])|(tx>=478); t[cut_]=0; h&=~cut_; t[97:100]=np.where(t[97:100,:,3:]>0,np.array([*S[6],255]),0); t[100:]=np.where(t[100:,:,3:]>0,np.array([*S[1],255]),0); t[h]=0
onto(t,1199,95,h)
b=np.zeros((130,540,4)); x=0
while x<404:
    w=int(r.integers(11,18)); 
    if r.random()<.8: block(b,x,int(top[min(x+w//2,529)])+14-int(r.integers(0,5)),w,5,7,6,x)
    x+=w+(int(r.integers(6,18)) if r.random()<.25 else 0)
for i in range(8): block(b,409+i*8,24+i*9,10,5,7,6,i)
onto(b,1199,80)
t=np.zeros((150,40,4)); yy_,xx_=np.mgrid[:150,:40]; wd=np.array([7,7,12,12,18,18,24,24])[np.clip(yy_//19,0,7)]; m=xx_<wd; cb=courses(150,40,23,4); cb=np.where((xx_>wd-5)[...,None],cb*.66,cb); put(t,m,cb); t[...,:3][(xx_==wd-1)]=S[0]
onto(t,1677,160)
b=np.zeros((160,48,4)); [block(b,1,1+i*38,w_,6,5,6,80+i) for i,w_ in enumerate((8,13,19,25))]; onto(b,1676,154)
# the outer wall broke off: stubs of stone stick out at its right side
b=np.zeros((150,26,4)); q=np.random.default_rng(12); y=2
while y<126: h_=int(q.integers(7,13)); w_=int(q.choice([0,5,8,12,16],p=[.15,.25,.25,.2,.15])); w_ and block(b,0,y,w_,4,h_-4,5,int(600+y)); y+=h_
onto(b,1744,318)
# 3. arches that carry the court, seen from outside; their feet stand in the mist
def bay_(x0,x1,y0,cx,half,rise,foot,seed,base=4,sp=None):
    h=np.zeros((foot-y0,x1-x0),bool); t=np.zeros((foot-y0,x1-x0,4)); put(t,~h,courses(foot-y0,x1-x0,seed,base-1)); s=(sp or 24)+rise; arch(t,cx-x0,s,half,rise,foot-y0,ring=7,inner=5,base=base,seed=seed,hole=h); t[h]=0; t[:3][t[:3,:,3]>0]=(*S[1],255); onto(t,x0,y0,h)
bay_(1199,1281,366,1240,31,40,560,41); bay_(1140,1199,398,1168,20,30,560,42,3); bay_(1679,1745,456,1711,25,34,600,43,sp=30)
t=np.zeros((130,110,4)); h=np.zeros((130,110),bool); ty,tx=np.mgrid[:130,:110]; st=(tx//9)*6+np.array([0,2,1,3,0,2,1,0,3,1,2,0,0])[tx//9]; put(t,(ty>=st),courses(130,110,44,2)); arch(t,34,62,20,28,130,ring=6,inner=4,base=3,seed=44,hole=h); arch(t,86,92,16,24,130,ring=6,inner=4,base=3,seed=45,hole=h); h&=ty>=st; t[h]=0
for i in range(12): block(t,i*9,int(st[0,i*9])-3,10,4,6,5,i)
onto(t,1745,474,h)
# mist climbs over the feet, in flat steps
n=noise(H,W,22,5,2.6)*.6+noise(H,W,8,6,2.2)*.4; lo=np.where(X<1290,560,600); lv=(Y-(lo-74))/74+ (n-.5)*1.25; mi=ok&(Y>lo-90)&(X<1860)&((X<1282)|(X>1678))&deep
for v,c in ((.35,SKY[1]),(.6,SKY[2]),(.85,SKY[3])):
    m=mi&(lv>v); a[...,:3][m]=c; hole[m]=False
# the lower end sinks into the dark in the same flat steps
for lo_,hi_,f in((-9,.14,0),(.14,.30,.25),(.30,.46,.5),(.46,.62,.78)):
    k=ok&(Y>560)&(X>1136)&(fz>lo_)&(fz<=hi_); a[...,:3][k]=(dark*(1-f)+SKY[0]*f) if f else a0[...,:3][k]; hole[k]=False
# 4. walls of single blocks: lit top, dark front, dark right side
def column_of(x,y0,y1,w=15,seed=0,t=7):
    q=np.random.default_rng(seed); y=y0
    while y<y1-6:
        h=int(q.integers(8,15)); low=q.random()<.18; block(a,x+int(q.integers(-1,2)),y+(3 if low else 0),w+int(q.integers(0,2)),min(h,y1-y-7)-(1 if low else 0),8,t-(1 if low else 0),seed*50+y); hole[y-1:y+h+9,x-2:x+w+3]=False; a[y-1:y+h+9,x-2:x+w+3,3]=255; y+=h+7
def face(x,y0,y1,left):
    c=courses(y1-y0,5,int(x),3,9,20,21); c=c*(np.array([.95,.9,.85,.8,.55]) if left else np.array([.55,1.05,1.1,1.1,1.15]))[None,:,None]; a[y0:y1,x:x+5,:3]=c; a[y0:y1,x:x+5,3]=255; hole[y0:y1,x:x+5]=False
def row_of(x0,x1,y,front=8,seed=0,t=7,up=2):
    q=np.random.default_rng(seed); x=x0
    while x<x1-5:
        w=min(int(q.integers(12,20)),x1-x); block(a,x,y-int(q.integers(0,up+1)),w,8,front,t,seed*70+x); x+=w
ivy(a,1722,330,10,26,91); row_of(1185,1296,353,8,1); column_of(1277,366,562,14,2,6); face(1292,372,560,True); column_of(1668,258,300,12,3,6); face(1663,262,305,False); row_of(1664,1744,305,7,4); column_of(1729,318,448,14,5); row_of(1664,1746,449,9,6); column_of(1668,466,562,12,7,6); face(1663,466,560,False)
# 5. shadows: light comes from the upper left, so the left wall throws one on the floor, as wide as the wall is high
sh=(X>=1296)&(X<1326)&(Y>=368+(X-1296)*.9)&(Y<560); so=(X>=1326)&(X<1334)&(Y>=396)&(Y<560); nb=(Y>=257)&(Y<270)&(X>=1199)&(X<1664); n2=(Y>=270)&(Y<276)&(X>=1199)&(X<1664); al=(X>=1664)&False
for m,kf in ((sh,(.58,.56,.68)),(so,(.78,.76,.85)),(nb,(.56,.54,.66)),(n2,(.78,.76,.85))): a[...,:3][m]*=np.array(kf)
# the inlay of the great bell is cut into the stone: a dark upper edge, a lit lower one
fl=(X>1320)&(X<1660)&(Y>300)&(Y<540); ink=fl&(a0[...,0]>a0[...,2]*.98)&(a0[...,0]>66)
up=np.zeros_like(ink); up[:-1]=ink[1:]; dn=np.zeros_like(ink); dn[1:]=ink[:-1]; a[...,:3][up&~ink&fl]*=.72; a[...,:3][dn&~ink&fl]*=1.16
# a few slabs sank: dark at their upper left, lit at their lower right. Only near the walls, where the fight is not
q=np.random.default_rng(4); gx0,gy0=1296,368
for cx,cy in () if FLOOR!='ground_before.png' else ((1344,416),(1360,480),(1344,512),(1616,304),(1632,352),(1616,496),(1632,512),(1440,528),(1584,528),(1328,288),(1232,320),(1408,304)):
    x0,y0=cx,cy; R=(slice(y0+1,y0+15),slice(x0+1,x0+15)); a[R][...,:3]*=.93; a[y0+1:y0+2,x0+1:x0+15,:3]*=.66; a[y0+2:y0+15,x0+1:x0+2,:3]*=.74; a[y0+14,x0+2:x0+15,:3]*=1.35; a[y0+2:y0+15,x0+14,:3]*=1.22
# 6. the floor strip below the lower wall is the back of the parapet
def strip(x0,x1): put(a,(X>=x0)&(X<x1)&(Y>=560)&(Y<576),S[2]); 
strip(1281,1391); strip(1488,1679)
# ---------- things in front, with their own place
os.makedirs('parts',exist_ok=True); P={}
def save(n,t,x,y): i=Image.fromarray(np.clip(t,0,255).round().astype('uint8')); b=i.getbbox(); i=i.crop(b); i.save(f'parts/{n}.png'); P[n]=(x+b[0],y+b[1],i.width,i.height)
def parapet(n,x0,x1,seed,gap=()):
    w=x1-x0; t=np.zeros((30,w+8,4)); q=np.random.default_rng(seed); m=np.zeros((30,w+8),bool); m[12:26,4:w+4]=True; put(t,m,courses(30,w+8,seed,4,6,13,21,0)); t[24:26][...,:3]*=.7; t[12:15][...,:3]*=.62; x=4
    while x<w+1:
        bw=min(int(q.integers(13,22)),w+4-x); low_=any(g0<=x-4<g1 for g0,g1 in gap); block(t,x,3+(3 if low_ else 0),bw,7,4,6 if low_ or q.random()<.3 else 7,seed*9+x); x+=bw
    save(n,t,x0-4,557)
parapet('front_left',1281,1391,61,((46,62),)); parapet('front_right',1488,1679,62,((70,104),))
def pier(n,w,hh,seed,x,y):
    """a square pillar: cap with a lit top, shaft of blocks, foot"""
    t=np.zeros((hh+6,w+10,4)); ty,tx=np.mgrid[:hh+6,:w+10]; m=(tx>=5)&(tx<w+5)&(ty>=12)&(ty<hh+2); c=courses(hh+6,w+10,seed,4,10,10,16); u=(tx-5)/w; c=np.where((u>.66)[...,None],c*.66,np.where((u<.14)[...,None],np.minimum(c*1.35,S[7]),c)); put(t,m,c); o=(tx==4)|(tx==w+5); put(t,o&(ty>=12)&(ty<hh+3),S[0])
    block(t,2,3,w+6,8,6,7,seed); block(t,2,hh-6,w+6,3,8,6,seed+1); save(n,t,x-5-w//2,y-hh-2)
t=np.zeros((32,31,4)); block(t,2,4,24,8,8,7,71); block(t,4,20,20,2,7,5,72); save('pier_gate',t,1365,556)      # not above y 560: there the floor begins, with feet and red edges
pier('pier_corner',19,58,72,1282,582)
# bells from our own concept picture, which has the size of the game when it is brought down to 640x360
B=Image.open('Bell_Tower_med.png').convert('RGBA'); from PIL import ImageDraw
def cut(poly):
    m=Image.new('L',B.size,0); ImageDraw.Draw(m).polygon(poly,fill=255); q=np.array(B).astype(float); q[...,3]=np.array(m); x=[p[0] for p in poly]; y=[p[1] for p in poly]; return q[min(y):max(y)+1,min(x):max(x)+1]
bell=cut([(22,35),(27,33),(31,36),(32,41),(39,43),(42,50),(45,57),(51,62),(55,66),(55,71),(50,77),(42,81),(33,84),(18,84),(12,81),(12,76),(14,69),(15,55),(18,47),(23,43),(21,39)])
from scipy.ndimage import binary_erosion; rim=(bell[...,3]>0)&~binary_erosion(bell[...,3]>0,iterations=3); bell[...,3][rim&(bell[...,2]>bell[...,0]+14)]=0      # the violet sky of the picture around it
link=np.array(B).astype(float)[22:34,22:29].copy(); warm=link[...,0]>link[...,2]*1.05; link[...,3]=warm*255
def bake(t,x,y):
    h,w=t.shape[:2]; R=(slice(y,y+h),slice(x,x+w)); m=t[...,3]>0; a[R][m]=t[m]; a[R][...,3][m]=255; hole[R][m]=False
def hang(n,up,flip,x,y):
    h,w=bell.shape[:2]; t=np.zeros((h+up,w,4)); cx=14
    for yy in range(up+4,-12,-11):
        for v in range(12):
            if 0<=yy+v-4<up+4: q=link[v]; m=q[:,3]>0; t[yy+v-4,cx-3:cx+4][m]=q[m]
    m=bell[...,3]>0; t[up:][m]=bell[m]; t[...,:3]*=.68; t=t[:,::-1] if flip else t; bake(t,x-(w-15 if flip else 14),y)
hang('bell_west',34,False,1240,384); hang('bell_east',40,True,1712,480)
from scipy.ndimage import binary_opening
thin=hole&~binary_opening(hole,np.ones((4,4)))&(Y>206); a[...,:3][thin]=S[0]; hole&=~thin      # hairlines between two parts are joints, not sky
a[...,3]=np.where(hole,0,255); a[...,:3][hole]=SKY[2]; out=np.clip(a,0,255).round().astype('uint8'); Image.fromarray(out).save('ground_new.png'); json.dump(P,open('parts/places.json','w'))
# ---------- quick look without Unity
far=np.array(Image.open('farsky.png').convert('RGB')); c=out.copy(); fy,fx=np.where(c[...,3]==0); c[fy,fx,:3]=far[np.clip(fy+20,0,719),np.clip(fx-1020,0,1119)]; c[...,3]=255; I=Image.fromarray(c)
for n,(x,y,w,h) in sorted(P.items(),key=lambda p:p[1][1]+p[1][3]): i=Image.open(f'parts/{n}.png'); I.alpha_composite(i,(x,y))
g2=Image.open('parts/pier_gate.png'); x,y,w,h=P['pier_gate']; I.alpha_composite(g2,(x+121,y)); cr=Image.open('parts/pier_corner.png'); x,y,w,h=P['pier_corner']; I.alpha_composite(cr,(x+394,y))
exec(open('standin.py').read())
I.crop((1040,40,1888,680)).convert('RGB').resize((1696,1280),0).save('look.png')
