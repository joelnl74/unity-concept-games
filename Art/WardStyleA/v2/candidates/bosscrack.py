"""python bosscrack.py <in folder> <out folder>: two variants of the crack in the boss's bell, from the finished sheets.
boss_a: a dull ember line that stays on the bell.  boss_b: a dark slit, no glow.  Only pixels at the crack change."""
import os,sys
import numpy as np
from PIL import Image
INK=(18,10,26); IN,OUT=sys.argv[1:3]
def grow(m,n=1):
    for _ in range(n):
        p=np.pad(m,1); m=p[1:-1,1:-1]|p[:-2,1:-1]|p[2:,1:-1]|p[1:-1,:-2]|p[1:-1,2:]|p[:-2,:-2]|p[2:,2:]|p[:-2,2:]|p[2:,:-2]
    return m
def crack(c,ember):
    a=c.copy(); r,g,b,al=[c[...,i].astype(int) for i in range(4)]; lum=(r*.3+g*.59+b*.11)
    hot=(al>0)&(r>195)&(g<150)&(b<70)
    if hot.sum()<6: return c,0
    fire=hot|(grow(hot,3)&(al>0)&(r>225)&(g>140)&(b<100)); ys,xs=np.where(fire); inside=np.zeros_like(fire)
    for y in range(ys.min(),ys.max()+1):
        q=xs[ys==y]
        if not len(q): continue
        side=[lum[y,x] for x in list(range(q.min()-8,q.min()-3))+list(range(q.max()+4,q.max()+9)) if 0<=x<c.shape[1] and al[y,x]]
        if side and np.median(side)<52: inside[y]=fire[y]                      # below the rim: the dark mouth of the bell
    top=np.where(inside.any(1))[0]; 
    if len(top): inside|=fire&(np.arange(c.shape[0])[:,None]>=top.min())
    rest=grow(inside,3)&(al>0)&~fire&(((r>g*1.5)&(r>45))|(lum>105)); rest[:(np.where(inside.any(1))[0].min() if inside.any() else 999)+1]=0; inside|=rest
    a[inside,:3]=INK; on=fire&~inside; halo=grow(fire,4)&~fire&~inside&(al>0)&(lum>150)&(r-b>70)
    a[halo,:3]=np.where((lum[halo]>190)[:,None],(214,142,92),(178,111,79))    # the metal round it is bronze again
    lum=np.where(fire,0,lum); Y=sorted(set(np.where(on)[0])); H=max(len(Y),1); px=None
    for i,y in enumerate(Y):
        X=np.where(on[y])[0]; h=[x for x in X if hot[y,x]] or list(X); x=int(round(np.mean(h)))
        if px is not None: x=min(max(x,px-1),px+1)
        px=x; a[y,X,:3]=(155,97,76) if max(lum[y,X.max()+2:X.max()+5])>60 else INK; wide=i>H*.45
        L=[x,x+1] if wide else [x]
        for u in L: a[y,u,:3]=INK if not ember else (214,106,52) if u==x and i>H*.3 else (146,64,44)
        if ember and al[y,x-1]: a[y,x-1,:3]=(51,27,39)
        if al[y,L[-1]+1] and max(lum[y,L[-1]+1:L[-1]+4])>75 and min(lum[y,L[-1]+3:L[-1]+6])>45: a[y,L[-1]+1,:3]=(220,145,90) if i%4 else (178,111,79)
    a[...,3]=c[...,3]; return a,int((a!=c).any(-1).sum())
for n,e in(('boss_a',True),('boss_b',False)):
    os.makedirs(f'{OUT}/{n}',exist_ok=True)
    for f in('Boss.png','BossFall.png'):
        s=np.array(Image.open(f'{IN}/{f}').convert('RGBA')); N=[]
        for y in range(0,s.shape[0],160):
            for x in range(0,s.shape[1],160): s[y:y+160,x:x+160],k=crack(s[y:y+160,x:x+160],e); N.append(k)
        Image.fromarray(s).save(f'{OUT}/{n}/{f}',optimize=True); print(n,f,'most pixels changed in a frame',max(N))
