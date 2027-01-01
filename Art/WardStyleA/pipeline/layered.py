"""layered.py <mage> <work folder>: writes one long strip per layer, for aseprite_source.lua to build the layered .aseprite file.
Also proves that the layers stacked together give exactly the exported frames."""
import sys, os; from anim import *; from PIL import ImageFilter
ORDER = ['wand_behind', 'boots', 'robe', 'arms', 'wand', 'hat', 'cleanup']
def kind(g, i, n, seen_robe):
    t = set(''.join(g))
    if i == n-1: return 'hat'
    if len(g) <= 4: return 'boots'
    if len(g) >= 12 and len(g[0]) >= 24: return 'robe'
    if not t & set('dml') or (g == WAND_E): return 'wand' if seen_robe else 'wand_behind'
    return 'arms'
mage, out = sys.argv[1:3]; os.makedirs(out, exist_ok=True); c = pal(mage); dress(mage); strips = {k: [] for k in ORDER}; bad = 0
for clip in CLIPS:
    for f in 'SENW':
        for ly in CLIPS[clip][0](f):
            im = {k: Image.new('RGBA', (CELL, CELL)) for k in ORDER}; seen = False
            for i, (g, at) in enumerate(ly): k = kind(g, i, len(ly), seen); seen |= k == 'robe'; paint(im[k], g, at, c)
            flat = Image.new('RGBA', (CELL, CELL))
            for k in ORDER: flat.alpha_composite(im[k])
            want = frame(ly, c); p, q, r = flat.load(), want.load(), im['cleanup'].load()
            for y in range(CELL):
                for x in range(CELL):
                    if p[x, y] != q[x, y]: r[x, y] = q[x, y]
            n = sum(1 for v in im['cleanup'].getdata() if v[3]); bad = max(bad, n)
            flat.alpha_composite(im['cleanup']); assert flat.tobytes() == want.tobytes(), (clip, f)
            for k in ORDER: strips[k].append(im[k].transpose(Image.FLIP_LEFT_RIGHT) if f == 'W' else im[k])
for k in ORDER: sheet(strips[k]).save(f'{out}/{k}.png')
print(mage, 'layers equal the exported frames; most cleanup pixels in one frame:', bad)
