"""Figures made of bones, plates and grids, for the enemies. One letter per pixel; the contour is added at the end."""
from PIL import Image
from kit import rgb
BONE = dict(H='dcc6ae', B='b09888', K='7c6672', D='4e3c58', o='1a0c22', k='0c0712', e='f2b04a',
            l='d4d8e4', r='7e86a4', R='565a7c', w='6b3f2a')
class Fig:
    def __init__(s, w, h): s.w, s.h, s.p = w, h, {}
    def put(s, x, y, c):
        if c == '_': s.p.pop((x, y), None)
        elif c != '.': s.p[x, y] = c
    def grid(s, g, x, y):
        for j, row in enumerate(g):
            for i, c in enumerate(row): s.put(x+i, y+j, c)
        return s
    def over(s, t, dx=0, dy=0, line=True):
        """Put figure t on top. With line, ink separates it from what lies below."""
        t = {(x+dx, y+dy): c for (x, y), c in t.p.items()}
        if line:
            for (x, y) in t:
                for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    q = (x+a, y+b)
                    if q in s.p and q not in t: s.p[q] = 'o'
        s.p.update(t); return s
    def flip(s):
        f = Fig(s.w, s.h); f.p = {(s.w-1-x, y): c for (x, y), c in s.p.items()}; return f
    def relight(s, pairs):
        """After a flip: swap light and dark ends of the named ramps."""
        m = dict(pairs); s.p = {q: m.get(c, c) for q, c in s.p.items()}; return s
    def image(s, pal):
        im = Image.new('RGBA', (s.w, s.h)); px = im.load(); full = dict(s.p)
        for (x, y) in s.p:
            for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                if (x+a, y+b) not in full: full[x+a, y+b] = 'o'
        cut = [q for q in full if not (0 <= q[0] < s.w and 0 <= q[1] < s.h)]
        for (x, y), c in full.items():
            if (x, y) not in cut: px[x, y] = rgb(pal[c])
        im.info['cut'] = len([q for q in cut if q in s.p]); return im
def line(a, b):
    (x0, y0), (x1, y1) = a, b; n = max(abs(x1-x0), abs(y1-y0), 1)
    return [(int(x0+(x1-x0)*i/n+.5), int(y0+(y1-y0)*i/n+.5)) for i in range(n+1)]
def limb(f, pts, tones='HBK', knob=True):
    """Two-pixel bone along the points, light on the upper left, a knob at every joint."""
    t = Fig(f.w, f.h); hi, mid, lo = tones
    for a, b in zip(pts, pts[1:]):
        steep = abs(b[1]-a[1]) >= abs(b[0]-a[0])
        for x, y in line(a, b):
            t.put(x, y, mid); t.put(x+(1 if steep else 0), y+(0 if steep else 1), lo)
    if knob:
        for x, y in pts[1:-1]: t.put(x, y, hi); t.put(x+1, y, mid); t.put(x, y+1, mid); t.put(x+1, y+1, lo)
    return t
def ball(w, h, cx, cy, rx, ry, ramp='HBKD', cut=(-.75, .15, .95)):
    """Shaded ellipse in clean steps, light from the upper left. cut: where the tones change, -1.4 lit .. 1.4 dark."""
    f = Fig(w, h)
    for y in range(int(cy-ry)-1, int(cy+ry)+2):
        for x in range(int(cx-rx)-1, int(cx+rx)+2):
            a, b = (x-cx)/(rx+.35), (y-cy)/(ry+.35)
            if a*a+b*b <= 1: v = a+b; f.put(x, y, ramp[sum(v > c for c in cut[:len(ramp)-1])])
    return f
def tube(w, h, pts, r, ramp='HBKD'):
    """Thick limb of plates: balls along the line, shaded as one piece across its width."""
    f = Fig(w, h); far = {}
    for (a, b) in zip(pts, pts[1:]):
        for cx, cy in line(a, b):
            for y in range(int(cy-r)-1, int(cy+r)+2):
                for x in range(int(cx-r)-1, int(cx+r)+2):
                    d = ((x-cx)**2+(y-cy)**2)**.5
                    if d <= r+.3 and d <= far.get((x, y), (99,))[0]: far[x, y] = (d, (x-cx+(y-cy)*.6)/max(r, 1))
    for (x, y), (_, v) in far.items(): f.put(x, y, ramp[min(len(ramp)-1, sum(v > c for c in (-.45, .35, .9)))])
    return f
def arc(w, h, cx, cy, r, half, face, tones='wW'):
    """A bow: limbs of `half` pixels to both sides of the grip at cx,cy, belly towards `face` (dx,dy)."""
    f = Fig(w, h); dx, dy = face
    for t in range(-half, half+1):
        bend = round(r*(t/half)**2)
        x, y = (cx-dx*bend, cy+t) if dx else (cx+t, cy-dy*bend)
        f.put(x, y, tones[0] if abs(t) > 1 else 'w'); f.put(x-(dx if dx else 0), y-(dy if dy else 0), tones[1])
    return f
