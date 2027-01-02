"""copies the pictures into the project, with their places"""
import json,shutil
from PIL import Image
TT='../depth/Docs/FourMages/tools/rooms/depth/'; D='../depth/Assets/Games/FourMages/Art/Floors/DrownedWorks/'; P=json.load(open('parts/places.json')); T=json.load(open('parts/things.json'))
shutil.copy('ground_new.png',D+'Ground.png')
for n in('sky','far'): shutil.copy(n+'.png',D+f'Depth/{n}.png')
L=[]
def put(name,pic,x,y,tall,light=0): i=Image.open(f'parts/{pic}.png'); shutil.copy(f'parts/{pic}.png',D+f'Depth/{pic}.png'); L.append(f'{name} {pic} {i.width} {i.height} {x} {y} {tall} {light}')
for n in('front_left','front_right'): x,y,w,h=P[n]; put(n,n,x+w//2,y+h,'flat')
x,y,w,h=P['pier_gate']; put('pier_gate_west','pier_gate',x+w//2,y+h,'flat'); put('pier_gate_east','pier_gate',x+w//2+121,y+h,'flat')
x,y,w,h=P['pier_corner']; put('pier_corner_west','pier_corner',x+w//2,y+h,'low',h-9); put('pier_corner_east','pier_corner',x+w//2+394,y+h,'low',h-9)
open(TT+"places.txt",'w',newline='\n').write('\n'.join(L)+'\n'); S=[]
for thing,n in(('column','column'),('angel','angel'),('pillar','pillar'),('sarcophagus','tomb')):
    fx,fy,w,h,up=T[n+'_shadow']; shutil.copy(f'parts/{n}_shadow.png',D+f'Depth/{n}_shadow.png'); S.append(f'{thing} {n}_shadow {w} {h} {fx} {fy} {up}')
open(TT+"shadows.txt",'w',newline='\n').write('\n'.join(S)+'\n'); shutil.copy('parts/tomb.png',D+'Depth/tomb.png')
