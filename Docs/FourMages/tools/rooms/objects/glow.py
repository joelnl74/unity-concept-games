"""The warm spot under a fire is painted into Ground.png. Takes it away where a fire left, and paints it where the fire went."""
import numpy as np
from PIL import Image
import grid
REACH={'fire_brazier.png':(44,31),'fire_candelabra.png':(31,23),'fire_waypost.png':(31,23),'fire_candles.png':(24,17)}   # pixels
BAYER=np.array([[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]])/16
WARM=np.array([48,24,-3.])   # orange at the middle, never red
RINGS=[(-40.5,-7.05,3.8,4.7)]   # the ring of the anchor sign: middle, inner and outer radius in metres. Its lines stay when a light beside it goes
def floor(rows,size):
    w=np.kron(np.array([[c!='0' for c in r] for r in rows]),np.ones((8,8),bool)); W,H=size; F=np.zeros((H,W),bool); oy,ox=(H-w.shape[0])//2,(W-w.shape[1])//2
    y0,x0=max(oy,0),max(ox,0); q=w[max(-oy,0):,max(-ox,0):][:H-y0,:W-x0]; F[y0:y0+q.shape[0],x0:x0+q.shape[1]]=q; return F
def warm_at(p): return (p[...,0]>p[...,2]*.85)
def away(a,F,x,y,reach,busy):
    wide=1.5 if reach[0]>40 else 1.3; rx,ry=int(reach[0]*wide),int(reach[1]*wide); H,W=F.shape; Y0,Y1,X0,X1=max(y-ry,2),min(y+ry,H-2),max(x-rx,2),min(x+rx,W-2); yy,xx=np.mgrid[Y0:Y1,X0:X1]
    m=(np.hypot((xx-x)/rx,(yy-y)/ry)<1)&F[Y0:Y1,X0:X1]; t=a[Y0:Y1,X0:X1,:3]; edge=m&(np.hypot((xx-x)/rx,(yy-y)/ry)>.86)&~warm_at(t); best=None
    for dy in range(-480,481,16):
        for dx in range(-800,801,16):
            if Y0+dy<0 or X0+dx<0 or Y1+dy>H or X1+dx>W or (abs(dx)<rx and abs(dy)<ry): continue
            s=a[Y0+dy:Y1+dy,X0+dx:X1+dx,:3]
            if not F[Y0+dy:Y1+dy,X0+dx:X1+dx][m].all(): continue
            dirt=busy[Y0+dy:Y1+dy,X0+dx:X1+dx][m].mean()
            if dirt>.05: continue
            e=np.abs(s[edge]-t[edge]).mean()+.003*(abs(dx)+abs(dy))+400*dirt
            if best is None or e<best[0]: best=(e,dx,dy)
    if best is None: raise Exception(f'no clean floor for {x},{y}')
    # the patch takes the brightness of the floor round it, and its edge is scattered, so that no round line stays
    s=a[Y0+best[2]:Y1+best[2],X0+best[1]:X1+best[1],:3].copy(); s*=np.clip(np.median(t[edge],0)/np.maximum(np.median(s[edge],0),1),.85,1.15)
    d=np.hypot((xx-x)/rx,(yy-y)/ry); m&=(d<.8)|((1-d)/.2>BAYER[yy%4,xx%4]); t[m]=s[m]; return best
def give(a,F,x,y,reach):
    rx,ry=reach; H,W=F.shape; Y0,Y1,X0,X1=max(y-ry,0),min(y+ry,H),max(x-rx,0),min(x+rx,W); yy,xx=np.mgrid[Y0:Y1,X0:X1]
    d=np.hypot((xx-x)/rx,(yy-y)/ry); m=np.clip(1.15-d*1.15,0,1)**1.25; q=m*6; m=np.minimum(np.floor(q+BAYER[yy%4,xx%4]*.8)/6,1)*F[Y0:Y1,X0:X1]
    t=a[Y0:Y1,X0:X1,:3]; free=np.clip(1-(t[...,0]-45)/70,.15,1); t+=(m*free)[...,None]*WARM
def move(im,rows,old,new,rings=()):
    """rows: the floor map without the loose objects and without raised stone, top first. old, new: {(x, y) in metres: name of the flame picture}"""
    # where the picture has a hole (a room with depth shows the sky there) nothing changes, and no patch comes from it
    hole=np.asarray(im.convert('RGBA'))[...,3]; a=np.asarray(im.convert('RGB')).astype(float).copy(); H,W=a.shape[:2]; F=floor(rows,(W,H))&(hole>0); at=lambda p:(round(W/2+p[0]*16),round(H/2-p[1]*16)-2); l=a.mean(2); busy=(warm_at(a)|(l>68)|(a[...,2]>100))
    yy,xx=np.mgrid[:H,:W]; line=np.zeros((H,W),bool); was=a.copy()
    for x,y,r0,r1 in rings: r=np.hypot(xx-W/2-x*16,yy-H/2+y*16)/16; line|=(r>r0)&(r<r1)&(a[...,0]>=a[...,2]*.95)
    for p,n in old.items():
        if p not in new: print('away',p,*[round(float(v),1) for v in away(a,F,*at(p),REACH[n],busy)])
    a[line]=was[line]
    for p,n in new.items():
        if p not in old: give(a,F,*at(p),REACH[n])
    out=Image.fromarray(np.clip(a,0,255).round().astype('uint8'))
    if 'A' in im.mode and hole.min()<255: out.putalpha(Image.fromarray(hole))
    return out
