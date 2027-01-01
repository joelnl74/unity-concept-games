"""python screen.py room.png theme foes props mages gameart out.png scale [count] [cx cy] : a 640 x 360 test screen with a full fight:
many foes, red warnings, a fire zone and a storm zone, four mages. Draw order and feet as in the game."""
import sys, random; from PIL import Image
room, theme, foes, props, mages, art, out, k = sys.argv[1:9]; N = int(sys.argv[9]) if len(sys.argv) > 9 else 110; R = random.Random(9)
im = Image.open(room).convert('RGBA'); cx, cy = (int(sys.argv[10]), int(sys.argv[11])) if len(sys.argv) > 11 else (im.width//2, im.height//2)
o = lambda p: Image.open(p).convert('RGBA'); todo = []; shadow = o(f'{art}/Shadow.png')
def add(s, x, y, ax, ay, sh=1): todo.append((y, x, s, ax, ay, sh))
def flat(n, c, size, x, y): s = o(f'{art}/{n}.png').crop((c*size[0], 0, c*size[0]+size[0], size[1])); im.alpha_composite(s, (x-size[0]//2, y-size[1]//2))
flat('ZoneMagma2', 2, (144, 144), cx+150, cy-50); flat('ZoneStorm2', 1, (144, 144), cx-190, cy+70)
for a, b in ((90, 62), (-40, -96), (-110, 20), (20, 96)): flat('WarningFloorBig', 0, (46, 21), cx+a, cy+b)
spots = [(-52, -8), (-14, 30), (26, -6), (62, 34)]
for i, (m, f) in enumerate((('violet', 'cast_E'), ('orange', 'idle_S'), ('blue', 'walk_E'), ('green', 'cast_N'))): add(o(f'{mages}/{m}/{f}.png').crop((0, 0, 64, 64)), cx+spots[i][0], cy+spots[i][1], 32, 56)
P = {'chapel': [('Pillar1', x, y, 22, 60) for x in (-128, 0, 128) for y in (-72, 72)], 'graveyard': [('Gravestone1', -200, -60, 22, 39), ('Gravestone2', 120, 80, 22, 54), ('Gravestone1', 210, 30, 22, 39), ('Angel', -130, 60, 32, 85)]}.get(theme, [])
for n, x, y, ax, ay in P: add(o(f'{props}/{n}.png'), cx+x, cy+y, ax, ay, 0)
C = dict(Skeleton=(24, 32), Runner=(24, 32), Brute=(40, 48), Archer=(32, 32), Bomber=(32, 32)); S = {n: o(f'{foes}/{n}.png') for n in C}; n = 0
if theme == 'hall': add(o(f'{foes}/Boss.png').crop((240, 0, 320, 80)), cx+20, cy-70, 40, 78)
put = []
while n < N:
    a, b = R.randrange(-250, 250), R.randrange(-165, 168)
    if min(abs(a-x)+abs(b-y)*1.4 for x, y in spots) < 34 or any((a-x)**2+(b-y)**2*2 < 190 for x, y in put): continue
    put.append((a, b)); n += 1; q = R.choices(list(C), (10, 4, 1, 2, 2))[0]; w, h = C[q]; row = (2 if a < 0 else 1) if abs(a) > abs(b) else (0 if b < 0 else 3)
    c = R.choice((0, 1, 2, 2, 1, 3)); add(S[q].crop((c*w, row*h, c*w+w, row*h+h)), cx+a, cy+b, w//2, h-1)
for y, x, s, ax, ay, sh in sorted(todo, key=lambda t: t[0]):
    if sh: im.alpha_composite(shadow, (int(x)-9, int(y)-4))
    im.alpha_composite(s, (int(x-ax), int(y-ay)))
flat('ImpactFire2', 1, (80, 72), cx+84, cy-22)
im.crop((cx-320, cy-180, cx+320, cy+180)).convert('RGB').resize((640*int(k), 360*int(k)), 0).save(out)
