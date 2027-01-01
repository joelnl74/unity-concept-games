"""Weapon icons, warrior portraits and the boiling spring that the geyser leaves behind.
python screen.py <warrior folder> <out folder> <folder with the old ZoneBoil1-3.png, for the exact outline of the area>"""
import sys, os, math, random
from PIL import Image
WAR, OUT, OLD = sys.argv[1:4]; os.makedirs(OUT, exist_ok=True)
P = {'o': '1a0c22', '1': '3a3f58', '2': '68728f', '3': '9aa6bf', '4': 'd3dce8', '5': 'ffffff', 'g': 'f0aa38', 'G': 'a8642a', 'y': 'ffe08a', 'b': '5a3226', 'B': '8a5234', 'r': '4a5573'}
ICON = {'Sword': '''
.............ooo
............o55o
...........o554o
..........o554o.
.........o554o..
........o554o...
.......o554o....
..oo..o554o.....
.oyyoo554o......
..ogyo54o.......
...ogyoo........
..obBogyo.......
.obBo.oggo......
ogBo...oo.......
oGgo............
.oo.............''', 'Shield': '''
................
.oooooooooooooo.
.oyyyyyyggggggo.
.og554443g2222Go
.og544443g2222Go
.og444433g2221Go
.ogggggyyyggggGo
.og444433g2221Go
.og444333g2221Go
.og443333g2211Go
..og43333g221Go.
..og43333g211Go.
...og3333g21Go..
....oGG33gGGo...
......oGGGo.....
.......ooo......''', 'Hammer': '''
......oooo......
.....o5544oo....
....o554433oo...
...oy5444332go..
...oyg443332gGo.
....oyg3332gGo..
.....oyg32gGo...
....ooooggGo....
...obBo.ooo.....
..obBo..........
..oBbo..........
.obBo...........
.oBbo...........
obBo............
ogGo............
.oo.............''', 'Chain': '''
.oooo...........
o5544o..........
o4oo3o..........
o4oo3oo.........
o4333455o.......
.oooo3oo4o......
....o4oo3o......
....o3332goo....
.....oooggGo....
.......oGo4o.oo.
..oo....o54oo5o.
.o55o...o54oo4o.
.o445o.o544o43o.
..o3445544333o..
...oo333332oo...
.....oooooo.....'''}
def icon(t):
    im = Image.new('RGBA', (16, 16))
    for y, r in enumerate(t.strip('\n').split('\n')):
        for x, c in enumerate(r[:16]):
            if c != '.': h = P[c]; im.putpixel((x, y), tuple(int(h[i:i+2], 16) for i in (0, 2, 4))+(255,))
    return im
for n, t in ICON.items(): icon(t).save(f'{OUT}/{n}.png')
for i, c in enumerate(('violet', 'orange', 'blue', 'green')):  # the order of Portrait1 to 4
    Image.open(f'{WAR}/{c}/idle_S.png').convert('RGBA').crop((35, 36, 59, 56)).save(f'{OUT}/WarriorPortrait{i+1}.png')
# --- boiling spring
W = [(20, 24, 58), (27, 44, 98), (36, 74, 150), (58, 122, 206), (116, 184, 240), (190, 228, 250), (244, 252, 255)]; ROCK = [(26, 20, 38), (54, 44, 66), (84, 70, 92), (116, 98, 116)]
VENT = {1: [(.0, -.12, 1), (-.45, .28, .7), (.46, .22, .75)], 2: [(.02, -.1, 1), (-.5, -.22, .75), (.52, -.3, .8), (-.34, .46, .7), (.42, .38, .75)], 3: [(.02, -.05, 1), (-.55, -.25, .8), (.5, -.42, .8), (-.12, -.6, .65), (-.42, .42, .75), (.56, .22, .85), (.12, .55, .7)]}
for k in (1, 2, 3):
    old = Image.open(f'{OLD}/ZoneBoil{k}.png').convert('RGBA'); c = old.height; a = old.crop((0, 0, c, c)).getchannel('A').load(); q = random.Random(k)
    area = {(x, y) for y in range(c) for x in range(c) if a[x, y] > 200}; best = max(area, key=lambda s: 0); todo = [(c//2, c//2)]; body = {todo[0]}
    for x, y in todo:  # only the piece in the middle, without bubbles that fly off
        for u, v in ((x+1, y), (x-1, y), (x, y+1), (x, y-1)):
            if (u, v) in area and (u, v) not in body: body.add((u, v)); todo.append((u, v))
    depth = {}; ring = {s for s in body if any((s[0]+u, s[1]+v) not in body for u, v in ((1, 0), (-1, 0), (0, 1), (0, -1)))}; d = 0; seen = set()
    while ring and d < 14:
        for s in ring: depth[s] = d
        seen |= ring; ring = {(x+u, y+v) for x, y in ring for u, v in ((1, 0), (-1, 0), (0, 1), (0, -1)) if (x+u, y+v) in body} - seen; d += 1
    xs = [x for x, y in body]; ys = [y for x, y in body]; cx, cy, rx, ry = (min(xs)+max(xs))/2, (min(ys)+max(ys))/2, (max(xs)-min(xs))/2, (max(ys)-min(ys))/2
    vents = [(cx+u*rx, cy+v*ry, s) for u, v, s in VENT[k]]; out = Image.new('RGBA', (c*4, c))
    stones = [q.choice((0, 1, 1, 2)) for _ in range(200)]
    for f in range(4):
        im = Image.new('RGBA', (c, c)); p = im.load(); put = lambda x, y, col: p.__setitem__((int(x), int(y)), col+(255,)) if 0 <= x < c and 0 <= y < c else None
        for (x, y) in body:
            e = depth.get((x, y), 14); ang = int((math.atan2(y-cy, x-cx)+math.pi)*rx/5); rim = 3+stones[ang % 200]
            if e < rim:  # broken stones around the spring, lit from the upper left
                joint = int((math.atan2(y-cy, x-cx)+math.pi)*rx) % 5 == 0; put(x, y, ROCK[0] if e == 0 or joint else ROCK[3] if e == 1 and (y < cy or x < cx) else ROCK[2] if e < rim-1 else ROCK[1]); continue
            if e == rim: put(x, y, W[5] if (ang+f) % 4 else W[4]); continue
            wave = min((math.hypot((x-vx)/1.0, (y-vy)/.72)-f*2.25) % 9 if math.hypot(x-vx, (y-vy)/.72) < 20*s+4 else 99 for vx, vy, s in vents)
            dist = min(math.hypot(x-vx, (y-vy)/.72)/s for vx, vy, s in vents)
            tone = 3 if dist < 7 else 2 if dist < 17 or e < rim+3 else 1
            put(x, y, W[4] if wave < 1.1 and dist > 7 and (x*3+y*5) % 11 else W[tone])
        for i, (vx, vy, s) in sorted(enumerate(vents), key=lambda t: t[1][1]):
            g = (f+i*3) % 4; h = int((9+15*s)*(.62, 1, .9, .5)[g]); w = 2.2+1.6*s; vx, vy = round(vx), round(vy)
            for y in range(-3, 4):  # foam around the foot
                for x in range(-9, 10):
                    r = math.hypot(x/(w+3.5), y/3.2)
                    if r < 1: put(vx+x, vy+y, W[6] if r < .7 else W[5])
            for y in range(h):
                t = y/h; half = w*(.75+.35*(1-t)**3+.45*t**4); sway = round(math.sin(y*.5+f*1.57+i)*.6)
                for x in range(-5, 6):
                    if abs(x) <= half: put(vx+x+sway, vy-y, W[3] if x > half*.55 else W[4] if x > half*.1 and (y+f*2+x) % 5 else W[6] if x < 0 else W[5])
            for j in range(3+(s > .8)*2):  # crown of spray
                u = (-1, 1, 0, -1.7, 1.7)[j]; r = (2.6, 2.4, 3, 1.5, 1.5)[j]*(.8+.3*s); bx, by = vx+u*w*.95, vy-h-(.5 if abs(u) == 1 else 2 if u == 0 else -2)
                for y in range(-4, 5):
                    for x in range(-4, 5):
                        if x*x+y*y <= r*r: put(bx+x, by+y, W[6] if x+y < r*.5 else W[4])
            for j in range(3):  # steam: few clear puffs that rise and shrink
                t = ((f+j*4/3+i) % 4)/4; r = 2.8*(1-t)*s+.6; bx, by = vx+math.sin(j*2.1+i)*5*s+t*3, vy-h-4-t*13
                for y in range(-3, 4):
                    for x in range(-3, 4):
                        if x*x+y*y <= r*r and 0 <= bx+x < c and 0 <= by+y < c: p[int(bx+x), int(by+y)] = ((214, 222, 238) if x+y < 1 else (150, 160, 190))+(210 if t < .5 else 140,)
        out.paste(im, (f*c, 0))
    out.save(f'{OUT}/ZoneBoil{k}.png')
