import sys; sys.path.insert(0,'env'); sys.path.insert(0,'.')
from tr3 import *; from ground import recolour
import os
from PIL import ImageDraw
S=1672/1500; K='fm/Art/WardStyleA/references/Abbey_Kit.png'; A='g/Assets/Games/FourMages/Art/Floors/NorthWalk/'; O='env/orig/'; os.makedirs(O,exist_ok=True)
SRC=dict(column=(1146,322,1228,518),angel=(562,318,690,518),pew=(42,383,256,508),pew_broken=(310,383,519,512),candles=(732,396,842,508))
def orig(n):
    if not os.path.exists(O+n+'.png'): Image.open(A+n+'.png').convert('RGBA').save(O+n+'.png')
    return Image.open(O+n+'.png')
def fromkit(n,cols=22,h=None,w=None):
    o=orig(n); b=o.getbbox(); W,H=b[2]-b[0]-2,b[3]-b[1]-2; a=cut(K,[int(v*S) for v in SRC[n]],tol=22); H=h or H; i=edge(small(a,H,pal_of(a,cols),w=w,fill=.45)); c=Image.new('RGBA',o.size); c.alpha_composite(i,(max(0,(b[0]+b[2]-i.width)//2),max(0,b[3]-i.height))); return c,i.size,(W,H)
if __name__=='__main__':
    names=[f[:-4] for f in sorted(os.listdir(A)) if f.endswith('.png') and f!='Ground.png']; r=Image.new('RGB',(1640,700),(50,42,66)); x=y=6; h=0; D={}
    for n in names:
        D[n]=Image.fromarray(recolour(np.array(orig(n)),.85)) 
    for n in ('column','angel'):
        D[n],a,b=fromkit(n); print(n,a,b,orig(n).size)
    c=np.array(D['column']); p=orig('pillar'); W,H=p.size; b=p.getbbox(); ys,xs=np.where(c[...,3]>0); c=c[ys.min():ys.max()+1,xs.min():xs.max()+1]; h=min(b[3]-b[1],54); low=c[-h:].copy(); w=low.shape[1]
    cutline=np.interp(np.arange(w),[0,5,9,13,17,20,24,28,w],[24,19,21,13,14,7,9,1,4]).round().astype(int)+np.tile([0,1],w)[:w]
    for x in range(w):
        y=cutline[x]; q=low[y:,x]; low[:y,x]=0
        if low[y,x,3] and low[y,x,:3].sum()>90: low[y:y+2,x,:3]=[(150,116,154),(120,92,130)]
    im=edge(Image.fromarray(low)); R=Image.new('RGBA',(W,H)); R.alpha_composite(im,((b[0]+b[2]-im.width)//2,b[3]-im.height)); dr=ImageDraw.Draw(R)
    for x,y,s in((b[0]+1,b[3]-6,5),(b[2]-7,b[3]-5,4),(b[2]-13,b[3]-4,3)): dr.rectangle([x-1,y-1,x+s+1,y+s],fill=INK); dr.rectangle([x,y,x+s,y+s-1],fill=(82,62,98)); dr.line([x,y,x+s,y],fill=(132,100,140))
    D['pillar']=R
    for n,k in(('pillar',.80),('angel',.88),('column',.90)):
        q=np.array(D[n]).astype(float); l=q[...,:3]@L; f=np.where(l>60,1-(1-k)*np.clip((l-60)/60,0,1.4),1); q[...,:3]*=f[...,None]; D[n]=Image.fromarray(recolour(q.round().astype('uint8'),.6))
    for n in names:
        i=D[n]; i=i.resize((i.width*3,i.height*3),0)
        if x+i.width>1630: x=6; y+=h+8; h=0
        if i.height>260: continue
        r.paste(i,(x,y),i); x+=i.width+10; h=max(h,i.height)
    r.save('v/kit.png')
    for n,i in D.items(): i.save('env/props/'+n+'.png')
