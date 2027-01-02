"""The tomb with a visible right side and a deep top, and the shadows that the tall things throw on the floor."""
import json
from stone import *
D='../depth/Assets/Games/FourMages/Art/Floors/NorthWalk/'
def load(n): return np.array(Image.open(D+n+'.png').convert('RGBA')).astype(float)
def save(a,n): Image.fromarray(np.clip(a,0,255).round().astype('uint8')).save(f'parts/{n}.png')
# tomb: the front stays, behind it the same outline is pushed back to the upper right
s=load('sarcophagus'); H,W=s.shape[:2]; F0=13; dx,dy=7,9; t=np.zeros((H+4,W+6,4)); oy=4; al=s[...,3]>0
front=al.copy(); front[:F0]=False
xs=np.where(front[F0:F0+4].any(0))[0]; l,rr=xs.min(),xs.max(); by=np.where(front.any(1))[0].max()
def side(y):   # colour of the right side at a height: lid, groove, wall with a recessed panel, foot
    return S[4] if y<F0+4 else S[1] if y<F0+5 else S[3] if y<by-4 else S[4] if y<by-1 else S[2]
for k in range(dx,0,-1):
    up=round(k*dy/dx)
    for y in range(F0,by+1):
        e=np.where(front[y])[0]
        if len(e): x=e.max()+k; c=side(y); c=S[2] if (F0+8<y<by-7 and 1<k<dx-1) else c; t[y+oy-up,x]=(*c,255)
# outline of the side
for k in range(dx+1):
    up=round(k*dy/dx); e=np.where(front[by])[0].max()+k; y=by+oy-up; t[y:y+1,min(e,t.shape[1]-1)]=(*S[0],255)
t[F0+oy-dy:by+oy-dy+1,rr+dx]=(*S[0],255)
# the top: a slab seen from above with a raised, lighter middle and a carved cross
for v in range(dy+1):
    sh=round(v*dx/dy); y=F0+oy-v; c=S[7] if v>1 else S[8]; t[y,l+sh:rr+sh+1]=(*c,255); t[y,l+sh]=(*S[8],255); t[y,rr+sh]=(*S[5],255)
    if 3<=v<=dy-3: t[y,l+sh+6:rr+sh-5]=(*S[8],255)
    if v==dy-2: t[y,l+sh+6:rr+sh-5]=(*S[6],255)
    if v==3: t[y,l+sh+6:rr+sh-5]=(*S[9],255)
mid=(l+rr)//2
for v in range(4,dy-2): t[F0+oy-v,mid+round(v*dx/dy):mid+round(v*dx/dy)+2]=(*S[6],255)
t[F0+oy-6,mid+round(6*dx/dy)-7:mid+round(6*dx/dy)+6]=(*S[6],255)
t[F0+oy-dy,l+dx:rr+dx+1]=(*S[0],255)
m=front; yy,xx=np.where(m); t[yy+oy,xx]=s[yy,xx]
save(t,'tomb')
# thrown shadows: the outline laid down to the lower right, one flat dark colour
P={}
def thrown(n,src,kx=.50,ky=.34,a=.46):
    al=src[...,3]>0; H,W=al.shape; ys,xs=np.where(al); foot=ys.max(); SH=int(H*ky)+14; SW=W+int(H*kx)+4; o=np.zeros((SH,SW),bool)
    Y,X=np.mgrid[:SH,:SW]; h=np.clip((Y-6)/ky,-12,H); sy=(foot-h).round().astype(int); sx=(X-h.clip(0)*kx).round().astype(int); ok=(sx>=0)&(sx<W)&(sy>=0)&(sy<H)&(Y>=6); o[ok]=al[np.clip(sy,0,H-1),np.clip(sx,0,W-1)][ok]
    from scipy.ndimage import binary_closing
    o=binary_closing(o,iterations=2)|o; t=np.zeros((SH,SW,4)); t[o]=(12,8,26,round(a*255)); save(t,n); P[n]=(W/2,6,SW,SH,int(H-1-foot))   # where the middle of the foot of the thing lies in this picture
for n in('column','angel','pillar'): thrown(n+'_shadow',load(n))
thrown('tomb_shadow',t[:, :],.42,.30); P['tomb']=(W/2,int(H+oy-1-by),t.shape[1],t.shape[0]); json.dump(P,open('parts/things.json','w')); print(P)
