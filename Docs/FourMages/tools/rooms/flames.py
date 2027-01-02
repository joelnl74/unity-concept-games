"""python env/flames.py <clone>: puts the moving flames on the redrawn candles, candelabra and brazier. Run once, after finish.py.
A prop and its flame share the middle of their lower edge. Sizes, frames and pivots of the sheets stay."""
import sys,os,shutil; sys.path[:0]=['env','.']
import numpy as np
from PIL import Image
from redraw import clean
A=sys.argv[1]+'/Assets/Games/FourMages/Art/Floors/Animated/'; op=lambda p:np.array(Image.open(p).convert('RGBA'))
for n in('candles','candelabra','brazier'):
    if not os.path.exists(f'env/orig/fire_{n}.png'): shutil.copy(A+f'fire_{n}.png',f'env/orig/fire_{n}.png')
    if n=='candles' and not os.path.exists('env/props_r2/candles_burning.png'): shutil.copy('env/props/candles.png','env/props_r2/candles_burning.png')
def up(a,k): b=np.zeros_like(a); b[:-k]=a[k:]; return b
Image.fromarray(up(op('env/orig/fire_candelabra.png'),3)).save(A+'fire_candelabra.png')
f=op('env/orig/fire_brazier.png'); f[31:]=0; Image.fromarray(up(f,3)).save(A+'fire_brazier.png')
# candles: the drawn flames go, three rows of wax go, so that the moving flames fit into their frame
c=op('env/props_r2/candles_burning.png'); c[:11,6:11]=0; c[:7,14:20]=0; short=np.zeros_like(c); short[3:18]=c[:15]; short[18:]=c[18:]; i=clean(Image.fromarray(short)); i=i.crop(i.getbbox()); b=Image.new('RGBA',(28,28)); b.alpha_composite(i,(1,26-i.height)); c=np.array(b); b.save('env/props/candles.png')
top=lambda x:np.where(c[:,x,3]>0)[0].min()
src=op('env/orig/fire_candelabra.png'); out=np.zeros((24,128,4),'uint8')
for k in range(8):
    for x,ph in((int(sys.argv[2]),0),(int(sys.argv[3]),3)):
        q=src[6:19,((k+ph)%8)*24+8:((k+ph)%8)*24+17]; ys,xs=np.where(q[...,3]>0); q=q[ys.min():ys.max()+1]; h=q.shape[0]; row=24-(28-(top(x)+2)); cx=x-6
        for yy in range(h):
            for xx in range(9):
                Y,X=row-h+yy,k*16+cx+xx-4
                if q[yy,xx,3] and 0<=Y<24 and k*16<=X<k*16+16: out[Y,X]=q[yy,xx]
Image.fromarray(out).save(A+'fire_candles.png')
# proof: prop and flame together
o=Image.new('RGBA',(330,70),(50,38,68,255)); X=2
for n,w,h in(('candles',16,24),('candelabra',24,48),('brazier',32,56)):
    p=Image.open(f'env/props/{n}.png').convert('RGBA'); s=Image.open(A+f'fire_{n}.png').convert('RGBA')
    for k in(0,2,5): o.alpha_composite(p,(X,68-p.height)); o.alpha_composite(s.crop((k*w,0,k*w+w,h)),(X+p.width//2-w//2,68-h)); X+=p.width+4
o.convert('RGB').resize((1650,350),0).save('v/flames.png')
