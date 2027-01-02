"""python env/export.py <project>: floors, water maps (with a list of places) and the wheel into the game"""
import sys,os,json; sys.path.insert(0,'env')
import prev, wheel
from PIL import Image
A=sys.argv[1]+'/Assets/Games/FourMages/Art/Floors'; os.makedirs(A+'/Water',exist_ok=True); P=[]
for room,parts in prev.B.items():
    W,H=prev.G[room].size; prev.G[room].convert('RGB').save(f'{A}/{room}/Ground.png')
    for k,m,x,y in parts: Image.fromarray(m).save(f'{A}/Water/{k}.png'); P.append(dict(room=room,name=k,x=x/16-W/32,y=H/32-(y+m.shape[0])/16,falls=bool(m[0,m.shape[1]//2,0]>127 or 'wheel_' in k and k!='wheel_trough')))
W,H=prev.G['DrownedWorks'].size; [wheel.frame(k/16).save(f'{A}/Water/wheel_turn{k:02}.png') for k in range(16)]
open('env/places.txt','w').write('\n'.join(f"{p['room']};{p['name']};{p['x']};{p['y']};{int(p['falls'])}" for p in P)+f"\nDrownedWorks;wheel;{(872-54)/16-W/32};{H/32-(156+54)/16};2\n")
print(len(P))
