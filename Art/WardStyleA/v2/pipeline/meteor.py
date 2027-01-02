"""Where a meteor will land: a fiery rose window that burns into the floor. 4 frames of 96 x 64 as before, loops. python -I meteor.py <out folder>"""
import sys, math, random
from PIL import Image, ImageDraw
W, H, N = 96, 64, 4; RX, RY = 46, 30; h = lambda s: tuple(int(s[i:i+2], 16) for i in (0, 2, 4))
FIRE = [h(c) for c in ('3a1420', '6a2018', 'a8381a', 'e06a1e', 'ffab3c', 'ffe9a0')]
q = random.Random(5); cracks = []
for i in range(13):
    a = math.tau*i/13+q.uniform(-.15, .15); pts = []; r = .2
    while r < .74: pts.append((r, a)); r += .035; a += q.uniform(-.14, .14)
    cracks.append(pts)
sheet = Image.new('RGBA', (W*N, H)); p = sheet.load()
for f in range(N):
    t = f/N*math.tau
    for y in range(H):
        for x in range(W):
            u, v = (x-47.5)/RX, (y-31.5)/RY; r = math.hypot(u, v); a = math.atan2(v, u); c = None; al = 255; seg = (a/math.tau*12) % 1
            pulse = .5+.5*math.sin(t-r*5)
            if r > 1: continue
            if r > .93: c = 4 if math.cos(a*3-t) < .4 else 5
            elif r > .895: c = 1
            elif r > .76:  # leaves of the rose, every second one glows
                k = math.hypot((seg-.5)*.42, (r-.825)*1.0)
                c = (4 if (int(a/math.tau*12)+f) % 4 == 0 else 3) if k < .05 else 1; al = 255 if k < .05 else 190
            elif r > .72: c = 3
            else:
                glow = (1-r/.72)+.16*pulse; c = 0 if glow < .3 else 1 if glow < .62 else 2; al = 150 if c == 0 else 190
                if (x+y) % 2 and abs(glow-.3) < .05: c = 1
            p[x+f*W, y] = FIRE[c]+(al,)
    d = ImageDraw.Draw(sheet)
    for pts in cracks:
        for (r, a), (r2, a2) in zip(pts, pts[1:]):
            c = 5 if r < .32 else 4 if r < .5+.08*math.sin(t) else 3 if r < .66 else 2; at = lambda r, a: (int(47.5+RX*r*math.cos(a))+f*W, int(31.5+RY*r*math.sin(a)))
            d.line((at(r, a), at(r2, a2)), fill=FIRE[c]+(255,), width=2 if r < .4 else 1)
    for y in range(H):
        for x in range(W):
            r = math.hypot((x-47.5)/RX, (y-31.5)/RY)
            if r < .2: p[x+f*W, y] = FIRE[5 if r < .1+.03*(f % 2) else 4 if r < .16 else 3]+(255,)
sheet.save(sys.argv[1]+'/MeteorTarget.png')
