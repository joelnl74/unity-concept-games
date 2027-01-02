"""The skeleton, drawn bone by bone at game size. Used by models.py.
Canvas 40x36, feet on row 34, dark edge on row 35; the walking cell is the part (8,4)-(32,36)."""
import numpy as np
from PIL import Image
INK = (18, 10, 26); C = {'k': INK, 'w': (243, 215, 199), 'h': (224, 190, 179), 'm': (193, 157, 150), 'd': (147, 117, 119), 'D': (104, 79, 85), 'g': (71, 50, 62), 'r': (197, 105, 80), 'R': (173, 88, 77), 'o': (223, 167, 143)}
NEAR, FAR = ('w', 'h', 'm'), ('m', 'd', 'D')
SIDE = [".hwwwh..", "hwwwwwh.", "mhwwwdwh", "mhhkkhkk", "mmhkkhkk", ".mmhhkhh", "..dhhhhh", "...khkh.", "...mhhm."]
FRONT = [".hwwwh.", "hwwwdwh", "mhwwwhm", "mkkhkkm", "hkkhkkh", ".mhkhm.", "..hhh..", "..khk..", "..mhm.."]
BACK = [".hwwwh.", "hwwwwwh", "hwwwkhh", "mhwwhkm", "mhhhhhm", "dmhhhmd", ".dmmmd.", "..gmg..", "...m..."]
RIBSIDE = [".hwwwh.", "hggggwh", "ghwwhgh", "mggggwm", "gmhhhgm", ".gggmg.", "..gmg.."]
RIBFRONT = [".hh.hh.", "hgghggh", "ghhwhhg", "mgghggm", "ghhwhhg", ".gghgg.", "..gmg.."]
RIBBACK = [".hhwhh.", "hgghggh", "ghhwhhg", "mgghggm", "gmhwhmg", ".gghgg.", "..ghg.."]
PELVIS = ["hmgggmh", "mhhghhm", ".mgkgm."]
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
def line(p, a, b, c):
    n = max(abs(b[0]-a[0]), abs(b[1]-a[1]), 1)
    for t in range(n+1): p.putpixel((round(a[0]+(b[0]-a[0])*t/n), round(a[1]+(b[1]-a[1])*t/n)), (*C[c], 255))
def limb(im, a, b, c, tone=NEAR, end='hand'):
    """two thin bones with thick joints, ending in a hand or a foot"""
    L, M, S = tone; p = new(); line(p, a, b, M); line(p, b, c, M); im = lay(im, p); p = new()
    for x, y in ((b[0], b[1]),): p.putpixel((x, y), (*C[L], 255)); p.putpixel((x+1, y), (*C[M], 255)); p.putpixel((x, y+1), (*C[M], 255))
    x, y = c
    if end == 'hand': Q = [(0, 0, L), (1, 0, M), (0, 1, M), (1, 1, S)]
    elif end == 'foot': Q = [(0, -1, M), (0, 0, S), (1, 0, M), (2, 0, L)]
    else: Q = [(0, -1, M), (-1, 0, M), (0, 0, L), (1, 0, S)]
    for i, j, t in Q:
        if 0 <= x+i < 40 and 0 <= y+j < 36: p.putpixel((x+i, y+j), (*C[t], 255))
    a = np.array(im); q = np.array(p); m = q[..., 3] > 0; e = grow(m) & ~m & (a[..., 3] == 0); a[e] = (*INK, 255); a[m] = q[m]; return Image.fromarray(a)
def sword(im, a, b, wide=1.5):
    """a long tapering blade with rust and old blood, dark guard at the hand a, pale point at b"""
    A = np.array(im); Y, X = np.mgrid[:36, :40]; d = np.array([b[0]-a[0], b[1]-a[1]], float); n = np.hypot(*d); d /= n; t = (X-a[0])*d[0]+(Y-a[1])*d[1]; s = -(X-a[0])*d[1]+(Y-a[1])*d[0]; s = s if d[0] > abs(d[1])*.3 or d[1] < 0 else -s
    w = np.where(t > n-3.5, .35+(wide-.35)*np.clip(n-t, 0, 3.5)/3.5, wide); f = (t >= 2.4) & (t <= n+.3) & (abs(s) <= w); A[grow(f) & ~f] = (*INK, 255)
    for y, x in zip(*np.where(f)):
        k = int(t[y, x]); c = 'w' if s[y, x] < -.7 else 'o'
        if s[y, x] > .9: c = 'd'
        if c == 'o' and k % 4 in (1, 2): c = 'r'
        if c == 'd' and k % 5 == 2: c = 'R'
        if t[y, x] > n-1.2: c = 'w'
        A[y, x] = (*C[c], 255)
    for s0 in (-2.2, -1.2, 0, 1.2, 2.2):
        x, y = round(a[0]+d[0]*1.8-d[1]*s0), round(a[1]+d[1]*1.8+d[0]*s0)
        if 0 <= x < 40 and 0 <= y < 36: A[y, x] = (*(C['D'] if abs(s0) > 2 else (57, 38, 46)), 255)
    return Image.fromarray(A)
def side(head, chest, hip, near, far, sword_arm, free_arm, tip, lead='far'):
    """one pose from the side: legs (hip, knee, foot), arms (shoulder, elbow, hand)"""
    u = lambda q, k: (q[0], q[1]-k); leg = lambda L: (u(L[0], 2), u(L[1], 1), L[2]); arm_ = lambda A: (u(A[0], 2), u(A[1], 1), A[2])
    head, chest, hip, near, far, sword_arm, free_arm = u(head, 0), u(chest, 2), u(hip, 1), leg(near), leg(far), arm_(sword_arm), arm_(free_arm); o = new(); arm = lambda o, A, t: limb(o, *A, t)
    if lead == 'near': o = arm(o, free_arm, FAR)
    o = limb(o, *far, ('h', 'm', 'd'), 'foot')
    if lead == 'far': o = arm(o, sword_arm, ('h', 'm', 'd')); o = sword(o, sword_arm[2], tip); o = hand(o, sword_arm[2])
    o = rows(o, RIBSIDE, *chest); o = rows(o, PELVIS, *hip); o = limb(o, *near, NEAR, 'foot'); o = rows(o, SIDE, *head)
    if lead == 'far': o = arm(o, free_arm, NEAR)
    else: o = arm(o, sword_arm, NEAR); o = sword(o, sword_arm[2], tip); o = hand(o, sword_arm[2])
    return o
def hand(o, p):
    for i, j, t in ((0, 0, 'w'), (1, 0, 'h'), (0, 1, 'h'), (1, 1, 'm')): o.putpixel((p[0]+i, p[1]+j), (*C[t], 255))
    return o
def front(head, chest, hip, legL, legR, armL, armR, tip, back=False):
    u = lambda q, k: (q[0], q[1]-k); leg = lambda L: (u(L[0], 2), u(L[1], 1), L[2]); arm_ = lambda A: (u(A[0], 2), u(A[1], 1), A[2])
    head, chest, hip, legL, legR, armL, armR = (head[0]+1, head[1]), u(chest, 1), u(hip, 1), leg(legL), leg(legR), arm_(armL), arm_(armR); o = new(); o = limb(o, *legL, NEAR, 'toe'); o = limb(o, *legR, ('h', 'm', 'd') if not back else NEAR, 'toe'); S = armR if back else armL; E = armL if back else armR
    if back: o = limb(o, *S, NEAR); o = sword(o, S[2], tip); o = hand(o, S[2])
    o = limb(o, *E, ('h', 'm', 'd')); o = rows(o, RIBBACK if back else RIBFRONT, *chest); o = rows(o, PELVIS, *hip); o = rows(o, BACK if back else FRONT, *head)
    if not back: o = limb(o, *S, NEAR); o = sword(o, S[2], tip); o = hand(o, S[2])
    return o
def poses():
    P = {}
    arms = dict(sword_arm=((21, 20), (22, 23), (23, 25)), free_arm=((15, 19), (12, 22), (13, 25)), tip=(30, 22))
    w = lambda y, near, far, fx=0: side((18, 8+y), (15, 18+y), (14, 25+y), near, far, tuple((a, b+y) for a, b in arms['sword_arm']), tuple((a+(fx if k else 0), b+y) for k, (a, b) in enumerate(arms['free_arm'])), (30, 22+y))
    P['E'] = [w(0, ((15, 28), (14, 31), (10, 34)), ((20, 28), (23, 30), (23, 34))), w(1, ((16, 29), (18, 31), (16, 34)), ((19, 29), (20, 31), (17, 32)), 0), w(0, ((16, 28), (20, 30), (21, 34)), ((19, 28), (15, 31), (11, 34)), -1)]
    P['Ew'] = side((18, 11), (15, 21), (14, 27), ((15, 29), (14, 31), (10, 34)), ((20, 29), (22, 31), (22, 34)), ((15, 21), (11, 21), (10, 16)), ((21, 22), (22, 25), (25, 26)), (14, 6), 'near')
    P['E1'] = side((19, 9), (15, 20), (13, 26), ((14, 28), (11, 31), (6, 34)), ((19, 28), (23, 30), (22, 34)), ((21, 22), (25, 22), (29, 22)), ((15, 20), (11, 21), (9, 24)), (38, 21), 'far')
    P['E2'] = side((19, 11), (15, 21), (13, 27), ((14, 29), (11, 31), (6, 34)), ((19, 29), (23, 31), (22, 34)), ((20, 22), (22, 25), (25, 27)), ((15, 21), (11, 22), (9, 25)), (35, 33), 'far')
    f = lambda y, l, r, tip, a=((15, 19), (13, 22), (12, 25)), b=((25, 19), (27, 22), (27, 25)): front((16, 8+y), (17, 18+y), (17, 25+y), l, r, tuple((p, q+y) for p, q in a), tuple((p, q+y) for p, q in b), (tip[0], tip[1]+y))
    L, R = ((18, 28), (16, 30), (16, 34)), ((22, 28), (24, 30), (24, 34)); up = lambda A, n: (A[0], (A[1][0], A[1][1]-1), (A[2][0], A[2][1]-n)); dn = lambda A: (A[0], (A[1][0], A[1][1]+1), A[2])
    P['S'] = [f(0, L, up(R, 2), (10, 33)), f(1, dn(L), dn(R), (10, 32)), f(0, up(L, 2), R, (10, 33))]
    wl, wr = ((18, 29), (14, 31), (14, 34)), ((22, 29), (26, 31), (26, 34))
    P['Sw'] = front((16, 11), (17, 21), (17, 27), wl, wr, ((15, 22), (11, 22), (10, 17)), ((25, 22), (28, 24), (28, 27)), (13, 6))
    P['S1'] = front((16, 10), (17, 20), (17, 26), wl, wr, ((15, 21), (12, 22), (9, 24)), ((25, 21), (28, 23), (28, 26)), (4, 34))
    P['S2'] = front((16, 11), (17, 21), (17, 27), wl, wr, ((15, 22), (14, 25), (18, 27)), ((25, 22), (28, 24), (28, 27)), (29, 29))
    m = lambda A: tuple((40-x, y) for x, y in A); n = lambda y, l, r, tip: front((16, 8+y), (17, 18+y), (17, 25+y), l, r, ((15, 19+y), (13, 22+y), (12, 25+y)), ((25, 19+y), (27, 22+y), (27, 25+y)), (tip[0], tip[1]+y), True)
    P['N'] = [n(0, L, up(R, 2), (30, 33)), n(1, dn(L), dn(R), (30, 32)), n(0, up(L, 2), R, (30, 33))]
    P['Nw'] = front((16, 11), (17, 21), (17, 27), wl, wr, ((15, 22), (12, 24), (11, 27)), ((25, 22), (29, 22), (29, 17)), (27, 6), True)
    P['N1'] = front((16, 10), (17, 20), (17, 26), wl, wr, ((15, 21), (12, 23), (11, 26)), ((25, 21), (28, 18), (28, 14)), (29, 2), True)
    P['N2'] = front((16, 11), (17, 21), (17, 27), wl, wr, ((15, 22), (12, 24), (11, 27)), ((25, 22), (28, 24), (30, 26)), (37, 33), True)
    # fall: thrown back, on the knees, a heap of bones
    a = side((16, 10), (15, 20), (14, 26), ((15, 28), (14, 31), (12, 34)), ((20, 28), (22, 31), (22, 34)), ((21, 21), (24, 21), (26, 19)), ((15, 21), (12, 21), (10, 18)), (30, 12))
    b = side((15, 14), (15, 23), (14, 28), ((15, 31), (18, 33), (13, 34)), ((20, 31), (23, 32), (22, 34)), ((21, 24), (24, 26), (26, 28)), ((15, 23), (12, 25), (10, 28)), (30, 33))
    def heap(hx, hy, spread):
        o = new(); o = sword(o, (23, 34-spread), (31, 34)); o = limb(o, (11, 33), (14, 32), (17, 34), FAR, 'toe'); o = rows(o, RIBSIDE[:4], 12-spread, 30); o = limb(o, (19, 32), (23, 32), (26, 34), NEAR, 'toe'); o = rows(o, SIDE, hx, hy); return limb(o, (10, 33), (12, 32), (14, 33), NEAR)
    c = new(); c.paste(w(2, ((15, 30), (14, 32), (11, 34)), ((20, 30), (23, 32), (22, 34))).crop((0, 0, 40, 36)), (0, 0)); P['fall'] = [c, a, b, heap(17, 22, 0), heap(18, 24, 1)]
    return P
