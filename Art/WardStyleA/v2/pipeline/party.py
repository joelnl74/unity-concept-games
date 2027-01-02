"""The other spells of the whole party, one picture each, flat on the floor under the figures: 8 frames of 240 x 168.
python party.py <out folder>"""
import sys, math, random
import numpy as np
from PIL import Image, ImageDraw
from burst import field, rgb, space, strip
def canvas(w, h):
    global W, H, FL, X, Y, U, V, R, A, CA, SA, RX, RY
    W, H, FL = w, h, .68; X, Y, U, V, R, A = space(W, H, FL); CA, SA = np.cos(A), np.sin(A); RX = W/2-4; RY = RX*FL
canvas(240, 168)
FIRE = ['3a1018', '6e1c18', 'b23a1a', 'e8741f', 'ffb845', 'fff0b0']; SEA = ['0e1838', '173066', '2453a8', '3f8be0', '8accff', 'eefaff']
STORM = ['15102c', '251a4c', '3b2a74', '5a3fa4', 'a884f4', 'f4ecff']; STONE = ['120c1c', '2a2230', '463c44', '6b5d58', '9a8872', 'd8c49c']
def ring(n, k, t, amp): return amp*(n(CA*k+20, SA*k+20+t)-.5)
def paint(idx, mask, pal, al=(150, 190, 225, 255, 255, 255)):
    im = np.zeros((H, W, 4)); idx = np.clip(idx.astype(int), 0, 5)
    for i, c in enumerate(pal): im[(idx == i) & mask] = (*rgb(c), al[i])
    return Image.fromarray(im.astype('uint8'), 'RGBA')
def crack(q, a, reach, step=.075, jag=.16, start=.06):
    r = start; pts = []
    while r < reach: pts.append((r, a)); r += step*q.uniform(.7, 1.3); a += q.uniform(-jag, jag)*(1.1-.5*r)
    return pts
at = lambda r, a: (W/2+RX*r*math.cos(a), H/2+RY*r*math.sin(a))
def branches(q, n, reach, jag=.16):
    o = []
    for i in range(n):
        m = crack(q, math.tau*(i+q.uniform(-.25, .25))/n, reach*q.uniform(.82, 1), jag=jag); o.append((m, 0))
        for _ in range(2):
            k = q.randrange(max(1, len(m)//3), max(2, len(m)-2)); o.append((crack(q, m[k][1]+q.choice((-1, 1))*q.uniform(.12, .3), min(1, m[k][0]+q.uniform(.15, .34)), start=m[k][0], jag=jag), 1))
    return o
def line(d, pts, upto, fill, w, taper=True, dy=0):
    for (r, a), (r2, a2) in zip(pts, pts[1:]):
        if r2 > upto: break
        p, q = at(r, a), at(r2, a2); d.line((p[0], p[1]+dy, q[0], q[1]+dy), fill=fill, width=max(1, round(w*(1-r*.7))) if taper else w)
def tidal():
    """a wave that runs outward: dark trough, steep blue back, foam on the front, ripples left behind"""
    n, m = field(31), field(32); o = []
    for f in range(8):
        t = (f+.8)/8; c = .2+.74*(1-(1-t)**1.7); fr = R-c-ring(n, 3, f*.35, .09)-ring(m, 9, f*.5, .035); w = .25*(1-.35*t); d = -fr/w; gone = max(0, t-.62)/.38
        idx = np.where(d < .13, 5, np.where(d < .26, 4, np.where(d < .5, 3, np.where(d < .78, 2, 1)))); streak = m(CA*13+20, SA*13+20+R*5) > .62; idx = np.where((d > .22) & (d < .8) & streak, idx+1, idx)
        mask = (d > 0) & (d < 1) & (R < 1) & ~((n(U*9+5, V*12+5+f*.2) < gone*.95) & (d > .1)) & ~((gone > .6) & (n(CA*7+3, SA*7+3) < gone*.7))
        rip = (np.abs(((c-R)*6.5+f*.15) % 1-.5) < .07) & (d > 1) & (n(U*6+30, V*8+30) > .5+.2*t); idx = np.where(rip, 3, idx); o.append(paint(idx, mask | rip, SEA))
    return o
def firestorm():
    """a wheel of fire: five burning arms, ragged tongues outside, embers in the gaps"""
    n, m = field(41), field(42); o = []
    for f in range(8):
        t = f/7; size = (.5, .8, .98, 1, 1, .95, .85, .7)[f]; s = R/size; turn = -f*.5; lick = n(CA*6+20, SA*6+20+f*.7)*.5+m(CA*13+20+f*.5, SA*13+20)*.5
        arm = (A*5/math.tau+1.25*np.log(s+.08)+turn*5/math.tau+.35*(n(U*5+20, V*7+20+f*.3)-.5)) % 1; crest = np.abs(arm-.5)*2
        z = .95-.95*crest+.5*(m(U*9+20, V*12+20+f*.5)-.5)-.45*np.clip(s-.55, 0, 1)-.3*np.clip((.22-s)/.22, 0, 1); z -= max(0, t-.6)*.9; idx = z*6.2
        mask = (s < 1.02-.42*lick-.1*crest) & (z > .02) & (R < 1); o.append(paint(idx, mask, FIRE, (110, 170, 225, 255, 255, 255)))
    return o
def quake():
    """the floor breaks into plates: wide at the middle, closing toward the edge, lit lips, glow deep in the gaps, loose stones"""
    q = random.Random(51); n = field(52); pts = [(0.02, 0.03)]
    for ring_, k in ((.3, 6), (.58, 10), (.88, 15)): pts += [((ring_+q.uniform(-.07, .07))*math.cos(math.tau*(i+q.uniform(-.3, .3))/k+ring_*4), (ring_+q.uniform(-.07, .07))*math.sin(math.tau*(i+q.uniform(-.3, .3))/k+ring_*4)) for i in range(k)]
    bu = U+.1*(n(U*7+20, V*7+20)-.5); bv = V+.1*(n(U*7+50, V*7+50)-.5); D = np.stack([np.hypot(bu-x, bv-y) for x, y in pts]); own = D.argmin(0); S = np.sort(D, 0); gap = S[1]-S[0]
    lift = np.array([q.choice((0, 0, 1, 2)) for _ in pts])[own]; stones = [(q.uniform(.2, .95), q.uniform(0, math.tau), q.choice((2, 2, 3, 4)), q.uniform(5, 16)) for _ in range(50)]; o = []
    for f in range(8):
        t = (f+1)/8; reach = min(1, .32+t*1.5); edge = reach-.22*n(CA*5+20, SA*5+20); shut = (1, 1, 1, 1, .85, .6, .38, .2)[f]; wide = np.clip(.15*(1.12-R/np.maximum(edge, .05)*.95), 0, 1)*shut; hole = (gap < wide) & (R < edge)
        lip = np.zeros_like(hole); lip[:-1] |= hole[:-1] & ~hole[1:]; lip = np.roll(lip, 1, 0) & ~hole; low = np.zeros_like(hole); low[:, 1:] = hole[:, :-1] & ~hole[:, 1:]; plate = (R < edge*.93) & ~hole & (lift > 0) & (f < 7)
        idx = np.where(lip, 5 if f < 5 else 4, np.where(low, 4, np.where(hole, 0, np.where(lift == 2, 3, 2)))); im = np.array(paint(idx, hole | lip | low | plate, STONE, (255, 255, 90, 90, 255, 255)))
        if f < 6: im[hole & (gap < wide*.4) & (R < edge*.7)] = (*rgb('e0762a' if f < 3 else '9a3e1e'), 255)
        im = Image.fromarray(im, 'RGBA'); d = ImageDraw.Draw(im)
        for r, a, z, h in stones:
            g = t*1.5-r*.5
            if not 0 < g < 1: continue
            x, y = at(r, a); y -= h*4*g*(1-g); x, y = int(x), int(y); d.rectangle((x-1, y-1, x+z, y+z), fill=(26, 12, 34, 255)); d.rectangle((x, y, x+z-1, y+z-1), fill=(*map(int, rgb(STONE[3])), 255)); d.line((x, y, x+z-1, y), fill=(*map(int, rgb(STONE[5 if z > 2 else 4])), 255))
        o.append(im)
    return o
def geyser():
    """water bursts up in the middle and falls outward: a crown of jets with a white heart that opens, drops ahead of the tips"""
    q = random.Random(61); n = field(62); m = field(63); k = 23; far = np.array([q.choice((.5, .62, .7, .84, 1, 1))*q.uniform(.94, 1) for _ in range(k)]); off = np.array([q.uniform(-.28, .28) for _ in range(k)])
    drops = [(q.uniform(0, math.tau), q.uniform(.55, 1.02), q.uniform(6, 20), q.uniform(0, .3), q.choice((1, 2, 2))) for _ in range(70)]; o = []
    for f in range(8):
        t = (f+1)/8; grow = 1-(1-min(1, t*1.45))**2; a = (A/math.tau*k+.5*(n(U*4+20, V*5+20)-.5)) % k; i = np.floor(a).astype(int) % k; d = np.abs(a-i-.5-off[i])*2
        tip = np.clip(1-d**1.6, 0, 1); long = grow*(.44+(far[i]-.44)*tip+.06*(m(CA*9+20, SA*9+20+f*.3)-.5)); open_ = max(0, t-.3)*1.3; s = R/np.maximum(long, .05); inner = open_*(.8+.5*(n(CA*6+20, SA*6+20+f*.3)-.2)); p = np.clip((R-inner)/np.maximum(long-inner, .03), -1, 2)
        ray = m(CA*17+R*1.5+20, SA*17+20+R*1.5); idx = np.where(p > .9+.07*(t > .5), 5, np.where(p > .8+.1*(t > .5), 4, np.where(ray > .62, 4, np.where(ray > .47, 3, np.where(p < .1, 3, 2))))); idx = np.where((R < .24*grow) & (open_ < .16), 5, np.where((R < .33*grow) & (open_ < .16), 4, idx))
        mask = (p > 0) & (p < 1) & (R < 1) & ~(m(U*11+20, V*14+20+f*.3) < max(0, t-.36)*1.3); rip = (np.abs(R-inner*.62) < .012) & (t > .45) & (n(U*6+30, V*8+30) > .42); wet = (R < inner) & (n(U*5+60, V*6+60) > .44+t*.16)
        im = paint(np.where(mask, idx, np.where(rip, 3, 1)), mask | rip | wet, SEA, (150, 110, 230, 255, 255, 255)); dr = ImageDraw.Draw(im)
        for b, r, h, late, z in drops:
            g = t*1.25-late*.6
            if not .12 < g < 1: continue
            x, y = at(r*(1-(1-g)**2), b); y -= h*4*g*(1-g); x, y = int(x), int(y); dr.rectangle((x, y, x+z-1, y+z), fill=(*map(int, rgb('8accff')), 255)); dr.point((x, y), fill=(*map(int, rgb('eefaff')), 255))
        o.append(im)
    return o
def thunder():
    """a storm front that creeps over the floor with lightning running out to its edge, where each bolt thins out"""
    n, m = field(71), field(72); q = random.Random(73); o = []
    for f in range(8):
        t = f/7; size = (.55, .8, .96, 1, 1, .98, .92, .8)[f]; s = R/size; bend = n(U*3+20, V*4+20+f*.15); z = m(U*4.5+bend*2.6+20-f*.12, V*6.5+bend*2.6+20)*.7+n(U*9+bend*3+40, V*12+40)*.3; z = (z-.5)*2+.5-.55*np.clip(s-.5, 0, 1)-max(0, t-.55)*.9
        im = paint(np.where(z > .74, 3, np.where(z > .5, 2, 1)), (z > .28) & (s < 1) & (R < 1), STORM, (0, 120, 165, 200, 0, 0)); d = ImageDraw.Draw(im)
        for p, k in branches(q, (4, 6, 6, 5, 5, 4, 2, 0)[f] or 1, .9*size, .34) if f < 7 else []:
            line(d, p, 1, (90, 56, 180, 255), 5-2*k, False)
            line(d, p, 1, (190, 156, 255, 255), 3-k if not k else 1, False); line(d, p, 1, (250, 244, 255, 255), 1, False)
            if not k and p:
                (x, y), (x0, y0) = at(*p[-1]), at(*p[max(0, len(p)-3)]); g = math.atan2(y-y0, x-x0); [d.line((x, y, x+l*math.cos(g+b), y+l*FL*math.sin(g+b)), fill=(190, 156, 255, 255)) for b, l in ((.1, 10), (-.7, 5))]
        if f < 6: x, y = W//2, H//2; z = (9, 11, 8, 6, 5, 3)[f]; [d.polygon([(x+z*k*(1.5+1.3*(i % 2))*math.cos(i*math.pi/9+f), y+z*k*(1+.9*(i % 2))*math.sin(i*math.pi/9+f)) for i in range(18)], fill=c) for k, c in ((1.3, (90, 56, 180, 255)), (1, (168, 132, 244, 255)), (.68, (250, 244, 255, 255)))]
        o.append(im)
    return o
def meteor():
    """the blow of the meteor, flat on the floor: white heart, a crown of flame that runs outward, a black crater with glowing cracks"""
    n, m = field(81), field(82); q = random.Random(83); net = branches(q, 8, .62, .26); stones = [(q.uniform(.3, 1), q.uniform(0, math.tau), q.choice((3, 4, 5)), q.uniform(8, 20)) for _ in range(22)]; o = []
    for f in range(8):
        t = (f+1)/8; c = .98*(1-(1-t)**2.1); lick = m(CA*9+20, SA*9+20+f*.6)*.6+n(CA*4+20, SA*4+20+f*.3)*.4; out_ = c*(.72+.36*lick); w = np.maximum(.06, .5*(1-t)**.8+.05); d = (out_-R)/w; gone = max(0, t-.5)*1.7
        idx = np.where(d < .16, 2, np.where(d < .36, 3, np.where(d < .72, 4, 5 if f < 3 else 3))); idx = np.where(m(U*8+20, V*11+20+f*.5) > .6, idx-1, idx); mask = (d > 0) & (d < 1) & (R < 1) & ~(m(U*7+60, V*9+60+f*.3) < gone*.85)
        if f < 2: mask |= R < out_*.8; idx = np.where(R < out_*.62, 5, idx)
        pit = (R < min(c*.8, .6)*(.8+.35*n(CA*5+40, SA*5+40))) & ~mask; im = np.zeros((H, W, 4)); im[pit] = (*rgb('140c18'), (225, 225, 225, 220, 205, 170, 120, 70)[f]); base = Image.fromarray(im.astype('uint8'), 'RGBA'); dr = ImageDraw.Draw(base)
        if f > 1:
            for p, k in net: line(dr, p, min(.58, c*.75), (*map(int, rgb(('e8741f', 'e8741f', 'e8741f', 'e8741f', 'b23a1a', 'b23a1a', '6e1c18', '3a1018')[f])), 255), 3-k); line(dr, p, .34 if f < 6 else 0, (*map(int, rgb('ffb845' if f < 5 else 'e8741f')), 255), 1, False)
        base.alpha_composite(paint(idx, mask, FIRE, (150, 200, 240, 255, 255, 255))); dr = ImageDraw.Draw(base)
        for r, a, z, h in stones:
            g = t*1.35-.15
            if not 0 < g < 1: continue
            x, y = at(r*g**.6, a); y -= h*4*g*(1-g); x, y = int(x), int(y); dr.polygon([(x-z*.6, y), (x-z*.2, y-z*.7), (x+z*.5, y-z*.5), (x+z*.6, y+z*.2), (x, y+z*.5)], fill=(60, 46, 56, 255), outline=(26, 12, 34, 255)); dr.line((x-z*.2, y-z*.4, x+z*.3, y-z*.3), fill=(255, 184, 69, 255) if f < 4 else (140, 120, 120, 255))
        o.append(base)
    return o
if __name__ == '__main__':
    for name, fn in (('TidalWave', tidal), ('Firestorm', firestorm), ('Earthquake', quake), ('Geyser', geyser), ('Thunderstorm', thunder), ('Meteor', meteor)): strip(fn()).save(f'{sys.argv[1]}/Impact{name}Big.png')
    canvas(136, 96); strip(meteor()).save(f'{sys.argv[1]}/ImpactMeteor.png')  # 8 m wide, as far as one meteor hits
