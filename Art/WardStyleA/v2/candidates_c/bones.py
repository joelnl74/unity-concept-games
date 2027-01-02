"""The skeleton, bone by bone at game size, in the language of Enemies.png: small skull, hunched back, thick joints,
warm light from the upper left and near-black hollows. Used by models.py.
Canvas 40x36, feet on row 34, dark edge on row 35; the walking cell is the part (8,4)-(32,36)."""
import numpy as np
from PIL import Image
INK = (18, 10, 26); C = {'k': INK, 'w': (240, 214, 196), 'h': (216, 178, 163), 'm': (178, 138, 134), 'd': (130, 98, 110), 'D': (84, 60, 78), 'r': (205, 104, 72), 'R': (150, 72, 66), 'o': (226, 160, 126)}
NEAR, MID, FAR = ('w', 'h', 'm'), ('h', 'm', 'd'), ('m', 'd', 'D')
SIDE = ["..hwwh..", ".hwwwwh.", "hhwwwwwh", "mhhwkkwk", "dmhhkkhk", ".dmhhwhh", "..kkhkhk", "...mhhh."]
FRONT = [".hwwhm.", "hwwwwhm", "hwwhhhm", "hkkhkkm", "hkkwkkd", ".hhkhm.", ".hwhhm.", "..dhd.."]
BACK = [".hwwhm.", "hwwwhhm", "hwwhhhm", "hhhhhmm", "hhhhmmd", ".hhhmd.", "..mkd.."]
RIBSIDE = [".hwwh..", "hkkkwh.", "mwwhkkm", "hkkkwhm", "mwwhkkm", ".kkkwm.", "..hm...", "..mh..."]
RIBFRONT = ["hwwhhmm", "hkkhkkm", "hwwhhmm", "mkkhkkd", ".hwhhm.", "..kmk.."]
RIBBACK = ["hhhwmmm", "hkkhkkm", "hhhwmmm", "mkkhkkd", ".hhwmm.", "..khk.."]
PELVIS = ["whhmm.", "hhhmmd", ".mk.d."]; PELVISFRONT = ["hwhhhmm", "hhkdkmm", ".hk.kd."]
def new(): return Image.new('RGBA', (40, 36))
def grow(m): o = m.copy(); o[1:] |= m[:-1]; o[:-1] |= m[1:]; o[:, 1:] |= m[:, :-1]; o[:, :-1] |= m[:, 1:]; return o
def lay(im, part):
    """a part with its own dark edge over what is already there"""
    a, p = np.array(im), np.array(part); m = p[..., 3] > 0; a[grow(m) & ~m] = (*INK, 255); a[m] = p[m]; return Image.fromarray(a)
def rows(im, R, x, y):
    p = new()
    for j, r in enumerate(R):
        for i, c in enumerate(r):
            if c != '.' and 0 <= x+i < 40 and 0 <= y+j < 36: p.putpixel((x+i, y+j), (*C[c], 255))
    return lay(im, p)
def limb(im, a, b, c, tone=NEAR, end='hand', flip=False, thin=False):
    """two bones of two pixels with a knob at the joint, ending in a hand or a flat foot; the far side of a bone is darker"""
    L, M, S = tone; p = new()
    def put(x, y, t):
        if 0 <= x < 40 and 0 <= y < 36: p.putpixel((x, y), (*C[t], 255))
    for s, e in ((a, b), (b, c)):
        n = max(abs(e[0]-s[0]), abs(e[1]-s[1]), 1); steep = abs(e[1]-s[1]) >= abs(e[0]-s[0])
        for t in range(n+1):
            x, y = round(s[0]+(e[0]-s[0])*t/n), round(s[1]+(e[1]-s[1])*t/n); put(x, y, L if t < n*.45 else M); (not thin or 1 < t < n*.5) and put(x+steep, y+(not steep), S)
    x, y = b
    for i, j, t in ((-1, 0, L), (0, 0, L), (1, 0, M), (0, 1, M), (1, 1, S), (0, -1, L)): put(x+i, y+j, t)
    x, y = c; f = -1 if flip else 1
    if end == 'hand': Q = [(0, 0, L), (1, 0, M), (0, 1, M), (1, 1, S), (-1, 1, M)]
    elif end == 'foot': Q = [(0, -1, M), (1*f, -1, M), (0, 0, S), (1*f, 0, M), (2*f, 0, L), (3*f, 0, M)]
    else: Q = [(-1, 0, M), (0, 0, L), (1, 0, M), (2, 0, S), (0, -1, M), (1, -1, S)]
    for i, j, t in Q: put(x+i, y+j, t)
    return lay(im, p)
def sword(im, a, b, wide=1.5):
    """a broad rusty blade, light along one edge, dark guard at the hand a, point at b"""
    A = np.array(im); Y, X = np.mgrid[:36, :40]; d = np.array([b[0]-a[0], b[1]-a[1]], float); n = np.hypot(*d); d /= n; t = (X-a[0])*d[0]+(Y-a[1])*d[1]; s = -(X-a[0])*d[1]+(Y-a[1])*d[0]; s = s if d[0] > abs(d[1])*.3 or d[1] < 0 else -s
    w = np.where(t > n-3, .4+(wide-.4)*np.clip(n-t, 0, 3)/3, wide); f = (t >= 2.3) & (t <= n+.3) & (abs(s) <= w); A[grow(f) & ~f] = (*INK, 255)
    for y, x in zip(*np.where(f)):
        k = int(t[y, x]); c = 'w' if s[y, x] < -.6 else 'h' if s[y, x] < .5 else 'd'
        if c == 'h' and k % 5 in (1, 2, 3): c = 'r' if k % 5 != 3 else 'o'
        if c == 'd' and k % 4 == 1: c = 'R'
        if t[y, x] > n-1.3: c = 'w'
        A[y, x] = (*C[c], 255)
    for s0 in (-2, -1, 0, 1, 2):
        x, y = round(a[0]+d[0]*1.7-d[1]*s0), round(a[1]+d[1]*1.7+d[0]*s0)
        if 0 <= x < 40 and 0 <= y < 36: A[y, x] = (*C['D'], 255)
    return Image.fromarray(A)
def hand(o, p):
    for i, j, t in ((0, 0, 'w'), (1, 0, 'h'), (0, 1, 'h'), (1, 1, 'm')): o.putpixel((p[0]+i, p[1]+j), (*C[t], 255))
    return o
def side(head, chest, hip, near, far, sword_arm, free_arm, tip, lead='far'):
    """one pose from the side: legs (hip, knee, foot), arms (shoulder, elbow, hand)"""
    o = new()
    if lead == 'near': o = limb(o, *free_arm, FAR)
    o = limb(o, *far, MID, 'foot')
    if lead == 'far': o = limb(o, *sword_arm, MID); o = hand(sword(o, sword_arm[2], tip), sword_arm[2])
    o = rows(o, PELVIS, *hip); o = limb(o, *near, NEAR, 'foot'); o = rows(o, RIBSIDE, *chest); o = rows(o, SIDE, head[0], head[1]+1)
    if lead == 'far': return ball(limb(o, *free_arm, NEAR), free_arm[0])
    o = limb(o, *sword_arm, NEAR); return hand(sword(o, sword_arm[2], tip), sword_arm[2])
def ball(o, p):
    """the near shoulder is a ball of its own"""
    n = new()
    for i, j, t in ((0, 0, 'w'), (1, 0, 'h'), (0, 1, 'h'), (1, 1, 'm')): n.putpixel((p[0]+i, p[1]+j), (*C[t], 255))
    return lay(o, n)
def front(head, chest, hip, legL, legR, armL, armR, tip, back=False):
    o = new(); o = limb(o, *legL, NEAR, 'toe', thin=True); o = limb(o, *legR, MID, 'toe', thin=True); S, E = (armR, armL) if back else (armL, armR)
    if back: o = limb(o, *S, MID, thin=True); o = hand(sword(o, S[2], tip), S[2])
    o = rows(o, PELVISFRONT, *hip); o = rows(o, RIBBACK if back else RIBFRONT, *chest); o = limb(o, *E, NEAR if back else MID, thin=True)
    x, y = chest; o = rows(o, ['hm', 'md'], x+2, y-2); o = rows(o, BACK if back else FRONT, *head)
    if not back: o = limb(o, *S, NEAR, thin=True); o = hand(sword(o, S[2], tip), S[2])
    return o
def poses():
    P = {}; dy = lambda A, n: tuple((x, y+n) for x, y in A)
    SA, FA = ((21, 17), (22, 21), (23, 24)), ((13, 15), (10, 19), (10, 23))
    w = lambda y, near, far, fx=0: side((19, 8+y), (14, 14+y), (14, 22+y), near, far, dy(SA, y), dy((FA[0], (FA[1][0]+(fx > 0), FA[1][1]), (FA[2][0]+fx, FA[2][1])), y), (31, 21+y))
    P['E'] = [w(0, ((14, 23), (16, 28), (10, 34)), ((17, 23), (22, 27), (21, 34))), w(-1, ((14, 22), (15, 28), (13, 34)), ((17, 22), (22, 25), (21, 30)), 1), w(0, ((15, 23), (21, 27), (20, 34)), ((16, 23), (15, 28), (10, 33)), 3)]
    P['Ew'] = side((19, 11), (14, 17), (14, 24), ((14, 26), (15, 30), (10, 34)), ((17, 26), (22, 29), (21, 34)), ((13, 18), (10, 20), (10, 15)), ((21, 20), (23, 24), (26, 26)), (15, 6), 'near')
    P['E1'] = side((19, 9), (13, 15), (12, 22), ((13, 24), (12, 29), (5, 34)), ((17, 24), (22, 28), (21, 34)), ((20, 18), (24, 19), (29, 19)), ((11, 17), (7, 19), (3, 22)), (39, 18), 'far')
    P['E2'] = side((20, 12), (14, 17), (12, 24), ((13, 26), (12, 30), (5, 34)), ((17, 26), (22, 29), (21, 34)), ((21, 21), (24, 24), (26, 27)), ((12, 19), (7, 20), (3, 18)), (35, 33), 'far')
    f = lambda y, l, r, tip, a=((13, 16), (11, 20), (12, 25)), b=((25, 16), (27, 20), (26, 25)): front((16, 8+y), (16, 16+y), (16, 22+y), l, r, dy(a, y), dy(b, y), (tip[0], tip[1]+y))
    L, R = ((17, 24), (15, 28), (15, 34)), ((21, 24), (23, 28), (23, 34)); up = lambda A, n: (A[0], (A[1][0], A[1][1]-1), (A[2][0], A[2][1]-n))
    P['S'] = [f(0, L, up(R, 2), (10, 33)), f(1, L, R, (10, 32)), f(0, up(L, 2), R, (10, 33))]
    wl, wr = ((17, 26), (13, 29), (13, 34)), ((21, 26), (25, 29), (25, 34))
    P['Sw'] = front((16, 11), (16, 19), (16, 25), wl, wr, ((13, 20), (10, 20), (10, 15)), ((25, 20), (27, 23), (27, 26)), (14, 6))
    P['S1'] = front((16, 10), (16, 18), (16, 24), wl, wr, ((13, 19), (11, 21), (9, 24)), ((25, 19), (27, 22), (27, 25)), (4, 34))
    P['S2'] = front((16, 11), (16, 19), (16, 25), wl, wr, ((13, 20), (13, 24), (18, 26)), ((25, 20), (27, 23), (27, 26)), (29, 28))
    n = lambda y, l, r, tip: front((16, 8+y), (16, 16+y), (16, 22+y), l, r, ((13, 16+y), (11, 20+y), (12, 25+y)), ((25, 16+y), (27, 20+y), (26, 25+y)), (tip[0], tip[1]+y), True)
    P['N'] = [n(0, L, up(R, 2), (30, 33)), n(1, L, R, (30, 32)), n(0, up(L, 2), R, (30, 33))]
    P['Nw'] = front((16, 11), (16, 19), (16, 25), wl, wr, ((13, 20), (11, 23), (11, 26)), ((25, 20), (29, 20), (28, 15)), (25, 6), True)
    P['N1'] = front((16, 10), (16, 18), (16, 24), wl, wr, ((13, 19), (12, 22), (11, 25)), ((25, 19), (27, 16), (28, 12)), (30, 2), True)
    P['N2'] = front((16, 11), (16, 19), (16, 25), wl, wr, ((13, 20), (11, 23), (11, 26)), ((25, 20), (27, 23), (30, 25)), (37, 32), True)
    # fall: thrown back, on the knees, a heap of bones
    a = side((15, 10), (13, 17), (14, 24), ((15, 26), (14, 30), (12, 34)), ((18, 26), (22, 29), (22, 34)), ((20, 19), (24, 19), (26, 16)), ((14, 18), (10, 18), (9, 14)), (31, 10))
    b = side((15, 15), (12, 22), (14, 28), ((15, 30), (19, 33), (13, 34)), ((18, 30), (22, 32), (21, 34)), ((20, 24), (24, 27), (26, 29)), ((13, 24), (10, 27), (11, 31)), (31, 33))
    def heap(hx, hy, spread):
        o = new(); o = sword(o, (23, 33-spread), (31, 33)); o = limb(o, (10, 33), (14, 32), (17, 34), FAR, 'toe'); o = rows(o, [".hwhwhm.", "hkhkhkhm", "wkhkhkmd", "hkmkmkmd", "mkmkdkd."], 10-spread, 28); o = limb(o, (18, 32), (22, 32), (26, 34), NEAR, 'toe'); o = rows(o, SIDE, hx, hy); return limb(o, (9, 33), (12, 33), (14, 34), NEAR, 'toe')
    P['fall'] = [w(2, ((14, 25), (16, 29), (10, 34)), ((17, 25), (22, 28), (21, 34))), a, b, heap(16, 22, 0), heap(17, 25, 1)]
    return P
