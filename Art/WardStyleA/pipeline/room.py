"""Puts a room together: redrawn walls (left half, mirrored), code-drawn floor inside the agreed mask."""
import colorsys
from PIL import Image
from floors import floor
def halves(top, low, size, at=224, seam=None):
    """top covers y 0..512, low covers y at..at+512. Join them on row `seam`, or the row where they differ least."""
    w, h = size; c = w//2; L = Image.new('RGB', (c, h)); a, b = top.convert('RGB'), low.convert('RGB')
    if seam is None:
        best = {y: sum(abs(p-q) for p, q in zip(a.crop((0, y-2, c, y+2)).tobytes(), b.crop((0, y-2-at, c, y+2-at)).tobytes())) for y in range(at+8, 504)}
        seam = min(best, key=best.get); print('seam at', seam, best[seam])
    L.paste(a.crop((0, 0, c, seam)), (0, 0)); L.paste(b.crop((0, seam-at, c, h-at)), (0, seam))
    return L
def mirrored(L):
    im = Image.new('RGB', (L.width*2, L.height)); im.paste(L, (0, 0)); im.paste(L.transpose(Image.FLIP_LEFT_RIGHT), (L.width, 0)); return im
def hue(im, box, turn):
    """Turn the hue of the saturated cold pixels (glass, cloth) in box."""
    px = im.load()
    for y in range(box[1], box[3]):
        for x in range(box[0], box[2]):
            h, l, s = colorsys.rgb_to_hls(*(v/255 for v in px[x, y][:3]))
            if s > .3 and .42 < h < .82 and l > .22: px[x, y] = tuple(round(v*255) for v in colorsys.hls_to_rgb((h+turn) % 1, l, s))
def lay(im, box, theme, seed):
    f = floor(box[2]-box[0], box[3]-box[1], theme, seed); im.paste(f.convert('RGB'), box[:2]); return im

def stitch(im, new, x, y, clear=None):
    """Lay a repaired piece over the picture. clear (x0, x1, y0, y1): inside the piece, which part may change."""
    a, b, c, d = clear or (0, new.width, 0, new.height); im.paste(new.crop((a, c, b, d)), (x+a, y+c)); return im
def lum(p): return .3*p[0]+.59*p[1]+.11*p[2]
def each(im, box, fn):
    """Change pixels of box: fn(x, y, (r,g,b), (h,l,s)) gives a new colour or None."""
    px = im.load()
    for y in range(box[1], box[3]):
        for x in range(box[0], box[2]):
            p = px[x, y]; q = fn(x, y, p, colorsys.rgb_to_hls(*(v/255 for v in p)))
            if q: px[x, y] = tuple(max(0, min(255, round(v))) for v in q)
def hls(h, l, s): return tuple(v*255 for v in colorsys.hls_to_rgb(h % 1, l, s))
def dim(im, box, k): each(im, box, lambda x, y, p, c: [v*k for v in p])
def no_red(x, y, p, c):
    """Reddish wood and leaves turn to warm brown: red belongs to warnings."""
    h, l, s = c
    if s > .18 and (h < .04 or h > .93): return hls(.045, l, s*.9)
def no_stain(x, y, p, c):
    """Brown glow painted on stone goes back to plum; the flame and its lamp stay."""
    h, l, s = c
    if (h < .11 or h > .9) and s > .16 and l < .36: return hls(.79, l*.82, .2)
def no_cyan(x, y, p, c):
    h, l, s = c
    if .44 < h < .6 and s > .2 and l > .2: return hls(.76, min(l, .44), .14)
def fill(im, box, theme, seed, k, below=17):
    """Black gaps get a dim stone floor, so that they read as a place in the dark."""
    f = floor(box[2]-box[0], box[3]-box[1], theme, seed).convert('RGB').load()
    each(im, box, lambda x, y, p, c: [v*k for v in f[x-box[0], y-box[1]]] if lum(p) < below else None)
import math, random
def inlay(im, cx, cy, kind, k=1.22, seed=3):
    """A worn stone mark in the floor: the same slabs, a little lighter, with a dark joint around it. Never brighter than 55."""
    R = random.Random(seed); px = im.load(); IN = set()
    for y in range(cy-100, cy+101):
        for x in range(cx-100, cx+101):
            r = math.hypot(x-cx, y-cy); a = math.atan2(y-cy, x-cx)
            if kind == 'sun':                                                 # ring, twelve rays, inner disc
                f = abs(((a/(2*math.pi)*12) % 1)-.5)*2; on = 88 < r <= 95 or r < 20 or 27 < r < 34 or (38 < r < 80 and f < (.78 if int(a/(2*math.pi)*12+12) % 2 else .5)*(80-r)/42)
            else:                                                             # round paving: three rings of wedge stones
                on = False
                for r0, r1, n in ((0, 21, 1), (23, 54, 12), (56, 94, 20)):
                    if r0 <= r <= r1: on = n == 1 or abs(((a/(2*math.pi)*n+.25) % 1)-.5)*2*math.pi*r/n < math.pi*r/n-1.2
            if on: IN.add((x, y))
    worn = [(cx+R.randrange(-90, 90), cy+R.randrange(-90, 90), R.randrange(7, 17)) for _ in range(9)]
    keep = {q for q in IN if all(math.hypot(q[0]-a, q[1]-b) > r+R.uniform(-1, 1) for a, b, r in worn)}
    for x, y in keep:
        edge = (x, y+1) not in keep or (x+1, y) not in keep; lit = (x, y-1) not in keep or (x-1, y) not in keep
        g = .72 if edge else k*1.18 if lit else k; g = min(g, 50/max(1, lum(px[x, y]))); px[x, y] = tuple(round(v*g) for v in px[x, y])
