"""python models.py [out folder]
Builds the sheets of Brute, Archer and Boss from the cleaned frames in v2/figures/models, and the Skeleton from bones.py.
Names, sizes, frame order, feet and pivots are those of the older sheets, so the game needs no change.
Frames face down (S), right (E) and up (N); left is right mirrored, as before."""
import os, sys, json
import numpy as np
import bones
from PIL import Image
H = os.path.dirname(os.path.abspath(__file__)); SRC = os.path.join(H, '..', 'figures', 'models'); OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(H, '..', 'figures')
INK = (18, 10, 26)
REF = {  # colours measured on the reference sheet
    'Brute': [[7, 6, 13], [17, 13, 25], [29, 22, 37], [51, 26, 44], [71, 34, 56], [65, 50, 73], [94, 41, 67], [77, 60, 84], [114, 46, 76], [95, 71, 93], [132, 49, 83], [152, 58, 92], [124, 86, 93], [108, 85, 111], [127, 98, 124], [153, 108, 109], [145, 115, 137], [188, 120, 92], [182, 132, 126], [164, 132, 148], [213, 142, 110], [188, 150, 157], [220, 159, 134], [206, 170, 172], [236, 188, 163], [224, 190, 190], [241, 211, 199], [249, 235, 223]],
    'Archer': [[8, 6, 13], [19, 13, 25], [30, 22, 36], [49, 25, 37], [64, 31, 49], [83, 34, 62], [69, 48, 68], [89, 53, 45], [99, 41, 71], [91, 60, 79], [119, 47, 80], [123, 74, 57], [141, 56, 89], [131, 86, 84], [159, 96, 67], [164, 68, 100], [156, 106, 97], [188, 118, 81], [194, 105, 119], [173, 128, 121], [215, 138, 89], [203, 141, 109], [228, 156, 103], [218, 158, 138], [240, 176, 115], [241, 190, 142], [247, 210, 169], [253, 236, 203]],
    'Boss': [[8, 7, 15], [18, 14, 26], [29, 22, 37], [51, 27, 39], [85, 31, 31], [68, 38, 52], [89, 36, 64], [68, 51, 75], [87, 57, 60], [155, 36, 23], [108, 59, 50], [115, 44, 74], [89, 66, 91], [110, 72, 72], [135, 78, 62], [141, 54, 85], [212, 60, 19], [108, 80, 106], [129, 87, 84], [155, 97, 76], [126, 94, 119], [245, 85, 14], [147, 103, 106], [178, 111, 79], [245, 121, 27], [150, 113, 131], [173, 119, 108], [200, 127, 83], [170, 130, 137], [249, 159, 42], [197, 138, 116], [220, 145, 90], [194, 148, 147], [239, 165, 93], [253, 209, 44], [221, 161, 124], [247, 185, 108], [215, 168, 159], [238, 183, 142], [254, 238, 87], [252, 208, 128], [238, 194, 172], [253, 232, 150], [250, 230, 193]]}
METAL = [[7, 6, 13], [17, 13, 25], [29, 22, 37], [44, 38, 60], [60, 49, 75], [74, 60, 88], [92, 72, 101], [108, 86, 116], [127, 98, 124], [145, 115, 137], [164, 132, 148], [188, 150, 157], [206, 170, 172], [224, 190, 190], [241, 211, 199]]
METALS = {'Brute': 44, 'Boss': 26}      # below this much more red than blue it is armour, not bronze or leather
def load(f, n): return Image.open(os.path.join(SRC, f, n+'.png')).convert('RGBA')
def box(im): return im.getbbox()
def torso(im):
    """middle of the body: median of the filled pixels between 35 and 65 percent of the height"""
    m = np.asarray(im)[..., 3] > 0; b = box(im); h = b[3]-b[1]; return int(round(np.median(np.where(m[b[1]+h*35//100:b[1]+h*65//100])[1])))
def place(im, w, h, x, foot, ax, bottom):
    o = Image.new('RGBA', (w, h)); b = box(im); dx = x-ax
    if b[2]-b[0] <= w-2 and w > 40: dx = min(max(dx, 1-b[0]), w-1-b[2])            # never over the edge of the cell
    o.paste(im, (dx, foot-bottom), im); return o
def lean(im, n):
    """the figure above its feet pushed n pixels aside, whole rows at a time"""
    b = box(im); o = Image.new('RGBA', im.size); t = b[3]-b[1]
    for y in range(b[1], b[3]): o.paste(im.crop((0, y, im.width, y+1)), (round(n*min(1, (b[3]-1-y)/(t*.75))), y))
    return o
def sink(im, n, at=.45):
    """the upper body n pixels lower, the legs stay"""
    b = box(im); k = b[1]+int((b[3]-b[1])*(1-at)); o = im.copy(); o.paste((0, 0, 0, 0), (0, 0, im.width, k)); up = im.crop((0, 0, im.width, k)); o.paste(up, (0, n), up); return o
def palette(frames, name):
    """every colour becomes the nearest one of the reference; the knight's metal keeps to the lavender ramp"""
    R = np.array(REF[name]); M = np.array(METAL); lum = np.array([.3, .59, .11]); out = []
    for f in frames:
        a = np.array(f); m = a[..., 3] > 0; P = a[m][:, :3].astype(float); D = P[:, None]-R[None]; g = (D*lum).sum(2); d = (D**2).sum(2)+1.5*g**2; C = R[d.argmin(1)]
        if name in METALS: k = (P[:, 0]-P[:, 2] < METALS[name]) & (P[:, 1] > P[:, 0]*.6); C[k] = M[abs((P[k]@lum)[:, None]-(M@lum)[None]).argmin(1)]
        C[C.sum(1) < 62] = INK; r = (C[:, 0] > 170) & (C[:, 1] < 70) & (C[:, 2] < 80); C[r, 1] = 74; a[m, :3] = C; out.append(Image.fromarray(a))
    return out
def sheet(name, F, w, h, rows):
    C = len(F[rows[0]]); o = Image.new('RGBA', (C*w, len(rows)*h))
    for r, k in enumerate(rows):
        for c, f in enumerate(F[k]): o.paste(f, (c*w, r*h))
    os.makedirs(OUT, exist_ok=True); o.save(os.path.join(OUT, name), optimize=True); print(name, o.size)
def figure(n, w, h, foot, shift):
    F = {}
    for d in 'SEN':
        W = [load(n, f'walk_{d}_{i}') for i in range(6)]; ax = torso(W[0]); bot = int(np.median([box(i)[3] for i in W])); row = []
        for i in W: b = box(i)[3]; row.append(place(i, w, h, w//2+shift.get('walk_'+d, 0), foot, ax, min(max(bot, b-1), b+1)))
        def one(c): i = load(n, c); return place(i, w, h, w//2+shift.get(c[:-2], 0), foot, torso(i), box(i)[3])
        wind, hit = one(f'wind_{d}_0'), one(f'hit_{d}_0'); e = -1 if d == 'E' else 0
        row += [sink(wind, 1), wind, hit, sink(hit, 1) if n != 'Archer' else lean(hit, e)]
        row.append(lean(sink(row[0], 1), -2 if n != 'Boss' else -3) if d == 'E' else sink(row[0], 2))
        if n == 'Boss': call = one(f'call_{d}_0'); row += [sink(call, 2), call]
        F[d] = row
    fall = [load(n, f'fall_E_{i}') for i in range(6)]; ax = torso(load(n, 'fall_E_0')); bot = int(np.median([box(i)[3] for i in fall])); fall = [place(i, w, h, w//2+shift.get('fall', 0), foot, ax, bot) for i in fall]
    L = F['S']+F['E']+F['N']+fall; L = palette(L, n); k = len(F['S']); F = {'S': L[:k], 'E': L[k:2*k], 'N': L[2*k:3*k]}; fall = L[3*k:]; F['W'] = [i.transpose(0) for i in F['E']]
    sheet(n+'.png', F, w, h, 'SWEN'); sheet(n+'Fall.png', {'E': fall}, w, h, 'E')
def skeleton():
    P = bones.poses(); cut = lambda i, y=4: i.crop((8, y, 32, y+32)); m = lambda L: [i.transpose(0) for i in L]; F = {}; S = {}
    for d in 'SEN': F[d] = [cut(i) for i in P[d]+[P[d+'w']]]; S[d] = [P[d+'w'], P[d+'1'], P[d+'2'], P[d][1]]
    F['W'], S['W'] = m(F['E']), m(S['E']); sheet('Skeleton.png', F, 24, 32, 'SWEN'); sheet('SkeletonSwing.png', S, 40, 36, 'SWEN')
    sheet('SkeletonFall.png', {'E': [cut(i, 8) for i in P['fall']]}, 24, 32, 'E')
if __name__ == '__main__':
    figure('Brute', 64, 64, 56, {'wind_S': 2, 'wind_E': 2, 'wind_N': -2}); figure('Archer', 64, 64, 56, {}); figure('Boss', 160, 160, 145, {}); skeleton()
