"""One landmark for every room: large, carved into the wall or laid into the floor, so that nobody walks into it.
Every wall piece is a picture whose lower middle stands on the foot of the wall. python landmarks.py <out.png> draws them all on one sheet."""
import math, random, sys
import numpy as np
from PIL import Image, ImageDraw
import stone as S
from relief import Relief, MAT
tau = math.tau; R_ = lambda n: random.Random(n)
def skull_stair(opening):
    """a skull as wide as the stairs are deep: the stairs lead into its mouth"""
    r = Relief(128, 116); m = 64
    r.ell(m, 44, 47, 42, 2, 22, 'stone'); r.ell(m, 62, 41, 26, 4, 18, 'stone')
    for s in (-1, 1):
        r.ell(m+s*37, 66, 14, 11, 10, 10, 'stone', s*.35); r.cap(m+s*41, 70, m+s*35, 110, 11, 9, 4, 'stone')
        r.cap(m+s*8, 47, m+s*36, 40, 5, 6, 17, 'stone')
    r.cap(m-25, 84, m+25, 84, 8, 8, 10, 'stone')
    for s in (-1, 1):
        r.dent(m+s*21, 57, 14.5, 13, 20, s*.12); u, v = r.local(m+s*21, 57.5, s*.12); r.hole((u/12.5)**2+(v/11.3)**2 < 1, z=4)
    r.hole(r.mask([(m, 64), (m+7, 78), (m+2, 76), (m, 78), (m-2, 76), (m-7, 78)]), z=4)
    im = r.image(); d = ImageDraw.Draw(im); g = S.RGB
    for i in range(-4, 5):  # upper teeth hang into the opening
        x = m+i*6; h = 9 if abs(i) < 3 else 7; d.rectangle((x-3, 84, x+2, 84+h+1), fill=g[0]); d.rectangle((x-2, 84, x+1, 84+h), fill=g[7]); d.line((x-2, 84, x-2, 84+h), fill=g[9]); d.line((x+1, 85, x+1, 84+h), fill=g[5]); d.point((x-2, 84+h), fill=g[5])
    for a, b in (((m+14, 6), (m+9, 15)), ((m+9, 15), (m+15, 22)), ((m+15, 22), (m+12, 30)), ((m+15, 22), (m+21, 25))): d.line(a+b, fill=g[1]); d.line((a[0]+1, a[1], b[0]+1, b[1]), fill=g[8])
    w, h = opening.size; out = Image.new('RGBA', (128, 116)); out.alpha_composite(im); hole = Image.new('RGBA', (w, h)); hole.alpha_composite(opening); top = 94
    out.paste(hole.crop((0, h-(116-top), w, h)), (m-w//2, top)); d = ImageDraw.Draw(out); d.line((m-w//2-1, top, m-w//2-1, 115), fill=g[0]); d.line((m+w//2, top, m+w//2, 115), fill=g[0])
    for i in range(-4, 5):
        x = m+i*6; h = 9 if abs(i) < 3 else 7; d.rectangle((x-3, 90, x+2, 84+h+1), fill=g[0]); d.rectangle((x-2, 90, x+1, 84+h), fill=g[7]); d.line((x-2, 90, x-2, 84+h), fill=g[9]); d.line((x+1, 90, x+1, 84+h), fill=g[5])
    return out
GLAZE = [tuple(int(h[i:i+2], 16) for i in (0, 2, 4)) for h in ('232a5e', '344394', '4f68c4', '7f9be6', 'b9cdf6')]; PLUM = [tuple(int(h[i:i+2], 16) for i in (0, 2, 4)) for h in ('32204f', '4c3375', '6b4c9c', '9676c4', 'c4aee2')]
def rose_window():
    """a round window six metres wide, moonlight behind it"""
    n = 100; r = Relief(n, n); c = n/2; r.X = c+(r.X-c)/.85; r.Y = c+(r.Y-c)/.85; X, Y = r.X-c, r.Y-c; e = np.hypot(X, Y); a = (np.arctan2(Y, X)/tau) % 1
    r.ring(c, c, 53, 5.5, 3, 'pale'); r.ring(c, c, 46.5, 1.6, 3, 'stone'); glass = e < 46
    r.put(glass, np.full(e.shape, 0.), 'dark')
    def leaf(k, r0, r1, w, off=0): i = ((a*k+off) % 1-.5)/k*tau; u, v = e*np.cos(i), e*np.sin(i); m_, h = (r0+r1)/2, (r1-r0)/2; return ((u-m_)/h)**2+(v/w)**2
    panes = [leaf(12, 22, 41, 6.4), ((e*np.cos(((a*12+.5) % 1-.5)/12*tau)-41.5)/3.4)**2+(e*np.sin(((a*12+.5) % 1-.5)/12*tau)/3.4)**2, leaf(6, 8.5, 21, 4.9, .5), (e/6.2)**2]
    open_ = np.zeros(e.shape, bool)
    for p in panes: open_ |= p < 1
    r.put(glass & ~open_, 4-2*np.clip(1.4-np.minimum.reduce([np.sqrt(p) for p in panes]), 0, 1), 'pale'); im = r.image(); q = im.load()
    for y in range(n):
        for x in range(n):
            i, j = min(n*3-1, x*3+1), y*3+1; k = [p[j, i] < 1 for p in panes]
            if e[j, i] >= 46 or not any(k): continue
            w = k.index(True); pal = GLAZE if w in (0, 3) else PLUM; d_ = 1-e[j, i]/46; t = 1.1+d_*2.6+.5*(((x+y)//5) % 3 == 0)-.4*((y-x)//7 % 2); edge = math.sqrt(panes[w][j, i])
            if w == 3: t = 4
            if edge > .86: t -= 1.2
            q[x, y] = pal[max(0, min(4, int(t)))]+(255,)
            if w == 0 and (int(e[j, i]) in (29, 35)): q[x, y] = (26, 22, 46, 255)
    return im
def books():
    """shelves up to the vault, a ladder in front"""
    w, h = 148, 104; g = S.RGB; W = MAT['wood'][0]; im = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im); q = R_(5)
    d.rectangle((0, 8, w-1, h-1), fill=W[0]); d.rectangle((1, 9, w-2, h-2), fill=W[3]); pal = [MAT['leather'][0][1:5], [(38, 30, 40), (60, 48, 56), (86, 70, 74), (116, 98, 94)], [(30, 34, 50), (44, 50, 72), (62, 70, 96), (88, 98, 124)], [(44, 34, 30), (74, 56, 44), (106, 82, 58), (140, 114, 78)], [(32, 38, 38), (46, 56, 52), (64, 78, 68), (92, 106, 88)]]
    bays = [(5, 49), (53, 95), (99, 143)]; rows = [14, 31, 48, 65, 82]
    for a, b in bays:
        for t in rows:
            d.rectangle((a, t, b-1, t+15), fill=(14, 10, 20)); d.line((a, t+16, b-1, t+16), fill=W[5]); d.line((a, t+15, b-1, t+15), fill=W[1]); x = a+1
            while x < b-2:
                z = q.random(); wd = q.choice((2, 3, 3, 4, 5)); he = q.randrange(8, 14); c = q.choice(pal)
                if z < .09: x += q.randrange(2, 6); continue
                if z < .2 and x+12 < b:  # a pile lying flat
                    y = t+14
                    for _ in range(q.randrange(2, 5)): u = q.randrange(0, 3); c = q.choice(pal); d.rectangle((x+u, y-2, x+9+u, y), fill=c[1]); d.line((x+u, y-2, x+9+u, y-2), fill=c[3]); d.point((x+9+u, y-1), fill=(150, 140, 120)); y -= 3
                    x += 13; continue
                if x+wd >= b: break
                d.rectangle((x, t+15-he, x+wd-1, t+14), fill=c[1+(wd > 3)]); d.line((x, t+15-he, x, t+14), fill=c[3 if wd > 2 else 2]); d.line((x+wd-1, t+16-he, x+wd-1, t+14), fill=c[0])
                if wd > 2 and q.random() < .7: d.line((x+1, t+18-he, x+wd-2, t+18-he), fill=(150, 120, 76)); d.line((x+1, t+12, x+wd-2, t+12), fill=(110, 86, 60))
                x += wd
    for x in (1, 49, 95, 143): d.rectangle((x, 9, x+3, h-2), fill=W[3]); d.line((x, 9, x, h-2), fill=W[5]); d.line((x+3, 9, x+3, h-2), fill=W[1])
    d.rectangle((0, 2, w-1, 11), fill=W[0]); d.rectangle((1, 3, w-2, 9), fill=W[4]); d.line((1, 3, w-2, 3), fill=W[6]); d.line((1, 9, w-2, 9), fill=W[2])
    for x in range(6, w-6, 8): d.rectangle((x, 5, x+3, 7), fill=W[2])
    d.rectangle((0, h-5, w-1, h-1), fill=W[4]); d.line((0, h-5, w-1, h-5), fill=W[6]); d.line((0, h-1, w-1, h-1), fill=W[0])
    for o, c in ((2, (10, 8, 16)), (0, None)):  # ladder
        for k in range(0, 92):
            y = 12+k; x = 64+k*.16
            for e in (0, 14):
                u = int(x+e)+o
                if c: d.point(((u, y+1), (u+1, y+1)), fill=c)
                else: d.point((u, y), fill=(164, 122, 82)); d.point((u+1, y), fill=(112, 76, 54)); d.point((u+2, y), fill=W[0])
            if k % 9 == 4: d.line((int(x)+2+o, y+(1 if c else 0), int(x)+14+o, y+(1 if c else 0)), fill=c or (150, 110, 74)); c or d.line((int(x)+3, y+1, int(x)+13, y+1), fill=W[1])
    return im
def gear_teeth(r, cx, cy, rad, n, z, mat, w=5, h=6):
    for i in range(n): a = tau*(i+.25)/n; x, y = cx+rad*math.cos(a), cy+rad*math.sin(a); u, v = r.local(x, y, a); r.slab((abs(u) < h) & (abs(v) < w/2), z, mat, 1.2)
def hoist_wheel():
    """the wheel that carries the weight, its chain running down over the rim"""
    r = Relief(112, 100); cx, cy = 56, 46
    for s in (-1, 1): r.poly([(cx+s*6, 30), (cx+s*14, 30), (cx+s*44, 100), (cx+s*33, 100)], 5, 'wood', 2); r.box(cx+s*39-9, 90, cx+s*39+9, 100, 8, 'stone', 2)
    gear_teeth(r, cx, cy, 39, 20, 13, 'bronze', 7, 6); r.ring(cx, cy, 33, 5.5, 10, 'bronze'); r.ring(cx, cy, 25, 2, 9, 'bronze')
    for i in range(6): a = tau*i/6+.26; r.cap(cx, cy, cx+32*math.cos(a), cy+32*math.sin(a), 4.4, 2.8, 8, 'bronze')
    r.ell(cx, cy, 11, 11, 14, 6, 'brass'); r.dent(cx, cy, 4, 4, 9, dark=2); im = r.image(); d = ImageDraw.Draw(im); b = MAT['iron'][0]
    for i, y in enumerate(range(50, 100, 5)):
        if i % 2: d.rectangle((cx-1, y-1, cx+1, y+5), fill=b[0]); d.line((cx, y, cx, y+4), fill=b[5])
        else: d.ellipse((cx-4, y-1, cx+3, y+6), fill=b[0]); d.ellipse((cx-3, y, cx+2, y+5), outline=b[4]); d.line((cx-3, y+2, cx-3, y+3), fill=b[6])
    return im
def cask():
    """a cask as long as a cart, lying on its cradle, with a tap at the end"""
    r = Relief(112, 66); cx, cy = 56, 32; u = (r.X-cx)/50; half = 17+9*(1-u*u); v = r.Y-cy; body = (abs(u) < 1) & (abs(v) < half)
    for x in (cx-28, cx+28): r.poly([(x-10, 52), (x+10, 52), (x+14, 65), (x-14, 65)], 9, 'wood', 2, -.8)
    stave = np.abs(((v/half*4.5) % 1)-.5); r.put(body, 10+np.sqrt(np.clip(half**2-v**2, 0, None))*.8-np.clip(stave-.4, 0, 1)*14, 'wood', .3)
    for x, w in ((cx-46, 3.4), (cx-27, 3), (cx+27, 3), (cx+46, 3.4)): r.put(body & (abs(r.X-x) < w), 12+np.sqrt(np.clip(half**2-v**2, 0, None))*.8, 'bronze')
    r.ell(cx, cy-20, 5, 3.4, 30, 4, 'brass'); im = r.image(); d = ImageDraw.Draw(im); B = MAT['brass'][0]
    for x, y in ((cx-52, cy+9),): d.rectangle((x-3, y-2, x+6, y+3), fill=B[0]); d.rectangle((x-2, y-1, x+6, y+2), fill=B[4]); d.line((x-2, y-1, x+6, y-1), fill=B[6]); d.rectangle((x-2, y+3, x+1, y+7), fill=B[3]); d.rectangle((x, y-6, x+2, y-2), fill=B[5]); d.line((x-2, y-7, x+4, y-7), fill=B[6])
    return im
def organ():
    """an organ as wide as the room, the stairs go up between its two halves"""
    w, h, m = 222, 112, 111; r = Relief(w, h); P = []
    for s in (-1, 1):
        r.box(m+s*77-33, 88, m+s*77+33, 112, 7, 'wood', 2); r.box(m+s*77-35, 84, m+s*77+35, 91, 12, 'wood', 2)
        for i in range(6): P.append((m+s*(48+i*11.4), 28-i*4.6 if i < 5 else 20, 70, i % 3 == 2))
    for i in range(-3, 4): P.append((m+i*10.6, 6+abs(i)*3, 18+abs(i)*.01, i % 3 == 2))
    for x, top, low, old in P:
        r.cap(x, top+5, x, low, 4.9, 4.9, 6, 'bronze' if old else 'brass'); r.box(x-4.9, top, x+4.9, top+5, 12, 'brass', 1.6)
        if low > 50: r.cap(x, low+3, x, 84, 4.2, 1.8, 6, 'brass')
    r.box(m-42, 20, m+42, 27, 12, 'wood', 2); im = r.image(); d = ImageDraw.Draw(im); B = MAT['brass'][0]; W = MAT['wood'][0]
    for x, top, low, old in P:
        if low > 50: x = int(x); d.rectangle((x-3, low-3, x+2, low+1), fill=B[0]); d.line((x-3, low+2, x+2, low+2), fill=B[6])
    for s in (-1, 1):
        for i in range(4): x = m+s*77-27+i*14; d.rectangle((x, 95, x+11, 107), fill=W[1]); d.line((x, 108, x+11, 108), fill=W[5])
    return im
SKULL = ('..xxxxx..', '.xaaaaax.', 'xabbbbaax', 'xabbbbbax', 'xbkkbkkax', 'xbkkbkkax', 'xabbkbbcx', '.xbbbbcx.', '.xbkbkcx.', '..xxxxx..')
def skull(d, x, y, t, flip=False):
    b = MAT['bone'][0]; c = dict(x=b[0], a=b[min(6, t)], b=b[t-1], c=b[max(1, t-2)], k=(12, 9, 20))
    for j, r in enumerate(SKULL):
        for i, k in enumerate(r[::-1] if flip else r):
            if k != '.': d.point((x+i, y+j), fill=c[k])
def bone_wall():
    """the wall of the dead: rows of skulls between the ends of long bones, a cross of paler ones, an arch around it"""
    w, h = 142, 96; im = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im); q = R_(11); b = MAT['bone'][0]; m = w//2
    inside = lambda x, y: 6 <= x < w-6 and (y > 46 or ((x-m+.5)/(m-6))**2+((y-46)/42)**2 < 1)
    for y in range(h-3):
        for x in range(w):
            if inside(x, y): d.point((x, y), fill=(17, 13, 26))
    y = h-15; k = 0
    while y > 0:
        for i in range(-1, 16):
            x = i*10+(5 if k % 2 else 0)+1; cx, cy = x+4, y+5
            if not all(inside(x+a, y+e) for a in (0, 8) for e in (0, 9)) or q.random() < .02: continue
            cross = abs(cx-m) < 9 and 14 < cy or abs(cx-m) < 38 and 36 < cy < 52
            skull(d, x, y, 5+(q.random() < .25) if cross else 3+(q.random() < .3), q.random() < .5)
        y -= 10; k += 1
        if k % 2 == 0:  # butt ends of long bones
            y -= 1
            for x in range(8, w-8, 6):
                if inside(x, y+4) and inside(x+5, y+4) and y > 4: t = 3; d.rectangle((x, y+4, x+4, y+8), fill=b[0]); d.rectangle((x+1, y+5, x+3, y+7), fill=b[t]); d.point((x+1, y+5), fill=b[t+1]); d.point((x+2, y+6), fill=b[1])
            y -= 5
    r = Relief(w, h); e = np.sqrt(((r.X-m)/(m-3))**2+((r.Y-46)/45)**2); o = np.sqrt(((r.X-m)/(m-9))**2+((r.Y-46)/39)**2)
    r.slab(((r.Y <= 46) & (e < 1) & (o > 1)) | ((r.Y > 46) & (abs(r.X-m) < m-3) & (abs(r.X-m) > m-9)), 7, 'stone', 2); r.box(0, h-6, w, h, 8, 'stone', 2); im.alpha_composite(r.image())
    return im
def angel():
    """an angel bowed over its sword, wings open to both sides"""
    r = Relief(112, 92); m = 56; k = .82; r.X = 56+(r.X-56)/k; r.Y = r.Y/k
    for s in (-1, 1):  # three layers of feathers hang from the arm of the wing, the outer ones long
        for n, base, lo, hi, rad, z in ((13, 0, 34, 74, 3.7, 3), (10, 0, 22, 40, 3.6, 7), (8, 0, 12, 22, 3.4, 10)):
            for i in range(n):
                t = i/(n-1); x, y = (9+t/.5*17, 38-t/.5*20) if t < .5 else (26+(t-.5)/.5*16, 18-(t-.5)/.5*4); a = .02+.2*t; l = lo+(hi-lo)*t**.8; r.cap(m+s*x, y, m+s*(x+l*math.sin(a)), y+l*math.cos(a), rad, rad*.75, z+t, 'stone', -.5 if n == 13 else -.1)
        r.cap(m+s*8, 40, m+s*26, 18, 5, 5, 14, 'pale'); r.cap(m+s*26, 18, m+s*43, 14, 5, 3.4, 14, 'pale')
    r.poly([(m-11, 40), (m+11, 40), (m+22, 102), (m-22, 102)], 14, 'stone', 5)
    for x in (-15, -9, -3, 4, 10, 16): r.cap(m+x*.45, 56, m+x, 101, 1.8, 3.1, 14, 'pale')
    r.ell(m, 42, 15, 9, 14, 7, 'pale')
    for s in (-1, 1): r.cap(m+s*13, 43, m+s*12, 56, 5, 4.5, 18, 'pale'); r.cap(m+s*12, 56, m+s*2, 62, 4.5, 3.4, 21, 'pale')
    r.ell(m, 28, 9.5, 11, 17, 8, 'pale'); r.dent(m, 31, 5.6, 7.4, 12, dark=1); r.ell(m, 31.5, 4.4, 6, 14, 5, 'pale')
    r.ring(m, 24, 15.5, 1.7, 5, 'brass'); r.box(m-27, 101, m+27, 112, 20, 'stone', 2.5)
    r.cap(m, 64, m, 100, 2.4, 1.6, 26, 'iron', 1); r.box(m-9, 64, m+9, 68, 29, 'brass', 1.3); r.cap(m, 55, m, 64, 2, 2, 27, 'brass')
    im = r.image(); d = ImageDraw.Draw(im); g = S.RGB; d.line((m-3, 25, m-2, 25), fill=g[2]); d.line((m+1, 25, m+2, 25), fill=g[2]); d.point((m, 29), fill=g[3]); return im
def fountain():
    """a bearded face of stone, water runs from its mouth into the basin under it"""
    r = Relief(132, 104); m = 66
    r.ell(m, 44, 36, 42, 2, 16, 'stone')
    for i in range(13):  # hair and beard in thick locks
        a = math.pi*(1+i/12); x, y = m+32*math.cos(a), 36+28*math.sin(a); r.cap(x, y, m+50*math.cos(a), 40+39*math.sin(a), 7, 4, 7, 'stone', -.4)
    for s in (-1, 1):
        for i in range(5): r.cap(m+s*(12+i*6), 66-i*4, m+s*(17+i*8), 92-i*7, 6, 3, 10-i, 'stone', -.2)
        r.cap(m+s*6, 33, m+s*27, 30, 4.4, 5, 15, 'pale'); r.ell(m+s*20, 50, 10, 7, 12, 7, 'pale', s*.5)
        r.dent(m+s*15, 40, 8, 5.4, 11); r.ell(m+s*15, 40.5, 5, 3.4, 12, 4, 'pale'); r.cap(m+s*3, 58, m+s*22, 64, 5, 3.4, 16, 'pale')
    r.cap(m, 34, m, 51, 4, 6.4, 17, 'pale'); r.ell(m, 69, 13, 9, 14, 3, 'stone'); u = ((r.X-m)/10)**2+((r.Y-69)/7)**2; r.hole(u < 1, z=3)
    r.box(m-48, 88, m+48, 104, 22, 'stone', 3); r.box(m-52, 86, m+52, 92, 25, 'pale', 2)
    im = r.image(); d = ImageDraw.Draw(im); w = MAT['water'][0]; q = R_(2)
    d.rectangle((m-46, 84, m+45, 87), fill=w[1]); d.line((m-46, 84, m+45, 84), fill=w[0])
    for x in range(-7, 8):
        t = q.choice((3, 4, 4, 5)); c0 = 68-int(.05*x*x)
        for y in range(c0, 87): d.point((m+x, y), fill=w[max(1, min(6, t+(1 if (y*3+x*5) % 11 < 2 else 0)-(1 if abs(x) > 5 else 0)))])
    for x in range(-15, 16, 3): d.line((m+x, 85+(x % 2), m+x+1, 85+(x % 2)), fill=w[5 if abs(x) < 10 else 3])
    d.line((m-8, 84, m+8, 84), fill=w[6]); return im
def clock():
    """a tower clock that stands still at five to twelve"""
    r = Relief(82, 90); c, y0 = 41, 40
    r.poly([(4, 90), (4, 78), (12, 72), (70, 72), (78, 78), (78, 90)], 6, 'stone', 3); r.ring(c, y0, 35.5, 4.4, 6, 'pale'); d_ = np.hypot(r.X-c, r.Y-y0); r.put(d_ < 32, np.full(d_.shape, 4.), 'bone', .1); r.ring(c, y0, 30.6, 1.3, 5, 'brass'); r.ring(c, y0, 16, .9, 4.6, 'brass', -1)
    im = r.image(); d = ImageDraw.Draw(im); k = (20, 15, 28); B = MAT['brass'][0]
    for i in range(12):  # strokes that point to the middle, as many as the numeral has
        a = tau*i/12; n = {0: 3, 3: 3, 6: 3, 9: 3}.get(i, 1); s, co = math.sin(a), -math.cos(a)
        for j in range(n): o = (j-(n-1)/2)*3; d.line((c+19.5*s-o*co, y0+19.5*co+o*s, c+27*s-o*co, y0+27*co+o*s), fill=k, width=2 if n == 1 else 1)
    for a, n, w in ((-tau*5/60, 25, 2), (-.05, 15, 3)):
        e = (c+n*math.sin(a), y0-n*math.cos(a)); b = (c-7*math.sin(a), y0+7*math.cos(a)); d.line(b+e, fill=(14, 10, 20), width=w+2); d.line(b+e, fill=(60, 52, 66), width=w)
    d.ellipse((c-4, y0-4, c+3, y0+3), fill=B[0]); d.ellipse((c-3, y0-3, c+2, y0+2), fill=B[5]); return im
def sluice():
    """a sluice gate half raised between two posts, the water shoots out below it into the canal"""
    r = Relief(128, 122); m = 64
    for s in (-1, 1): r.box(m+s*46-11, 12, m+s*46+11, 108, 10, 'stone', 3); r.box(m+s*46-14, 6, m+s*46+14, 18, 14, 'pale', 3); r.box(m+s*34-2.5, 18, m+s*34+2.5, 108, 7, 'iron', 1)
    r.box(m-50, 0, m+50, 9, 12, 'wood', 2.5); r.hole(np.zeros(r.z.shape, bool)); r.box(m-32, 24, m+32, 70, 6, 'wood', 1)
    for y in (30, 47, 64): r.box(m-32, y-3, m+32, y+3, 9, 'iron', 1.3)
    for s in (-1, 1): r.box(m+s*13-2.5, 9, m+s*13+2.5, 66, 11, 'bronze', 1.2)
    r.ring(m, 15, 12, 3, 16, 'bronze'); gear_teeth(r, m, 15, 15, 12, 17, 'bronze', 4, 3); r.ell(m, 15, 5, 5, 16, 4, 'brass')
    for i in range(4): a = tau*i/4+.4; r.cap(m, 15, m+11*math.cos(a), 15+11*math.sin(a), 1.8, 1.5, 15, 'bronze')
    im = r.image(); d = ImageDraw.Draw(im); w = MAT['water'][0]; q = R_(8); W = MAT['wood'][0]; I = MAT['iron'][0]
    for x in range(m-32, m+32, 8):
        for y in range(25, 70):
            if im.getpixel((x, y))[:3] in W: d.point((x, y), fill=W[0]); im.getpixel((x+1, y))[:3] in W and d.point((x+1, y), fill=W[5])
    for s in (-1, 1):
        for y in range(12, 64, 4): d.line((m+s*13-2, y, m+s*13+1, y), fill=S.BRONZE[1])
        for y in (30, 47, 64): d.rectangle((m+s*25-1, y-1, m+s*25, y), fill=I[6])
    d.rectangle((m-32, 70, m+31, 121), fill=w[1]); d.line((m-32, 70, m+31, 70), fill=(12, 10, 24)); d.line((m-32, 71, m+31, 71), fill=w[0])
    x = m-32
    while x < m+32:
        n = q.choice((2, 2, 3, 4)); t = q.choice((2, 3, 3, 4, 5)); a = q.randrange(72, 76); d.rectangle((x, a, min(x+n-1, m+31), 121), fill=w[t])
        for y in range(a, 116, q.choice((7, 9, 12))): d.line((x, y, min(x+n-1, m+31), y), fill=w[min(6, t+1)])
        x += n
    for x in range(m-32, m+32): h = 117-int(3*abs(math.sin(x*.55)))-q.randrange(0, 2); d.line((x, h, x, 121), fill=w[6 if (x*5) % 7 < 3 else 5])
    return im
def water_wheel():
    """the wheel that drives the works, fed from a trough above"""
    r = Relief(144, 106); cx, cy = 72, 54
    for i in range(16): a = tau*i/16; u, v = r.local(cx+43*math.cos(a), cy+43*math.sin(a), a); r.slab((abs(u) < 7.5) & (abs(v) < 2.2), 9, 'wood', 1, .8)
    r.ring(cx, cy, 43, 3.4, 7, 'wood', .4); r.ring(cx, cy, 33, 2.6, 7, 'wood', .2)
    for i in range(8): a = tau*i/8+.2; r.cap(cx, cy, cx+42*math.cos(a), cy+42*math.sin(a), 3, 2.6, 6, 'wood', .2)
    r.ell(cx, cy, 10, 10, 12, 6, 'bronze'); r.ell(cx, cy, 4, 4, 18, 3, 'brass')
    r.box(0, 2, 44, 13, 12, 'wood', 2); r.box(2, 13, 9, 106, 6, 'wood', 2); r.box(30, 13, 35, 30, 5, 'wood', 1.5)
    r.box(8, 92, 136, 106, 20, 'stone', 3); r.box(4, 90, 140, 96, 23, 'pale', 2)
    im = r.image(); d = ImageDraw.Draw(im); w = MAT['water'][0]; q = R_(4)
    d.line((3, 4, 43, 4), fill=w[4]); d.line((3, 5, 43, 5), fill=w[3])
    for i in range(11):  # over the lip, then down with the buckets on the left side of the wheel
        for y in range(5, 90):
            t = (3, 4, 5, 3, 4, 6, 4, 3, 5, 4, 3)[i]
            if y < 17: x = 42+i*.9+(y-5)*.25
            else:
                v = y-cy; x = cx-math.sqrt(max(0, 49**2-v*v))+i*.8-3 if y > 26 else 42+i*.9+3-(y-17)*.55
            if y < 26 or (y*3+i*5) % 11 < 7: d.point((int(x), y), fill=w[max(2, t-(y > 60))])
    d.rectangle((10, 88, 133, 91), fill=w[1]); d.line((10, 88, 133, 88), fill=w[3])
    for x in range(14, 60, 4): d.line((x, 89, x+2, 89), fill=w[5])
    return im
def pipes():
    """thick pipes along the whole wall, one hand wheel for all of them"""
    w, h = 158, 66; r = Relief(w, h); cx, cy = 74, 32
    r.cap(-8, 14, w+8, 14, 7, 7, 3, 'bronze'); r.cap(-8, 50, w+8, 50, 8.5, 8.5, 3, 'bronze')
    for x in (20, 128): r.cap(x, 14, x, 50, 6, 6, 4, 'bronze')
    for x in (8, 38, 110):
        for y, q in ((14, 9.5), (50, 11)): r.box(x-3.5, y-q, x+3.5, y+q, 14, 'bronze', 2, .4)
    for y, q in ((14, 10), (50, 11.5)): r.box(w-7, y-q, w-1, y+q, 16, 'bronze', 2, .6)
    for x in (20, 128): r.box(x-9, 29, x+9, 35, 13, 'bronze', 2, .4)
    r.ell(cx, cy, 15, 15, 6, 8, 'bronze'); r.ring(cx, cy, 25, 3.6, 18, 'brass')
    for i in range(6): a = tau*i/6+.5; r.cap(cx, cy, cx+24*math.cos(a), cy+24*math.sin(a), 2.8, 2.2, 17, 'brass'); r.ell(cx+25*math.cos(a), cy+25*math.sin(a), 5, 5, 20, 4, 'brass')
    r.ell(cx, cy, 6.5, 6.5, 20, 5, 'brass'); im = r.image(); d = ImageDraw.Draw(im)
    for c in (143,):  # a gauge
        d.ellipse((c-8, 24, c+7, 39), fill=S.RGB[0]); d.ellipse((c-7, 25, c+6, 38), fill=S.BRONZE[5]); d.ellipse((c-5, 27, c+4, 36), fill=(176, 168, 146)); d.line((c, 32, c+3, 29), fill=(30, 20, 30)); d.line((c-1, 32, c+2, 29), fill=(30, 20, 30))
    return im
def tools():
    """tools for giants on a board: hammer, saw, tongs"""
    r = Relief(80, 68); r.Y = r.Y*1.1; r.box(0, 0, 80, 74, 3, 'wood', 2, -1.4)
    r.cap(16, 20, 16, 66, 3, 3.4, 9, 'wood', .6); r.box(4, 7, 29, 21, 14, 'iron', 3, .8)
    r.poly([(36, 20), (49, 20), (45, 64), (37, 64)], 9, 'iron', 1, .6); r.ring(42, 13, 6, 2.6, 11, 'wood', .8)
    for s in (-1, 1): r.cap(65, 27, 65+s*7, 66, 2.6, 2, 9, 'iron', .6); r.cap(65, 27, 65+s*8, 16, 3, 3, 10, 'iron', .6); r.cap(65+s*8, 16, 65+s*2, 6, 3, 2, 10, 'iron', .6)
    r.ell(65, 27, 4, 4, 12, 3, 'brass'); im = r.image(); d = ImageDraw.Draw(im); I = MAT['iron'][0]
    for y in range(19, 57, 4): x = 49-int((y-18)*.1); d.polygon(((x, y), (x+3, y+1), (x, y+3)), fill=I[5])
    for x in (9, 23): d.point(((x, 9), (x+1, 9)), fill=I[6])
    return im
# --- laid into the floor: worn metal and stone, darker than every warning
INLAY = ((84, 66, 62), (108, 84, 68), (128, 102, 78)); CUT = (26, 21, 38)
def inlay(ground, cx, cy, half, fn, seed, wear=.13):
    """fn(x, y) gives None, 0 to 2 for metal, or a colour for stone. Every metal line gets a dark cut below it"""
    q = R_(seed); gap = {(i, j) for i in range(-60, 60) for j in range(-60, 60) if q.random() < wear}; g = ground.load(); hit = {}
    for y in range(-half, half+1):
        for x in range(-half, half+1):
            k = fn(x, y)
            if k is not None and (isinstance(k, tuple) or (x//5, y//5) not in gap): hit[x, y] = k
    for (x, y), k in hit.items():
        if isinstance(k, tuple): c = k if (cx+x) % 16 and (cy+y) % 16 else tuple(int(v*.72) for v in k); g[cx+x, cy+y] = c+(255,)
    for (x, y), k in hit.items():
        if not isinstance(k, tuple):
            g[cx+x, cy+y] = INLAY[k if (cx+x) % 16 and (cy+y) % 16 else 0]+(255,)
            if isinstance(hit.get((x, y+1)), (tuple, type(None))): g[cx+x, cy+y+1] = CUT+(255,)
def floor_book(ground, cx, cy):
    """an open book, nine metres wide"""
    def fn(x, y):
        a = abs(x); top = -34-int(7*math.sin(min(1, a/66)*math.pi)) if a <= 66 else 99; bot = top+68
        if a > 70: return None
        if a > 66 or y > bot or y < top:
            t2 = -34; return 1 if (66 < a <= 70 and -28 < y < 42 and a > 68) or (bot < y <= bot+6 and y > bot+4) else (50, 40, 60) if (66 < a < 70 and -28 < y < 42 or bot < y <= bot+4) else None
        if a < 2: return 1
        if a < 7: return (40, 35, 54)
        if y-top < 2 or bot-y < 2 or 66-a < 2: return 1
        u, v = a-12, y-top-10
        if 0 <= u < 46 and 0 <= v < 50 and v % 8 < 2 and not (x < 0 and 46-u < 22 and v < 22) and ((a*13+v//8*29) % 37 > 4) and not (v > 40 and u > 24): return (52, 45, 66)
        if x < 0 and 36 <= a < 58 and 0 <= v < 20: e = min(a-36, 57-a, v, 19-v); return 0 if e < 1 else 1 if abs(abs(a-47)*1.9-v+1) < 1.6 or v in (11, 12) and abs(a-47) < 6 else (58, 50, 74)
        return (68, 60, 84) if a > 12 else (58, 51, 74)
    inlay(ground, cx, cy, 72, fn, 1, .07)
def bell_half(y, t, b):
    v = (y-t)/(b-t)
    return None if not 0 <= v <= 1 else 24*math.sqrt(min(1, v/.16)) if v < .16 else 24+9*((v-.16)/.56)**1.2 if v < .72 else 33+17*((v-.72)/.28)**1.7
def floor_bell(ground, cx, cy):
    """a bell inside a ring, eight metres wide, cracked like the one of the warden"""
    def fn(x, y):
        e = math.hypot(x, y)
        if 62 < e <= 64.4 or 54.4 < e <= 55.6: return 1
        if 55.6 < e <= 62: a = (math.atan2(y, x)/tau*36) % 1; return 0 if abs(a-.5) < .09 else (46, 40, 60)
        if e > 64: return None
        y += 4; w = bell_half(y, -36, 34)
        if math.hypot(x, y+41) < 7.5 and y < -35: return 1 if math.hypot(x, y+41) > 4.4 else None
        if 34 < y < 46 and math.hypot(x, y-36) < 8: return 2 if math.hypot(x, y-36) > 6 or x < -2 else 1
        if w is None or abs(x) > w: return None
        c = 9+(y-4)*.1+((y//5*7) % 5-2)*1.6
        if y > 2 and abs(x-c) < .8+max(0, y-8)*.07: return CUT
        if w-abs(x) < 2.2 or y > 31 or y < -33.5: return 1
        if y in (-18, -17, 16, 17, 22): return 1
        if abs(x) < 1.6 and -12 < y < 11 or -6 < y < -2 and abs(x) < 7: return 0
        return (74, 60, 66) if x < -w*.45 else (62, 50, 62) if x < w*.35 else (52, 42, 58)
    inlay(ground, cx, cy, 66, fn, 2)
def floor_sun(ground, cx, cy):
    """a sun with a quiet face, in a room where nobody fights"""
    def fn(x, y):
        x, y = x/.88, y/.88; e = math.hypot(x, y); a = (math.atan2(y, x)/tau*16) % 1; i = int((math.atan2(y, x)/tau*16) % 16)
        if 73.8 < e <= 76 or 69.6 < e <= 70.9: return 1
        if e > 74: return None
        if e <= 29:
            if e > 27: return 2
            f = lambda px, py, rx, ry: ((x-px)/rx)**2+((y-py)/ry)**2
            if any(.55 < f(s*10, -5, 6, 3.4) < 1.25 and y > -6 for s in (-1, 1)) or any(abs(y+13+abs(x-s*10)*-.12-abs(x-s*10)**2*.03) < 1 and abs(x-s*10) < 7 for s in (-1, 1)): return CUT
            if abs(x-2) < 1 and -6 < y < 7 or abs(y-7) < 1 and -2 < x < 3: return CUT
            if abs(y-15+x*x*.03) < 1.1 and abs(x) < 9: return CUT
            return (106, 85, 71) if x+y < -12 else (93, 74, 66) if x+y < 16 else (78, 62, 61)
        if e < 32: return CUT
        long_ = i % 2 == 0; n = 68 if long_ else 54; w = (1-(e-32)/(n-32))*.46; o = abs(a-.5)
        if e < n and o < w: return 2 if w-o < .07+.0006*e else (94, 75, 66) if a < .5 else (74, 58, 60)
        return None
    inlay(ground, cx, cy, 78, fn, 3, .06)
def floor_anchor(ground, cx, cy):
    """a ship's anchor in the floor of the lowest landing: the works once had a harbour"""
    def seg(x, y, a, b, c, e): t = max(0, min(1, ((x-a)*(c-a)+(y-b)*(e-b))/((c-a)**2+(e-b)**2))); return math.hypot(x-a-t*(c-a), y-b-t*(e-b))
    def inside(x, y):
        a = abs(x); r_ = abs(math.hypot(x, y+54)-9); arc = abs(math.hypot(x, y-8)-44) if y > 8 else 99
        fluke = 99 if not (a+y > 38 and a-y < 54 and y > -10+(a-44)*.0 and a > 33 and y < 24 and (y+12) > abs(a-44)*1.7) else 0
        return min(seg(x, y, 0, -45, 0, 50)-4.6, r_-2.6, seg(x, y, -26, -34, 26, -34)-3.4, math.hypot(a-28, y+34)-5, arc-(5.2 if y > 14 else 4.4), fluke)
    def fn(x, y):
        e = inside(x, y)
        if e <= 0: lit_ = inside(x-1.6, y-1.6) > 0; low = inside(x+1.6, y+1.6) > 0; return 2 if lit_ else 0 if low else (82, 65, 64)
        q = math.hypot(x, y)
        if 69 < q <= 71 or 65.4 < q <= 66.4: return 1
        return None
    inlay(ground, cx, cy, 72, fn, 4, .06)
def abbey_gate():
    """the gate of the abbey, six metres wide, two wings with a bell on them; it stays shut"""
    w, h = 104, 74; r = Relief(w, h); m = 52; u = (r.X-m)/50; top = 30-27*np.sqrt(np.clip(1-u*u, 0, 1))**.9; frame = (abs(u) < 1) & (r.Y > top); u2 = (r.X-m)/40; top2 = 31-20*np.sqrt(np.clip(1-u2*u2, 0, 1)); inner = (abs(u2) < 1) & (r.Y > top2)
    r.slab(frame & ~inner, 9, 'stone', 2.5); r.put(inner, np.full(u.shape, 4.) -((r.X-m) % 8 < .8)*1.5, 'wood', .2); r.put(inner & (abs(r.X-m) < .7), np.full(u.shape, 4.), 'dark')
    for y in (29, 62): r.put(inner & (abs(r.Y-y) < 3), 6.5-abs(r.Y-y)*.3, 'iron')
    for s in (-1, 1): r.ring(m+s*9, 53, 4, 1.3, 9, 'iron', .5)
    for y in range(-15, 14):  # the bell of the abbey
        b = bell_half(y*2.4, -36, 34)
        if b: r.put((abs(r.Y-(y+41)) <= .5) & (abs(r.X-m) < b/2.5), 9+np.sqrt(np.clip((b/2.5)**2-(r.X-m)**2, 0, None))*.6, 'brass')
    r.cap(m, 56, m, 58, 3, 3, 9, 'brass'); r.ring(m, 24, 3, 1.3, 9, 'brass'); im = r.image(); d = ImageDraw.Draw(im); g = S.RGB; wd = MAT['wood'][0]
    for y in range(28, 60):  # the bell hangs in front of the wood and throws a shadow on it
        for x in range(66, 30, -1):
            if im.getpixel((x-4, y-3))[:3] in MAT['brass'][0] and im.getpixel((x, y))[:3] in wd: d.point((x, y), fill=wd[1])
    d.rectangle((m-8, 11, m+7, 16), fill=MAT['iron'][0][0]); d.rectangle((m-7, 12, m+6, 15), fill=MAT['iron'][0][3]); d.line((m-7, 12, m+6, 12), fill=MAT['iron'][0][5]); d.rectangle((m-2, 16, m+1, 21), fill=MAT['iron'][0][0]); d.line((m-1, 16, m-1, 21), fill=MAT['iron'][0][5])
    for i in range(1, 12):  # joints of the arch
        a = math.pi*(1+i/12); d.line((m+41*math.cos(a), 31+20*math.sin(a), m+49*math.cos(a), 30+26*math.sin(a)), fill=g[2])
    for y in range(40, 74, 11):
        for a in (3, 93): d.line((a, y, a+7, y), fill=g[2])
    for y in (29, 62):
        for x in range(m-34, m+36, 11):
            if abs(x-m) > 4: d.rectangle((x, y-1, x+1, y), fill=MAT['iron'][0][6])
    return im
WALL = dict(abbey_gate=abbey_gate, rose_window=rose_window, books=books, hoist_wheel=hoist_wheel, cask=cask, organ=organ, bone_wall=bone_wall, angel_wall=angel, fountain=fountain, clock=clock, sluice=sluice, water_wheel=water_wheel, pipes=pipes, tools=tools)
FLOOR = dict(floor_book=floor_book, floor_bell=floor_bell, floor_sun=floor_sun, floor_anchor=floor_anchor)
if __name__ == '__main__':
    o = Image.new('RGBA', (1000, 640), (50, 44, 66, 255)); x = y = 8; row = 0
    for k, f in WALL.items():
        im = f()
        if x+im.width > 992: x = 8; y += row+8; row = 0
        o.alpha_composite(im, (x, y)); x += im.width+8; row = max(row, im.height)
    op = Image.new('RGBA', (40, 50), (10, 8, 18, 255)); im = skull_stair(op); o.alpha_composite(im, (x, y))
    for i, f in enumerate(FLOOR.values()): f(o, 90+i*170, 540)
    o.convert('RGB').resize((2000, 1280), 0).save(sys.argv[1])
