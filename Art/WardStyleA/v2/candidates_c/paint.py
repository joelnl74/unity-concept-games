from PIL import Image
import numpy as np
INK=(18,10,26)
def ascii(im,x0,y0,rows,pal):
    for j,r in enumerate(rows):
        for i,c in enumerate(r):
            if c=='.' : continue
            x,y=x0+i,y0+j
            if 0<=x<im.width and 0<=y<im.height: im.putpixel((x,y),(0,0,0,0) if c=='_' else (*pal[c],255))
def poly(shape,P):
    Y,X=np.mgrid[:shape[0],:shape[1]]; m=np.zeros(shape,bool); n=len(P); X=X+0.0; Y=Y+0.0; c=np.zeros(shape,int)
    for i in range(n):
        x0,y0=P[i]; x1,y1=P[(i+1)%n]
        if y0==y1: continue
        k=((y0>Y)!=(y1>Y)); xi=x0+(Y-y0)*(x1-x0)/(y1-y0); c+=(k&(X<xi))
    return c%2==1
def grow(m,diag=False):
    o=m.copy(); o[1:]|=m[:-1]; o[:-1]|=m[1:]; o[:,1:]|=m[:,:-1]; o[:,:-1]|=m[:,1:]
    if diag: o[1:,1:]|=m[:-1,:-1]; o[:-1,:-1]|=m[1:,1:]; o[1:,:-1]|=m[:-1,1:]; o[:-1,1:]|=m[1:,:-1]
    return o
def shrink(m): return ~grow(~m)
def put(im,m,c):
    a=np.array(im); a[m]=(*c,255) if not isinstance(c,np.ndarray) else np.dstack([c,np.full(m.shape,255)])[m]; return Image.fromarray(a.astype('uint8'))
def shield(im,P,cross,tilt=0):
    """warm rim, two-sided violet face, thin gold cross. P from the upper left, clockwise; cross=(x,y top,length,arm)"""
    im=im.convert('RGBA'); m=poly((im.height,im.width),P); inner=shrink(m); im=put(im,grow(m)&~m,INK); Y,X=np.mgrid[:im.height,:im.width]; cx,cy,L,arm=cross; mid=cx+(Y-cy)*tilt
    rim=m&~inner; right=X>mid+1; low=Y>np.where(m.any(1))[0].mean()+4
    c=np.zeros((*m.shape,3),int); c[:]=(214,150,120); c[~right&low]=(184,122,104); c[right]=(150,104,106); c[right&low]=(118,80,92); top=m&~np.roll(m,1,0); c[top&~right]=(240,196,164); c[top&right]=(212,146,125)
    im=put(im,rim,c); f=np.zeros_like(c); f[:]=(72,60,86); f[right]=(50,44,68); up=inner&~shrink(inner)&~right; f[up&(Y<np.where(m.any(1))[0].min()+12)]=(92,76,106); im=put(im,inner,f)
    o,d=(232,164,106),(186,116,78)
    for t in range(L):
        x=int(round(cx+t*tilt)); im.putpixel((x,cy+t),(*o,255))
        if t%(L-1)==0: 
            for s in(-1,1): im.putpixel((x+s,cy+t),(*d,255))
    y=cy+L*4//10; x=int(round(cx+(y-cy)*tilt))
    for s in range(-arm,arm+1): im.putpixel((x+s,y),(*o,255))
    for s in(-arm,arm): im.putpixel((x+s,y+1),(*d,255))
    return im
def ball(im,cx,cy,r,ramp,spikes=(),light=(-.35,-.45)):
    """round iron ball with pointed spikes. ramp dark to light"""
    Y,X=np.mgrid[:im.height,:im.width]; r=r-.45; d=np.hypot(X-cx,Y-cy); m=d<=r; S={}
    for a in spikes:
        ux,uy=np.cos(np.radians(a)),-np.sin(np.radians(a)); lit=uy<.3 and ux<.8
        for q,c in((1.0,(164,132,148) if lit else (108,86,116)),(2.1,(241,211,199) if lit else (145,115,137))):
            x,y=int(round(cx+ux*(r+q))),int(round(cy+uy*(r+q)))
            if 0<=x<im.width and 0<=y<im.height: S[(x,y)]=c
    s=m.copy()
    for x,y in S: s[y,x]=1
    im=put(im,grow(s)&~s,INK)
    l=np.hypot(X-cx-light[0]*r,Y-cy-light[1]*r)/r; k=np.clip((1.7-l)/1.7*len(ramp)*.98-.35,0,len(ramp)-1).astype(int); im=put(im,m,np.array(ramp)[k])
    for (x,y),c in S.items():
        if not m[y,x]: im.putpixel((x,y),(*c,255))
    return im
def rows(im,box,f):
    """shift the rows inside box sideways by f(y)"""
    x0,y0,x1,y1=box; a=np.array(im); o=a.copy(); o[y0:y1,x0:x1]=0
    for y in range(y0,y1):
        s=int(round(f(y)))
        for x in range(x0,x1):
            if a[y,x,3] and 0<=x+s<im.width: o[y,x+s]=a[y,x]
    return Image.fromarray(o)
def over(a,b,x=0,y=0): o=a.copy(); o.alpha_composite(b,(x,y)) if x>=0 and y>=0 else o.alpha_composite(b.crop((max(0,-x),max(0,-y),b.width,b.height)),(max(0,x),max(0,y))); return o
def pad(im,l,t,r,b): o=Image.new('RGBA',(im.width+l+r,im.height+t+b)); o.paste(im,(l,t)); return o
