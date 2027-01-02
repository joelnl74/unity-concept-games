"""The warrior as a jointed figure: parts are text grids, arms and sword are drawn from joints, so every action is a list of poses.
python warrior.py <out folder>"""
import sys, os, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../pipeline'))
from PIL import Image
from kit import pal, rgb, rows, close_pinholes
CELL = 64; CAN = 96; OFF = 16  # drawn in the mages' 64 pixel cell, saved in a 96 pixel cell so that weapons have room
STEEL = {'0': '2e2436', '1': '4a3d57', '2': '6f627a', '3': '9b8f9f', '4': 'c7bac4', '5': 'f1e6e6', 'a': 'c08868'}  # mauve steel, a warm edge below
def colours(c):
    q = {**pal(c), **{k: rgb(v) for k, v in STEEL.items()}}; q.update({k: tuple(round(v*s) for v in q[k][:3])+(255,) for k, s in (('l', .93), ('m', .86), ('d', .82))}); q['e'] = tuple(round(v*.58) for v in q['d'][:3])+(255,); return q
HELM = {'S': rows('''
...ooooooo...
..o3454332o..
.o344543322o.
.o345543322o.
.o344543321o.
o34444444332o
o45555555543o
o3kkkkkkkkk2o
o333k3k3k322o
.o33k3k3k32o.
.o23k3k3k21o.
..o2333321o..
...ooooooo...'''), 'E': rows('''
...ooooooo...
..o2344432o..
.o234554332o.
.o234554333o.
.o2344443333o
.o2234455555o
.o223kkkkkkko
.o22333k3k32o
.o12233k3k32o
.o12223k3k31o
..o12233321o.
..o11222221o.
...oooooooo..'''), 'N': rows('''
...ooooooo...
..o1233432o..
.o112334432o.
.o112334432o.
o11223344321o
o11122334321o
o11122333221o
o01112233221o
.o011222221o.
.o234444332o.
.o011122211o.
.o123333221o.
..ooooooooo..''')}
PLUME = rows('''
.......oooooo....
.....oolllllloo..
....olllmlllmmmo.
...ollmllmmlmmmdo
..ollmllmdmmdmmdo
..olmllmddoodmmdo
.ollmlmdo..oodmdo
.olmlmmdo....oGgo
.olmlmdo......oo.
oollmmdo.........
olllmddo.........
ommmddo..........
.ooooo...........''')
PLUMEN = rows('''
...ooooo...
..ollllmoo.
.ollmllmmmo
.olmllmmdmo
ollmlmmdmmo
olmllmdmmdo
olmlmmdmddo
olmlmddmdo.
ommlmddmdo.
.ommddmddo.
..oommddo..
....oooo...''')
PAULDRON = {'S': rows('''
..ooooo.
.o23443o
o234554o
o1223221
o2344432
o0122321
.oa2210o
..ooooo.'''), 'E': rows('''
..ooooo..
.o23443o.
o2345543o
o1122221o
o2344432o
o0123221o
.oa2210o.
..ooooo..''')}
TORSO = {'S': rows('''
.oooo.........oooo.
o2344o1333321o3432o
o3455o2445432o4432o
o2344o2344431o3321o
o1233o1233321o2210o
.oooookkkkkkkooooo.
....oo1233210oo....
....obBBgGBBbbo....
....ollmogodmdo....
...ollmdogodmmdo...
...olmddoookdmmo...
...ogggGo.ogGGGo...
....ooooo.oooo.....'''), 'E': rows('''
...oooooooo...
..oed12332o...
..oed134432o..
..oed234554o..
..oed234443o..
..ood123332o..
...oo112221o..
..obBBBBgGBo..
..oledmdddmo..
.olmedmmdemmo.
.ommedmmdedmo.
..oggggoogGGo.
...oooo..ooo..''')}
TORSO['N'] = TORSO['S']
CAPE = {'N': rows('''....ooooooooooo....
....oeeeeeeeeeo....
...oledddddddemo...
...olledddddemdo...
...ollledddemmdo...
..ollmdledemmmmdo..
..ollmdelmmdemmdo..
.omllddmmmmdemmmdo.
.omllddmmmmdemmmdo.
.omllddmlmmdemmmdo.
omllmdemlmmddemmmdo
omllmdemlmmddemmmdo
omllmdemlmmddemmmdo
omllmdemlmmddemmmdo
oggggdemlmmddeGGGGo
.oooogggggggggoooo.
.....ooooooooo.....
...................'''), 'E': rows('''
........oooooo
.......ollmmgo
......ollmmdgo
......olmmdgoo
.....olldmdgoo
.....olmdmdgoo
.....olmdmegoo
....ollmdmgooo
....olmdlmgooo
...ollmdlmgooo
...olmedlmgooo
...olmdlmeggoo
..ollmelmegooo
..olmdlmdegooo
.ollmelmdegoo.
.olmmelmdeggo.
ogggmmeeggGo..
.ooogggggGo...''')}
CAPE['F'] = rows('''
................oooo
.............ooogmmo
...........oogglmmdo
.........ooggllmmmdo
.......ooggllllmmddo
.....ooggllllmmmmdeo
...oogggllllmmmdmdeo
.oogglllllmmmddmddeo
oggllllmmmmddmmmddeo
ogllllmmmmddmmmmdeeo
oglmmmmddmmmmmmddeo.
.oggmmdoogmmmddeeo..
..ooggo..ogmmdeeo...
....oo....oggGGo....
...........oooo.....''')
SHIELD = {'S': rows('''
..ooooooooo..
oogggggggggoo
ogdddddddddGo
ogdddggddddGo
ogddggggdgdGo
ogdddgggddgGo
ogdggggggdgGo
ogdddgggggdGo
ogddgggggddGo
ogdgddggggdGo
ogddddggdgdGo
.ogddggddgGo.
.ogddgdddgGo.
.oggdddddGGo.
..oggdddGGo..
...oggdGGo...
....ogGGo....
.....ooo.....'''), 'E': rows('''
..ooooo
.oggggo
oggddGo
ogdddGo
ogdddGo
ogdgdGo
ogggdGo
ogdggGo
oggggGo
ogggdGo
ogdggGo
ogdgdGo
ogdddGo
.ogddGo
.ogddGo
..oggGo
...ogo.
....o..'''), 'N': rows('''
.oooooooo
ogggggGGo
ogkbbbkGo
ogbBBbkGo
ogb232kGo
ogbBBbkGo
ogb232kGo
ogbBBbkGo
ogbBbbkGo
ogbBbkkGo
ogkbbkkGo
.ogbbkGo.
.ogbkkGo.
..ogkGo..
..oggGo..
...ogo...
....o....''')}
LEG = {'S': rows('''
..o231o.
..o221o.
..o110o.
.o2344o.
.o1332o.
..o110o.
..o231o.
..o341o.
.o1231o.
o2344a1o
oooooooo'''), 'E': rows('''
.o233o...
.o232o...
.o121o...
.o2344o..
.o1332o..
.o0110o..
.o1231o..
.o1341oo.
o01234431
oa1122332
ooooooooo''')}
LEG['N'] = LEG['S']
FRONTLEG = rows('''
.o2333oo....
.o12344432o.
..oo123443o.
....oo2332o.
....o01221o.
....o2341o..
....o2331o..
....o1231oo.
...o1234431o
...oa112233o
...ooooooooo''')
BACKLEG = rows('''
......o2332o
.....o23431o
....o23431o.
...o12332o..
...o0110o...
..o2341o....
.o2331o.....
.o1231o.....
o123443o....
oa11223o....
oooooooo....''')
def swing(g, n):
    """the hem trails n pixels behind the shoulders"""
    k = len(g); return [r[max(0, 0):] for r in ['.'*(n-round(n*(j/k)**1.3))+r+'.'*round(n*(j/k)**1.3) for j, r in enumerate(g)]]
flip = lambda g: [r[::-1] for r in g]
class Draw:
    def __init__(s, col): s.im = Image.new('RGBA', (CAN, CAN)); s.c = col; s.edge = set(); s.keep = set()
    def grid(s, g, x, y):
        p = s.im.load()
        for j, r in enumerate(g):
            for i, ch in enumerate(r):
                if ch == '_' and 0 <= x+i+OFF < CAN: p[x+i+OFF, y+j+OFF] = (0, 0, 0, 0)
                elif ch != '.' and -OFF <= x+i < CAN-OFF and -OFF <= y+j < CAN-OFF: p[x+i+OFF, y+j+OFF] = s.c[ch]
    def dots(s, d, ink=True):
        """a set of pixels with a contour around it"""
        p = s.im.load()
        if ink:
            for x, y in d:
                for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    if (x+a, y+b) not in d and -OFF <= x+a < CAN-OFF and -OFF <= y+b < CAN-OFF: p[x+a+OFF, y+b+OFF] = s.c['o']
        for (x, y), ch in d.items():
            if -OFF <= x < CAN-OFF and -OFF <= y < CAN-OFF: p[x+OFF, y+OFF] = s.c[ch]
    def arm(s, a, b, far=False):
        d = {}; n = max(abs(b[0]-a[0]), abs(b[1]-a[1]), 1)
        for i in range(n+1):
            x, y = round(a[0]+(b[0]-a[0])*i/n), round(a[1]+(b[1]-a[1])*i/n)
            for u, v, ch in ((-1, 0, '4'), (0, 0, '3'), (1, 0, '2'), (-1, 1, '2'), (0, 1, '2'), (1, 1, '1')): d[x+u, y+v] = ch if not far else '12'[ch in '34']
        for u in (0, 1, 2):
            for v in (0, 1, 2): d[b[0]-1+u, b[1]-1+v] = ('433', '332', '221')[v][u] if not far else ('332', '221', '211')[v][u]
        s.dots(d)
    def hammer(s, hand, deg, length=15):
        a = math.radians(deg); ux, uy = math.cos(a), -math.sin(a); nx, ny = -uy, ux; d = {}
        if nx*-.7+ny*-.7 < 0: nx, ny = -nx, -ny
        put = lambda t, w, ch: d.__setitem__((round(hand[0]+ux*t+nx*w), round(hand[1]+uy*t+ny*w)), ch)
        for i in range(-8, length*2): put(i/2, 0, 'B'); put(i/2, .6, 'b' if i % 6 else 'g')
        for i in range(0, 13):
            for w in range(-11, 12): t = length-3+i/2; put(t, w/2, 'g' if abs(w) in (6, 7) else '4' if w > 4 else '3' if w > -3 else '2')
        s.edge = {q for q, c in d.items() if c in '234'}; s.dots(d)
    def chain(s, hand, deg, length):
        a = math.radians(deg); d = {}
        for t in range(2, length):  # links two wide, lit and dark in turn
            x, y = round(hand[0]+math.cos(a)*t), round(hand[1]-math.sin(a)*t); q = t % 5
            d[x, y] = '5' if q < 3 else '2'
            if q < 3: d[(x, y+1) if abs(math.cos(a)) > .7 else (x+1, y)] = '3'
        x, y = round(hand[0]+math.cos(a)*length), round(hand[1]-math.sin(a)*length)
        ux, uy = math.cos(a), -math.sin(a)
        for t, w, c in [(0, i, '4' if abs(i) < 2 else '5') for i in range(-3, 4)]+[(-1, 3, '4'), (-2, 3, '3'), (-1, -3, '4'), (-2, -3, '3'), (1, 0, '4'), (2, 0, '5'), (1, 1, '3'), (1, -1, '4')]: d[round(x+ux*t-uy*w), round(y+uy*t+ux*w)] = c  # a small anchor
        s.edge = set(d); s.dots(d)
    def sword(s, hand, deg, length=17):
        """deg: 0 points right, 90 up. Blade three wide, light falls on its upper left edge."""
        a = math.radians(deg); ux, uy = math.cos(a), -math.sin(a); nx, ny = -uy, ux; d = {}
        if nx*-.7+ny*-.7 < 0: nx, ny = -nx, -ny
        put = lambda t, w, ch: d.__setitem__((round(hand[0]+ux*t+nx*w), round(hand[1]+uy*t+ny*w)), ch)
        for i in range(0, length*3+1):
            t = 3+i/3; k = t-3 > length-3
            for w in ((0,) if t-3 > length-1.3 else (0, .6) if k else (-1, -.5, 0, .5, 1)): put(t, w, '3' if w < -.4 else '4' if w < .4 else '5')
        s.edge = set(d)
        for i in range(-3, 1): put(i*.8, 0, 'B')
        put(-3.2, 0, 'g')
        for w in range(-7, 8): put(2.4, w/2, 'g' if w > -3 else 'G')
        s.dots(d)
def specks(im, ink, only=None, keep=(), least=5):
    """lone coloured pixels that overlapping parts leave behind become outline"""
    p = im.load(); seen = set(); ok = lambda x, y: p[x, y][3] and p[x, y][:3] != ink[:3] and (only is None or p[x, y][:3] in only and (x, y) not in keep)
    for y in range(CAN):
        for x in range(CAN):
            if (x, y) in seen or not ok(x, y): continue
            group = [(x, y)]; seen.add((x, y))
            for u, v in group:
                for a in (-1, 0, 1):
                    for b in (-1, 0, 1):
                        q = (u+a, v+b)
                        if not (only and a and b) and q not in seen and 0 <= q[0] < CAN and 0 <= q[1] < CAN and ok(*q): seen.add(q); group.append(q)
            if len(group) < (3 if only is None else least):
                for q in group: p[q] = ink
    return im
def figure(face, col, p):
    """p: bob, lean (x of the upper body), legs ((dx, dy), (dx, dy)) left and right on the picture, hand, deg, shield (x, y) or None, sway, over: sword in front"""
    w = face == 'W'; f = 'E' if w else face; D = Draw(col); G = (lambda g: flip(g)) if w else (lambda g: g)
    def at(x, g): return CELL-x-max(map(len, g)) if w else x
    b = p.get('bob', 0)-2; l = p.get('lean', 0); y0 = 26+b; sw = p.get('sway', 0); hand = (p['hand'][0], p['hand'][1]-2); sh = p.get('shield'); legs = p.get('legs', ((0, 0), (0, 0)))
    helm = lambda: (D.grid(G(PLUME), at(16+l-max(0, sw), PLUME), y0-6) if f != 'N' else None, D.grid(G(HELM[f]), at(25+l, HELM[f]), y0), D.grid(PLUMEN, 24+l, y0-6+(sw > 1)) if f == 'N' else None)
    def leg():
        if p.get('stance') and f == 'E':
            g = [r.translate(str.maketrans('4321a', '32211')) for r in FRONTLEG]; D.grid(G(g), at(30, g), 45); D.grid(G(BACKLEG), at(18, BACKLEG), 45); return
        for i, x in (((1, 31), (0, 26)) if f == 'E' else ((0, 24), (1, 32))): g = [r.translate(str.maketrans('4321a', '32211' if f == 'E' else '43211')) for r in LEG[f]] if f == 'E' and i == 1 or f != 'E' and legs[i][1] < 0 else LEG[f]; D.grid(G(g), at(x+legs[i][0], g), 45+legs[i][1])
    def hold(front): 
        sx = p['shoulder']; D.arm((sx[0]+l, sx[1]+b), hand, far=not front); getattr(D, p.get('tool', 'sword'))(hand, p['deg'], *([p['length']] if 'length' in p else [])); D.arm(hand, hand, far=not front)
        if front and f != 'N': g = PAULDRON[f]; D.grid(g, sx[0]+l-4, sx[1]+b-4)
    def shield():
        if sh and p.get('brace'): c = (sh[0]+l+5, sh[1]+b+6) if f != 'E' or w else (sh[0]+l+1, sh[1]+b+5); D.arm((31+l, 43+b), c)
        if sh: k = 'S' if w else f; D.grid(SHIELD[k], sh[0]+l, sh[1]+b); D.keep = {(sh[0]+l+OFF+i, sh[1]+b+OFF+j) for j, r in enumerate(SHIELD[k]) for i, ch in enumerate(r) if ch != '.'}
    def cape(g=None):
        g = g or swing(CAPE['E'], round(1.5*sw)); D.grid(G(g), at(29+l-max(map(len, g)), g), 37+b)
    torso = lambda: D.grid(G(TORSO[f]), at((23 if f != 'E' else 25)+l, TORSO[f]), 37+b)
    front = p.get('front'); order = p.get('first')
    if front is not None:  # actions: weapon and shield before or behind the body
        if not front: hold(True)
        if order: shield()
        if f == 'N': leg(); torso(); D.grid(CAPE['N'], 23+l, 37+b); helm()
        else:
            if f == 'E': cape(CAPE['F'] if sw > 1 or p.get('stance') else None)
            leg(); torso(); helm()
        if not order: shield()
        if front: hold(True)
    elif f == 'S': leg(); torso(); helm(); shield(); hold(True)
    elif f == 'N': hold(True) if not p.get('over') else None; shield(); leg(); torso(); D.grid(CAPE['N'], 23+l+(sw > 1), 37+b); helm(); hold(True) if p.get('over') else None
    elif w: hold(False); cape(); leg(); torso(); helm(); shield()
    else: shield(); cape(); leg(); torso(); helm(); hold(True)
    im = specks(specks(close_pinholes(D.im, col['o']), col['o']), col['o'], [col[k][:3] for k in 'lmd'], D.keep, 12 if w else 5)
    return (im, D.edge) if p.get('want_edge') else im
BASE = {'S': dict(shoulder=(25, 42), hand=(21, 48), deg=232, shield=(35, 38)), 'E': dict(shoulder=(31, 43), hand=(36, 48), deg=325, shield=(38, 37)),
        'N': dict(shoulder=(39, 43), hand=(43, 48), deg=308, shield=(17, 38)), 'W': dict(shoulder=(30, 43), hand=(23, 48), deg=215, shield=(21, 38))}
def pose(face, **k): return {**BASE[face], **k}
def idle(face):
    o = []
    for b, s in ((0, 0), (0, 0), (1, 1), (1, 0)): q = pose(face, bob=b, sway=s); q['hand'] = (q['hand'][0], q['hand'][1]+b); o.append(q)
    return o
def walk(face):
    o = []
    for i in range(6):
        u = [1, 0, -1, -1, 0, 1][i]; b = -1 if i in (1, 4) else 0; a = u*3 if face in 'EW' else 0
        up = (0, (0, 0, 0, -1, -3, -1)[i]), (0, (-1, -3, -1, 0, 0, 0)[i])
        legs = ((a, up[0][1]), (-a, up[1][1])) if face in 'EW' else ((0, [1, 1, 0, -1, -3, -1][i]), (0, [-1, -3, -1, 1, 1, 0][i]))
        q = pose(face, bob=b, legs=legs, sway=[1, 2, 1, 1, 2, 1][i]); h = q['hand']; q['hand'] = (h[0]-(u if face in 'EW' else 0), h[1]+b); o.append(q)
    return o
ANGLE = {'E': 0, 'N': 90, 'W': 180, 'S': 270}
def sheet(r):
    o = Image.new('RGBA', (CAN*len(r), CAN))
    for i, f in enumerate(r): o.paste(f, (i*CAN, 0))
    return o
def reach(face, deg, r=10):
    a = math.radians(deg); u = math.sin(a); return (round(32+math.cos(a)*r), round(46-u*r*.62-max(0, u)*7))
SHOULDER = {'S': (27, 43), 'E': (31, 43), 'N': (37, 43), 'W': (33, 43)}
STEP = {'E': (2, 0), 'W': (-2, 0), 'S': (0, 1), 'N': (0, -1)}
def act(face, deg, r=10, **k):
    q = pose(face, shoulder=SHOULDER[face], hand=reach(face, deg, r), deg=deg, front=math.sin(math.radians(deg)) < .5, first=face in 'EN'); q.update(k); return q
def sweep(face):  # back, three cuts through 150 degrees, follow through
    a = ANGLE[face]; d = STEP[face][0]; legs = ((-d, 0), (d, 0)) if face in 'EW' else ((0, 0), (0, 0))
    first = {**act(face, a+95, 8, lean=-d//2), **(dict(hand=(20, 39), deg=155) if face == 'E' else {})}
    o = [first, act(face, a+45, lean=d//2, legs=legs, sway=1, stance=1, bob=1), act(face, a, 11, lean=d, legs=legs, sway=2, stance=1, bob=2), act(face, a-50, lean=d, legs=legs, sway=2, stance=1, bob=2), act(face, a-80, 9, lean=d//2, sway=1)]
    if face == 'N': o[2].update(hand=(47, 37), deg=96, front=True); o[3].update(hand=(47, 40), front=True)
    if face == 'E': o[1].update(hand=(44, 37))
    if face == 'W': o[3].update(hand=(20, 37)); o[4].update(hand=(20, 38), deg=112)
    return o
GUARDED = {'S': (26, 38), 'E': (40, 36), 'N': (19, 31), 'W': (15, 37)}
def guard(face):
    d = STEP[face][0]; base = BASE[face]; o = []
    for i, k in enumerate((.5, 1, 1, 1)):
        x = tuple(round(a+(b-a)*k) for a, b in zip(base['shield'], GUARDED[face])); b = (0, 1, 1, 2)[i]; rest = {'S': 200, 'E': 200, 'N': 330, 'W': 340}[face]
        o.append(pose(face, shield=x, brace=face != 'N', lean=d*(i > 0), stance=i > 0, bob=b+(i > 0), hand={'S': (21, 47), 'E': (19, 48), 'N': (43, 47), 'W': (44, 48)}[face], deg=rest, sway=2*(i > 0), legs=((-2, 0), (2, 0)) if face in 'EW' and i else ((0, 0), (0, 0)), front=face in 'SN', first=face == 'N', shoulder=SHOULDER[face]))
    return o
WIND = {'S': ((20, 45), 135), 'N': ((44, 45), 40), 'E': ((20, 42), 155), 'W': ((44, 42), 25)}
def slam(face):
    a = ANGLE[face]; d = STEP[face][0]; m = -1 if face == 'W' else 1; up = {'S': (108, 13), 'N': (60, 12), 'E': (115, 15), 'W': (65, 15)}[face]
    hit = {'S': (270, (31, 47)), 'N': (97, (45, 35)), 'E': (-20, (41, 44)), 'W': (200, (23, 44))}[face]; side = {'S': (22, 40), 'N': (43, 40), 'E': (29, 38), 'W': (35, 38)}[face]
    h = lambda p, g, n, **k: act(face, g, hand=p, tool='hammer', length=n, **k)
    low = dict(front=True, stance=1, lean=d, legs=((-d, 0), (d, 0)) if face in 'EW' else ((0, 0), (0, 0)))
    return [h(WIND[face][0], WIND[face][1], 13, front=face in 'SN', bob=1, lean=-d//2), h({'E': (22, 36), 'W': (42, 36)}.get(face, (side[0], side[1]-3)), up[0], up[1], front=face in 'SN', bob=-1, lean=-d//2), h(hit[1], hit[0], 15, bob=2, sway=2, **low), h(hit[1], hit[0], 15, bob=1 if face == 'N' else 3, sway=1, **low), h((side[0], 47), hit[0]-20*m if face != 'N' else 60, 13, bob=1, front=True)]
def throw(face):  # the chain itself is drawn by the game between hand and enemy
    a = ANGLE[face]; d = STEP[face][0]; c = lambda g, r, n, **k: act(face, g, r, tool='chain', length=n, **k)
    if face == 'N': n = lambda h, g, l, **k: act(face, g, hand=h, tool='chain', length=l, front=False, **k); return [n((45, 47), -40, 11), n((45, 41), 20, 13), n((47, 36), 87, 18, sway=2), n((47, 37), 87, 16, sway=1), n((44, 41), 60, 11)]
    return [c(a+140, 9, 12, lean=-d//2), c(a+60, 9, 14, lean=0), c(a, 13, 14, lean=d, sway=2, stance=1, bob=1), c(a, 12, 12, lean=d, sway=1, bob=2, stance=1), c(a+20, 8, 11, lean=-d//2, bob=1)]
def spin():
    o = []
    for i in range(8):
        g = 290-i*45; f = 'SSWWNNEE'[i] if i else 'S'; o.append((f, act(f, g, 11, sway=2, bob=i % 2, **(dict(hand=(47, 38), front=True) if i == 5 else {}))))
    return o
CLIPS = {'idle': (idle, [140]*4), 'walk': (walk, [90]*6), 'sweep': (sweep, [90, 45, 45, 60, 210]), 'guard': (guard, [50, 200, 200, 200]), 'slam': (slam, [150, 130, 60, 180, 280]), 'throw': (throw, [90, 70, 120, 120, 100])}
def fall(col):
    a = figure('E', col, pose('E', bob=4, lean=1, deg=300, hand=(37, 51))); D = Draw(col); body = figure('E', col, pose('E', front=False, shield=None, hand=(33, 47), deg=270, length=3)).crop((16+OFF, 20+OFF, 48+OFF, 56+OFF)).transpose(Image.ROTATE_90)
    b = body.load()
    for y in range(body.height):  # the visor is one dark slit
        for x in range(body.width):
            if b[x, y][:3] == col['i'][:3]: b[x, y] = col['k']
            elif x in (17, 18, 19) and b[x, y][:3] == col['k'][:3]: b[x, y] = col['2']
    for y in range(body.height):  # the plume lies under him; beside him it read as an arm
        for x in range(16):
            if x < 4 or b[x, y][:3] in [col[q][:3] for q in 'lmdgG'] or y > (21 if x < 14 else 23) or y < 7: b[x, y] = (0, 0, 0, 0)
    D.im.alpha_composite(body, (14+OFF, 26+OFF)); D.grid(['______oooo', 'ooooooo44o', 'o332o3331o', 'o221o2221o', 'oooooooooo', 'o332o3321o', 'o221o2211o', 'oooooooooo'], 42, 34); D.grid(SHIELD['S'], 38, 41); D.sword((17, 57), 12, 15); D.im = close_pinholes(D.im, col['o'])
    mid = figure('E', col, pose('E', bob=6, lean=-2, deg=335, hand=(34, 53))); return [a, mid, D.im]
def glow(edge, im):
    """the weapon itself in white and grey steps plus one hard line around it: tinted by the game it stays a drawn weapon, not a blur"""
    o = Image.new('RGBA', (CAN, CAN)); p = o.load(); src = im.load()
    for x, y in edge:
        u, v = x+OFF, y+OFF
        if 0 <= u < CAN and 0 <= v < CAN:
            c = src[u, v]; l = .3*c[0]+.59*c[1]+.11*c[2]; k = 255 if l > 205 else 215 if l > 140 else 165 if l > 70 else 110; p[u, v] = (k, k, k, 255)
    for x, y in edge:
        for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            u, v = x+a+OFF, y+b+OFF
            if 0 <= u < CAN and 0 <= v < CAN and not p[u, v][3] and src[u, v][:3] in ((26, 12, 34), (0, 0, 0)): p[u, v] = (120, 120, 120, 255)
    return o
if __name__ == '__main__':
    import json
    O = sys.argv[1]; info = dict(cell=[CAN, CAN], pivot=[48, 72], facings='S E N W', clips={n: ms for n, (_, ms) in CLIPS.items()}, glow='<clip>_<facing>_glow.png, same frames, grey, one for all colours')
    info['clips'].update(spin=[55]*8, fall=[120, 120, 0]); info['hold'] = dict(guard='frames 2 to 4 repeat while the guard is up', fall='last frame stays', throw='frame 3 stays while the chain is out')
    for c in ('violet', 'blue', 'green', 'orange'):
        os.makedirs(f'{O}/{c}', exist_ok=True); col = colours(c)
        for n, (fn, ms) in CLIPS.items():
            for f in 'SENW':
                r = [figure(f, col, {**q, 'want_edge': 1}) for q in fn(f)]; sheet([i for i, e in r]).save(f'{O}/{c}/{n}_{f}.png')
                if c == 'violet' and n != 'guard': os.makedirs(f'{O}/glow', exist_ok=True); sheet([glow(e, i) for i, e in r]).save(f'{O}/glow/{n}_{f}_glow.png')
        r = [figure(f, col, {**q, 'want_edge': 1}) for f, q in spin()]; sheet([i for i, e in r]).save(f'{O}/{c}/spin.png')
        if c == 'violet': sheet([glow(e, i) for i, e in r]).save(f'{O}/glow/spin_glow.png')
        sheet(fall(col)).save(f'{O}/{c}/fall.png')
    for name, mid, half in [(f, ANGLE[f], 62) for f in 'SENW']+[('around', 0, 181)]:  # the cut through the air: grey, tinted by the game
        fr = []
        for k, (r0, r1, v) in enumerate(((27, 41, 235), (30, 42, 200), (35, 42, 130), (39, 42, 70))):
            im = Image.new('RGBA', (112, 112)); p = im.load()
            for y in range(112):
                for x in range(112):
                    dx, dy = x-56, (y-56)/.8; r = math.hypot(dx, dy); a = (math.degrees(math.atan2(-dy, dx))-mid+180) % 360-180
                    if abs(a) > half: continue
                    t = (half-a)/(2*half) if half < 180 else 1; inner = r1-(r1-r0)*min(1, t*1.4)*(1 if half == 181 else min(1, (1-t)*6+.15))
                    if inner <= r <= r1: q = (r-inner)/(r1-inner+.01); p[x, y] = (255, 255, 255, int(v*(1 if q > .7 else .62 if q > .35 else .3)))
            fr.append(im)
        o = Image.new('RGBA', (448, 112)); [o.paste(i, (j*112, 0)) for j, i in enumerate(fr)]; os.makedirs(f'{O}/cut', exist_ok=True); o.save(f'{O}/cut/{name}.png')
    info['cut'] = dict(cell=[112, 112], middle='point on the ground between the feet, 8 pixels higher', ms=[45, 45, 50, 60], starts='second frame of sweep or spin')
    D = Draw(colours('blue')); D.chain((8, 8), 0, 42); D.im.crop((29, 22, 44, 28)).save(f'{O}/chain.png'); D.im.crop((62, 19, 71, 30)).save(f'{O}/chain_hook.png')
    json.dump(info, open(f'{O}/warrior.json', 'w'), indent=1)
