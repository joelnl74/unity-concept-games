"""The floor circle of a spell that four players cast together: an empty ring and four quarters, like a rose window. White and grey, the game tints it.
python -I circle.py <out folder>"""
import sys, math
from PIL import Image
out = sys.argv[1]; N = 112; M = (N-1)/2; G = {1: 90, 2: 150, 3: 210, 4: 255}
def picture(f):
    im = Image.new('RGBA', (N, N)); p = im.load()
    for y in range(N):
        for x in range(N):
            k = f(x-M, y-M)
            if k: v = G[k] if k < 5 else 255; p[x, y] = (v, v, v, 255)
    return im
on = lambda a, b, w=.5: abs(a-b) <= w
def cross(u, v, r, s):  # small cross with open ends, the sign of the abbey
    return abs(u) < 1 and abs(v) <= r or abs(v-(-r*.3 if s else 0)) < 1 and abs(u) <= r*.7
def ring(x, y):
    r = math.hypot(x, y); a = math.degrees(math.atan2(y, x)) % 90
    if on(r, 54.6, .6): return 3
    if on(r, 51, .5) and int(a*2) % 5: return 2
    if on(r, 40, .5): return 2
    if 42 < r < 49.5 and min(a, 90-a) < .9*60/r: return 2   # bars between the quarters
    if on(r, 13, .6): return 2
    return 0
def lines(x, y):
    """one quarter, lower right: arch, trefoil, signs along the rim"""
    r = math.hypot(x, y); a = math.degrees(math.atan2(y, x))
    if not 0 < a < 90 or x < 1.5 or y < 1.5: return 0
    if on(r, 54.6, 1.1): return 4
    if on(r, 51, .5): return 4
    if on(r, 40, .6): return 4
    for i in range(5):                                       # signs between the two rings
        t = math.radians(9+18*i); u = -(x-45.5*math.cos(t))*math.sin(t)+(y-45.5*math.sin(t))*math.cos(t); v = (x-45.5*math.cos(t))*math.cos(t)+(y-45.5*math.sin(t))*math.sin(t)
        if i % 2 == 0 and cross(u, -v, 3.2, True) or i % 2 and on(abs(u)+abs(v), 2.5, .6): return 4
    t = math.radians(45); c = (26*math.cos(t), 26*math.sin(t)); u, v = x-c[0], y-c[1]
    if on(math.hypot(u, v), 11.5, .6): return 3              # round light in the middle of the quarter
    lobes = [(c[0]+4.6*math.cos(math.radians(q)), c[1]+4.6*math.sin(math.radians(q))) for q in (45, 165, 285)]; d = min(math.hypot(x-i, y-j) for i, j in lobes)
    if on(d, 4, .6): return 4                                # trefoil
    if r > 14 and (on(y, x*.30+1.5, .5) or on(x, y*.30+1.5, .5)) and r < 39.5: return 2
    if on(r, 13, .6): return 4
    return 0
def quarter(n):
    turn = [lambda x, y: (y, -x), lambda x, y: (x, y), lambda x, y: (-y, x), lambda x, y: (-x, -y)]
    turn = [lambda x, y: (x, -y), lambda x, y: (x, y), lambda x, y: (-x, y), lambda x, y: (-x, -y)]; return lambda x, y: lines(*turn[n](x, y))
ring_ = picture(ring); ring_.save(f'{out}/TeamRing.png')
for i in range(4): picture(quarter(i)).save(f'{out}/TeamQuarter{i+1}.png')   # clockwise from upper right
def heart(x, y):  # lights up when all four are in
    r = math.hypot(x, y)
    if on(r, 13, .8) or on(r, 10, .5): return 4
    return 4 if cross(x, y+1, 7.4, True) else 0
picture(heart).save(f'{out}/TeamHeart.png')
