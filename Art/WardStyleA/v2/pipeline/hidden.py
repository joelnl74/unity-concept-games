"""The hidden spells of the mages: one element wrapped in another, what a strong spell makes of something on the floor, and the blink.
python hidden.py <out folder>. Impacts have 8 frames, what stays has 4 and loops. 16 pixels are one metre."""
import sys, math, random
import numpy as np
from PIL import Image, ImageDraw
import burst, elements, party, spikes
from burst import field, rgb, strip
from elements import FIRE, SEA, BOLT, EARTH, MUD, MIST, FLAT, L6, Frame, ink, zigzag, bolt, star, pond, mist, flame, lightning, rock, sparks, scorch
GLASS = ('123040', '1f5a6a', '3f97a0', '86d4cf', 'd6fbf2', 'ffffff'); CLAY = ('17101a', '3c2a2a', '5c4038', '745246', '967060', 'bd9a80')
DARK = '120a14'
def new(w, h): im = Image.new('RGBA', (w, h)); return im, ImageDraw.Draw(im)
def paint(w, h, parts):
    """parts: (mask, colour, alpha), the later ones on top"""
    im = np.zeros((h, w, 4))
    for m, c, a in parts: im[m] = (*rgb(c), a)
    return Image.fromarray(im.astype('uint8'), 'RGBA')
def firewhirl(w=128, h=136, oy=108, rx=34, top=80):
    """a column of fire that turns: narrow at the foot, wide and torn into single tongues at the top, with gaps that show who stands behind it"""
    n, m = field(301), field(302); y, x = np.mgrid[0:h, 0:w]; o = []; z_ = rx/34
    for f in range(4):
        tt = f/4; t = (oy-y)/top; c = np.clip(t, 0, 1); lean = 5*z_*np.sin(t*3.2+tt*math.tau)*c; half = z_*(11+27*c**1.25+5*np.exp(-(c/.1)**2)); q = (x+.5-w/2-lean)/half
        turn = np.arcsin(np.clip(q, -1, 1))/math.pi; band = (t*2.7-turn*.9+tt+.24*(n(q*2+20, t*6+20)-.5)) % 1
        lick = m(q*3.1+40, np.full_like(q, 20.)+f*1.7)*.65+n(q*7+40, np.full_like(q, 30.)+f*2.3)*.35; crown = .6+.85*np.clip(lick-.24, 0, 1)*(1-.22*np.abs(q)); rag = 1+.3*(m(t*9+20+f*3.7, np.sign(q)*2+30)-.45)
        ok = (t > -.045*np.sqrt(np.clip(1-q*q, 0, 1))-.005) & (t < crown) & (np.abs(q) < rag); near = np.clip((crown-t)/.16, 0, 1)
        z = np.abs(band-.5)*2; i = np.where(z > .82, 4, np.where(z > .56, 3, np.where(z > .3, 2, 1))); i = np.where((z > .93) & (np.abs(q) < .5) & (t < .6), 5, i); i = np.where((np.abs(q) > .84) & (i > 2), 2, i); i = np.where(near < .5, np.minimum(i, 2), i); i = np.where(near < .22, 1, i)
        ok &= ~((z < .07+.2*np.clip(t-.45, 0, 1)) & (np.abs(q) < .8) & (t > .2))
        im, d = new(w, h); F = Frame(w, h, oy)
        for k in range(13):  # the ring at its foot
            a = math.tau*k/13+tt*math.tau/13*2; g = .5+.5*math.sin(k*2.4+f*math.pi/2); F.tongue(w/2+rx*math.cos(a), oy+rx*FLAT*math.sin(a), (2.8+1.2*(k % 3 == 0))*z_, (5+7*g)*z_, 1.5*math.sin(a), L6[:5])
        back = F.image(FIRE); im.alpha_composite(scorch(Image.new('RGBA', (w, h)), w, oy, rx*1.05, 9, DARK, 120)); im.alpha_composite(back)
        im.alpha_composite(paint(w, h, [(ok & (i == k), c_, (150, 205, 235, 245, 255, 255)[k]) for k, c_ in enumerate(FIRE)])); d = ImageDraw.Draw(im); q_ = random.Random(5)
        for k in range(12):  # flakes that tear off the top
            a = q_.uniform(0, math.tau)+tt*math.tau; up = (q_.uniform(0, 1)+tt) % 1; r = (16+22*up)*z_; x_, y_ = int(w/2+r*math.cos(a)), int(oy-top*(.55+.6*up)+r*.3*math.sin(a))
            if 1 < y_ < h-3 and 1 < x_ < w-3: d.rectangle((x_, y_, x_+(up < .5), y_+1+(k % 2)), fill=ink(FIRE[4 if up < .4 else 3 if up < .7 else 2]))
        o.append(im)
    return o
def mudslide(w=112, h=96, oy=58, rx=44):
    """a wave of the same wet earth as the mud on the floor: folds that roll over each other, high in the middle, with a wet light edge and stones that ride on it"""
    n, m = field(311), field(312); o = []; q0 = random.Random(12); X = np.arange(w); S = [(q0.uniform(-.75, .75), q0.uniform(-.7, .6), q0.choice((3, 4, 5)), i) for i in range(9)]
    for f in range(4):
        w_ = math.tau*f/4; im = np.zeros((h, w, 4)); land = {}
        for y_ in range(oy-34, oy+36):
            u, v = (X-w/2+.5)/rx, (y_-oy)/(rx*.74); r = np.hypot(u, v)+.22*(n(u*3+20, v*3+20)-.5); on = r < 1; dome = np.clip(1-r**2.2, 0, 1)
            wave = .5+.5*np.sin(v*9+2.6*n(u*2.2+40, v*1.6+40)*2-w_+u*1.1); lump = m(u*5+20+.25*math.cos(w_), v*6+20+.25*math.sin(w_)); z = dome*(5+11*wave+6*lump); back = .5+.5*np.sin((v-.05)*9+2.6*n(u*2.2+40, (v-.05)*1.6+40)*2-w_+u*1.1); rise = (wave-back)+.5*(lump-.5)
            tone = np.where(rise > .2, 1, np.where(rise > .06, 2, np.where(rise > -.14, 3, 2))); tone = np.where((wave > .86) & (lump > .42), 4, tone); tone = np.where((wave > .95) & (lump > .5), 5, tone); tone = np.where(r > .93, 0, np.where(r > .86, 1, tone))
            for x_ in np.nonzero(on)[0]: t = int(round(y_-z[x_])); im[max(0, t):y_+1, x_] = (*rgb(MUD[tone[x_]]), 255); land[(x_, y_)] = t
        p = Image.fromarray(im.astype('uint8'), 'RGBA'); d = ImageDraw.Draw(p)
        for a, c, z_, i in S: key = (int(w/2+rx*a), int(oy+rx*.74*c)); t = land.get(key); (t is not None) and rock(d, key[0], t-1, z_, random.Random(i))
        for k in range(10):  # spatters at the rim
            a = math.tau*k/10+.2; g = (k*.37+f/4) % 1; x_, y_ = int(w/2+rx*(.92+.2*g)*math.cos(a)), int(oy+rx*.74*(.92+.2*g)*math.sin(a)-12*4*g*(1-g)-2); d.rectangle((x_, y_, x_+1, y_+1), fill=ink(MUD[3+k % 2]))
        o.append(p)
    return o
def arcs(d, q, w, oy, rx, count, turn, z=1., inner=.2, outer=.95):
    for k in range(count):
        a = math.tau*(k+q.uniform(-.25, .25))/count+turn; b = a+q.uniform(-.35, .35); bolt(d, zigzag(q, w/2+rx*inner*math.cos(a), oy+rx*FLAT*inner*math.sin(a), w/2+rx*outer*math.cos(b), oy+rx*FLAT*outer*math.sin(b), rx*.17, rx*.07), z)
def orb(w=112, h=112, oy=70, rx=50):
    """a ball of lightning above the floor: white heart, violet shell that boils, arcs that feel for the slabs around it"""
    o = []; lift = 26; y, x = np.mgrid[0:h, 0:w]; n = field(321)
    for f in range(4):
        q = random.Random(600+f); im, d = new(w, h); u, v = (x-w/2+.5)/(rx*.42), (y-oy+.5)/(rx*.42*FLAT); im.alpha_composite(paint(w, h, [(np.hypot(u, v) < 1, '160c2c', 130)])); d = ImageDraw.Draw(im)
        cx, cy = w/2, oy-lift
        for k in range(5):
            a = math.tau*(k+q.uniform(-.2, .2))/5+f*.8; r = q.uniform(.75, .98); ex, ey = w/2+rx*r*math.cos(a), oy+rx*FLAT*r*math.sin(a); bolt(d, zigzag(q, cx+10*math.cos(a), cy+8*math.sin(a), ex, ey, 9, 4.5), 1.5); d.line((ex-3, ey, ex+3, ey), fill=ink(BOLT[2])); d.line((ex-1, ey, ex+1, ey), fill=ink(BOLT[3]))
        a = np.arctan2(y-cy, x-cx); e = np.hypot(x-cx+.5, y-cy+.5)/(17+(0, 1, 2, 1)[f]); e = e+.34*(n(np.cos(a)*2.6+20+f*1.9, np.sin(a)*2.6+20)-.5)
        im.alpha_composite(paint(w, h, [(e < 1.08, BOLT[0], 255), (e < .98, BOLT[1], 255), (e < .74, '7a55d8', 255), (e < .58, BOLT[2], 255), (e < .4, BOLT[3], 255)])); d = ImageDraw.Draw(im)
        for k in range(2): a_ = q.uniform(0, math.tau); bolt(d, zigzag(q, cx+6*math.cos(a_), cy+6*math.sin(a_), cx+20*math.cos(a_+.6), cy+19*math.sin(a_+.6), 6, 3), 1)
        o.append(im)
    return o
def mantle(w=112, h=96, oy=54, rx=46):
    """lightning that runs around somebody: three heads with a tail along the ring, the middle stays open"""
    o = []
    for f in range(4):
        q = random.Random(640+f); im, d = new(w, h)
        for lane, (r, up, count) in enumerate(((.94, 0, 3), (.72, 17, 2))):
            for k in range(count):
                head = math.tau*k/count+(f/4)*math.tau/count*(1 if lane == 0 else -1); way = -1 if lane == 0 else 1; pts = []; s = 1
                for j in range(9): a = head+way*j*.17; s = -s; rr = r+s*q.uniform(.02, .075); pts.append((w/2+rx*rr*math.cos(a), oy-up+rx*FLAT*rr*math.sin(a)+s*q.uniform(0, 2)))
                bolt(d, pts, 2.2 if lane == 0 else 1.5); x_, y_ = pts[0]; z = 6 if lane == 0 else 4; star(d, x_, y_, z*1.25, z, BOLT[1], q, 5); star(d, x_, y_, z*.9, z*.7, BOLT[2], q, 5); d.rectangle((x_-1, y_-1, x_+1, y_+1), fill=ink(BOLT[3]))
        o.append(im)
    return o
def ember(w=48, h=48, oy=26, rx=18):
    """something hot under the slabs: cracks that glow and fade, loose plates, a thread of smoke"""
    o = []; q0 = random.Random(77); cr = []
    for k in range(6):
        a = math.tau*(k+q0.uniform(-.25, .25))/6; r = 3; p = [(w/2, oy)]
        while r < rx*q0.uniform(.8, 1.02): p.append((w/2+r*math.cos(a), oy+r*FLAT*math.sin(a))); r += 4; a += q0.uniform(-.4, .4)
        cr.append(p)
    for f in range(4):
        im, d = new(w, h); d.ellipse((w/2-rx, oy-rx*FLAT, w/2+rx, oy+rx*FLAT), fill=ink(DARK, 120)); hot = (1, 2, 3, 2)[f]
        for k in range(5): a = math.tau*k/5+.5; rock(d, w/2+rx*.72*math.cos(a), oy+rx*FLAT*.72*math.sin(a)-1, 4+k % 2, random.Random(k+3))
        for p in cr: d.line(p, fill=ink(FIRE[0]), width=3)
        for p in cr: d.line(p[:2+hot], fill=ink(FIRE[1+hot]), width=1)
        z = 3+hot*.7; star(d, w/2, oy, z*1.5, z, FIRE[1], q0, 6); star(d, w/2, oy, z*1.1, z*.7, FIRE[1+hot], q0, 6); d.rectangle((w/2-1, oy-1, w/2, oy), fill=ink(FIRE[2+hot]))
        for k in range(3): g = (k/3+f/12) % 1; x_, y_ = int(w/2+3*math.sin(g*7+k)), int(oy-4-16*g); d.rectangle((x_, y_, x_+1, y_+1), fill=ink(FIRE[4] if g < .35 else FIRE[3] if g < .7 else FIRE[2]))
        o.append(im)
    return o
def sinkhole(n=152):
    """the floor falls into one dark pit: what is left of it is a ragged ring of slabs, some gone, some tipping in, light where they broke"""
    R = n/2-5; y, x = np.mgrid[0:n, 0:n]; u, v = (x-n/2+.5)/R, (y-n/2+.5)/(R*.74); r, a = np.hypot(u, v), np.arctan2(v, u); k, m = field(331), field(332); o = []; q0 = random.Random(23)
    hole = .68+.34*(k(np.cos(a)*1.9+20, np.sin(a)*1.9+20)-.5)+.12*(m(np.cos(a)*6+20, np.sin(a)*6+20)-.5); edge = .95+.14*(m(np.cos(a)*3+60, np.sin(a)*3+60)-.5); P = []
    for _ in range(9000):
        b, c = q0.uniform(0, math.tau), q0.uniform(.5, 1.05); z = q0.choice((7, 10, 13)); p = (c*math.cos(b), c*math.sin(b), z)
        if all(math.hypot(p[0]-j[0], p[1]-j[1]) > (p[2]+j[2])*.58/R for j in P): P.append(p)
    bu, bv = u+.05*(m(u*7+20, v*7+20)-.5), v+.05*(m(u*7+50, v*7+50)-.5); D = np.stack([np.hypot(bu-p[0], bv-p[1])-p[2]*.004 for p in P]); own = D.argmin(0); T = np.sort(D, 0); gap = (T[1]-T[0])*R; tone = np.array([q0.random() for _ in P])[own]; far = np.array([math.hypot(p[0], p[1]) for p in P])[own]; cu, cv = np.array([p[0] for p in P])[own], np.array([p[1] for p in P])[own]; inward = ((bu-cu)*cu+(bv-cv)*cv)/np.maximum(far, .01)
    for f in range(4):
        slip = .03*np.sin(f*math.pi/2+tone*19); pit = r < hole+slip; slab = ~pit & (r < edge) & (gap > 2) & (tone > .1); lit = slab & ((r < hole+slip+.04) | ((gap < 3.6) & (inward < -.02))); wall = pit & (v < 0) & (r > hole+slip-.2-.16*k(a*2.4+40, np.full_like(r, 20.))); depth = r/np.maximum(hole, .1)
        swirl = ((np.log(np.maximum(r, .03))*1.4+a/math.tau*2+f/4) % 1 < .12) & pit & (r > .16) & (k(u*5+50, v*5+50) > .46)
        im = paint(n, n, [(r < edge, '120c16', 235), (pit, '150e1c', 255), (pit & (depth < .84), '0b0711', 255), (pit & (depth < .62), '050308', 255), (swirl, '2a1f34', 255), (wall, EARTH[0], 255), (wall & ((a*9+k(u*9+20, v*3+20)*2) % 1 > .55), '2a2232', 255), (slab, EARTH[1], 255), (slab & (tone > .45), EARTH[2], 255), (slab & (tone > .85), EARTH[3], 255), (lit, EARTH[3], 255), (lit & (r < hole+slip+.03) & (v > -.35), EARTH[4], 255)]); d = ImageDraw.Draw(im)
        for j in range(9):
            b = math.tau*(j*.618 % 1); g = ((j*.37)+f/4) % 1; rr = .7-.5*g; rock(d, n/2+R*rr*math.cos(b+g*.8), n/2+R*.74*rr*math.sin(b+g*.8), (9, 7, 5)[j % 3]*(1-.6*g), random.Random(j))
        o.append(im)
    return o
def stormfog(n, seed):
    """the steam, full of lightning: the same torn streaks in violet tones, three bolts at a time that jump from streak to streak"""
    fog = burst.steamzone(n, seed); R = n/2-6; o = []; swap = {'3a4462': '2a1f52', '55617f': '4b3c86', '6a7696': '6a58ac', '93a1bf': 'a99adf'}
    for f, im in enumerate(fog):
        a = np.array(im); base = a.copy()
        for c, e in swap.items(): a[(base[..., :3] == np.array(rgb(c)).astype(int)).all(-1), :3] = np.array(rgb(e)).astype(int)
        a[..., 3] = np.where(a[..., 3] > 60, np.minimum(255, a[..., 3].astype(int)+45), a[..., 3]); im = Image.fromarray(a, 'RGBA'); d = ImageDraw.Draw(im); q = random.Random(seed*9+f)
        for k in range(3 if n < 170 else 4):
            b = math.tau*(k/3+f*.19)+q.uniform(-.3, .3); r = q.uniform(.3, .6); c = b+q.uniform(.7, 1.25); s = q.uniform(.6, .9); p = zigzag(q, n/2+R*r*math.cos(b), n/2+R*.9*r*math.sin(b), n/2+R*s*math.cos(c), n/2+R*.9*s*math.sin(c), 12, 5); bolt(d, p, 2.3)
            i = len(p)//2; g = c+.9; bolt(d, zigzag(q, *p[i], p[i][0]+R*.24*math.cos(g), p[i][1]+R*.22*math.sin(g), 8, 3), 1.2); star(d, *p[0], 7, 5, BOLT[2], q, 6); star(d, *p[0], 4, 3, BOLT[3], q, 6)
        o.append(im)
    return o
def clay(n, seed):
    """mud that was burnt hard: dark plates of uneven size, cracks between them, a rim that crumbles into single pieces"""
    x, y, u, v, e, r = pond(n, seed); q = random.Random(seed); m, k = field(seed+3), field(seed+5); pts = []
    for _ in range(9000):
        a, c = q.uniform(0, math.tau), 1.08*math.sqrt(q.random()); p = (c*math.cos(a), c*math.sin(a), q.choice((10, 13, 17, 21)))
        if all(math.hypot(p[0]-b[0], p[1]-b[1]) > (p[2]+b[2])*.53/(n/2) for b in pts): pts.append(p)
    bu, bv = u+.09*(m(u*6+20, v*6+20)-.5), v+.09*(m(u*6+50, v*6+50)-.5); D = np.stack([np.hypot(bu-a, bv-b)-z*.012 for a, b, z in pts]); own = D.argmin(0); S = np.sort(D, 0); gap = (S[1]-S[0])*n/2; tone = np.array([q.random() for _ in pts])[own]; cy = np.array([b[1] for b in pts])[own]; cx = np.array([b[0] for b in pts])[own]; up = (bv-cy)*.8+(bu-cx)*.45; o = []
    mid = np.hypot(cx, cy); keep = (mid < .8) | (tone*.5+mid < 1.16); chip = k(u*9+20, v*9+20)
    for f in range(4):
        on = (e < .97+.08*(chip-.5)) & keep; plate = on & (gap > 2.2+1.6*(mid > .62)) & ~((gap < 4.5) & (chip > .66)); lit = plate & (gap < 4.6) & (up < -.05) & (chip > .36); low = plate & (gap < 5) & (up > .03); glow = (e < .72) & (gap < 1.5) & (m(u*3+70+.2*math.cos(f*math.pi/2), v*3+70+.2*math.sin(f*math.pi/2)) > .6)
        o.append(paint(n, n, [(e < .99+.1*(chip-.5), CLAY[0], 190), (on, CLAY[0], 255), (glow, 'a84a18', 255), (plate, '33262a', 255), (plate & (tone > .55), CLAY[1], 255), (plate & (tone < .2), '2a1f25', 255), (low, '231a20', 255), (lit, CLAY[2], 255), (lit & (tone > .6), CLAY[3], 255)]))
    return o
def pressure(w, h, oy, rx, seed):
    """steam that was held too long: a white flash with fire in it, then a hard ring of hot steam, jets along its edge, that tears and thins out"""
    n, m = field(seed), field(seed+1); y, x = np.mgrid[0:h, 0:w]; u, v = (x-w/2+.5)/rx, (y-oy+.5)/(rx*FLAT*1.1); r, a = np.hypot(u, v), np.arctan2(v, u); q = random.Random(seed); o = []; k = round(rx/4.6)
    for f in range(8):
        t = f/7; c = (.3, .62, .84, .93, .97, 1, 1, 1)[f]; wd = (.3, .36, .3, .25, .21, .17, .12, .07)[f]; jet = n(np.cos(a)*k*.33+20, np.sin(a)*k*.33+20)*.6+m(np.cos(a)*k*.7+20, np.sin(a)*k*.7+20+f*.2)*.4; front = c*(.84+.3*(jet-.5)); d_ = (front-r)/wd; gone = m(u*5+20, v*7+20+f*.25) < (0, 0, 0, .28, .42, .5, .58, .64)[f]; ok = (d_ > 0) & (d_ < 1) & ~(gone & (d_ > .12)) & ~(gone & (t > .6))
        parts = [(ok, '5d74a4', (235, 235, 235, 225, 205, 170, 125, 70)[f]), (ok & (d_ < .72), MIST[1], (255, 255, 250, 240, 215, 180, 130, 75)[f]), (ok & (d_ < .36), MIST[2], (255, 255, 255, 250, 230, 190, 140, 80)[f])]
        if f < 4: parts += [(ok & (d_ < .13), 'ffffff', 255)]
        im = paint(w, h, parts); dr = ImageDraw.Draw(im)
        if f < 3:
            z = rx*(.34, .4, .24)[f]
            for s, c_ in ((1.25, FIRE[2]), (1.02, FIRE[3]), (.78, FIRE[4]), (.5, FIRE[5])): star(dr, w/2, oy, z*s*1.2, z*s*.8, c_, random.Random(seed+f), 9)
        for j in range(k*2):  # drops of hot water that fly ahead
            b = q.uniform(0, math.tau) if f == 0 else math.tau*(j*.618 % 1); g = t*1.3-(j % 4)*.08
            if .1 < g < 1: x_, y_ = int(w/2+rx*(.35+.65*g)*math.cos(b)), int(oy+rx*FLAT*(.35+.65*g)*math.sin(b)-rx*.4*4*g*(1-g)); dr.rectangle((x_, y_, x_+(j % 2), y_+1), fill=ink('eefaff' if g < .6 else '8accff'))
        o.append(im)
    return o
def volcano(w=128, h=144, oy=101, rx=50):
    """the floor breaks up into a cone, fire shoots out of its mouth, lava runs down in tongues and the cone falls in"""
    o = []; n = field(351); y, x = np.mgrid[0:h, 0:w]
    for f in range(8):
        im = scorch(Image.new('RGBA', (w, h)), w, oy, rx*1.05, 8, DARK, (0, 90, 150, 150, 140, 120, 90, 50)[f]); up = (.35, .8, 1, 1, .95, .8, .55, .3)[f]; top = oy-34*up; F = Frame(w, h, oy)
        jet = (.25, .8, 1, .92, .72, .45, .2, 0)[f]
        if jet > .1:
            for dx, kh, b in ((-5, .55, -1.5), (5, .6, 1.4), (-2, .82, -.5), (3, .9, .45), (0, 1, 0)): F.tongue(w/2+dx, top+5, 11*(.7+.3*jet), 58*jet*kh*(1+.06*math.sin(f*3+dx)), b, L6)
            im.alpha_composite(F.image(FIRE))
        t = (y-top)/max(1, oy+rx*.3-top); q = (x-w/2+.5)/(7+(rx*.72-7)*np.clip(t, 0, 1)**1.5); foot = 1-.25*q*q; cone = (t > 0) & (t < foot+.08*(n(x/5+20, y/5+20)-.5)) & (np.abs(q) < 1+.12*(n(y/5+20, np.sign(q)*3+40)-.5)); ridge = n(q*3.4+20+t*.6, t*2.2+20); i = np.where(q < -.35, 3, np.where(q > .3, 1, 2)); i = np.where(ridge > .6, i+1, np.where(ridge < .36, i-1, i)); i = np.clip(i, 0, 4)
        lava = cone & (np.abs(n(q*2.6+60, t*1.3+60-f*.12)-.5) < (.03, .06, .1, .1, .085, .06, .035, .0)[f]); lip = np.hypot((x-w/2+.5)/9.5, (y-top-2)/3.6)+.35*(n(x/3+70, y/3+70)-.5); mouth = lip < .72
        im.alpha_composite(paint(w, h, [(cone & (i == k), c, 255) for k, c in enumerate(EARTH)]+[(lava, FIRE[2] if f < 6 else FIRE[1], 255), (lava & (ridge > .46), FIRE[3] if f < 5 else FIRE[2], 255), (lip < 1.12, EARTH[1], 255), ((lip < 1.12) & (lip > .8) & (y > top+2), EARTH[4], 255), (mouth, FIRE[2] if f < 6 else EARTH[0], 255), ((lip < .42) & (f < 5), FIRE[3], 255)])); d = ImageDraw.Draw(im); q_ = random.Random(31)
        for k in range(18):
            b = q_.uniform(-1, 1); s = q_.uniform(.5, 1); late = q_.uniform(.5, 2.5); z = q_.choice((2, 3, 4)); g = (f-late)/4.5
            if 0 < g < 1:
                x_, y_ = w/2+b*rx*1.1*g, top-60*s*4*g*(1-g)*.8+34*g*g
                if z > 2: d.ellipse((x_-z, y_-z, x_+z, y_+z), fill=ink(FIRE[1])); d.ellipse((x_-z+1, y_-z+1, x_+z-1, y_+z-1), fill=ink(FIRE[3] if g < .6 else FIRE[2]))
                d.rectangle((x_-1, y_-1, x_, y_), fill=ink(FIRE[5] if g < .5 else FIRE[3]))
        o.append(im)
    return o
def fault(w, h, oy, rx, seed):
    """one row of blades that lightning drives up through the floor, tall in the middle, and a single bolt that runs along their feet"""
    o = []; q0 = random.Random(seed); S = [(a*rx, t*rx*q0.uniform(.94, 1.06), a*rx*.3) for a, t in ((-.72, .72), (-.3, 1.15), (.16, 1.5), (.6, .95))]
    for f in range(8):
        im, d = new(w, h); im = scorch(im, w, oy, rx, seed, '140c20', (70, 120, 150, 150, 140, 120, 80, 40)[f]); d = ImageDraw.Draw(im); up = (.2, .85, 1.06, 1, .96, .66, .34, .0)[f]
        for a, t, lean in S:
            z = rx*.26; hh = t*up; x_, y_ = w/2+a, oy
            if f == 7: rock(d, x_, y_, z*.55, random.Random(int(a*9))); continue
            tip = (x_+lean*up, y_-hh); L, R_, M = (x_-z, y_), (x_+z, y_-1), (x_+z*.1, y_+z*.5); d.polygon([L, tip, R_, M], fill=ink(EARTH[2]), outline=ink(EARTH[0])); d.polygon([L, tip, M], fill=ink(EARTH[3])); d.polygon([M, tip, R_], fill=ink(EARTH[1])); d.line((L, tip), fill=ink(BOLT[3] if f < 3 else EARTH[4])); d.line(((L[0]*.6+M[0]*.4, L[1]*.6+M[1]*.4), (tip[0]*.7+M[0]*.3, tip[1]*.7+M[1]*.3)), fill=ink(EARTH[2]))
        if f < 6: bolt(d, zigzag(random.Random(seed+f//2), w/2-rx, oy+rx*.14, w/2+rx, oy+rx*.1, rx*.34, 2.5), (2.6, 2.4, 2, 1.5, 1, .6)[f])
        o.append(im)
    return o
def shards(w, h, oy, rx, seed, pal, kind):
    """something hard that bursts: a flash, then sharp pieces that fly outward and turn, land and lie there. kind: glass or clay"""
    q0 = random.Random(seed); P = []; o = []
    for i in range(30 if kind == 'glass' else 22): P.append((math.tau*(i*.618 % 1)+q0.uniform(-.2, .2), q0.uniform(.35, 1), q0.uniform(.35, 1), q0.uniform(5, 11)*rx/54, q0.uniform(0, 6), q0.choice((-1, 1))*q0.uniform(2, 5)))
    for f in range(8):
        im, d = new(w, h); g = (.12, .4, .64, .82, .94, 1, 1, 1)[f]; z0 = (.5, .44, .22, 0, 0, 0, 0, 0)[f]*rx
        if kind != 'glass': im = scorch(im, w, oy, rx*.9, seed, CLAY[0], (80, 150, 160, 150, 130, 100, 70, 35)[f]); d = ImageDraw.Draw(im)
        elif f > 2: im = scorch(im, w, oy, rx*.75, seed, GLASS[0], (0, 0, 0, 120, 110, 90, 60, 30)[f]); d = ImageDraw.Draw(im)
        if z0:
            for s, c in zip((1.3, 1.02, .72), (pal[2], pal[4], 'ffffff' if kind == 'glass' else pal[5])): star(d, w/2, oy-3, z0*s*1.15, z0*s*.78, c, random.Random(seed+f), 11)
        for a, r, hi, z, spin, sp in sorted(P, key=lambda s: math.sin(s[0])*s[1]):
            if f > 5 and (spin*10) % 3 < f-5: continue
            fly = min(1, g); x_, y_ = w/2+rx*r*fly*math.cos(a), oy+rx*FLAT*r*fly*math.sin(a); air = max(0, math.sin(min(1, (f+.5)/5.2)*math.pi))*hi*rx*.55*(f < 6); b = spin+sp*min(f, 5)*.45; flat_ = 1 if air > 2 else .5; z_ = z*(1 if f < 6 else .75)
            if air > 3: d.ellipse((x_-z_*.5, y_-1, x_+z_*.5, y_+1), fill=ink(DARK, 110))
            y_ -= air; long_ = 1.5 if kind == 'glass' else 1.0; T = [(x_+z_*long_*math.cos(b), y_+z_*long_*flat_*math.sin(b)), (x_+z_*.55*math.cos(b+1.9), y_+z_*.55*flat_*math.sin(b+1.9)), (x_+z_*.7*math.cos(b+3.6), y_+z_*.7*flat_*math.sin(b+3.6))]
            if kind != 'glass': T.append((x_+z_*.8*math.cos(b+5), y_+z_*.8*flat_*math.sin(b+5)))
            d.polygon(T, fill=ink(pal[2+(spin > 3)]), outline=ink(pal[0])); d.line((T[0], T[1]), fill=ink(pal[5 if (f+int(spin*3)) % 3 == 0 else 4]))
            if kind == 'glass' and z_ > 5 and f < 6: d.line((T[0], T[2]), fill=ink(pal[3]))
        o.append(im)
    return o
def firedamp(w, h):
    """mist that catches fire all at once: a blue front runs out, orange behind it, then it goes dark from the middle"""
    party.canvas(w, h); P = party; n, m = field(371), field(372); o = []; BLUEF = ('173066', '3f8be0', '8accff', 'eefaff')
    for f in range(8):
        t = (f+1)/8; c = (.36, .68, .88, .96, .98, .98, .96, .92)[f]; lick = m(P.CA*9+20, P.SA*9+20+f*.5)*.6+n(P.CA*4+20, P.SA*4+20+f*.3)*.4; front = c*(.78+.34*lick); wd = (.9, .62, .5, .42, .34, .26, .18, .1)[f]; d = (front-P.R)/wd; cell = n(P.U*6+20, P.V*8+20+f*.35); gone = cell < (0, 0, .18, .34, .44, .52, .6, .66)[f]; ok = (d > 0) & (d < 1) & (P.R < 1) & ~(gone & (d > .16))
        i = np.where(d < .1, 1, np.where(d < .2, 2, np.where(d < .34, 4, np.where(d < .58, 3, np.where(d < .8, 2, 1))))); i = np.where((cell > .62) & (d > .2), np.minimum(i+1, 5), i); blue = d < .2
        parts = [(ok & ~blue & (i == k), c_, 255 if f < 6 else 220) for k, c_ in enumerate(FIRE)]+[(ok & blue, BLUEF[1] if f < 6 else BLUEF[0], 255), (ok & (d < .1) & (f < 6), BLUEF[2], 255)]
        if f < 2: parts.append((P.R < front*(.62 if f == 0 else .4), BLUEF[3], 255))
        o.append(scorch(paint(P.W, P.H, parts), w, h//2, (w/2-6), 3, DARK, (0, 60, 110, 130, 130, 110, 80, 40)[f]))
    return o
def buried(w=136, h=128, oy=92, rx=58):
    """the ember goes off: a dome of fire in three tones, torn open by dark smoke, with the slabs that lay on top of it thrown into the air"""
    o = []; q0 = random.Random(44); n, m = field(441), field(442); y, x = np.mgrid[0:h, 0:w]; P = [(math.tau*(i*.618 % 1), q0.uniform(.5, 1.05), q0.uniform(.5, 1), q0.choice((3, 4, 5, 6)), i) for i in range(17)]
    for f in range(8):
        size = (.34, .72, .92, 1, 1.02, 1.03, 1.03, 1.03)[f]; high = (.5, 1, 1.15, 1.12, 1.05, .95, .8, .6)[f]; im = scorch(Image.new('RGBA', (w, h)), w, oy, rx*.95, 44, DARK, (60, 120, 150, 150, 140, 120, 90, 50)[f])
        u, v = (x-w/2+.5)/(rx*size*.86), np.where(y > oy, (y-oy)/(rx*FLAT*size*.8), (oy-y)/(rx*high*1.05*size)); a = np.arctan2(np.where(y > oy, -1, 1)*v, u); r = np.hypot(u, v)+.44*(n(np.cos(a)*4+20, np.sin(a)*4+20+f*.5)-.5)+.2*(m(np.cos(a)*9+20, np.sin(a)*9+20+f*.8)-.5)
        heat = 1-r+.75*(m(x/7+20, y/7+20+f*.9)-.5)+.35*(n(x/3.2+50, y/3.2+50+f*1.4)-.5)-.085*f; ok = (r < 1) & (heat > (-.3, -.2, -.12, -.05, 0, .03, .05, .06)[f]-.1)
        im.alpha_composite(paint(w, h, [(ok, '2a1620', (255, 255, 255, 255, 240, 220, 180, 120)[f]), (ok & (heat > .02), FIRE[1], 255), (ok & (heat > .16), FIRE[2], 255), (ok & (heat > .3), FIRE[3], 255), (ok & (heat > .46), FIRE[4], 255), (ok & (heat > .68), FIRE[5], 255)])); d = ImageDraw.Draw(im); g = (.1, .35, .58, .76, .9, 1, 1, 1)[f]
        for a_, r_, hi, z, i in sorted(P, key=lambda s: math.sin(s[0])):
            if f > 5 and i % 3 < f-5: continue
            air = max(0, math.sin(min(1, (f+.4)/5.4)*math.pi))*hi*52*(f < 6); rock(d, w/2+rx*r_*g*math.cos(a_), oy+rx*FLAT*r_*g*math.sin(a_)-air, z if f < 6 else z*.7, random.Random(i), f in (1, 2, 3))
        o.append(im)
    return o
def railstone(w=64, h=56, oy=36):
    """the stone at the head of the shot: it stands still for a moment in a broken ring of lightning, sparks fly back from it, then it cracks"""
    o = []
    for f in range(8):
        q = random.Random(90+f); im, d = new(w, h); z = (22, 20, 17, 13, 10, 7, 4, 0)[f]
        if f < 6:
            for k in range(5): b = math.tau*(k+q.uniform(-.25, .25))/5; bolt(d, zigzag(q, w/2+5*math.cos(b), oy+4*math.sin(b), w/2+(9+z)*math.cos(b), oy+(6+z*.7)*math.sin(b), 6, 3), 1.5 if f < 3 else 1)
        if f < 2: star(d, w/2, oy, 17-f*3, 12-f*2, BOLT[2], q, 9); star(d, w/2, oy, 11-f*2, 8-f, BOLT[3], q, 9)
        if f < 4: rock(d, w/2, oy, 9, random.Random(3)); d.line((w/2-5, oy-5, w/2+1, oy-7), fill=ink(BOLT[3]))
        else:
            for k in range(5): b = math.tau*k/5+.4; rock(d, w/2+(f-2)*3.4*math.cos(b), oy+4+(f-2)*2.2*math.sin(b), 4 if f < 6 else 3, random.Random(k))
        o.append(im)
    return o
def whitefog(n, seed):
    """the steam, thicker: the same torn streaks one tone lighter, lightest at the rim"""
    R = n/2-6; y, x = np.mgrid[0:n, 0:n]; r = np.hypot(x-n/2+.5, (y-n/2+.5)*1.1)/R; up = {'3a4462': '55617f', '55617f': '6a7696', '6a7696': '93a1bf', '93a1bf': 'c3cfe6'}; o = []
    for im in burst.steamzone(n, seed):
        a = np.array(im); b = a.copy(); c0 = b[..., :3].astype(int)
        for c, e in up.items(): a[(c0 == np.array(rgb(c)).astype(int)).all(-1), :3] = np.array(rgb(e)).astype(int)
        rim = (r > .7) & (b[..., 3] > 0) & (c0.sum(-1) > 400); a[rim, :3] = np.array(rgb('dfe8f6')).astype(int); a[..., 3] = np.where(b[..., 3] > 20, np.minimum(235, b[..., 3].astype(int)*1.35+10*(r > .6)), b[..., 3]); o.append(Image.fromarray(a, 'RGBA'))
    return o
def fall(kind, w=40, h=72):
    """a stone or a lump of lava on its way down, with the streak of its fall. The middle of the stone is 10 pixels above the lower edge"""
    o = []; pal = FIRE if kind == 'lava' else (BOLT[0], BOLT[1], '7a55d8', BOLT[2], 'cdb4fb', BOLT[3])
    for f in range(4):
        q = random.Random(f+(5 if kind == 'lava' else 50)); F = Frame(w, h, h-10); cx, cy = w/2, h-11
        for dx, kh, b in ((-3, .7, -.15), (3, .78, .15), (0, 1, .05)): F.tongue(cx+dx, cy, 8, 50*kh*q.uniform(.85, 1.05), b*math.sin(f*1.6), L6[:5 if kind == 'lava' else 4])
        im = F.image(pal, (160, 200, 235, 255, 255, 255)); d = ImageDraw.Draw(im); rock(d, cx, cy, 8 if kind == 'lava' else 9, random.Random(3))
        if kind == 'lava': d.line((cx-5, cy+1, cx-1, cy+3, cx+3, cy), fill=ink(FIRE[4])); d.line((cx-2, cy-4, cx+1, cy-1), fill=ink(FIRE[3]))
        o.append(im)
    return o
def hail(w=48, h=92):
    """a stone out of the thundercloud, large and dark, with a short white streak. Its middle is 14 pixels above the lower edge"""
    o = []
    for f in range(4):
        q = random.Random(f+50); F = Frame(w, h, h-14); cx, cy = w/2, h-15
        for dx, kh, b in ((-5, .62, -.15), (5, .7, .15), (0, 1, .05)): F.tongue(cx+dx, cy, 10, 58*kh*q.uniform(.85, 1.05), b*math.sin(f*1.6), L6[:4])
        im = F.image((BOLT[1], '7a55d8', BOLT[2], 'e6dcff'), (150, 205, 240, 255)); d = ImageDraw.Draw(im); rock(d, cx, cy, 13, random.Random(3)); d.line((cx-7, cy-7, cx+1, cy-11), fill=ink(BOLT[3])); o.append(im)
    return o
def target(kind, w=56, h=36):
    """where it will land: a shadow that the stone throws, with a broken rim. Never red"""
    o = []; c1, c2 = (FIRE[2], FIRE[4]) if kind == 'lava' else (BOLT[1], BOLT[2])
    for f in range(4):
        im, d = new(w, h); d.ellipse((8, 6, w-9, h-7), fill=ink(DARK, 120))
        for k in range(8): a = 360*k/8+f*11; d.arc((4, 3, w-5, h-4), a, a+24, fill=ink(c1), width=2); d.arc((5, 4, w-6, h-5), a+4, a+16, fill=ink(c2))
        o.append(im)
    return o
GREY = ('3c3c46', '6c6c78', 'a4a4b0', 'd4d4dc', 'ffffff')
def blink(into, w=64, h=72, oy=56):
    """the mage comes apart into slivers of light that are pulled up and together, or the other way round. White and grey: it takes the colour of the player"""
    q = random.Random(8); P = [(q.uniform(-10, 10), q.uniform(0, 31), q.uniform(-1, 1), q.choice((2, 3, 3, 4)), q.uniform(4, 11)) for _ in range(44)]; o = []
    for f in range(8):
        t = f/7; im, d = new(w, h); k = (1, .96, .8, .6, .42, .26, .12, .05)[f]; open_ = (.35, .8, 1, .94, .8, .6, .4, .2)[f]; z = 20*open_
        d.ellipse((w/2-z, oy-z*.5, w/2+z, oy+z*.5), outline=ink(GREY[3] if f < 4 else GREY[1])); 
        if f < 5: d.ellipse((w/2-z*.7, oy-z*.35, w/2+z*.7, oy+z*.35), outline=ink(GREY[2] if f < 3 else GREY[1]))
        if f < 4:  # the gap the mage goes through: a tall thin star
            a, b = (6, 9, 5, 2)[f], (26, 34, 30, 20)[f]; cy = oy-17
            for s, c in ((1.5, GREY[1]), (1, GREY[3]), (.55, GREY[4])): d.polygon([(w/2-a*s, cy), (w/2-a*s*.25, cy-b*s*.3), (w/2, cy-b*s*.72), (w/2+a*s*.25, cy-b*s*.3), (w/2+a*s, cy), (w/2+a*s*.25, cy+b*s*.3), (w/2, cy+b*s*.6), (w/2-a*s*.25, cy+b*s*.3)], fill=ink(c))
        for x_, y_, s, big, long_ in P:
            g = t*1.15-(.12 if y_ > 15 else 0)
            if g < 0 or g > 1 or (s*50) % 1 < (g-.55)*1.6: continue
            out = 1+1.5*g if into else 1-g*.75; px = w/2+x_*out+s*7*g; py = oy-y_-(13*g if into else 24*g*g+5*g); l = long_*(1-g)*(1 if not into else .6)+2; c = GREY[4] if g < .3 else GREY[3] if g < .6 else GREY[2]
            if 1 < py-l and py < h-1: d.rectangle((px, py-l, px+(big > 2 and g < .6), py), fill=ink(c))
        o.append(im)
    return o
if __name__ == '__main__':
    out = sys.argv[1]; only = sys.argv[2:]; J = {
        'ZoneFireWhirl2': firewhirl, 'ZoneFireWhirl1': lambda: firewhirl(88, 96, 76, 24, 56), 'ZoneWhiteFog1': lambda: whitefog(144, 421), 'ZoneWhiteFog2': lambda: whitefog(192, 422), 'ImpactRailstone': railstone, 'ZoneMudslide': mudslide, 'ZoneBallLightning': orb, 'ZoneStormMantle': mantle, 'ZoneBuriedEmber': ember, 'ZoneSinkhole': sinkhole,
        'ZoneStormFog1': lambda: stormfog(144, 401), 'ZoneStormFog2': lambda: stormfog(192, 402), 'ZoneStormFog3': lambda: stormfog(240, 403), 'ZoneBakedClay1': lambda: clay(96, 411), 'ZoneBakedClay2': lambda: clay(144, 412), 'ZoneBakedClay3': lambda: clay(192, 413),
        'ImpactPressure1': lambda: pressure(80, 72, 50, 35, 341), 'ImpactPressure2': lambda: pressure(128, 112, 78, 58, 343), 'ImpactVolcano': volcano, 'ImpactFaultline1': lambda: fault(48, 56, 39, 19, 361), 'ImpactFaultline2': lambda: fault(80, 88, 62, 33, 362),
        'ImpactGlass': lambda: shards(128, 112, 78, 55, 381, GLASS, 'glass'), 'ImpactShatter': lambda: shards(128, 112, 78, 55, 391, CLAY, 'clay'), 'ImpactFiredamp1': lambda: firedamp(128, 92), 'ImpactFiredamp2': lambda: firedamp(240, 168), 'ImpactBuriedEmber': buried,
        'FallLava': lambda: fall('lava'), 'FallStone': hail, 'TargetLava': lambda: target('lava'), 'TargetStone': lambda: target('stone'), 'BlinkOut': lambda: blink(False), 'BlinkIn': lambda: blink(True)}
    for name, fn in J.items():
        if not only or any(name.startswith(k) for k in only): strip(fn()).save(f'{out}/{name}.png')
