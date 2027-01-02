"""The water wheel, drawn anew for every step of its turn, lit from the top left. 8 spokes and 16 teeth: an eighth of a turn closes the loop."""
import numpy as np
from PIL import Image
INK=(18,10,26); WOOD=[(38,22,36),(66,37,46),(98,57,56),(136,83,68),(184,120,86)]; IRON=[(44,36,54),(84,68,88),(136,104,118)]; BRONZE=[(44,30,34),(84,60,46),(128,94,58),(176,134,78),(226,182,112)]
N=108; C=54; LX,LY=-.62,-.78
def frame(turn,cut=88):
    """turn 0..1 of an eighth; rows from cut on stand behind the trough"""
    o=np.zeros((N,N,4),'uint8'); th=turn*np.pi/4; lab=np.zeros((N,N),int); col=np.zeros((N,N,3))
    Y,X=np.mgrid[:N,:N]; x,y=X-C+.5,Y-C+.5; r=np.hypot(x,y); a=np.arctan2(y,x)-th; ux,uy=x/np.maximum(r,.1),y/np.maximum(r,.1)
    def put(m,light,ramp):
        k=np.clip(np.round(light*(len(ramp)-1)),0,len(ramp)-1).astype(int); R=np.array(ramp); col[m]=R[k][m]; lab[m]=1
    def line(m):
        g=m.copy(); g[1:]|=m[:-1]; g[:-1]|=m[1:]; g[:,1:]|=m[:,:-1]; g[:,:-1]|=m[:,1:]; e=g&~m; col[e]=INK; lab[e]=1
    def bar(n,r0,r1,w,ramp,base=.42,phase=0.):
        for i in range(n):
            t=th+(i+phase)*2*np.pi/n; c,s=np.cos(t),np.sin(t); u=x*c+y*s; v=-x*s+y*c; m=(u>=r0)&(u<=r1)&(abs(v)<=w/2); line(m); nx,ny=-s*v/(w/2),c*v/(w/2); put(m,np.clip(base+.46*(nx*LX+ny*LY),0,1),ramp)
    def ring(r0,r1,ramp,base=.5,seg=0):
        m=(r>=r0)&(r<=r1); line(m); q=(r-(r0+r1)/2)/((r1-r0)/2); put(m,np.clip(base+.44*q*(ux*LX+uy*LY)+.10*(ux*LX+uy*LY),0,1),ramp)
        if seg: f=((a+np.pi/seg)%(2*np.pi/seg))*r; j=m&(f<1.1); col[j]=WOOD[0]
    bar(8,6,33,5,WOOD,.45); bar(16,33,40,3.4,WOOD,.3); bar(16,42,50,4,WOOD,.55); ring(38.5,45.5,WOOD,.55,16); ring(29.5,34,WOOD,.5,8)
    for i in range(16):
        t=th+(i+.5)*np.pi/8; cx,cy=np.cos(t)*42,np.sin(t)*42; m=(abs(x-cx)<1)&(abs(y-cy)<1); col[m]=IRON[2]
    m=r<=10; line(m); put(m,np.clip(.5+.5*(x/10*LX+y/10*LY),0,1),BRONZE); m=r<=3.4; put(m,np.clip(.75+.3*(x/4*LX+y/4*LY),0,1),BRONZE)
    o[...,:3]=col; o[...,3]=np.where(lab>0,255,0)
    s=np.zeros_like(o); k=lab>0; sh=np.zeros_like(k); sh[4:,3:]=k[:-4,:-3]; e=sh&~k&(r<56); o[e]=(30,22,40,255); o[cut:]=0; return Image.fromarray(o)
def sheet(n=16):
    i=Image.new('RGBA',(N*8,N*((n+7)//8)))
    for k in range(n): i.paste(frame(k/n),(k%8*N,k//8*N))
    return i
if __name__=='__main__': sheet().save('env/out/wheel.png')
