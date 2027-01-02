# boards for the redraw: props beside our own column and angel (style), and the set pieces cut out of the ground pictures
import sys; sys.path.insert(0,'.')
from PIL import Image
import json
from overview import sh
P='env/props/'; pos={}
def board(name,items,W=224,H=160):
    o=Image.new('RGBA',(W,H)); pos[name]={}
    for n,x,y in items:
        i=sh('base2/Brute.png',64,64,2,0) if n=='brute' else Image.open(P+n+'.png').convert('RGBA'); b=i.getbbox(); i=i.crop(b); o.alpha_composite(i,(x,y-i.height)); pos[name][n]=(x,y-i.height,i.width,i.height)
    o.save(f'env/boards/{name}.png')
S=[('column',4,76),('angel',24,76)]
board('b1',S+[('brute',56,76),('brazier',108,76),('winch',160,76),('coffin',4,150),('cart',72,150),('gear',136,150)])
board('b2',S+[('candelabra',64,76),('candles',100,76),('scroll_crate',132,76),('hoist',166,76),('valve',4,150),('pilgrim_closed',62,150),('barrel',116,150),('desk',160,150)])
M=dict(skull=('NorthWalk',(1260,160,1412,308)),lion=('Ossuary',(796,604,948,744)),angelwall=('Ossuary',(1004,140,1124,260)),clock=('Ossuary',(1356,576,1444,692)),barrelwall=('NorthWalk',(904,812,1024,884)),pipes=('DrownedWorks',(1228,568,1396,644)),gearwall=('NorthWalk',(894,556,1010,692)),tools=('DrownedWorks',(170,892,262,980)),sluice=('DrownedWorks',(720,416,848,560)))
for n,(r,b) in M.items(): Image.open(f'env/out/{r}.png').convert('RGB').crop(b).save(f'env/boards/{n}.png'); print(n,b[2]-b[0],b[3]-b[1])
json.dump(pos,open('env/boards/pos.json','w'))
