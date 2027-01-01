"""python boss.py <folder with chosen frames> <out> : the bell warden. Frames come from PixelLab (design chosen from nine,
turned and posed from that one picture). Here: one palette, one contour, feet on one line, loose pixels out."""
import os, sys
from PIL import Image
from kit import rgb
INK = rgb('1a0c22')
PAL = [rgb(c) for c in ('1a0c22 2a1c34 3f3048 5c4a62 7c667c a08a96 c4acac '      # iron
                        '3a2430 5e3c34 8a5c3a b8863e dcae54 f6dc90 '              # bronze
                        '3c2040 5a3054 764468 '                                   # plum cloth
                        'f2a03a ffd070').split()]                                 # light in the crack
def near(p):
    r, g, b = p[:3]
    cloth = r > g*1.45 and b > g*1.05 and r > 60
    if not cloth and (b >= g or max(r, g, b)-min(r, g, b) < .3*max(r, g, b)): return min(PAL[:7], key=lambda c: abs(sum(c[:3])-(r+g+b)))     # plates stay iron, no brown specks
    if r > 190 and g < 150 and b < 90: return PAL[-2]                             # orange red of the crack turns amber
    if r > g*1.45 and b > g*1.05 and r > 60: return min(PAL[13:16], key=lambda c: abs(sum(c[:3])-(r+g+b)))
    return min(PAL[:13], key=lambda c: 2*(c[0]-r)**2+4*(c[1]-g)**2+3*(c[2]-b)**2)
def clean(path):
    im = Image.open(path).convert('RGBA'); px = im.load(); g = {(x, y): near(px[x, y]) for y in range(im.height) for x in range(im.width) if px[x, y][3] > 127}
    N4 = ((1, 0), (-1, 0), (0, 1), (0, -1)); N8 = N4+((1, 1), (1, -1), (-1, 1), (-1, -1))
    left = set(g)                                                                 # islands under 12 pixels go
    while left:
        st = [left.pop()]; c = set(st)
        while st:
            x, y = st.pop()
            for a, b in N8:
                if (x+a, y+b) in left: left.remove((x+a, y+b)); c.add((x+a, y+b)); st.append((x+a, y+b))
        if len(c) < 12: [g.pop(q) for q in c]
    for _ in range(2):                                                            # plates: calm planes, decided by the nine pixels around
        n = dict(g)
        for (x, y), v in g.items():
            if v not in PAL[1:7]: continue
            box = [g[x+a, y+b] for a in (-1, 0, 1) for b in (-1, 0, 1) if (x+a, y+b) in g and g[x+a, y+b] in PAL[1:7]]+[v]
            box.sort(key=PAL.index); m = max(box, key=box.count); n[x, y] = m if box.count(m) > 3 else box[len(box)//2]
        g = n
    for _ in range(2):                                                            # a pixel nobody shares a colour with joins its neighbours
        n = dict(g)
        for (x, y), v in g.items():
            near8 = [g[x+a, y+b] for a, b in N8 if (x+a, y+b) in g]
            if v in near8 or v in PAL[-2:] or len(near8) < 5: continue
            n[x, y] = max(near8, key=near8.count)
        g = n
    for q in list(g):                                                             # contour: every edge pixel ink
        if any((q[0]+a, q[1]+b) not in g for a, b in N4) and g[q] != INK: 
            for a, b in N4: 
                if (q[0]+a, q[1]+b) not in g: g[q[0]+a, q[1]+b] = INK
    return g
def put(g, w, h, dx, foot):
    """Lowest pixel on row `foot`."""
    low = max(y for _, y in g); im = Image.new('RGBA', (w, h)); lost = 0
    for (x, y), v in g.items():
        X, Y = x+dx, y+foot-low
        if 0 <= X < w and 0 <= Y < h: im.putpixel((X, Y), v)
        else: lost += 1
    return im, lost
ROWS = {'S': ('ws_2', 'ws_0', 'ws_5', 'raise_0', 'slamS2', 'call_0'), 'E': ('tw_0', 'tw_1', 'tw_2', 'raise_1', 'slam_1', 'callE3'), 'N': ('wn_2', 'wn_0', 'wn_6', 'raise_2', 'slamN3', 'call_2')}
DX = {'S': -5, 'E': -2, 'N': -1}; OWN = {'raise_0': -3, 'slamS2': -5, 'slamN3': -3, 'tw_0': 0, 'tw_1': 0, 'tw_2': 0}     # shift to the middle of the cell
if __name__ == '__main__':
    src, out = sys.argv[1:3]; os.makedirs(out, exist_ok=True); sheet = Image.new('RGBA', (480, 320))
    for r, d in enumerate('SWEN'):
        for c, n in enumerate(ROWS['E' if d == 'W' else d]):
            im, lost = put(clean(f'{src}/{n}.png'), 80, 80, OWN.get(n, DX['E' if d == 'W' else d]), 79)
            if n == 'slamN3': [im.putpixel((x, y), PAL[10]) for x, y in [(31, y) for y in range(38, 48)]+[(29, 41), (30, 41), (32, 41), (33, 41)]]      # the cross on his cloak
            if d == 'W': im = im.transpose(Image.FLIP_LEFT_RIGHT)
            sheet.paste(im, (c*80, r*80)); print(d, n, 'outside', lost) if lost else None
    sheet.save(f'{out}/Boss.png'); fall = Image.new('RGBA', (576, 80))
    for c, i in enumerate((6, 7, 8, 9, 10, 12)):
        im, lost = put(clean(f'{src}/fall_{i}.png'), 96, 80, 3, 74); print('fall', i, lost) if lost else None
        if c == 0: iron = im.crop((9, 60, 25, 75)); S = iron.load(); [S.__setitem__((x, y), (0, 0, 0, 0)) for x in range(16) for y in range(15) if (x-7.5)**2+(y-7)**2 > 50]
        if c > 1:                                                                 # the same ball stays beside him, on a short chain
            for x in range(8, 24):
                for y in range(58, 75): im.putpixel((x, y), (0, 0, 0, 0))
            for k, (x, y) in enumerate(((24, 71), (26, 72), (28, 71), (30, 72))):
                for a, b in ((0, -1), (0, 1), (-1, 0), (1, 0)): im.putpixel((x+a, y+b), INK)
                im.putpixel((x, y), PAL[10+k % 2])
            im.alpha_composite(iron, (9, 60))
        fall.paste(im, (c*96, 0))
    fall.save(f'{out}/BossFall.png')
