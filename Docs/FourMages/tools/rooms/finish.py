"""Last touch on the props, after redraw5.py: keeps only what won, one lit side and one cool dark side, in three hard steps."""
import sys; sys.path[:0]=['env','.']
import numpy as np
from PIL import Image
from redraw import comps
L=np.array([.299,.587,.114]); R1,P='env/props_r1/','env/props/'; op=lambda p:np.array(Image.open(p).convert('RGBA'))
def side(a,part=(.56,.80),k=(.80,.60),left=1.10,rows=None):
    f=a[...,3]>0; ys,xs=np.where(f); y0=ys.max()-(rows or 999); o=a.astype(float)
    for y in range(max(ys.min(),y0),ys.max()+1):
        r=np.where(f[y])[0]
        if len(r)<5: continue
        x0,x1=r[0],r[-1]; u=(r-x0)/(x1-x0); c=o[y,r,:3]; l=c@L; dark=l<26
        m=np.where(u>part[1]+(y%2)*.02,k[1],np.where(u>part[0]+(y%2)*.03,k[0],np.where(u<.16,left,1.)))[:,None]
        m=np.where(dark[:,None],1,m); n=c*m+np.array((6,6,20))*(1-np.minimum(m,1)); o[y,r,:3]=np.where(dark[:,None],c,n)
    a[...,:3]=np.clip(o[...,:3],0,255).round(); return a
def lone(a):
    """no loose pixels sticking out of the outline"""
    f=a[...,3]>0; n=sum(np.roll(np.roll(f,i,0),j,1).astype(int) for i,j in((0,1),(0,-1),(1,0),(-1,0))); a[f&(n<2)]=0; return a
if __name__=='__main__':
    sv=lambda n,a:Image.fromarray(a).save(P+n+'.png')
    for n in('scroll_crate','candles'): sv(n,side(lone(op('env/props_r2/'+n+'.png')),rows=9 if n=='candles' else None))
    sv('sarcophagus',side(op('env/props_r2/sarcophagus.png'),(.70,.86),(.84,.66),1.06)); sv('barrel',side(op(R1+'barrel.png')))
    a=op('env/props_r2/brazier.png'); f=a[...,:3].astype(float); l=f@L; ys=np.where(a[...,3]>0)[0]; hot=(l>120)&(np.arange(a.shape[0])[:,None]<ys.min()+10)&(np.abs(np.arange(a.shape[1])[None,:]-a.shape[1]/2)<9)
    K=np.array([(168,58,22),(226,104,26),(255,160,48),(255,214,120)],float); q=np.clip(((l-120)/32).astype(int),0,3); a[hot,:3]=K[q[hot]]; sv('brazier',side(a,rows=24))
    a=op('env/props_r2/urns.png'); ys,xs=np.where(a[...,3]>0); print('urns box',xs.min(),ys.min(),xs.max(),ys.max()); b=a.copy()
    small=[(y,x) for y,x in zip(ys,xs) if y>ys.max()-4 and x>xs.min()+15]      # the small urn stands straight on a foot again
    cx=int(np.mean([x for y,x in zip(ys,xs) if x>xs.min()+16 and ys.max()-12<y<ys.max()-7])) 
    for y,x in small: b[y,x]=0
    for d,(w,c) in enumerate(((2,(84,62,76)),(3,(156,108,76)),(3,(104,70,68)))):
        y=ys.max()-3+d; b[y,cx-w:cx+w+1]=(*c,255); b[y,[cx-w-1,cx+w+1]]=(14,8,24,255)
    b[ys.max(),cx-4:cx+5]=(14,8,24,255); sv('urns',side(b,(.9,.97),(.8,.66)))
    # broken pillar: the jagged shaft of round one on the rubble of round two
    o,w=op(R1+'pillar.png'),op('env/props_r2/pillar.png'); c=np.zeros(w.shape,'uint8'); yo=np.where(o[...,3]>0)[0].max(); yw=np.where(w[...,3]>0)[0].max(); xo=int(np.where(o[yo-9,:,3]>0)[0].mean()); xw=int(np.where(w[yw-9,:,3]>0)[0].mean())
    for y in range(o.shape[0]):
        Y=y-yo+yw
        if not 0<=Y<c.shape[0]: continue
        for x in range(o.shape[1]):
            X=x-xo+xw
            if o[y,x,3] and 0<=X<c.shape[1] and (abs(x-xo)<17 or y<yo-8): c[Y,X]=o[y,x]
    rub=(w[...,3]>0)&(np.arange(w.shape[0])[:,None]>yw-9)&(np.abs(np.arange(w.shape[1])-xw)>12)[None,:]; c[rub]=w[rub]; sv('pillar',side(c,(.58,.78),(.80,.62),1.08))
    a=op('env/props_r2/weight_raised.png'); f=a[...,:3].astype(float); l=f@L; n=a.shape[0]-46; m=(a[...,3]>0)&(l>24); f[m]=f[m]*(1.34,1.27,1.16)+(9,6,5); f[:n]=np.minimum(f[:n],(126,120,146)); a[...,:3]=np.clip(f,0,214).round(); t=a[n:].copy(); a[n:]=side(t,(.62,.84),(.84,.68),1.15); sv('weight_raised',a)
    for n in('crate','gear'): sv(n,side(op(R1+n+'.png'),(.62,.84),(.84,.66),1.08))
