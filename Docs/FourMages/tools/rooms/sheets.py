# blind sheets of the props: yardstick on top, then every prop as A | B; two sets with the sides swapped
import json,random,sys,os
import numpy as np
from PIL import Image,ImageDraw,ImageFont
from overview import sh
F=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',16); BG=(50,38,68)
N=[f[:-4] for f in sorted(os.listdir('env/props')) if f.endswith('.png')]
old=sys.argv[1] if len(sys.argv)>1 else 'env/orig'; new=sys.argv[2] if len(sys.argv)>2 else 'env/props'; tag=sys.argv[3] if len(sys.argv)>3 else 'p'
if len(sys.argv)>4: N=sys.argv[4].split(',')
random.seed(7); key={n:random.random()<.5 for n in N}
def fig(n,w,h,r,c):
    i=sh('base2/'+n+'.png',w,h,r,c); return i.crop(i.getbbox())
kit=Image.open('env/r_Abbey_Kit.png').convert('RGB'); kit=kit.resize((int(kit.width*420/kit.height),420))
yard=Image.new('RGB',(1500,440),BG); yard.paste(kit,(10,10)); x=kit.width+30
for n in('Boss','Brute','Archer'):
    i=Image.open('base2/'+n+'.png').convert('RGBA'); j=json.load(open('base2/'+n+'.json')) if os.path.exists('base2/'+n+'.json') else {}
    a=np.array(i)[...,3]>0; h=next(y for y in range(8,i.height) if y>20 and not a[y].any() and a[:y].any()) if (~a.any(1)).any() else i.height
    cols=a[:h].any(0); s=next(k for k in range(i.width) if cols[k]); e=next((k for k in range(s+8,i.width) if not cols[k]),i.width); t=i.crop((s,0,e,h)); t=t.crop(t.getbbox()); k=3; t=t.resize((t.width*k,t.height*k),0)
    if x+t.width<1490: yard.paste(t,(x,max(5,430-t.height)),t); x+=t.width+25
yard.save('v/yard.png')
for s in(1,2):
    os.makedirs(f'rev/{tag}{s}',exist_ok=True)
    for part in range(0,len(N),10):
        o=Image.new('RGB',(1500,450+5*270),BG); o.paste(yard,(0,0)); d=ImageDraw.Draw(o)
        for q,n in enumerate(N[part:part+10]):
            x0=q%2*750; y0=450+q//2*270; d.text((x0+8,y0+4),n,fill=(255,240,210),font=F); flip=key[n]^(s==2)
            for c,(p,l) in enumerate(((new if flip else old,'A'),(old if flip else new,'B'))):
                i=Image.open(f'{p}/{n}.png').convert('RGBA'); i=i.crop(i.getbbox()); k=min(5,max(1,min(330//i.width,230//i.height))); big=i.resize((i.width*k,i.height*k),0); xx=x0+20+c*365; o.paste(big,(xx,y0+28),big); d.text((xx,y0+250),l,fill=(255,255,255),font=F)
        o.save(f'rev/{tag}{s}/sheet{part//10+1}.png')
json.dump({n:'new is A in set 1' if key[n] else 'new is B in set 1' for n in N},open(f'env/key_{tag}.json','w'),indent=1)
