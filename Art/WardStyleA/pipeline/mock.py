"""python mock.py room.png pillar.png foes_folder mages_folder out.png scale : one 640 x 360 screen of the chapel with figures at game size."""
import sys, random; from PIL import Image
room, pillar, foes, mages, out, k = sys.argv[1:7]; R = random.Random(5)
im = Image.open(room).convert('RGBA'); p = Image.open(pillar).convert('RGBA')
sh = {n: Image.open(f'{foes}/{n}.png').convert('RGBA') for n in ('Skeleton', 'SkeletonSwing', 'SkeletonFall')}
cx, cy = im.width//2, 368; todo = []
def add(s, x, y, ax, ay): todo.append((y, x, s, ax, ay))
for x in (-8, 0, 8):
    for y in (4.5, -4.5): add(p, cx+x*16, cy-y*16, 22, 60)
for i, (m, f) in enumerate((('violet', 'cast_E'), ('orange', 'idle_S'), ('blue', 'walk_E'), ('green', 'cast_N'))):
    s = Image.open(f'{mages}/{m}/{f}.png').convert('RGBA').crop((0, 0, 64, 64)); add(s, cx-70+i*38, cy-60+(i % 2)*40, 32, 56)
n = 0
while n < 46:
    a, b = R.randrange(-240, 240), R.randrange(-170, 150); near = min(abs(a+70-i*38)+abs(b+60-(i % 2)*40) for i in range(4))
    if near < 34: continue
    n += 1; row = (2 if a < -14 else 1) if abs(a) > abs(b) else (0 if b < 0 else 3)
    if near < 62: c = R.randrange(4); s = sh['SkeletonSwing'].crop((c*40, row*36, c*40+40, row*36+36)); add(s, cx+a, cy+b, 20, 35)
    elif R.random() < .1: c = R.randrange(5); add(sh['SkeletonFall'].crop((c*24, 0, c*24+24, 32)), cx+a, cy+b, 12, 25)
    else: c = R.randrange(3); add(sh['Skeleton'].crop((c*24, row*32, c*24+24, row*32+32)), cx+a, cy+b, 12, 31)
for y, x, s, ax, ay in sorted(todo, key=lambda t: t[0]):
    e = Image.new('RGBA', im.size); d = Image.new('RGBA', (18, 5), (10, 6, 16, 130)); e.paste(d, (int(x)-9, int(y)-3)); im = Image.alpha_composite(im, e); im.alpha_composite(s, (int(x-ax), int(y-ay)))
v = im.crop((cx-320, 60, cx+320, 420)).convert('RGB'); v.resize((640*int(k), 360*int(k)), 0).save(out)
