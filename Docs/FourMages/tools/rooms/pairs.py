# blind pairs of the rooms, sides swapped between the two sets
import random,json,os,sys
from PIL import Image,ImageDraw,ImageFont
F=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',22); N='walk moon bell sun nave lion sluice channel wheel valve anchor falls turning boss'.split(); random.seed(int(sys.argv[3])); key={}
for s in(1,2): os.makedirs(f'rev/{sys.argv[2]}{s}',exist_ok=True)
for n in N:
    f=random.random()<.5; key[n]='new is A in set 1' if f else 'new is B in set 1'
    for s in(1,2):
        a,b=('new_','old_') if f^(s==2) else ('old_','new_'); o=Image.new('RGB',(1920,570)); d=ImageDraw.Draw(o)
        for k,p in enumerate((a,b)): o.paste(Image.open(f'shots/{p}{n}.png').convert('RGB').resize((956,538),1),(k*964,30)); d.text((k*964+8,3),'AB'[k]+'  '+n,fill='white',font=F)
        o.save(f'rev/{sys.argv[2]}{s}/{n}.png')
json.dump(key,open(f'env/key_{sys.argv[2]}.json','w'))
