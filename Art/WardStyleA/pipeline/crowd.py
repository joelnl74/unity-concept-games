"""Runner, archer and bomber. Same bones, palette and light as the skeleton, each with an outline of its own."""
import os, sys
from skeleton import *
from foekit import *
P = {**BONE, 'x': '606684', 'y': '434864', 'z': '2c2e46',                # runner: torn slate shroud
     'l': 'ae92aa', 'm': '786280', 'n': '4c3954', 'q': '9a6a40', 'Q': '5a3a30', 'g': 'c08a44',          # archer: dull plum cloak, brass cross
     'w': 'c48a50', 'W': '7a4c34', 's': '8c7c84', 'a': 'd8ccc8',
     '5': 'b4b2c8', '1': '8a88a0', '2': '5a5872', '3': '38364e', '4': '242238', 'f': 'ffd070', 'F': 'f09038', 'e': 'f2b04a'}
def small(w, h):
    """limb, hand and foot helpers for a cell of this size"""
    def lb(pts, t=NEAR): return limb(Fig(w, h), pts, t)
    def g(grid, x, y): return Fig(w, h).grid(grid, x, y)
    def lg(pts, t=NEAR, side=False):
        f = lb(pts[:-1]+[(pts[-1][0], pts[-1][1]-1)], t); x, y = pts[-1]
        f.grid([t[0]+t[1]+t[1]+t[2]] if side else [t[1]+t[1]+t[2]], x if side else x-1, y); return f
    return lb, g, lg
# ------------------------------------------------ runner 24 x 32, feet on row 30: low, on all fours, spikes on a hunched back
def runner(d, k):
    w, h = 24, 32; f = Fig(w, h); lb, g, lg = small(w, h); hot = k == 3; up = (0, -1, 0, 0)[k]
    if d == 'E':
        hind = [([(8,23),(11,26),(8,30)], [(7,23),(5,26),(2,29)]), ([(8,22),(10,26),(8,30)], [(7,22),(9,26),(5,29)]), ([(8,23),(5,26),(2,29)], [(7,23),(11,26),(9,30)]), ([(7,23),(9,27),(6,30)], [(6,23),(4,27),(2,30)])][k]
        fore = [([(13,20),(13,24),(11,28)], [(14,20),(18,24),(19,28)]), ([(13,19),(14,24),(14,28)], [(14,19),(16,24),(17,28)]), ([(13,20),(17,24),(19,28)], [(14,20),(14,24),(12,28)]), ([(11,17),(8,12),(10,7)], [(14,18),(17,23),(20,25)])][k]
        if hot: f.over(lb([(13,19),(9,22)], 'BKD')); f.over(g(HIPS['E'], 5, 21))
        f.over(lg(hind[1], FAR, True)); f.over(claw(lb, fore[1], FAR, hot, w, h))
        f.over(g(["....a...a...", "..a.xx.xxx.a", "..xxxxxxyyx.", ".xxxyyyyyyyz", "xxyyyyyyyyzz", "xyyzyyyzzyz.", "yy.zyyz.zz..", "y..zz......."], 3, 14+up))
        f.over(lg(hind[0], NEAR, True)); f.over(g(SKULL['E'] if not hot else HOT['E'], 13 if hot else 14, 13+up-(3 if hot else 0))); f.over(claw(lb, fore[0], NEAR, hot, w, h)); return f
    L, R = [([(8,23),(6,26),(7,30)], [(15,23),(17,25),(16,28)]), ([(8,22),(6,26),(7,30)], [(15,22),(17,26),(16,30)]), ([(8,23),(6,25),(7,28)], [(15,23),(17,26),(16,30)]), ([(8,23),(5,26),(6,30)], [(15,23),(18,26),(17,30)])][k]
    la, ra = [([(6,17),(3,21),(3,27)], [(17,17),(20,20),(20,24)]), ([(6,16),(3,21),(3,26)], [(17,16),(20,21),(20,26)]), ([(6,17),(3,20),(3,24)], [(17,17),(20,21),(20,27)]), ([(6,17),(3,13),(2,8)], [(17,17),(20,13),(20,8)])][k]
    hump = ["....a..a....", ".a.xxxxxx.a.", ".xxxxyyyyyz.", "xxxyyyyyyyzz", "xxyyyyyyyyzz", "xyyyyyyyyzzz", ".yyzyyyzyzz.", ".y.zyyz.zz..", "....zz..z..."]
    WIDE = ['.....a..a.....', '..a.xxxxxx.a..', '.axxxyyyyyzza.', '.xxxyyyyyyyzz.', 'xxyyyyyyyyyyzz', 'xyyyyyyyyyyzzz', 'yyyzyyyyzyyzzz', '.y.zyyy..zzz..', '.....zz...z...']
    f.over(lg(L)); f.over(lg(R, 'BKD'))
    if d == 'S':
        f.over(g(WIDE, 5, 11+up)); f.over(claw(lb, la, NEAR, hot, w, h)); f.over(claw(lb, ra, 'BKD', hot, w, h)); f.over(g(HOT['S'] if hot else SKULL['S'], 7, 15+up))
    else:
        f.over(g(SKULL['N'][:5], 7, 10+up)); f.over(claw(lb, la, NEAR, hot, w, h)); f.over(claw(lb, ra, 'BKD', hot, w, h)); f.over(g(hump[:1]+hump[1:5]+["xyyyyyyyyzzz", "xyyyyyyyyzzz"]+hump[6:], 6, 13+up))
    return f
HOT = {'S': SKULL['S'][:5]+['KeeBBeeKK']+SKULL['S'][6:], 'E': SKULL['E'][:5]+['KKBBBeeBk']+SKULL['E'][6:]}
def claw(lb, pts, t, hot, w, h):
    f = lb(pts, t); x, y = pts[-1]; s = -1 if hot else 1
    for a in (-1, 0, 1, 2): f.put(x+a, y+(s if a in (0, 1) else 0), t[1])
    for a in (-1, 1): f.put(x+a+(a > 0), y+2*s, 'a')
    return f
# ------------------------------------------------ archer 32 x 32, feet on row 30: pointed hood, cloak to the ground, long bow
HOOD = {'S': ["......lm.....", ".....lmmn....", "....llmmn....", "...llmmmmn...", "..llmmmmmmn..", "..lmkkkkkmn..", ".llkBBBBKkmn.", ".lmkBkBkKkmn.", ".lmkBkBkKkmn.", "..mmkBBKkmn..", "..nmkKkKkmn..", "...nnmmmn...."],
        'E': ["...lm........", "..lmmmm......", ".llmmmmmm....", ".lmmmmmmmm...", "llmmmmmmkkm..", "lmmmmmkBBBB..", "lmmmmkBkkBB..", "lmmmmkKkkBk..", "lmmmmkKBBBB..", ".mmmmmkBkBk..", ".nmmmmmkk....", "..nnmmmn....."],
        'N': ["......lm.....", ".....lmmn....", "....llmmn....", "...llmmmmn...", "..llmmmmmmn..", "..lmmmmmmmn..", ".llmmmmmmmmn.", ".lmmmmmmmmmn.", ".lmmmmmmmmmn.", "..mmmmmmmnn..", "..nmmmmmnnn..", "...nnnnnn...."]}
CLOAK = {'S': ["...lmmmmmn...", "..llmmmmmmn..", "..lmmmgmmmnn.", ".llmmgggmmmn.", ".lmmmmgmmmmnn", ".lmmmmgmmmmmn", ".lmmlmmmmnmmn", ".lmnlmmmmnmmn", ".lm.lmmmmn.mn", "..n.nmmnmn.n."],
         'E': ["...lmmmmn....", "..llmmmmmn...", "..lmmmmmmn...", ".llmmmmmmmn..", ".lmmnmmmmmn..", "llmmnmmmmmnn.", "lmmmnmmmmmmn.", "lmmnlmmmmnmn.", "lmn.lmmmmn.n.", "n...nmn.mn..."],
         'N': ["...lmmmmmn...", "..llmmmmmmn..", "..lmmmmmmmnn.", ".llmmmmmmmmn.", ".lmmmmmnmmmnn", ".lmmlmmnmmmmn", ".lmmlmmmmnmmn", ".lmnlmmmmnmmn", ".lm.lmmmmn.mn", "..n.nmmnmn.n."]}
def sleeve(pts, dark=False):
    f = limb(Fig(32, 32), pts, 'mmn' if dark else 'lmn'); x, y = pts[-1]
    for a, c in ((0, 'B'), (1, 'K')): f.put(x+a, y, c); f.put(x+a, y+1, c)
    return f
def archer(d, k):
    w, h = 32, 32; f = Fig(w, h); lb, g, lg = small(w, h); hot = k == 3; up = (0, -1, 0, 1)[k]
    hood = HOOD[d]
    if hot and d != 'N': hood = [r.replace('kBkBkKk', 'kBeBeKk') if d == 'S' else r.replace('BkkBB', 'BeeBB').replace('KkkBk', 'KeeBk') for r in hood]
    if d == 'E':
        a, b = [((16,30),(11,29)), ((14,30),(13,30)), ((10,29),(16,30)), ((18,30),(9,30))][k]
        f.over(lg([(13,26), (b[0],b[1]-2), b], FAR, True)); f.over(lg([(15,26), (a[0],a[1]-2), a], NEAR, True))
        if not hot:
            f.over(arc(w, h, 24, 19+up, 4, 9, (1, 0)), line=True); f.over(g(CLOAK[d], 8, 17+up)); f.over(g(hood, 8, 5+up)); f.over(sleeve([(15,19+up),(18,22+up),(22,19+up)])); return f
        f.over(g(CLOAK[d], 8, 17+up)); f.over(g(hood, 8, 5+up)); f.over(sleeve([(17,20),(21,20),(25,19)], True))
        for y in range(11, 30):                                                # string drawn back to the hand
            t = abs(y-20)/9; f.put(round(15+7*t), y, 's')
        f.over(arc(w, h, 27, 20, 5, 9, (1, 0)))
        for x in range(16, 30): f.put(x, 20, 'W' if x < 28 else 'a')
        f.put(30, 20, 'a'); f.put(28, 19, 'a'); f.put(28, 21, 'a'); f.over(sleeve([(13,20),(9,21),(14,20)])); return f
    L, R = [((12,30),(19,28)), ((12,30),(18,30)), ((12,28),(18,30)), ((9,30),(21,30))][k]
    f.over(lg([(12,26), (L[0],L[1]-2), L])); f.over(lg([(18,26), (R[0],R[1]-2), R], 'BKD'))
    if d == 'S':
        if not hot:
            f.over(g(CLOAK[d], 9, 17+up)); f.over(g(hood, 9, 5+up)); f.over(arc(w, h, 25, 20+up, 4, 9, (1, 0))); f.over(sleeve([(19,19+up),(22,22+up),(24,20+up)], True)); f.over(sleeve([(10,19+up),(8,22+up),(9,25+up)])); return f
        f.over(g(CLOAK[d], 9, 17+up)); f.over(g(hood, 9, 5+up))
        f.over(sleeve([(9,18),(8,21),(13,23)])); f.over(sleeve([(21,18),(23,20),(17,19)], True))
        b = arc(w, h, 15, 23, 7, 12, (0, 1)); f.over(b)                            # one unbroken bow in front of the chest
        for a, b in (((4, 20), (13, 15)), ((26, 20), (17, 15))):
            for x, y in line(a, b): f.put(x, y, 's')                           # string drawn back to the hand at the chest
        q = Fig(w, h)
        for y in range(18, 27): q.put(15, y, 'H')
        q.grid(['aaaaa', '.aaa.', '..a..'], 13, 26); f.over(q); f.over(g(['BBK', 'BKK'], 14, 15)); return f
    if not hot:
        f.over(arc(w, h, 6, 20+up, 4, 9, (-1, 0))); f.over(sleeve([(11,19+up),(9,22+up),(7,20+up)])); f.over(g(CLOAK[d], 9, 17+up)); f.over(g(hood, 9, 5+up))
        f.over(g([".a..", ".w.B", "qQQw", "qQQQ", "qQQQ", ".QQ."], 16, 14+up)); return f
    f.over(arc(w, h, 15, 5, 4, 10, (0, -1)))
    for y in range(1, 8): f.put(15, y, 'a' if y < 3 else 'W')
    f.over(sleeve([(11,19),(7,15),(8,11)])); f.over(sleeve([(19,19),(23,16),(22,12)], True)); f.over(g(CLOAK[d], 9, 17+up)); f.over(g(hood, 9, 5+up)); f.over(g([".a..", ".w.B", "qQQw", "qQQQ", "qQQQ", ".QQ."], 16, 14+up)); return f
# ------------------------------------------------ bomber 32 x 32, feet on row 30: small skeleton behind a great iron ball
def bomb(cx, cy, r, hot, fuse=1, lit=0):
    f = ball(32, 32, cx, cy, r, r, '5123', (-.95, -.1, .7)); f.put(cx-r//2, cy-r//2-1, 'a'); x, y = cx+fuse*2, cy-r
    if r > 5: f.put(x+1, y, 'W'); f.put(x+2, y-1, 'W'); x += 2                 # fuse clear of the jaw
    f.put(x, y, 'W'); f.put(x+fuse, y-1, 'W')
    if hot: y += 2; x += 1; f.put(x+fuse, y-1, 'W')
    for a, b, c in ((0, 0, 'f'), (1, 0, 'f'), (-1, 0, 'F'), (2, 0, 'F'), (0, -1, 'F'), (1, 1, 'F')) if hot else (((0, 0, 'a'), (0, -1, 'f'), (1, 0, 'f'), (-1, 0, 'F'), (0, 1, 'F')) if lit % 2 else ((0, 0, 'a'), (0, -1, 'f'), (1, -1, 'F'), (-1, 0, 'f'), (1, 0, 'F'))): f.put(x+fuse*2+a, y-2+b, c)
    return f
def bomber(d, k):
    w, h = 32, 32; f = Fig(w, h); lb, g, lg = small(w, h); hot = k == 3; up = (0, -1, 0, 0)[k]
    if d == 'E':
        a, b = [([(14,24),(17,27),(18,30)], [(13,24),(11,27),(8,29)]), ([(14,23),(16,27),(14,30)], [(13,23),(15,26),(12,29)]), ([(14,24),(12,27),(9,29)], [(13,24),(17,27),(17,30)]), ([(14,25),(18,27),(18,30)], [(12,25),(10,27),(8,30)])][k]
        f.over(lg(b, FAR, True)); f.over(g(HIPS['E'], 12, 22+up+hot)); f.over(g(RIBS['E'], 11, 17+up+hot)); f.over(lg(a, NEAR, True))
        if hot: f.over(lb([(17,20),(21,17),(20,11)], FAR)); f.over(bomb(15, 8, 5, True)); f.over(g(HOT['E'], 12, 13)); f.over(lb([(12,20),(8,17),(10,11)])); return f
        f.over(g(SKULL['E'], 11, 8+up)); f.over(bomb(23, 21+up, 6, False, 1, k)); f.over(lb([(13,19+up),(15,23+up),(19,24+up)])); return f
    L, R = [([(13,24),(11,27),(12,30)], [(18,24),(20,26),(19,28)]), ([(13,23),(11,27),(12,30)], [(18,23),(20,27),(19,30)]), ([(13,24),(11,26),(12,28)], [(18,24),(20,27),(19,30)]), ([(13,25),(10,27),(10,30)], [(18,25),(21,27),(21,30)])][k]
    if d == 'N' and not hot: b = ball(32, 32, 16, 20+up, 9, 8, '1233', (-.8, .1, .8)); [b.put(x, y+up, c) for x, y, c in ((22, 13, 'W'), (23, 12, 'W'), (24, 10, 'a'), (24, 9, 'f'), (23, 10, 'F'), (25, 10, 'f'), (25, 9 if k % 2 else 11, 'F'))]; f.over(b)
    f.over(lg(L)); f.over(lg(R, 'BKD')); f.over(g(HIPS[d], 12, 22+up+hot)); f.over(g(RIBS[d], 12, 17+up+hot))
    if hot: f.over(bomb(15, 8, 5, True)); f.over(lb([(12,20),(8,16),(9,10)])); f.over(lb([(18,20),(23,16),(21,10)], 'BKD')); f.over(g(HOT['S'] if d == 'S' else SKULL['N'], 11, 13)); d == 'N' and f.over(g(['.H.', 'HHK', '.H.', 'HHK', '.H.'], 15, 19)); return f
    if d == 'S': f.over(g(SKULL['S'], 11, 6+up)); f.over(bomb(16, 21+up, 6, False, 1, k)); f.over(lb([(10,17+up),(7,21+up),(10,26+up)])); f.over(lb([(20,17+up),(24,21+up),(21,26+up)], 'BKD')); return f
    f.over(lb([(11,18+up),(8,20+up),(9,23+up)])); f.over(lb([(20,18+up),(23,20+up),(22,23+up)], 'BKD')); f.over(g(SKULL['N'], 11, 7+up)); return f
def west(f):
    """Mirror a figure and turn every ramp back to light on the left."""
    f = f.flip(); out = dict(f.p); ramps = ('HBKD', 'xyz', 'lmn', '51234')
    for r in ramps:
        for y in range(f.h):
            run = []
            for x in range(f.w+1):
                if f.p.get((x, y)) in tuple(r): run.append(x)
                elif run:
                    for X, c in zip(run, sorted((f.p[q, y] for q in run), key=r.index)): out[X, y] = c
                    run = []
    g = Fig(f.w, f.h); g.p = out; return g
def walk_sheet(draw, w, h, cols=4):
    out = Image.new('RGBA', (w*cols, h*4)); lost = []
    for r, d in enumerate(DIRS):
        for c in range(cols):
            f = west(draw('E', c)) if d == 'W' else draw(d, c); im = f.image(P); out.paste(im, (c*w, r*h)); lost += [(d, c, im.info['cut'])] if im.info['cut'] else []
    return out, lost
if __name__ == '__main__':
    o = sys.argv[1]; os.makedirs(o, exist_ok=True)
    for n, fn, w in (('Runner', runner, 24), ('Archer', archer, 32), ('Bomber', bomber, 32)):
        im, lost = walk_sheet(fn, w, 32); im.save(f'{o}/{n}.png'); print(n, im.size, 'outside:', lost)
