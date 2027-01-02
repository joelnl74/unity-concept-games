"""Steam and whirlpool: one picture for a small and one for a huge spell, drawn flat on the floor, open in the middle, no stamps side by side.
python burst.py <out folder>. Strips of 8 frames: ImpactSteam 80 x 72, ImpactSteamBig and ImpactMaelstromBig 240 x 168."""
import sys, math, random
import numpy as np
from PIL import Image, ImageDraw
rgb = lambda s: np.array([int(s[i:i+2], 16) for i in (0, 2, 4)], float)
def field(seed, n=64):
    g = np.random.default_rng(seed).random((n, n))
    def at(u, v):
        u, v = np.mod(u, n), np.mod(v, n); i, j = u.astype(int), v.astype(int); a, b = u-i, v-j; a, b = a*a*(3-2*a), b*b*(3-2*b); i2, j2 = (i+1) % n, (j+1) % n
        return (g[i, j]*(1-a)+g[i2, j]*a)*(1-b)+(g[i, j2]*(1-a)+g[i2, j2]*a)*b
    return at
def space(w, h, flat):
    y, x = np.mgrid[0:h, 0:w]; u = (x-w/2+.5)/(w/2-4); v = (y-h/2+.5)/((w/2-4)*flat); return x, y, u, v, np.hypot(u, v), np.arctan2(v, u)
def steam(w, h, seed, along, across):
    """a torn ring of mist that rolls outward over the floor: streaks along the ring, three see-through tones with hard edges, holes between them"""
    n1, n2, n3 = field(seed), field(seed+1), field(seed+2); fl = min(.72, (h-8)/(w-8)); x, y, u, v, r, a = space(w, h, fl); out = []
    for f in range(8):
        t = (f+.7)/8; front = .24+.62*(1-(1-t)**2); ca, sa = np.cos(a), np.sin(a); far = n3(ca*1.6+20, sa*1.6+20)-.5
        bend = n2(u*3+9, v*4+9+t)*1.3; q = a+bend*.55+r*1.7-t*.5; c, s = np.cos(q), np.sin(q)
        m = n1(c*along+30, s*along+30+r*across*.35)*.6+n2(c*along*1.9+r*across+40, s*along*1.9+40)*.4
        m = np.clip((m-.5)*2.3+.5, 0, 1); width = .2+.06*t; d = np.exp(-np.abs((r-front-far*.3)/width)**2.4)
        z = d*(.12+m*1.05)*(1.12-.35*t)-max(0, t-.5)*.5; z[r > 1] = 0; im = np.zeros((h, w, 4)); k = 1-.4*max(0, t-.5)*2
        for lim, col, al in ((.38, '46526c', 105), (.47, '5f6d88', 130), (.66, '8191ab', 155), (.86, 'b4c2d4', 175)): im[z > lim] = (*rgb(col), al*k)
        out.append(Image.fromarray(im.astype('uint8'), 'RGBA'))
    return out
BLUE = ['0c1230', '14235a', '1f3f93', '2f6fd0', '6ab4ff', 'dff2ff']
def whirl(w, h, seed):
    n = field(seed); x, y, u, v, r, a = space(w, h, .66); out = []; q = random.Random(seed)
    for f in range(8):
        t = f/7; size = (.55, .85, 1, 1, .98, .92, .8, .6)[f]; s = r/size; turn = f*.62
        arm = (a*3/math.tau+1.55*np.log(s+.06)+turn*3/math.tau) % 1; fine = (a*6/math.tau+2.3*np.log(s+.06)+turn*6/math.tau+.3*n(u*6+20, v*6+20)) % 1
        crest = np.abs(arm-.5)*2; z = .5-.5*crest+.18*(fine > .8)+.22*(n(np.cos(a)*3+20, np.sin(a)*3+20+s*6+f*.4)-.5); z -= .35*np.clip((.3-s)/.3, 0, 1)
        idx = np.clip((z*7.2).astype(int), 0, 4); idx[(crest < .07) & (s > .2) & (n(np.cos(a)*4+9, np.sin(a)*4+9+s*5+f) > .42)] = 5
        keep = s < .99-.52*crest**1.15-.05*n(np.cos(a)*5+10, np.sin(a)*5+10+f*.5)
        keep &= crest < 1-max(0, t-.5)*1.5  # at the end the arms get thin, they never tear into pieces
        im = np.zeros((h, w, 4))
        for i, c in enumerate(BLUE): im[(idx == i) & keep] = (*rgb(c), (120, 175, 225, 255, 255, 255)[i])
        eye = s < .1; im[eye] = (*rgb('0a0818'), 255); im[(s >= .1) & (s < .135) & keep] = (*rgb('b98aff'), 255)
        p = Image.fromarray(im.astype('uint8'), 'RGBA'); d = ImageDraw.Draw(p)
        if f < 6:
            for _ in range(5 if f < 4 else 2):  # lightning runs along the arms into the eye
                b = q.uniform(0, math.tau); k = q.uniform(.5, .85)*size; pts = []
                while k > .14:
                    pts.append((w/2+(w/2-4)*k*math.cos(b)+q.uniform(-2, 2), h/2+(w/2-4)*.66*k*math.sin(b)+q.uniform(-2, 2))); k -= .075; b += q.uniform(.02, .28)
                    if len(pts) > 5 and q.random() < .25: break
                d.line(pts, fill=(112, 62, 190, 255), width=3); d.line(pts, fill=(236, 214, 255, 255), width=1)
        out.append(p)
    return out
def steamzone(n, seed):
    """the steam that stays: torn streaks that circle low over the floor, with clear gaps between them. 4 frames that loop"""
    x, y, u, v, r, a = space(n, n, .98); n1, n2, n3 = field(seed), field(seed+1), field(seed+2); out = []; k = n/96
    for f in range(4):
        w = math.tau*f/4; bend = (n2(u*3+9, v*4+9)-.5)*1.4; q = a+bend+r*2.1+.09*math.sin(w); c, s = np.cos(q), np.sin(q); ac = 5*k**.5
        m = n1(c*1.6+30+.12*math.cos(w), s*1.6+30+r*ac)*.62+n2(c*3+r*ac*2+40, s*3+40+.12*math.sin(w))*.38; m = np.clip((m-.5)*2.5+.5, 0, 1)
        z = m*(1.02-.3*np.exp(-(r/.3)**2))-np.clip((r-.72-.16*(n3(np.cos(a)*3+20, np.sin(a)*3+20)-.5))/.24, 0, 1)*.75; im = np.zeros((n, n, 4))
        for lim, col, al in ((.3, '3a4462', 50), (.56, '55617f', 120), (.72, '6a7696', 130), (.93, '93a1bf', 145)): im[(z > lim) & (r < .99)] = (*rgb(col), al)
        out.append(Image.fromarray(im.astype('uint8'), 'RGBA'))
    return out
def strip(fr): o = Image.new('RGBA', (fr[0].width*len(fr), fr[0].height)); [o.paste(i, (k*i.width, 0)) for k, i in enumerate(fr)]; return o
if __name__ == '__main__':
    O = sys.argv[1]; strip(steam(80, 72, 3, 1.5, 5)).save(O+'/ImpactSteam.png'); strip(steam(240, 168, 11, 2.6, 11)).save(O+'/ImpactSteamBig.png'); strip(whirl(240, 168, 21)).save(O+'/ImpactMaelstromBig.png')
    for i, n in enumerate((96, 144, 192), 1): strip(steamzone(n, 80+i)).save(f'{O}/ZoneSteam{i}.png')
