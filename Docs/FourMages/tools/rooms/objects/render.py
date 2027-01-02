# Draws a dungeon floor from the scene file: ground, water, things, flames, and light from every fire. No Unity needed.
import re,math,os
from pathlib import Path
import numpy as np
from PIL import Image
ROOT=Path(__file__).resolve().parents[5]
R=str(ROOT/'Assets/Games/FourMages/Art/Floors')+'/'
PPM=16
ROOMS={'The North Walk':'NorthWalk','The Ossuary':'Ossuary','The Drowned Works':'DrownedWorks'}
cache={}
piv={}
def img(name):
    if name not in cache:
        for r,_,fs in os.walk(R):
            if name in fs:
                cache[name]=Image.open(os.path.join(r,name)).convert('RGBA'); t=open(os.path.join(r,name)+'.meta').read()
                al=int(re.search(r'^  alignment: (\d)',t,re.M)[1]); cu=re.search(r'spritePivot: \{x: ([\d.]+), y: ([\d.]+)',t)
                piv[name]={0:(.5,.5),2:(.5,1),6:(0,0),7:(.5,0)}.get(al,(float(cu[1]),float(cu[2]))); break
        else: cache[name]=None
    return cache[name]
def parse(tree='tree.txt'):
    fl={}; cur=None; thing=None; sect=None
    for l in open(tree,encoding='utf8'):
        ind=(len(l)-len(l.lstrip()))//2; s=l.strip()
        m=re.match(r'(.*) \((-?[\d.]+),(-?[\d.]+)\) s([-\d.e]+),([-\d.e]+)( OFF)? ?(.*)',s)
        if ind==1 and m and m[1] in ROOMS: cur=fl.setdefault(ROOMS[m[1]],[]); continue
        if ind<=1: cur=None
        if cur is None or not m: continue
        n,x,y,sx,sy,off,rest=m[1],float(m[2]),float(m[3]),float(m[4]),float(m[5]),m[6],m[7]
        if ind==2: sect=n
        if ind==3: thing=n
        cur.append(dict(ind=ind,sect=sect,thing=thing if ind>=3 else n,name=n,x=x,y=y,sx=sx,sy=sy,off=bool(off),rest=rest))
    return fl
def frame0(name,im):
    n={'fire_brazier.png':12,'fire_candelabra.png':8,'fire_candles.png':8,'fire_waypost.png':8,'fire_sconce.png':10,'banner.png':8}.get(name)
    return im.crop((0,0,im.width//n,im.height)) if n else im
LIGHT={'fire_brazier.png':(7.5,1.0),'fire_candelabra.png':(5,.7),'fire_candles.png':(4,.55),'fire_waypost.png':(7,.9),'fire_sconce.png':(6.5,.9)}
def water(im):
    a=np.asarray(im).astype(float); r=a[...,0]/255; g=a[...,1]/255; H,W=r.shape
    yy,xx=np.mgrid[0:H,0:W]
    w1=np.sin(xx*.35+np.sin(yy*1.9)*2.2+yy*.9)+np.sin(xx*.13-yy*1.7); w2=np.sin(xx*2.3+np.sin(xx*.7)*3)+np.sin(yy*.5+xx*1.1)
    c=np.array([[15,18,50],[24,30,80],[38,54,124],[60,97,178],[120,164,224]],float)
    k=np.where(r>.5,np.clip(1.9+w2*.8,1,4),np.clip(.9+w1*.75,0,3)).round().astype(int); k=np.where(g>.45,4,k)
    o=np.zeros_like(a); o[...,:3]=c[k]*.8; o[...,3]=a[...,3]; return Image.fromarray(o.astype('uint8'))
AMB=[1.42,1.24,1.5]
_full={}
def draw(objs,key,box=None,old=None):
    k=(id(objs),key,old is not None)
    if k not in _full: _full[k]=draw_all(objs,key,old=old)
    im=_full[k]; cx,cy=im.width/2,im.height/2
    return im if box is None else im.crop(tuple(int(round(v)) for v in(cx+box[0]*16,cy-box[3]*16,cx+box[2]*16,cy-box[1]*16)))
def draw_all(objs,key,box=None,light=True,tags=False,only=None,old=None):
    G=img_floor(key) if old is None else reglow(img_floor(key),old,objs,key); W,H=G.size; cx,cy=W/2,H/2
    flat=Image.new('RGBA',(W,H)); flat.paste(G,(0,0)); glow=Image.new('RGBA',(W,H)); L=np.zeros((H,W,3)); fires=[]
    S=[]
    for o in objs:
        m=re.search(r'SR:(\S+) ord(-?\d+)',o['rest'])
        if not m or o['off'] or m[1]=='Ground.png' : continue
        n,od=m[1],int(m[2]); im=img(n)
        if im is None: continue
        if n=='ReflectionShape.png': continue
        fire=n in LIGHT; im=frame0(n,im)
        if n.startswith('Shadow'):
            w,h=max(1,round(im.width*o['sx'])),im.height; im=im.resize((w,h),Image.NEAREST); a=np.asarray(im).copy(); a[...,:3]=8; a[...,3]=(a[...,3]*.55).astype('uint8'); im=Image.fromarray(a)
        elif 'wheel_turn' not in n and os.path.exists(R+'Water/'+n): im=water(im)
        X=cx+o['x']*16; Y=cy-o['y']*16
        vx,vy=piv[n]; px=round(X-im.width*vx); py=round(Y-im.height*(1-vy))
        z=(0,od,0) if od<-5 else (1,-o['y'] if o['sect']=='Things' else 999,od)
        S.append((z,im,px,py,fire,n,o))
    for z,im,px,py,fire,n,o in sorted(S,key=lambda s:s[0]):
        if fire:
            glow.alpha_composite(im,(px,py)) if px>=0 and py>=0 else None
            fires.append((px+im.width/2,py+im.height*.6,*LIGHT[n]))
        elif px>=0 and py>=0 and px+im.width<=W and py+im.height<=H: flat.alpha_composite(im,(px,py))
    a=np.asarray(flat.convert('RGB')).astype(float)
    if light:
        yy,xx=np.mgrid[0:H,0:W]; L[:]=np.array(AMB)
        for fx,fy,r,k in fires:
            r*=16; x0,x1,y0,y1=[int(max(0,v)) for v in(fx-r,fx+r,fy-r,fy+r)]
            d=np.hypot(xx[y0:y1,x0:x1]-fx,(yy[y0:y1,x0:x1]-fy)*1.25)/r; f=np.clip(1-d,0,1)**1.5*k
            L[y0:y1,x0:x1]+=f[...,None]*np.array([1.1,.72,.38])
        lum=(a.max(2)/255)[...,None]; warm=L-np.array(AMB); g=np.array(AMB)*(1-lum)+np.array([.86,.80,.92])*lum
        a=a*np.minimum(g+warm*(1-.55*lum),2.1)
    out=Image.fromarray(np.clip(a,0,255).astype('uint8')).convert('RGBA'); out.alpha_composite(glow)
    if box: out=out.crop(tuple(int(round(v)) for v in(cx+box[0]*16,cy-box[3]*16,cx+box[2]*16,cy-box[1]*16)))
    return out.convert('RGB')
def fires_of(objs): return {(o['x'],o['y']):re.search(r'SR:(\S+)',o['rest'])[1] for o in objs if o['name'].startswith('fire_') and o['sect']=='Things'}
def box(a,n):
    c=np.cumsum(np.pad(a,((n+1,n),(n+1,n)),mode='edge'),0); c=c[2*n+1:]-c[:-2*n-1]; c=np.cumsum(c,1); return (c[:,2*n+1:]-c[:,:-2*n-1])/(2*n+1)**2
def reglow(G,old,new,key):
    """The warm spot under a fire is painted into the ground: take it from where a fire left, and give it to where it went."""
    import grid; g=grid.Grid(key); w=np.array([[c!='0' for c in row] for row in g.c[::-1]]); H,W=G.size[1],G.size[0]; w=np.kron(w,np.ones((8,8),bool)); FL=np.zeros((H,W),bool); oy,ox=(H-w.shape[0])//2,(W-w.shape[1])//2; FL[oy:oy+w.shape[0],ox:ox+w.shape[1]]=w
    a=np.asarray(G).astype(float).copy(); A,B=fires_of(old),fires_of(new); R_={'fire_brazier.png':3.2,'fire_candelabra.png':2.4,'fire_candles.png':1.7,'fire_waypost.png':2.4}
    def patch(p,n):
        x,y=W/2+p[0]*16,H/2-p[1]*16; r=R_[n]*16; x0,x1,y0,y1=int(x-r),int(x+r),int(y-r*.9),int(y+r); yy,xx=np.mgrid[y0:y1,x0:x1]
        return a[y0:y1,x0:x1],np.clip(1.25-np.hypot((xx-x)/r,(yy-y-6)/(r*.75)),0,1),(xx,yy)
    for p,n in A.items():
        if p in B: continue
        q,m,_=patch(p,n); yy0=lambda t:(t[1].astype(int),t[0].astype(int)); c=q[...,:3]; lum=c.mean(2); hot=(c[...,0]>c[...,2]*.78)&FL[yy0(_)]&(m>0)
        cold=(c[...,0]<c[...,2]*.7)&(lum>8)&(lum<60); base=np.median(c[cold],0) if cold.sum()>50 else np.array([29,27,54.])
        loc=box(lum,4)+1e-3; k=np.clip(lum/loc,.55,1.25)[...,None]
        c[hot]=(base*k)[hot]
    for p,n in B.items():
        if p in A: continue
        q,m,_=patch(p,n); c=q[...,:3]; f=(np.clip(m-.3,0,1)**1.3)[...,None]*(c.mean(2)<58)[...,None]
        c+=f*c*np.array([2.3,1.35,-.35])
    return Image.fromarray(np.clip(a,0,255).astype('uint8'))
_g={}
def img_floor(k):
    if k not in _g: _g[k]=Image.open(R+k+'/Ground.png').convert('RGBA')
    return _g[k]
if __name__=='__main__':
    f=parse()
    for k in ROOMS.values(): draw(f[k],k).save('full_'+k+'.png')
