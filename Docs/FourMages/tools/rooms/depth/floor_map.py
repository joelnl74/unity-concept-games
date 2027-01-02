"""What level.py needs to know about one floor: floor_map.py <clone> <floor asset> <picture folder> <out folder>
Writes walk.png (where you can walk) and, from the output of ../objects/scene.py in tree.txt beside it, objs.json (every object with its picture and place)."""
import re,sys,os,json,numpy as np
from PIL import Image
clone,asset,pics,out=sys.argv[1:5]; A=f'{clone}/Assets/Games/FourMages'
W,H=Image.open(f'{out}/ground_before.png').size
rows=re.findall(r'(?m)^  - ([0-9]{100,})$',re.sub(r'\n    (?=[0-9])','',open(f'{A}/Config/{asset}.asset').read())); rows=rows[:len(rows)//2]
m=np.array([[c!='0' for c in q] for q in rows]); i=Image.fromarray((m*255).astype('uint8')).resize((m.shape[1]*8,m.shape[0]*8),0); x,y=(i.width-W)//2,(i.height-H)//2; i.crop((x,y,x+W,y+H)).save(f'{out}/walk.png')
R={}; room=None; things=False
for l in open(f'{out}/tree.txt',encoding='utf8').read().split('\n'):
    k=re.match(r'( *)(.*?) \((-?[\d.]+),(-?[\d.]+)\) s([-\d.e]+),([-\d.e]+)( OFF)? ?(.*)',l)
    if not k: continue
    d=len(k[1])//2; n=k[2]
    if 'RoomView.cs' in k[8]: room=n; R[room]=[]; things=False; continue
    if room and d==2: things=(n=='Things'); continue
    if room and d<2: room=None; continue
    if room and things:
        if d==3: cur=dict(n=n,x=float(k[3]),y=float(k[4]),off=bool(k[7])); R[room].append(cur)
        sp=re.search(r'SR:(\S+\.png) ord(-?\d+) flip(\d)',k[8])
        if sp and int(sp[2])==0 and 'pic' not in cur: cur.update(pic=next((f for f in (f'{A}/Art/Floors/{q}/{sp[1]}' for q in (pics,'NorthWalk','Ossuary','DrownedWorks')) if os.path.exists(f)),sp[1]),flip=int(sp[3]))
json.dump(R,open(f'{out}/objs.json','w'))
