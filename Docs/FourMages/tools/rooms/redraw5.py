"""Third round of props: takes them off board b5 (our own column and angel on it set the style). Run after redraw.py."""
import sys; sys.path[:0]=['env','.']
import json,numpy as np
from PIL import Image
from redraw import clean,stand
P=json.load(open('env/boards/pos5.json')); s=Image.open('env/boards/new_b5.png').convert('RGBA')
def iron(a):
    """blackened iron: cool and dark, only the light edges keep a little bronze; the chain is calmer than the block"""
    f=a[...,:3].astype(float); L=np.array([.299,.587,.114]); l=f@L; R=np.array([(8,6,18),(26,24,44),(50,48,76),(84,82,112),(128,124,150),(176,166,176)],float); K=R@L; c=np.stack([np.interp(l*.86,K,R[:,i]) for i in range(3)],-1); br=(f[...,0]>f[...,2]*1.45)&(l>70); k=np.where(br,.45,1.)[...,None]; f=c*k+f*(1-k)*.9; n=a.shape[0]-46; f[:n]=np.minimum(f[:n],(112,108,134)); a[...,:3]=f.round(); return a
for n,(x,y,w,h) in P.items():
    if n in('column','angel','crate'): continue     # the crate came back unchanged
    i=s.crop((max(0,x-5),max(0,y-8),min(224,x+w+5),min(160,y+h+4)))
    if n!='weight': stand(n,clean(i)); continue
    w=clean(i); o=Image.open('env/orig/weight_raised.png').convert('RGBA'); c=Image.new('RGBA',(max(32,(w.width+5)//4*4),o.height)); y=134-w.height; x=(c.width-w.width)//2
    a=np.array(w); ch=a[2:12]
    for t in range(y+2-10,-10,-10): c.alpha_composite(Image.fromarray(ch if t>=0 else ch[-t:]),(x,max(t,0)))
    c.alpha_composite(w,(x,y)); q=np.array(c)
    for r in range(24): q[r,:,3]=np.where(((np.arange(q.shape[1])+r)%4)<r//6,q[r,:,3],0)
    Image.fromarray(iron(q)).save('env/props/weight_raised.png'); print('weight',w.size,c.size,o.size)
