"""bring a piece of our own reference down to game size: per cell the most common tone, snapped to a given palette, closed outline"""
from PIL import Image
import numpy as np
L=np.array([.3,.59,.11]); INK=(18,10,26)
def cut(f,box,bg=None,tol=26):
    a=np.array(Image.open(f).convert('RGBA').crop(box)).astype(int)
    if a[...,3].min()==255:
        b=np.array(bg if bg is not None else a[2,2,:3]); d=abs(a[...,:3]-b).max(-1); near=d<tol
        m=np.zeros_like(near); m[0]=near[0]; m[-1]=near[-1]; m[:,0]|=near[:,0]; m[:,-1]|=near[:,-1]
        while True:
            n=m.copy(); n[1:]|=m[:-1]; n[:-1]|=m[1:]; n[:,1:]|=m[:,:-1]; n[:,:-1]|=m[:,1:]; n&=near
            if (n==m).all(): break
            m=n
        a[m,3]=0
    a[a[...,3]<128]=0; y,x=np.where(a[...,3]>0); return a[y.min():y.max()+1,x.min():x.max()+1]
def small(a,h,pal,w=None,dark=.5,fill=.5):
    """pal: list of colours; INK is used when most of a cell is dark"""
    H,W=a.shape[:2]; w=w or round(W*h/H); P=np.array(pal); o=np.zeros((h,w,4),'uint8'); fy,fx=H/h,W/w
    for y in range(h):
        for x in range(w):
            q=a[int(y*fy):max(int(y*fy)+1,int((y+1)*fy)),int(x*fx):max(int(x*fx)+1,int((x+1)*fx))].reshape(-1,4); s=q[q[:,3]>0][:,:3]
            if len(s)<len(q)*fill: continue
            l=s@L
            if (l<34).mean()>dark: o[y,x]=(*INK,255); continue
            s=s[l>=34] if (l>=34).any() else s; d=((s[:,None]-P[None])**2@np.array([.3,.59,.11])).argmin(1); k=np.bincount(d,minlength=len(P)).argmax(); o[y,x]=(*P[k],255)
    return Image.fromarray(o)
def pal_of(a,n):
    s=a[a[...,3]>0][:,:3]; s=s[(s@L)>=34]; i=Image.fromarray(s.astype('uint8')[None]).quantize(n,method=Image.MEDIANCUT,kmeans=3); p=np.array(i.getpalette()[:3*n]).reshape(-1,3); return [tuple(int(v) for v in c) for c in p]
def edge(im):
    a=np.pad(np.array(im),((1,1),(1,1),(0,0))); c=(a[...,3]>0)&(a[...,:3].sum(2)>70); p=np.pad(c,1); n=p[:-2,1:-1]|p[2:,1:-1]|p[1:-1,:-2]|p[1:-1,2:]; z=n&~c; a[z]=(*INK,255); a[(a[...,3]>0)&~c&~n]=0; i=Image.fromarray(a); return i.crop(i.getbbox())
