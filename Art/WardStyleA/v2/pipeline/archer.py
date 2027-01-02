"""The bone archer as a jointed figure: hood, tunic, boots, sleeves and a real bow with limb, string and arrow. Same cells as before.
python -I archer.py <out folder> <ArcherFall.png of before>"""
import sys, math
from PIL import Image
CELL = 64; C = {k: tuple(int(v[i:i+2], 16) for i in (0, 2, 4))+(255,) for k, v in {
    'o': '1a0c22', 'L': 'd08a9c', 'l': '9c4460', 'm': '742c46', 'd': '521f38', 'D': '341730', 'w': 'f3e1c1', 'b': 'cdb498', 'c': '9a7c6c', 'k': '120818',
    '1': '49343e', '2': '7c5b54', '3': 'b08a70', 'W': 'f0c486', 'B': 'c98a50', 'e': '86502f', 'g': 'e6b468', 'a': 'd9dfec'}.items()}
G = lambda t: t.strip('\n').split('\n')
HOOD = {'S': G('''
....ooooo....
...oLLLllo...
..oLlllmmmo..
.oLllmmmmmdo.
.oLlmdddmmdo.
oLlmdwwwbdmdo
oLlmwwwwwbmdo
oLlmwkkwkkmdo
oLlmwkkwkkmdo
.olmdwwwbbdo.
.oomdbkbkddo.
...ooooooo...'''), 'E': G('''
....ooooo.....
..ooLLLLloo...
.oLLlllmmmdo..
.oLllmmmmmmdo.
oLLlmmmmddddo.
oLllmmmdwwwbo.
oLlmmmdwwwwwo.
oLlmmmdwwkkwo.
oLlmmmdwwkkbo.
.olmmmddwwwo..
.oolmmddbkbo..
...oooooooo...'''), 'N': G('''
....ooooo....
...oLLLllo...
..oLlllmmmo..
.oLllmmmmmdo.
.oLlmmmmmmdo.
oLlmmmdmmmmdo
oLlmmmdmmmmdo
oLlmmmdmmmddo
oLlmmmmdmmddo
.olmmmmdmddo.
.oolmmmmddoo.
...ooooooo...''')}
BODY = {'S': G('''
.ooooooooooo.
oLlmmmmmmmmdo
olmmmmwmmmddo
olmmmwwwmmddo
olmmmmwmmmddo
.oeeeegeeeeo.
olmmmdmmmmddo
olmmddmmmmddo
olmmdommmdddo
.ooo..oooooo.'''), 'E': G('''
..oooooooo.
.oLlmmmmdo.
.olmmmmmdo.
.olmmmwmdo.
.olmmmmmdo.
.oeeeeegeo.
.olmmdmmdo.
olmmddmmmdo
olmmdommddo
.ooo..oooo.''')}
BODY['N'] = BODY['S']
CAPE = {'N': G('''
..ooooooooooo..
.oLlmmmmmmmddo.
.oLlmmmmmmmddo.
.oLlmmmwmmmddo.
.oLlmmwwwmmddo.
.olmmmmwmmmddo.
oLlmmdmwmdmmddo
olmmmdmmmdmmddo
olmmddmmmdmmddo
olmmdoommdoomdo
.ooo..ooo..ooo.'''), 'S': G('''
.ooooooooooooo.
.oldddddddddDo.
oldddddddddddDo
oldddddddddddDo
olddddddddddDDo
oldddddddddDDDo
.odoo.....ooDo.
..o.........o..'''), 'E': G('''
....oooo
...oLlmd
..oLlmmd
..olmmdd
.oLlmmdd
.olmmddD
oLlmmddD
olmmddDo
olmdoDo.
.oo..o..''')}
BOOT = {'S': G('''
o12o.
o12o.
o23o.
o233o
ooooo'''), 'E': G('''
.o12o.
.o12o.
.o23o.
.o2333o
.oooooo''')}
QUIVER = G('''
.oo.oo..
owaowao.
oowoowoo
.oeBBeo.
.oeBBeo.
..oeBeo.
..oeBeo.
...ooo..''')
flip = lambda g: [r.ljust(max(map(len, g)), '.')[::-1] for r in g]
class Draw:
    def __init__(s): s.im = Image.new('RGBA', (CELL, CELL)); s.p = s.im.load()
    def put(s, x, y, ch):
        if 0 <= x < CELL and 0 <= y < CELL: s.p[x, y] = C[ch]
    def grid(s, g, x, y):
        for j, r in enumerate(g):
            for i, ch in enumerate(r):
                if ch != '.': s.put(x+i, y+j, ch)
    def dots(s, d):
        for x, y in d:
            for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                if (x+a, y+b) not in d: s.put(x+a, y+b, 'o')
        for (x, y), ch in d.items(): s.put(x, y, ch)
    def arm(s, a, b, far=False):
        n = max(abs(b[0]-a[0]), abs(b[1]-a[1]), 1); d = {}
        for i in range(n+1):
            x, y = round(a[0]+(b[0]-a[0])*i/n), round(a[1]+(b[1]-a[1])*i/n)
            if far: d[x, y-1] = 'l'; d[x, y] = 'd'; continue
            for v, ch in ((0, 'L'), (1, 'm'), (2, 'd')): d[x, y+v-1] = ch; d.setdefault((x+1, y+v-1), 'm' if v < 2 else 'd')
        for u in (0, 1):
            for v in (0, 1): d[b[0]+u, b[1]+v-1] = ('wb', 'bc')[v][u] if not far else 'c'
        s.dots(d)
    def bow(s, grip, deg, pull=None, arrow=True, R=12, bend=5):
        """deg: where the arrow points. pull: pixels the string is drawn back, None = at rest"""
        a = math.radians(deg); ux, uy = math.cos(a), -math.sin(a); nx, ny = -uy, ux; d = {}; back = bend+(0 if pull is None else pull*.22); Q = R-(0 if pull is None else pull*.12)
        at = lambda t, w: (round(grip[0]+ux*t+nx*w), round(grip[1]+uy*t+ny*w)); lit = lambda w: (w < 0) == (nx*-.5+ny*-1 < 0)
        for i in range(-40, 41):
            t = i/40; b = -back*t*t; w = Q*t; out = 'e' if abs(i) < 7 else 'W' if (ny*t < 0) else 'B'
            d[at(b, w)] = out
            if abs(i) < 30: d.setdefault(at(b-.9, w), 'e')
        for t in (-1, 1): d[at(-back+1, Q*t+t)] = 'w'
        tips = [at(-back, -Q), at(-back, Q)]; nock = at(-pull, 0) if pull is not None else at(-back, 0); s.dots(d)
        for t in tips:
            n = max(abs(nock[0]-t[0]), abs(nock[1]-t[1]), 1)
            for i in range(1, n+1): s.put(round(t[0]+(nock[0]-t[0])*i/n), round(t[1]+(nock[1]-t[1])*i/n), 'w' if pull is not None else 'b')
        if arrow and pull is not None:
            q = {}
            for i in range(int(-pull), 8): q[at(i, 0)] = 'b'
            for t, w in ((8, 0), (9, 0), (7, 1), (7, -1)): q[at(t, w)] = 'a'
            s.dots(q)
        return nock
def figure(f, bob=0, lean=0, legs=((0, 0), (0, 0)), grip=None, deg=0, pull=None, arrow=True, sway=0, hand=None, front=True, hurt=False):
    w = f == 'W'; k = 'E' if w else f; D = Draw(); F = flip if w else (lambda g: g); y = 29+bob
    def at(x, g): return CELL-x-max(map(len, g)) if w else x
    m = lambda q: (63-q[0], q[1]) if w else q
    def put(g, x, y): g = F(g); D.grid(g, at(x, g), y)
    grip, hand = m(grip), m(hand) if hand else None; deg = 180-deg if w else deg; sh = m((30+lean, 42+bob)) if k == 'E' else (26+lean, 42+bob); sh2 = m((33+lean, 42+bob)) if k == 'E' else (37+lean, 42+bob)
    near, far = (sh, sh2) if k == 'E' else (sh2, sh)
    def weapon():
        n = D.bow(grip, deg, pull, arrow); h = hand or n
        if k == 'N' and deg < 120:  # both elbows beside the hood
            D.arm((38+lean, 42), (42+lean, 35)); D.arm((42+lean, 35), (grip[0]+1, grip[1]+2)); e = (20+lean, 37); D.arm((26+lean, 43), e); D.arm(e, (25+lean, 32) if pull else (22+lean, 31)); return
        if k != 'E' and abs(grip[0]-far[0]) < abs(grip[0]-near[0]): a, b = far, near
        else: a, b = (far, near) if k == 'E' else (near, far)
        D.arm(a, grip, far=k == 'E')
        if pull is not None and k != 'N':  # elbow up and back, hand at the cheek
            e = (b[0]+(n[0]-b[0])*.2, b[1]) if k == 'S' else (b[0]-(5 if not w else -5), b[1]-1); e = tuple(map(round, e)); D.arm(b, e); D.arm(e, n)
        elif pull is not None or hand: D.arm(b, h)
    if not front: weapon()
    if k == 'S': D.grid(CAPE['S'], 24+lean-sway, 41+bob)
    if k == 'S': D.grid(QUIVER, 36+lean, 33+bob)
    if k == 'E': put(CAPE['E'], 22+lean-sway, 40+bob); put(QUIVER, 19+lean, 35+bob)
    for i, x in (((1, 31), (0, 26)) if k == 'E' else ((0, 26), (1, 33))):
        g = BOOT[k if k == 'E' else 'S']; g = [r.translate(str.maketrans('23', '12')) for r in g] if k == 'E' and i == 1 else g; put(g, x+legs[i][0], 50+legs[i][1])
    put(BODY[k], (25 if k != 'E' else 26)+lean, 40+bob)
    if k == 'N': D.grid(CAPE['N'], 24+lean+sway, 40+bob); D.grid([r for r in QUIVER], 33+lean, 36+bob)
    put([r.translate(str.maketrans('k', 'g')) if j == 8 - (k == 'E') and pull is not None else r for j, r in enumerate(HOOD[k])], 25+lean*(2 if hurt else 1), y)
    if front: weapon()
    return D.im
def walk(f):
    o = []
    for i in range(6):
        u = (1, 0, -1, -1, 0, 1)[i]; b = -1 if i in (1, 4) else 0
        legs = ((u*3, (0, 0, 0, -1, -3, -1)[i]), (-u*3, (-1, -3, -1, 0, 0, 0)[i])) if f in 'EW' else ((0, (1, 1, 0, -1, -3, -1)[i]), (0, (-1, -3, -1, 1, 1, 0)[i]))
        g = {'S': ((45, 45), 0), 'N': ((18, 45), 180), 'E': ((43, 45), 350), 'W': ((43, 45), 350)}[f]
        o.append(figure(f, bob=b, legs=legs, sway=(0, 1, 1, 0, 1, 0)[i], grip=(g[0][0]-(u if f in 'EW' else 0), g[0][1]+b), deg=g[1], front=f != 'N', hand=(33+u*2, 48+b) if f in 'EW' else (21, 47+b) if f == 'S' else (40, 47+b)))
    return o
AIM = {'S': ((23, 50), 240, 13), 'N': ((35, 25), 84, 11), 'E': ((45, 41), 2, 13), 'W': ((45, 41), 2, 13)}
def shots(f):
    g, a, p = AIM[f]; step = ((-2, 0), (3, 0)) if f in 'EW' else ((-1, 0), (1, 0)); k = dict(deg=a, legs=step, front=f != 'N')
    back = {'S': (40, 41), 'N': (25, 45), 'E': (27, 42), 'W': (27, 42)}[f]
    return [figure(f, grip=g, pull=5, **k), figure(f, grip=g, pull=p, lean=-1, **k), figure(f, grip=g, lean=1, hand=back, sway=1, **k), figure(f, grip=(g[0], g[1]+2), hand=back, **k)]
def hit(f):
    g = {'S': (46, 41), 'N': (17, 41), 'E': (45, 46), 'W': (45, 46)}[f]
    return figure(f, bob=1, lean=-2, hurt=True, grip=g, deg={'S': 25, 'N': 155}.get(f, 22), front=f != 'N', hand={'S': (19, 41), 'N': (43, 41)}.get(f, (22, 43)), legs=((-1, 0), (3, 0)) if f in 'EW' else ((-1, 0), (1, 0)))
if __name__ == '__main__':
    S = Image.new('RGBA', (CELL*11, CELL*4))
    for r, f in enumerate('SWEN'):
        for i, im in enumerate(walk(f)+shots(f)+[hit(f)]): S.paste(im, (i*CELL, r*CELL))
    S.save(sys.argv[1]+'/Archer.png')
    F = Image.open(sys.argv[2]).convert('RGBA')  # the heap on the ground stays, the way down is the new figure
    for i, k in enumerate((dict(bob=1, lean=-2, grip=(43, 46), deg=350, legs=((-1, 0), (3, 0))), dict(bob=4, lean=-1, grip=(44, 49), deg=335, legs=((-2, 0), (3, 0))), dict(bob=9, lean=1, grip=(45, 52), deg=310))):
        im = figure('E', hand=(25, 46+k['bob']), **k); im.paste((0, 0, 0, 0), (0, 56, 64, 64)); q = im.load()
        for x in range(CELL):
            if q[x, 55][3]: q[x, 55] = C['o']
        F.paste(im, (i*CELL, 0))
    F.save(sys.argv[1]+'/ArcherFall.png')
