"""The distance: one large sky and far broken abbeys that sink into the mist. Sky 1000x720, far 1000x420."""
from stone import *
def sky2(h,w,seed=3):
    n=.6*noise(h,w,46,seed,2.8)+.28*noise(h,w,19,seed+1,2.4)+.12*noise(h,w,8,seed+2,2.2); g=np.linspace(-.12,.24,h)[:,None]; v=np.clip((n-.5)*1.15+.36+g,.05,.999); v=np.repeat(np.repeat(v[::2,::2],2,0),2,1)[:h,:w]
    return (v*len(SKY)).astype(int)
def far(h,w,seed=11):
    """two rows: arcades with broken, stepped ends, and between them towers with spires. Each row sinks into the mist in hard steps."""
    a=np.zeros((h,w,4)); Y,X=np.mgrid[:h,:w]; n=noise(h,w,20,seed,2.8)*.65+noise(h,w,7,seed+1,2.)*.35
    for c,base,pitch,half,sd in ((SKY[2]*.90,110,34,10,1),(SKY[1]*.92,165,48,15,2)):
        q=np.random.default_rng(seed+sd*17); m=np.zeros((h,w),bool); x=-10; light=SKY[3]
        while x<w:
            if q.random()<.62:
                k=int(q.integers(2,5)); L=k*pitch; top=base+int(q.integers(-6,14)); u=X-x; ins=(u>=0)&(u<L); gap=[int(v) for v in q.integers(0,9,L//7+2)]
                prof=top+np.array(gap)[np.clip(u//7,0,L//7+1)]; e1=int(q.integers(2,5)); prof=prof+np.maximum(0,(u-(L-e1*9))//9+1)*11+np.maximum(0,((e1-1)*6-u)//6+1)*(9 if q.random()<.5 else 0)
                w_=ins&(Y>=prof); cx=x+(u//pitch)*pitch+pitch//2; sp=top+half+26; kk=half*.8; d=np.where(Y<sp,np.hypot(X-np.where(X<cx,cx+kk,cx-kk),Y-sp)-half-kk,np.abs(X-cx)-half)
                m|=w_&~((d<0)&(Y<sp+half*5)); x+=L+int(q.integers(8,40))
            else:
                tw=int(pitch*.5); cx=x+tw; top=base-int(q.integers(6,34)); sp=int(tw*2.1); d=np.abs(X-cx)
                m|=(d<tw/2)&(Y>=top); m|=(d<(Y-(top-sp))*.24)&(Y>=top-sp)&(Y<top+1); m|=(np.abs(d-tw/2)<1.6)&(Y>=top-9)&(Y<top+1)   # body, spire, two pinnacles
                m|=(d<tw*.5+5)&(Y>=top+46)&(Y<top+46+200); m&=~((d<2.2)&(Y>top+8)&(Y<top+24)); x+=tw*2+int(q.integers(4,26))
        foot=base+96+(n-.5)*120; m&=Y<foot+26; put(a,m,c)
        for s,f in((6,.66),(15,.36)): e=(Y>=foot+s)&m; put(a,e,c*f+light*(1-f))
    return a
if __name__=='__main__':
    s=SKY[sky2(720,1120)]; f=far(420,1120); Y=np.mgrid[:720,:1120][0]; z=(Y-600)/80+(noise(720,1120,26,78,2.2)-.5)*.5; z=np.repeat(np.repeat(z[::2,::2],2,0),2,1); dark=np.array([20,15,36.])
    for v,k in((.1,.78),(.35,.5),(.6,.25),(.85,0)): s[z>v]=dark*(1-k)+SKY[0]*k
    Image.fromarray(s.astype('uint8')).save('sky.png'); Image.fromarray(f.astype('uint8')).save('far.png'); q=s.copy(); m=f[...,3]>0; q[200:620][m]=f[...,:3][m]; Image.fromarray(q.astype('uint8')).save('farsky.png')
