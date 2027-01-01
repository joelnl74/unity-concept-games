"""Brute: a dark iron knight, twice as wide as a skeleton. Horned helm, kite shield, spiked mace. Cells 40x48, feet on row 46."""
import os, sys
from foekit import *
from crowd import west, P as BASE, DIRS, walk_sheet
import crowd
W, H = 40, 48
I, Fr = '1234', '2344'                               # near iron, far iron
crowd.P.update({'1': '8f8a9e', '2': '625c76', '3': '413c54', '4': '2a2638', 'q': 'a87844', 'Q': '6e4a34', 't': '5a3450', 'T': '3c2238', 'u': '74466a', 'v': 'f2b04a'})
def B(cx, cy, rx, ry, r=I): return ball(W, H, cx, cy, rx, ry, r)
def T(pts, r, ramp=I): return tube(W, H, pts, r, ramp)
def G(g, x, y): return Fig(W, H).grid(g, x, y)
HELM = {'S': ["a...........a", "1...11122...2", "11.1112223.22", ".11112q22322.", "..1112q2233..", "..1122q2233..", "..ookkqkkoo..", "..1okkqkko3..", "..112oqo233..", "..1122q2333..", "...122q333...", "....23333...."],
        'E': ["a..........", "11..1122...", ".111112223.", "..111222q3.", "..112222q3.", "..1122222q.", "..112ookkqo", "..112okkkqo", "..1122o2oq.", "..1122222q.", "...223333..", "....3333..."],
        'N': ["a...........a", "1...11122...2", "11.1112223.22", ".11112223322.", "..1112222333.", "..112222333..", "..112222333..", "..122223333..", "..122223333..", "..222233333..", "...2233333...", "....33333...."]}
SHIELD = {'S': ["11222222223", "12333q33334", "12333q33334", "123qqqqq334", "12333q33334", "12333q33334", "12333q33334", "12333q33334", ".1233q3334.", ".1233q3334.", "..12333334.", "...123334..", "....1234...", ".....34...."],
          'E': ["1224", "1334", "13q4", "1qq4", "13q4", "13q4", "1334", "1334", "1334", "1334", ".134", ".134", "..34"]}
def pauldron(cx, cy, r=I):
    """Two overlapping shoulder plates with a hard lower edge instead of a ball."""
    m = dict(zip('1234', r)); g = ["..1111...", ".1122222.", "112222223", "122222333", "333333344", ".1222233.", ".2233334.", "..3344..."]
    return G([''.join(m.get(c, c) for c in row) for row in g], cx-4, cy-4)
def kneecap(x, y, r): return G([f"{r[0]}{r[1]}{r[1]}{r[2]}", f"{r[1]}{r[1]}{r[2]}{r[3]}", f".{r[2]}{r[3]}."], x-2, y-1)
def boot(x, y, d, r): return G([f"{r[0]}{r[1]}{r[1]}{r[1]}{r[2]}.", f"{r[0]}{r[1]}{r[1]}{r[2]}{r[2]}{r[3]}"] if d == 'E' else [f".{r[0]}{r[1]}{r[1]}{r[2]}.", f"{r[0]}{r[1]}{r[1]}{r[2]}{r[2]}{r[3]}"], x, y)
def leg(hip, knee, foot, d, r=I):
    f = T([hip, knee], 2.4, r); f.over(T([knee, (foot[0], foot[1]-2)], 1.9, r), line=False); f.over(kneecap(knee[0], knee[1], r)); f.over(boot(foot[0]-2, foot[1]-1, d, r)); return f
def mace(x, y, dx, dy, n=8):
    """Short shaft from the fist, round head with four spikes."""
    f = Fig(W, H); m = max(abs(dx), abs(dy))
    for k in range(-2, n): X, Y = round(x+dx/m*k), round(y+dy/m*k); f.put(X, Y, 'q'); f.put(X+(abs(dy) >= abs(dx)), Y+(abs(dx) > abs(dy)), 'Q')
    hx, hy = round(x+dx/m*(n+2)), round(y+dy/m*(n+2)); f.over(ball(W, H, hx, hy, 3, 3, '5123', (-.7, .1, .9)))
    for a, b in ((4, 0), (-4, 0), (0, 4), (0, -4)): f.put(hx+a, hy+b, 'a')
    for a, b in ((3, 3), (-3, 3), (3, -3), (-3, -3)): f.put(hx+a, hy+b, '1')
    return f
def arm(pts, r=I):
    f = T(pts, 1.8, r); x, y = pts[-1]; f.over(B(x, y, 2, 2, r), line=False); return f
def cape(d, up, sway=0):
    if d == 'E': g = ["..uttT", ".uttTT", ".uttTT", "uttTTT", "uttTT.", "uttTT.", "uttTT.", "uttTT.", "uttTT.", "ut.tT.", "u..T.."]; return G(g, 6-sway, 20+up)
    g = ["..uttttttttT..", ".uttttttttttT.", ".uttttttttttT.", "uttttTttttTttT", "uttttTttttTttT", "uttttTttttTttT", "uttTttttTtttTT", "uttTttttTtttTT", "uttTttttTtttTT", "uttTttttTtttTT", "uttTttt.TtttTT", "ut.Ttt..Ttt.TT", "u...t....t...T"]
    return G(g, 13+sway, 19+up)
def brute(d, k):
    f = Fig(W, H); hot = k == 3; up = (0, -1, 0, 1)[k]; eye = {'k': 'v'} if hot else {}
    helm = [r.replace('okkqkko', 'kvvqvvk') if hot and d == 'S' else r.replace('okkkqo', 'okvvqo') if hot and d == 'E' else r for r in HELM[d]]
    if d == 'E':
        near, far = [((18,32),(22,37),(23,46)), ((18,31),(20,38),(19,46)), ((18,32),(17,38),(13,46)), ((17,33),(23,38),(24,46))][k], [((17,32),(15,38),(11,45)), ((17,31),(18,38),(16,45)), ((17,32),(22,37),(23,46)), ((16,33),(13,38),(9,46))][k]
        f.over(cape('E', up, (0, 1, 2, 2)[k])); f.over(leg(*far, 'E', Fr)); f.over(arm([(21,22+up),(24,26+up),(27,26+up)], Fr)); f.over(G(SHIELD['E'], 28, 20+up)); f.over(B(18, 24+up, 7, 7)); f.over(leg(*near, 'E'))
        f.over(G(["2qqqqqQ3", "uttttTT.", "uttttTT.", ".utttT..", "..utT..."], 14, 30+up))
        if hot: f.over(mace(9, 9, -1, -5, 1)); f.over(G(helm, 18, 9)); f.over(arm([(14,20),(8,17),(9,10)])); f.over(pauldron(14, 19)); return f
        f.over(G(helm, 17, 7+up)); hx, hy = [(12, 31), (13, 31), (14, 31)][k]; f.over(mace(hx, hy+up, (-5, -4, -3)[k], 4, 4)); f.over(arm([(14,22+up),(12+k,27+up),(hx,hy+up)])); f.over(pauldron(14, 20+up)); return f
    L, R = [((15,33),(13,38),(12,46)), ((15,32),(13,38),(12,46)), ((15,33),(13,37),(13,44)), ((15,34),(11,39),(10,46))][k], [((24,33),(26,37),(26,44)), ((24,32),(26,38),(27,46)), ((24,33),(26,38),(27,46)), ((24,34),(28,39),(29,46))][k]
    if d == 'S':
        f.over(cape('S', up)); f.over(leg(*L, 'S')); f.over(leg(*R, 'S', Fr)); f.over(B(20, 25+up, 8, 7)); f.over(G(["12qqqqqqqq34", "1.uttttttT.3", "..uttttttT..", "..uttqqttT..", "...utqqtT...", "...uttttT...", "....uttT....", ".....uT....."], 14, 30+up))
        if hot: f.over(mace(7, 11, 0, -5, 2)); f.over(arm([(11,21),(6,18),(7,12)])); f.over(pauldron(11, 20)); f.over(pauldron(29, 20, '2234')); f.over(G(helm, 14, 9)); f.over(G(SHIELD['S'], 27, 23)); return f
        f.over(arm([(11,22+up),(8,27+up),(8,32+up)])); f.over(mace(8, 33+up, -1+(k > 0), 5, 4)); f.over(B(8, 32+up, 2, 2)); f.over(pauldron(11, 20+up)); f.over(pauldron(29, 20+up, '2234')); f.over(G(helm, 14, 7+up)); f.over(G(SHIELD['S'], 26, 23+up)); return f
    f.over(G(SHIELD['S'][:8]+SHIELD['S'][9:], 1, 23+up)); f.over(leg(*L, 'N')); f.over(leg(*R, 'N', Fr)); f.over(B(20, 25+up, 8, 7)); f.over(arm([(11,22+up),(8,27+up),(9,31+up)]))
    if hot: f.over(mace(33, 11, 0, -5, 2)); f.over(arm([(29,21),(34,18),(33,12)], Fr))
    else: f.over(mace(32, 33+up, 1-(k == 1), 5, 4)); f.over(arm([(29,22+up),(32,27+up),(32,32+up)], Fr))
    f.over(cape('N', up, (-1, 0, 1, 0)[k])); f.over(pauldron(11, 20+up)); f.over(pauldron(29, 20+up, '2234')); f.over(G(helm, 14, (9 if hot else 7+up))); return f
def fall():
    out = Image.new('RGBA', (200, 48)); a = []          # ground on row 40
    f = brute('S', 1); g = Fig(W, H); g.p = {(x, y-6): c for (x, y), c in f.p.items() if y >= 6}; a.append(g)
    f = Fig(W, H); f.over(G(["uttttttttttttT", "uttttttttttttT", ".uttttttttttT."], 13, 34)); f.over(leg((15,33),(10,36),(7,40), 'S')); f.over(leg((25,33),(30,36),(32,40), 'S', Fr)); f.over(B(20, 27, 8, 7)); f.over(arm([(11,24),(7,29),(6,34)])); f.over(pauldron(11, 22)); f.over(pauldron(29, 23, '2234')); f.over(G(HELM['S'], 14, 10)); f.over(G(SHIELD['S'], 27, 26)); a.append(f)
    f = Fig(W, H); f.over(G(["..utttttttttttttT.", ".uttttttttttttttT.", "uttttttttttttttttT"], 9, 38)); f.over(T([(8,39),(14,37)], 2)); f.over(B(20, 34, 8, 6)); f.over(pauldron(11, 31)); f.over(pauldron(29, 34, '2234')); f.over(G(HELM['S'], 15, 20)); f.over(G(SHIELD['E'], 33, 27)); a.append(f)
    f = Fig(W, H); f.over(G(["..utttttttttttttttttT.", "uttttttttttttttttttttT"], 7, 39)); f.over(G(['uuttttttT', 'uttttttTT', 'uttTttTTT'], 4, 31)); f.over(B(15, 36, 8, 4.4)); f.over(pauldron(7, 36)); f.over(G(HELM['E'], 20, 29)); f.over(G(["1222222222224", "133333q333334", "1333qqqq3334.", ".2223q33344.."], 26, 37)); a.append(f)
    f = Fig(W, H); f.over(G(["uttttttttttttttttttttT"], 7, 40)); f.over(G(['uutttttT', 'utttTtTT'], 4, 34)); f.over(B(13, 37.5, 8, 3.2)); f.over(B(6, 38, 3, 2.6)); f.over(G(HELM['E'][3:], 20, 32)); f.over(G(["12222222222.", "1333q333334.", ".2223q33344."], 28, 38)); a.append(f)
    for f in a[2:]: f.over(mace(12, 37, -1, 0, 3))
    for i, f in enumerate(a): out.paste(f.image(crowd.P), (i*W, 0))
    return out
if __name__ == '__main__':
    o = sys.argv[1]; os.makedirs(o, exist_ok=True); im, lost = walk_sheet(brute, W, H); im.save(f'{o}/Brute.png'); fall().save(f'{o}/BruteFall.png'); print('Brute', im.size, 'outside:', lost)
