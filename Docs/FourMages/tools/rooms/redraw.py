"""Takes the redrawn props off their boards: hard edges, few colours, no loose pixels, standing where the old one stood."""
import sys; sys.path[:0]=['env','.']
import json,numpy as np
from PIL import Image
from tr3 import edge
from ground import wood
P=json.load(open('env/boards/pos.json'))
def comps(m):
    lab=np.zeros(m.shape,int); k=0
    for y,x in zip(*np.where(m)):
        if lab[y,x]: continue
        k+=1; st=[(y,x)]; lab[y,x]=k
        while st:
            b,c=st.pop()
            for i in(-1,0,1):
                for j in(-1,0,1):
                    u,v=b+i,c+j
                    if 0<=u<m.shape[0] and 0<=v<m.shape[1] and m[u,v] and not lab[u,v]: lab[u,v]=k; st.append((u,v))
    return lab,k
def clean(i,cols=26):
    a=np.array(i.convert('RGBA')); a[...,3]=np.where(a[...,3]>140,255,0); lab,k=comps(a[...,3]>0); n=np.bincount(lab.ravel(),minlength=k+1)
    for q in range(1,k+1):
        if n[q]<max(12,n[1:].max()*.2): a[lab==q]=0
    f=a[...,3]>0; s=Image.fromarray(a[f][None,:,:3]).quantize(cols,method=Image.MEDIANCUT,kmeans=3,dither=0).convert('RGB'); a[f,:3]=np.array(s)[0]; a[~f]=0; return edge(Image.fromarray(a))
def stand(n,i):
    o=Image.open(f'env/orig/{n}.png').convert('RGBA'); b=o.getbbox(); W=max(o.width,(i.width+5)//4*4); H=max(o.height,i.height+o.height-b[3]); c=Image.new('RGBA',(W,H)); cx=(b[0]+b[2])/2+(W-o.width)/2; x=min(max(0,round(cx-i.width/2)),W-i.width); c.alpha_composite(i,(x,H-(o.height-b[3])-i.height)); c=c if n in('brazier','candles') else Image.fromarray(wood(np.array(c))); c.save(f'env/props/{n}.png'); print(n,o.size,c.size,i.size,(b[2]-b[0],b[3]-b[1]))
if __name__=='__main__':
    for bd in('b1','b2'):
        s=Image.open(f'env/boards/new_{bd}.png').convert('RGBA')
        for n,(x,y,w,h) in P[bd].items():
            if n in('column','angel','brute','coffin'): continue
            e=1 if n=='brazier' else 6; stand(n,clean(s.crop((max(0,x-e),max(0,y-8),x+w+7,y+h+3))))
    s=Image.open('env/boards/new_b4.png').convert('RGBA'); stand('coffin',clean(s.crop((110,80,192,128))))
    w=clean(s.crop((112,0,176,78))); o=Image.open('env/orig/weight_raised.png').convert('RGBA'); c=Image.new('RGBA',(max(32,(w.width+5)//4*4),o.height)); y=134-w.height; x=(c.width-w.width)//2
    a=np.array(w); ch=a[2:12]; X=x
    for t in range(y+2-10,-10,-10): c.alpha_composite(Image.fromarray(ch),(X,t)) if t>=0 else c.alpha_composite(Image.fromarray(ch[-t:]),(X,0))
    c.alpha_composite(w,(x,y)); q=np.array(c); 
    for r in range(24): q[r,:,3]=np.where(((np.arange(q.shape[1])+r)%4)<r//6,q[r,:,3],0)
    Image.fromarray(q).save('env/props/weight_raised.png'); print('weight',w.size,c.size)
    T=["..oooo........",".oaaaao...oo..","oabbaaao.oabo.","oakbkabooabo..",".oababo.obo...","..oaao.oabo...","...oo.oabao...","......ooo....."]; C=dict(o=(14,8,24),a=(176,150,140),b=(132,104,112),k=(14,8,24)); z=np.zeros((8,14,4),'uint8')
    for y,r in enumerate(T):
        for x,c in enumerate(r):
            if c!='.': z[y,x]=(*C[c],255)
    Image.fromarray(z).save('env/props/bones.png')
