"""Interface frames in Style A: iron plates with a thin gold line, pointed like the masonry. One pixel here is one game pixel (3 on screen).
python -I frames.py <out folder>"""
import sys, json
from PIL import Image
out = sys.argv[1]; C = {k: tuple(int(v[i:i+2], 16) for i in (0, 2, 4))+(255,) for k, v in dict(o='0e0a16', p='15121f', q='1d1930', d='5c3a1e', g='a8702c', y='e8b04a', w='ffe6a0', s='3a3552', t='7a7298').items()}
new = lambda w, h: Image.new('RGBA', (w, h))
def inside(w, h, cut): return lambda x, y: 0 <= x < w and 0 <= y < h and min(x, w-1-x)+min(y, h-1-y) >= cut
def plate(w, h, cut, rings, shape=None):
    """rings: colours from the edge inwards, the last one fills; upper and left edges catch the light"""
    im = new(w, h); p = im.load(); f = shape or inside(w, h, cut)
    left = {(x, y) for y in range(h) for x in range(w) if f(x, y)}
    for k in rings[:-1]:
        edge = {s for s in left if any((s[0]+a, s[1]+b) not in left for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))}
        for s in edge: p[s] = C[k if k != 'g' else 'y' if (s[0]-1, s[1]) not in left or (s[0], s[1]-1) not in left else 'g']
        left -= edge
    for s in left: p[s] = C[rings[-1]]
    return im
def dots(im, pts, k='w'):
    p = im.load()
    for x, y in pts: p[x, y] = C[k]
    return im
def corners(im, inset=3):
    w, h = im.size; i = inset
    for x, y, a, b in ((i, i, 1, 1), (w-1-i, i, -1, 1), (i, h-1-i, 1, -1), (w-1-i, h-1-i, -1, -1)): dots(im, [(x, y), (x+a, y), (x, y+b)], 'g'); dots(im, [(x, y)], 'w')
    return im
def tip(w, h):  # pointed at both ends like a banner bracket
    return lambda x, y: 0 <= x < w and 0 <= y < h and min(x, w-1-x) >= abs(y-(h-1)/2)
art = {}
art['Panel'] = (corners(plate(24, 24, 3, 'osogp')), 8)          # help box, recipes, boons, results
art['KeyFrame'] = (corners(plate(26, 26, 2, 'ogosp')), 0)        # icon 16 x 16 sits at 5, 5
art['KeyFrameOn'] = (corners(plate(26, 26, 2, 'oygoq')), 0)      # pressed or ready
art['KeyCap'] = (plate(15, 13, 1, 'ogp'), 0)                     # letter under the key frame, overlaps it by 3
art['KeyCapWide'] = (plate(15, 13, 1, 'ogp'), 4)                 # for longer key names
def round_(n): r = n/2; return lambda x, y: (x-r+.5)**2+(y-r+.5)**2 <= (r-.1)**2
art['Rune'] = (plate(22, 22, 0, 'ostop', round_(22)), 0); art['RuneOn'] = (plate(22, 22, 0, 'ogyoq', round_(22)), 0)
link = new(9, 7); dots(link, [(x, 3) for x in range(9)], 'g'); dots(link, [(4, 1), (4, 2), (4, 4), (4, 5), (3, 3), (5, 3)], 'y'); dots(link, [(4, 3)]); art['RuneLink'] = (link, 0)
art['Title'] = (plate(40, 19, 0, 'ogop', tip(40, 19)), 18)       # room name, combination name
bar = plate(282, 15, 0, 'ogop', tip(282, 15)); b = bar.load()
for y in range(4, 11):
    for x in range(14, 268): b[x, y] = C['o' if y in (4, 10) or x in (14, 267) else 'q']
for cx in (7, 274): dots(bar, [(cx, 5), (cx, 6), (cx, 8), (cx, 9), (cx-1, 7), (cx+1, 7)], 'y'); dots(bar, [(cx, 7)])
for x in (77, 140, 141, 204):                                    # quarter marks, so the health is readable
    b[x, 2] = C['w']; b[x, 12] = C['y']
art['BossBar'] = (bar, 0)
art['HealthBar'] = (plate(12, 8, 1, 'osq'), 3)
fill = new(4, 5); f = fill.load()
for x in range(4):
    for y, v in enumerate((255, 232, 205, 176, 138)): f[x, y] = (v, v, v, 255)
art['HealthFill'] = (fill, 0)
info = {}
for n, (im, cut) in art.items(): im.save(f'{out}/{n}.png'); info[n] = {'size': im.size, 'slice': cut}
info['BossBar']['fill'] = [15, 5, 252, 5]; info['KeyFrame']['icon'] = [5, 5, 16, 16]; json.dump(info, open(f'{out}/frames.json', 'w'), indent=1); print(len(art), 'frames')
