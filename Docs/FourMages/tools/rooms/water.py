"""Water of the rooms. Draws the maps that Water.shader reads (one per piece of water) and previews the shader in the same sums.
Map: R 255 = falls, 0 = stands; G = how much foam; B = how much light falls on it (128 = plain); alpha = shape."""
import numpy as np, sys
from PIL import Image
DEEP,BODY,MID,LIGHT,FOAM,GLINT=[np.array(c) for c in((15,18,50),(24,30,80),(38,54,124),(60,97,178),(120,164,224),(200,224,246))]
RAMP=np.array([DEEP,BODY,MID,LIGHT,FOAM,GLINT])
def h(x,y):
    a=np.sin(x*127.1+y*311.7)*43758.5453; return a-np.floor(a)
def noise(x,y):
    ix,iy=np.floor(x),np.floor(y); fx,fy=x-ix,y-iy; fx,fy=fx*fx*(3-2*fx),fy*fy*(3-2*fy)
    return (h(ix,iy)*(1-fx)+h(ix+1,iy)*fx)*(1-fy)+(h(ix,iy+1)*(1-fx)+h(ix+1,iy+1)*fx)*fy
def shade(m,ox,oy,t,fps=10):
    """ox, oy: pixel in the room of the lower left corner; rows of m from the top"""
    t=np.floor(t*fps)/fps; H,W=m.shape[:2]; X,Y=np.meshgrid(np.arange(W)+ox,oy+H-1-np.arange(H)); X=X.astype(float); Y=Y.astype(float); R,G,B=[m[...,i]/255. for i in range(3)]
    a=noise(X/32+t*.30,Y/4.2-t*.16); b=noise(X/20-t*.26+40,Y/3.1+t*.20); lift=(B-.5)*2
    v=(a+b)/2+lift*.3; line=abs(a-b); w=noise(X/30-t*.1,Y/16+5)
    p=np.where(v>.50,1.,0.); p=np.where((line<.07)&(v>.46)&(w>.38),2.,p); p=np.where((line<.035)&(v>.58)&(w>.5),3.,p); p=np.where((line<.02)&(v>.70)&(w>.62),4.,p)
    k=np.floor(X/2); s=26+14*h(k,7.); f=noise(X/1.7+3,(Y+t*s)/11); g=noise(X/5.5+9,(Y+t*24)/40); u=f*.55+g*.45+lift*.35
    q=np.select([u>.74,u>.56,u>.42,u>.27],[4.,3.,2.,2.],1.)
    L=np.where(R>.5,q,p); boil=noise(X/3.2+t*1.1*(1-R),(Y+t*s*.5*R)/2.6-t*1.9*(1-R)); L=np.where(G+boil*.7>1.0,4.,L); L=np.where(G+boil*.7>1.28,5.,L); L=np.where((G+boil*.7>.86)&(L<3),3.,L)
    o=np.zeros((H,W,4),'uint8'); o[...,:3]=RAMP[L.astype(int)]; o[...,3]=np.where(m[...,3]>127,255,0); return Image.fromarray(o)
def new(w,hh): return np.zeros((hh,w,4),'uint8')
def pool(w,hh,falls=()):
    """falls: (from, to) of the columns in which water comes down at the top"""
    m=new(w,hh); Y,X=np.mgrid[:hh,:w]; m[...,3]=255; d=np.minimum(np.minimum(X,w-1-X),hh-1-Y); b=128.-46*np.exp(-Y/3.)-30*(d<1); g=np.zeros((hh,w)); g[0]=.18
    for x0,x1,r in falls:
        dx=np.maximum(np.maximum(x0-X,X-x1),0); k=np.hypot(dx*.75,Y); g=np.maximum(g,1.05*np.exp(-(k/r)**1.5)); g=np.maximum(g,.42*np.exp(-((k-r*1.9)/1.3)**2))
    m[...,1]=np.clip(g,0,1)*255; m[...,2]=np.clip(b,0,255); return m
def fall(w,hh,foot=7):
    m=new(w,hh); Y,X=np.mgrid[:hh,:w]; m[...,3]=255; m[...,0]=255; e=np.minimum(X,w-1-X); b=128-50*np.exp(-e/2.)-52*np.exp(-Y/5.)+20*np.cos(X/w*np.pi*6)*(w>12); g=.80*np.exp(-((hh-1-Y)/foot)**1.2); m[...,1]=np.clip(g,0,1)*255; m[...,2]=np.clip(b,0,255); return m
