"""Read-only uniform PNG sheet checks. Requires Pillow. Exit 1 on error."""
import argparse,json
from PIL import Image
p=argparse.ArgumentParser(description=__doc__)
p.add_argument('png')
for key in ('width','height','count'):
    p.add_argument(key,type=int)
for key in ('idle','opaque','soft'):
    p.add_argument('--'+key,action='store_true')
a=p.parse_args()
w,h=a.width,a.height
im=Image.open(a.png)
if im.format!='PNG' or min(w,h,a.count)<1:
    p.error('Expected PNG and positive dimensions and count')
im=im.convert('RGBA')
errors,warnings,frames=[],[],[]
if im.width%w or im.height%h or (im.width//w)*(im.height//h)!=a.count:
    errors.append('grid or frame count mismatch')
else:
    for i in range(a.count):
        x,y=(i%(im.width//w))*w,(i//(im.width//w))*h
        alpha=im.crop((x,y,x+w,y+h)).getchannel('A')
        box=alpha.getbbox()
        frames.append(dict(index=i,box=box))
        if not box:
            errors.append(f'{i}: empty')
            continue
        lo,hi=alpha.getextrema()
        if a.opaque:
            if lo!=255: errors.append(f'{i}: transparent tile')
        else:
            if lo!=0: errors.append(f'{i}: missing transparent background')
            if not a.soft and sum(alpha.histogram()[1:255]): errors.append(f'{i}: partial alpha')
            l,t,r,b=box
            if l==0 or t==0 or w==r or h==b: warnings.append(f'{i}: inspect cell edge')
            if a.idle and (b!=56 or not 30<=b-t<=34): warnings.append(f'{i}: check idle baseline or height')
print(json.dumps(dict(size=im.size,frames=frames,errors=errors,warnings=warnings),indent=2))
raise SystemExit(int(bool(errors)))
