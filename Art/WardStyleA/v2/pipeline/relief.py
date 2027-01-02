"""Carved things: shapes are built as heights, lit from the upper left like every other stone, and set down in a few hard tones per material."""
import math, numpy as np
from PIL import Image, ImageDraw
import stone as S
hx = lambda *c: [tuple(int(h[i:i+2], 16) for i in (0, 2, 4)) for h in c]
# material: tones from dark to light, darkest and lightest tone it uses on a lit shape
MAT = dict(
 stone=(S.RGB, 2, 8.6), dim=(S.RGB, 1, 6.2), pale=(S.RGB, 3, 9.8),
 bronze=(S.BRONZE, .6, 6.2), brass=(hx('1a0c22', '33202c', '523636', '735039', '98703f', 'c0944e', 'dcb870'), .6, 5.9),
 wood=(hx('150d1b', '271823', '3c252a', '543430', '6e4637', '8a5c42', 'a37650'), .8, 5.6),
 iron=(hx('0d0b18', '191a2a', '272a3d', '383c52', '4d536b', '697089', '8d94ab'), .6, 5.6),
 bone=(hx('171222', '2f2835', '4d4349', '6e6360', '928776', 'b4a98f', 'd0c8ab'), .8, 5.6),
 dark=(hx('0b0814', '0f0c1b', '151125', '1d1830'), 0, 2.4),
 leather=(hx('140d1c', '2a1a2b', '432738', '5c3743', '784c4e', '96665c'), .6, 4.6),
 water=(hx('101630', '182447', '243a6b', '38598f', '5d8abd', '97c2e2', 'd6eef6'), 1, 5))
NAMES = list(MAT); LIT = np.array((-.46, -.66, .6)); LIT /= np.linalg.norm(LIT); SS = 3
class Relief:
    def __init__(s, w, h):
        s.w, s.h = w, h; s.z = np.zeros((h*SS, w*SS)); s.m = np.full(s.z.shape, -1); s.b = np.zeros(s.z.shape); s.Y, s.X = np.mgrid[0:h*SS, 0:w*SS]; s.X = (s.X+.5)/SS; s.Y = (s.Y+.5)/SS
    def put(s, mask, z, mat, bias=0):
        k = mask & ((z >= s.z) | (s.m < 0)); s.z = np.where(k, z, s.z); s.m[k] = NAMES.index(mat); s.b[k] = bias
    def local(s, cx, cy, rot): c, n = math.cos(rot), math.sin(rot); x, y = s.X-cx, s.Y-cy; return x*c+y*n, y*c-x*n
    def ell(s, cx, cy, rx, ry, z0, zr, mat, rot=0, bias=0):
        u, v = s.local(cx, cy, rot); e = (u/rx)**2+(v/ry)**2; s.put(e <= 1, z0+zr*np.sqrt(np.clip(1-e, 0, 1)), mat, bias)
    def cap(s, x0, y0, x1, y1, r0, r1, z0, mat, bias=0, flat=1.):
        dx, dy = x1-x0, y1-y0; t = np.clip(((s.X-x0)*dx+(s.Y-y0)*dy)/max(dx*dx+dy*dy, 1e-6), 0, 1); d = np.hypot(s.X-x0-t*dx, s.Y-y0-t*dy); r = r0+(r1-r0)*t; s.put(d <= r, z0+flat*np.sqrt(np.clip(r*r-d*d, 0, None)), mat, bias)
    def ring(s, cx, cy, r, w, z0, mat, bias=0, flat=1.): d = np.abs(np.hypot(s.X-cx, s.Y-cy)-r); s.put(d <= w, z0+flat*np.sqrt(np.clip(w*w-d*d, 0, None)), mat, bias)
    def mask(s, pts): im = Image.new('1', (s.w*SS, s.h*SS)); ImageDraw.Draw(im).polygon([(x*SS, y*SS) for x, y in pts], fill=1); return np.array(im)
    def slab(s, mask, z, mat, bevel=2., bias=0):
        """a flat piece with a slanted edge"""
        e = np.zeros(mask.shape); k = mask.copy(); n = int(bevel*SS)
        for i in range(n):
            e += k; p = np.pad(k, 1); k = k & p[:-2, 1:-1] & p[2:, 1:-1] & p[1:-1, :-2] & p[1:-1, 2:]
        s.put(mask, z-bevel+e/SS, mat, bias)
    def poly(s, pts, z, mat, bevel=2., bias=0): s.slab(s.mask(pts), z, mat, bevel, bias)
    def box(s, x0, y0, x1, y1, z, mat, bevel=1.5, bias=0): s.slab((s.X >= x0) & (s.X < x1) & (s.Y >= y0) & (s.Y < y1), z, mat, bevel, bias)
    def dent(s, cx, cy, rx, ry, depth, rot=0, dark=0):
        u, v = s.local(cx, cy, rot); e = (u/rx)**2+(v/ry)**2; k = (e <= 1) & (s.m >= 0); s.z -= k*depth*np.sqrt(np.clip(1-e, 0, 1)); s.b -= k*dark
    def hole(s, mask, mat='dark', z=0): k = mask & (s.m >= 0); s.m[k] = NAMES.index(mat); s.z[k] = z; s.b[k] = 0
    def image(s, outline=True):
        gy, gx = np.gradient(s.z, 1/SS); n = np.sqrt(gx*gx+gy*gy+1); l = np.clip((-gx*LIT[0]-gy*LIT[1]+LIT[2])/n, 0, 1)
        p = np.pad(s.z, SS, mode='edge'); far = np.zeros(s.z.shape)
        for a, b in ((0, SS), (SS, 0), (2*SS, SS), (SS, 2*SS)): far = np.maximum(far, p[a:a+s.z.shape[0], b:b+s.z.shape[1]]-s.z)
        l = np.where(far > 3.2, l*.25, l); c = (slice(SS//2, None, SS),)*2; M = s.m[c]; o = np.zeros((s.h, s.w, 4), np.uint8)
        same = (s.m == np.kron(M, np.ones((SS, SS), int))); f = lambda a: (a*same).reshape(s.h, SS, s.w, SS).sum((1, 3))/np.maximum(same.reshape(s.h, SS, s.w, SS).sum((1, 3)), 1)
        l, b = f(l), f(s.b); ix = np.zeros((s.h, s.w), int)
        for i, k in enumerate(NAMES):
            r, lo, hi = MAT[k]; q = M == i
            ix = np.where(q, np.clip(np.round(lo+(hi-lo)*np.clip((l-.12)/.86, 0, 1)**1.15+b), 0, len(r)-1).astype(int), ix)
        for _ in (0, 1):  # no lonely pixels
            P = np.pad(ix, 1, mode='edge'); Q = np.pad(M, 1, mode='edge'); nb = [(P[1+a:1+a+s.h, 1+e:1+e+s.w], Q[1+a:1+a+s.h, 1+e:1+e+s.w]) for a, e in ((-1, 0), (1, 0), (0, -1), (0, 1))]; n_ = sum((v == ix) & (m == M) for v, m in nb)
            best = ix.copy(); cnt = np.ones(ix.shape, int)
            for v, m in nb:
                c_ = sum((w == v) & (x == M) for w, x in nb)*(m == M); k = c_ > cnt; best = np.where(k, v, best); cnt = np.maximum(cnt, c_)
            ix = np.where((n_ == 0) & (cnt >= 2), best, ix)
        for i, k in enumerate(NAMES): q = M == i; o[q, :3] = np.array(MAT[k][0])[ix[q]]; o[q, 3] = 255
        if outline:
            a = np.pad(M >= 0, 1); e = (a[:-2, 1:-1] | a[2:, 1:-1] | a[1:-1, :-2] | a[1:-1, 2:]) & (M < 0); o[e] = (*S.RGB[0], 255)
        return Image.fromarray(o).copy()
