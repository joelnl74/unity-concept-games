"""The skeleton: crouched, big skull, rusty knife. Cells 40x36, feet on row 34, centre column 20.
Rows S W E N. walk(0..2), raised, swing 0..3 (raised, cut, follow-through, recover), fall."""
import sys
from foekit import *
W, H = 40, 36
NEAR, FAR = 'HBK', 'KKD'
LOW = 2                    # how far the trunk sits below the first draft: he stands 26 px, two thirds of a mage with hat and wand
SKULL = {
'S': ["..BHHBB..", ".BHHHBBK.", "BHHHBBBBK", "BHBBBBBBK", "BkkBBkkBK", "KkkBBkkKK", ".KBkkBKK.", "..BBBBK..", "..BkBkK.."],
'E': ["..BHHBB..", ".BHHHHBB.", "BHHHBBBBB", "BHHBBBBBB", "KBBBBkkBk", "KKBBBkkBk", ".KKBBBBkB", "...KBBBB.", "...KkBkB."],
'N': ["..BHHBB..", ".BHHHBBK.", "BHHBBBBKK", "BBBBBBBKK", "BBBBBBKKK", "KBBBBKKKD", ".KKBKKKD.", "..KKKDD..", "...DDD..."]}
RIBS = {
'S': ["HBBBBBK", "kkkBkkk", "HBBBBBK", ".kkBkk.", ".BBBBK.", "...B..."],
'E': [".HBBBB.", "HBkkkkB", "BBBBBBk", "Kkkkk..", ".BBBBK.", "..K...."],
'N': ["HBBHBBK", "kkkHkkk", "BBBHBKK", ".kkHkk.", ".BBHBK.", "...B..."]}
HIPS = {'S': [".HBBBK.", "BBkBkKK", ".K...D."], 'E': ["HBBK", "BkBK", ".KD."], 'N': [".HBBBK.", "BBBBKKK", ".K.K.D."]}
def skull(d, hot=False):
    g = SKULL[d]
    if hot and d != 'N': g = g[:5] + ['KeeBBeeKK' if d == 'S' else 'KKBBBeeBk'] + g[6:]
    return Fig(W, H).grid(g, 0, 0)
def foot(f, x, y, d, t):
    f.grid([t[0]+t[1]+t[1]+t[2]] if d == 'E' else [t[1]+t[1]+t[2]], x if d == 'E' else x-(0 if d == 'S' else 0), y)
def leg(pts, d, t=NEAR):
    (a, b), (c, e), q = pts; pts = [(a, b+LOW), (c, e+LOW//2), q]
    f = limb(Fig(W, H), pts[:-1]+[(pts[-1][0], pts[-1][1]-1)], t); foot(f, pts[-1][0]-(1 if d != 'E' else 0), pts[-1][1], d, t); return f
def arm(pts, t=NEAR):
    pts = [(x, y+LOW) for x, y in pts]
    f = limb(Fig(W, H), pts, t); x, y = pts[-1]
    for a in (0, 1):
        for b in (0, 1): f.put(x+a, y+b, t[a+b] if a+b < 2 else t[2])
    return f
def knife(x, y, dx, dy, n=8, grip=True):
    """Grip at x,y. Broad rusty blade: light edge, rust in the middle, pointed."""
    y += LOW; f = Fig(W, H); m = max(abs(dx), abs(dy)); ux, uy = dx/m, dy/m; flat = abs(dx) >= abs(dy)
    for k in range(-1, n+1):
        X, Y = round(x+ux*k), round(y+uy*k); q = (X, Y+1) if flat else (X+1, Y)
        if k < 1:
            if grip: f.put(X, Y, 'w'); f.put(*q, 'w')
        elif k == n: f.put(X, Y, 'l')
        else: f.put(X, Y, 'l'); f.put(*q, 'r' if k > 1 else 'R')
    return f
def body(f, d, rib, hip):
    rib, hip = (rib[0], rib[1]+LOW), (hip[0], hip[1]+LOW)
    sp = limb(Fig(W, H), [(rib[0]+3, rib[1]+5), (hip[0]+(3 if d != 'E' else 1), hip[1])], 'BBK', False)
    f.over(sp, line=False); f.over(Fig(W, H).grid(HIPS[d], *hip)); f.over(Fig(W, H).grid(RIBS[d], *rib))
def pose(d, k):
    """k: w0 w1 w2 (walk), s0 raised, s1 cut, s2 follow-through, s3 recover"""
    f = Fig(W, H); hot = k == 's0'
    if d == 'E':
        up = dict(w0=0, w1=-1, w2=0, s0=0, s1=1, s2=2, s3=0)[k]; fw = dict(s0=-1, s1=3, s2=3).get(k, 0)
        near, far = dict(w0=([(18,25),(21,28),(23,34)], [(17,25),(17,29),(12,33)]), w1=([(18,24),(20,28),(18,34)], [(17,24),(20,28),(16,31)]),
                         w2=([(18,25),(18,29),(13,33)], [(17,25),(21,28),(23,34)]), s0=([(18,25),(21,29),(21,34)], [(16,25),(15,29),(11,34)]),
                         s1=([(20,26),(25,29),(25,34)], [(18,26),(15,30),(10,34)]), s2=([(20,27),(25,30),(25,34)], [(18,27),(14,31),(9,34)]),
                         s3=([(18,25),(21,29),(21,34)], [(16,25),(15,29),(12,34)]))[k]
        rib, hip, sk = (17+fw, 17+up), (16+min(fw, 2), 23+up), (20+fw, 8+up)
        sh = (rib[0]+1, rib[1]+1); fs = (rib[0]+5, rib[1]+2)
        fa = dict(w0=[fs,(21,23),(19,26)], w1=[fs,(22,23),(21,26)], w2=[fs,(23,23),(22,26)], s0=[fs,(24,22),(27,20)],
                  s1=[fs,(18,22),(14,21)], s2=[fs,(18,24),(14,23)], s3=[fs,(24,22),(27,23)])[k]
        na = dict(w0=[sh,(16,23),(22,24)], w1=[sh,(16,22),(22,23)], w2=[sh,(16,23),(23,23)], s0=[sh,(13,18),(12,14)],
                  s1=[sh,(25,21),(29,20)], s2=[sh,(24,24),(27,26)], s3=[sh,(15,22),(20,25)])[k]
        kn = dict(w0=(24,24,5,-3,5), w1=(24,23,5,-3,5), w2=(25,23,5,-3,5), s0=(12,13,1,-7,7), s1=(30,20,8,0,8), s2=(28,26,6,4,8), s3=(21,25,5,3,7))[k]
        f.over(arm(fa, FAR)); f.over(leg(far, 'E', FAR)); body(f, 'E', rib, hip); f.over(leg(near, 'E'))
        f.over(skull('E', hot), sk[0], sk[1]+LOW); f.over(knife(*kn)); f.over(arm(na)); return f
    up = dict(w0=0, w1=-1, w2=0, s0=0, s1=1, s2=2, s3=0)[k]
    walk = dict(w0=([(17,25),(15,29),(15,34)], [(22,25),(23,28),(22,31)]), w1=([(17,24),(15,29),(16,34)], [(22,24),(24,29),(23,34)]), w2=([(17,25),(15,28),(16,31)], [(22,25),(24,29),(24,34)]))
    wide = ([(17,26),(13,29),(13,34)], [(22,26),(26,29),(26,34)])
    L, R = walk.get(k, ([(17,25),(14,29),(15,34)], [(22,25),(25,29),(24,34)]) if k in ('s0', 's3') else wide)
    rib, hip, sk = (16, 17+up), (16, 23+up), (15, 8+up)
    ls, rs = (16, 18+up), (22, 18+up)
    if d == 'S':     # his right hand, on our left, holds the knife
        ka = dict(w0=[ls,(12,21),(13,25)], w1=[ls,(12,21),(12,24)], w2=[ls,(12,21),(12,23)], s0=[ls,(12,20),(10,14)], s1=[ls,(12,21),(12,23)], s2=[ls,(15,23),(20,25)], s3=[ls,(12,22),(13,26)])[k]
        kn = dict(w0=(13,26,-3,5,6), w1=(12,25,-2,5,6), w2=(12,24,-2,5,6), s0=(10,13,0,-7,7), s1=(11,24,-4,7,8), s2=(21,26,8,2,8), s3=(13,27,-2,5,5))[k]
        fa = dict(w0=[rs,(25,21),(25,24)], w1=[rs,(25,21),(25,25)], w2=[rs,(25,21),(24,26)], s0=[rs,(26,20),(27,23)], s1=[rs,(26,21),(28,23)], s2=[rs,(26,22),(28,24)], s3=[rs,(25,21),(25,25)])[k]
        f.over(leg(L, 'S')); f.over(leg(R, 'S', 'BKD')); body(f, 'S', rib, hip); f.over(arm(fa, 'BKD'))
        if k == 's0': f.over(knife(*kn)); f.over(arm(ka)); f.over(skull('S', hot), sk[0], sk[1]+LOW)
        else: f.over(skull('S', hot), sk[0], sk[1]+LOW); f.over(knife(*kn)); f.over(arm(ka))
        return f
    ka = dict(w0=[rs,(26,21),(25,24)], w1=[rs,(26,21),(26,24)], w2=[rs,(26,21),(26,25)], s0=[rs,(26,20),(27,14)], s1=[rs,(26,17),(25,12)], s2=[rs,(24,15),(16,11)], s3=[rs,(26,22),(25,26)])[k]
    kn = dict(w0=(26,25,3,5,6), w1=(27,25,2,5,6), w2=(27,26,2,5,6), s0=(27,13,1,-7,7), s1=(25,11,-2,-8,9), s2=(11,12,-8,-6,8), s3=(27,26,4,4,6))[k]
    fa = dict(w0=[ls,(13,21),(13,25)], w1=[ls,(13,21),(13,24)], w2=[ls,(13,21),(14,24)], s0=[ls,(12,20),(11,23)], s1=[ls,(12,21),(10,23)], s2=[ls,(12,22),(11,25)], s3=[ls,(13,21),(13,24)])[k]
    f.over(knife(*kn, grip=k != 's2')); f.over(arm(ka, 'BKD')); f.over(leg(L, 'N')); f.over(leg(R, 'N', 'BKD')); body(f, 'N', rib, hip); f.over(arm(fa)); f.over(skull('N'), sk[0], sk[1]+LOW)
    if k == 's2': f.over(Fig(W, H).grid(['.HB...', 'HBKHH.', '.KKBBH', '...KKB'], 10, 12))  # fist and forearm come out from behind the skull
    return f
def get(d, k):
    """West is a mirror with the light put back on the upper left."""
    if d != 'W': return pose(d, k).image(BONE)
    f = pose('E', k).flip(); g = Fig(W, H); g.p = f.p
    return relit(g).image(BONE)
def relit(f):
    """Mirror images carry their light on the right: in every bone run, move light tones to the left end."""
    rank = {'H': 0, 'B': 1, 'K': 2, 'D': 3}; out = dict(f.p)
    for y in range(f.h):
        run = []
        for x in range(f.w+1):
            if f.p.get((x, y)) in rank: run.append(x)
            elif run:
                for X, c in zip(run, sorted((f.p[x2, y] for x2 in run), key=rank.get)): out[X, y] = c
                run = []
    g = Fig(f.w, f.h); g.p = out; return g
def falls():
    """Five pictures, cells 24 x 32, ground on row 25. He comes apart: knees, ribs, skull last."""
    out = Image.new('RGBA', (120, 32))
    def F(): return Fig(24, 32)
    def bone(pts, t=NEAR): return limb(F(), pts, t)
    def g(grid, x, y): return F().grid(grid, x, y)
    f = F()
    f.over(bone([(9,17),(6,20),(6,24)])).over(bone([(13,17),(16,20),(16,24)], 'BKD')).over(g(HIPS['S'], 8, 15)).over(g(RIBS['S'], 8, 10))
    f.over(bone([(8,11),(4,10),(3,6)])).over(bone([(14,11),(18,11),(20,7)], 'BKD')).over(g(SKULL['S'], 8, 1)).over(knife(1, 10, 0, 1, 6)); a = [f]; sword = lambda: knife(8, 22, -1, 0, 7)
    f = F().over(sword())
    f.over(bone([(9,21),(4,20),(3,24)])).over(bone([(14,21),(18,20),(19,24)], 'BKD')).over(g(HIPS['S'], 8, 19)).over(g(RIBS['S'], 8, 14))
    f.over(bone([(7,15),(3,14),(2,10)])).over(bone([(15,15),(19,16),(20,20)], 'BKD')).over(g(SKULL['S'], 8, 5)); a.append(f)
    f = F().over(knife(7, 21, -1, 0, 7))
    f.over(bone([(3,24),(8,23)])).over(bone([(15,23),(21,24)], 'BKD')).over(g(RIBS['S'], 7, 18)).over(bone([(14,20),(18,19),(20,22)], 'BKD')).over(g(SKULL['E'], 9, 10)); a.append(f)
    f = F()
    f.over(knife(6, 21, -1, 0, 6)).over(bone([(3,24),(7,24)])).over(bone([(16,24),(21,23)], 'BKD')).over(g(RIBS['E'], 4, 19)).over(g(SKULL['E'], 11, 16)); a.append(f)
    f = F()
    f.over(knife(6, 21, -1, 0, 6)).over(bone([(3,24),(5,24)])).over(g([".HBBB..", "HBkkkB.", "BkBBBkB"], 5, 22)).over(bone([(18,24),(21,24)], 'BKD')).over(g(["..BHHBB..", ".BHHHHBB.", "BHHBBBBBB", "KBBBBkkBk", "KKBBBkkBk", ".KKKBBBB."], 10, 19)); a.append(f)
    for i, f in enumerate(a): out.paste(f.image(BONE), (i*24, 0))
    return out
DIRS = 'SWEN'
def sheets():
    walk, swing = Image.new('RGBA', (96, 128)), Image.new('RGBA', (160, 144)); lost = []
    for r, d in enumerate(DIRS):
        for c, k in enumerate(('w0', 'w1', 'w2', 's0')):
            im = get(d, k); cell = im.crop((8, 4, 32, 36)); walk.paste(cell, (c*24, r*32))
            n = sum(a > 0 for a in im.getchannel('A').tobytes())-sum(a > 0 for a in cell.getchannel('A').tobytes())
            if n: lost.append((d, k, n))
        for c in range(4): im = get(d, f's{c}'); swing.paste(im, (c*40, r*36)); lost += [(d, f's{c}', im.info.get('cut'))]*bool(im.info.get('cut'))
    return dict(Skeleton=walk, SkeletonSwing=swing, SkeletonFall=falls()), lost
if __name__ == '__main__':
    import os; out = sys.argv[1]; os.makedirs(out, exist_ok=True); s, lost = sheets(); print('pixels outside a cell:', lost)
    for n, im in s.items(): im.save(f'{out}/{n}.png')
