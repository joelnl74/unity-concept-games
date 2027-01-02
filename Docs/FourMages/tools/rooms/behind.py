"""The wall layer behind the rooms, made calmer: python env/behind.py <folder in> <folder out> <quiet|deep>"""
import numpy as np, sys, os
from PIL import Image, ImageFilter, ImageDraw
from ground import floor_of, POOL, L
def label(m):
    """connected pieces, 4 neighbours, without scipy"""
    H,W=m.shape; lab=np.zeros((H,W),int); n=0
    for y0,x0 in zip(*np.where(m)):
        if lab[y0,x0]: continue
        n+=1; lab[y0,x0]=n; st=[(y0,x0)]
        while st:
            y,x=st.pop()
            for v,u in((y-1,x),(y+1,x),(y,x-1),(y,x+1)):
                if 0<=v<H and 0<=u<W and m[v,u] and not lab[v,u]: lab[v,u]=n; st.append((v,u))
    return lab,n
KEEP=dict(  # set pieces, never part of the layer behind: left, top of the gable, right, bottom, height of the gable
 NorthWalk=[(712,98,868,226,24),(1262,162,1408,310,20),(242,354,414,480,18),(884,558,1024,690,20),(884,814,1022,880,0),(496,214,556,350,0)],
 Ossuary=[(530,162,668,290,24),(1006,142,1118,258,18),(798,612,944,738,20),(1156,626,1254,690,0),(1364,580,1442,690,16),(180,170,416,324,26),(1390,282,1446,420,0),(186,594,240,644,0)],
 DrownedWorks=[(1230,572,1394,640,0),(174,896,254,976,0),(804,82,942,212,20),(724,420,848,592,16),(1440,156,1516,262,0),(1054,120,1124,214,0),(1592,168,1694,262,0)])
def behind(a,n):
    """True on the layer behind: everything dark that the light rim of the walls cuts off from every floor"""
    l=a[...,:3].astype(float)@L; f=a[...,:3].astype(int); rim=(l>58)&(f[...,2]>=f[...,1])&(f[...,2]-f[...,0]<30)
    r=np.array(Image.fromarray((rim*255).astype('uint8')).filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.MinFilter(3)))>0
    warm=(f[...,1]>f[...,2]+4)&(l>20); w=np.array(Image.fromarray((warm*255).astype('uint8')).filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(3)))>0; r=r|w      # ivy, bells, pipes, wood
    d=Image.fromarray((r*255).astype('uint8')); D=ImageDraw.Draw(d)
    for x0,y0,x1,y1,g in KEEP[n]: D.polygon([(x0,y0+g),((x0+x1)//2,y0),(x1,y0+g),(x1,y1),(x0,y1)] if g else [(x0,y0),(x1,y0),(x1,y1),(x0,y1)],fill=255)
    r=np.array(d)>0
    lab,k=label(~r); fl=floor_of(n)>.5; size=np.bincount(lab.ravel(),minlength=k+1); on=np.bincount(lab[fl].ravel(),minlength=k+1); ok=(size>900)&(on<size*.01); ok[0]=False
    m=ok[lab]
    for x0,y0,x1,y1,s in POOL[n]: m[y0-6:y1+6,x0-6:x1+6]=False
    # single light pixels of the layer itself (edges of its arches) belong to it, the rim does not
    g=np.array(Image.fromarray((m*255).astype('uint8')).filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5)))>0
    return g,lab,size,on
NIGHT=np.array((19.,16,31))
def calm(a,n,how):
    """quiet: windows out, half the contrast. deep: besides that the arches sink into the dark with their distance to the wall"""
    m=behind(a,n)[0]; f=a[...,:3].astype(float); o=f.copy(); l=f@L
    blue=m&(f[...,2]-f[...,0]>26); g=np.stack([l*.86+2,l*.78,l*1.25+4],-1); f[blue]=g[blue]*.5+NIGHT*.5
    # the dense upright bars: what stays the same over 15 px upwards and changes sideways is taken back, the arches stay
    def mean(z,r,ax):
        c=np.cumsum(np.pad(z,[(r+1,r) if k==ax else (0,0) for k in range(z.ndim)],'edge'),ax); k=2*r+1
        return ((c[k:]-c[:-k]) if ax==0 else (c[:,k:]-c[:,:-k]))/k
    bars=mean(f-mean(f,5,1),7,0); inner=np.array(Image.fromarray((m*255).astype('uint8')).filter(ImageFilter.MinFilter(13)))>0; f[inner]-=.65*bars[inner]
    d=np.zeros(m.shape); q=Image.fromarray((m*255).astype('uint8'))
    for k in range(1,15): q=q.filter(ImageFilter.MinFilter(9)); d+=np.array(q)>0         # steps of 4 px away from the wall
    d=d*4; near=np.clip(1-(d-14)/16,0,1)                                                  # the dark stones right at the wall stay
    s=(.5+.5*near) if how=='quiet' else np.clip(1-(d-10)/46,.22,1)
    lo=np.minimum(NIGHT,f+2); o[m]=(lo+(f-lo)*s[...,None])[m]; r=a.copy(); r[...,:3]=np.clip(o,0,255).round(); return r
if __name__=='__main__':
    os.makedirs(sys.argv[2],exist_ok=True)
    for n in('NorthWalk','Ossuary','DrownedWorks'):
        i=Image.open(f'{sys.argv[1]}/{n}.png'); a=np.array(i); m,lab,size,on=behind(a,n); print(n,m.mean().round(3)); Image.fromarray(calm(a,n,sys.argv[3])).save(f'{sys.argv[2]}/{n}.png')
        o=a[...,:3].copy(); o[m]=(o[m]*.4+np.array((200,40,40))*.6).astype('uint8'); Image.fromarray(o).resize((o.shape[1]//2,o.shape[0]//2),1).save(f'v/mask_{n}.png')
