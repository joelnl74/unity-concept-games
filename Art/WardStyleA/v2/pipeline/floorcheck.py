"""python floorcheck.py <floor folder>: does the floor fit four mages, a brute and a boss, and are the spawns fair?"""
import sys, json
from collections import deque
import numpy as np
from PIL import Image
o = sys.argv[1]; j = json.load(open(f'{o}/floor.json')); W, H = j['size']; rows = j['walk']['rows'][::-1]
g = np.array([[c == '1' for c in r] for r in rows]); al = np.array([[c != '0' for c in r] for r in rows]); S = 4
def clear(g):
    f = np.kron(g, np.ones((S//2, S//2), bool)); P = 8; q = np.pad(f, P); D = np.full(f.shape, 2.)
    for dy in range(-P, P+1):
        for dx in range(-P, P+1):
            s = q[P+dy:P+dy+f.shape[0], P+dx:P+dx+f.shape[1]]; D = np.where(s, D, np.minimum(D, np.hypot(max(abs(dy)-.5, 0), max(abs(dx)-.5, 0))/S))
    return D
D, A = clear(g), clear(al); ix = lambda p: (int(p[1]*S), int(p[0]*S)); bad = 0
def dist(ok, p):
    d = np.full(ok.shape, -1); y, x = ix(p); c = [(y+a, x+b) for a in range(-4, 5) for b in range(-4, 5) if ok[y+a, x+b]]
    if not c: return d
    q = deque([min(c, key=lambda c: abs(c[0]-y)+abs(c[1]-x))]); d[q[0]] = 0
    while q:
        y, x = q.popleft()
        for v in ((y+1, x), (y-1, x), (y, x+1), (y, x-1)):
            if 0 <= v[0] < ok.shape[0] and 0 <= v[1] < ok.shape[1] and ok[v] and d[v] < 0: d[v] = d[y, x]+1; q.append(v)
    return d
near = lambda d, p: max(d[ix(p)[0]-5:ix(p)[0]+6, ix(p)[1]-5:ix(p)[1]+6].max(), -1)
for n, r in (('mage', .4), ('brute', .7), ('boss', 1.3)):
    d = dist(D >= r, j['start']); lost = [k for k, p in [('exit', j['exit'])]+[(r_['id'], r_['entry']) for r_ in j['rooms']] if near(d, p) < 0]; bad += bool(lost)
    big = (D >= r) & (d >= 0); R = int(round(r*S))+1; cov = np.zeros_like(big)
    for a in range(-R, R+1):
        for b in range(-R, R+1):
            if np.hypot(a, b) <= R: cov |= np.roll(np.roll(big, a, 0), b, 1)
    hole = (D >= .4) & ~cov; ys, xs = np.where(hole); print(f'{n}: cannot reach {lost}, gaps too narrow {hole.sum()/16:.1f} m2', sorted({(int(x/S), int(y/S)) for x, y in zip(xs, ys)})[:12])
for r in j['rooms']:
    if len(r['places']) < 4 or any(D[ix(p)] < .6 for p in r['places']): bad += 1; print('places', r['id'], [round(float(D[ix(p)]), 2) for p in r['places']])
ent = {r['id']: r['entry'] for r in j['rooms']}; gs = {x['id']: x for x in j['gates']}; cam = lambda a, b: abs(a[0]-b[0]) < 20 and abs(a[1]-b[1]) < 11.25
for e in j['encounters']:
    z = e['zone']; free = D[z['y']*S:(z['y']+z['h'])*S, z['x']*S:(z['x']+z['w'])*S]; print(e['id'], 'zone', z['w'], 'x', z['h'], 'free m2 %.0f' % ((free >= .4).sum()/16), 'groups', len(e['gates']))
    sl = e['sleepers']; m = [round(float(D[ix(p)]), 2) for p in sl]; dd = [float(np.hypot(p[0]-ent[e['id']][0], p[1]-ent[e['id']][1])) for p in sl]; print('   asleep', len(sl), 'clear from %.2f' % min(m), 'from entry %.1f' % min(dd)); bad += len(sl) < 12 or min(m) < .7 or min(dd) < 8
    for k in e['gates']:
        for p in gs[k]['points']:
            d = np.hypot(p[0]-ent[e['id']][0], p[1]-ent[e['id']][1]); c = A[ix(p)]; w = dist(A >= .38, p); ok = near(w, ent[e['id']]) >= 0
            if d < 10 or c < .7 or not ok: bad += 1; print('  ', k, p, 'from entry %.1f clear %.2f reaches %s' % (d, c, ok))
im = Image.open(f'{o}/Ground.png').convert('RGB'); a = np.asarray(im).astype(float); L = a@[.299, .587, .114]; big = np.kron(g[::-1], np.ones((8, 8), bool)); print('floor brightness median %.0f, 5-95%% %.0f-%.0f' % (np.median(L[big]), *np.percentile(L[big], (5, 95))))
# every cool light needs an opening it comes from: a window, the stairs to daylight or the stone in a seal, straight behind it
src = [(p['foot'], p['name']) for p in j['props'] if p['name'] in ('window', 'stair_light', 'seal_shut')]+[(m['foot'], m['name']) for m in j.get('landmarks', ()) if m['name'] == 'rose_window']; loose = 0
for l in j['lights']:
    c = l['colour']; cool = int(c[5:7], 16) > int(c[1:3], 16)
    if cool and not any(-1 < l['at'][0]-f[0] < 2.5 and -3 < f[1]-l['at'][1] < 6 for f, _ in src): loose += 1; print('light without a window', l['at'])
bad += loose; print('cool lights', sum(int(l['colour'][5:7], 16) > int(l['colour'][1:3], 16) for l in j['lights']), 'without a source', loose)
bare = [r['id'] for r in j['rooms'] if r['id'] not in {m['room'] for m in j.get('landmarks', ())}]; bad += len(bare); print('rooms without a landmark', bare)
red = (a[..., 0] > 150) & (a[..., 0] > 2.2*a[..., 1]) & (a[..., 0] > 2.2*a[..., 2]); print('red pixels', int(red.sum())); print('FAULTS', bad)
ys, xs = np.where(red); print('red at', sorted({(int(x/16), H-1-int(y/16)) for x, y in zip(xs, ys)}))
