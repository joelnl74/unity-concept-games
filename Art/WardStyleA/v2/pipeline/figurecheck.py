"""python figurecheck.py <figures folder>: cell sizes, hard edges, equal foot row, nothing cut off, no warning red"""
import sys, json, glob, os
import numpy as np
from PIL import Image
bad = 0
for f in sorted(glob.glob(sys.argv[1]+'/*.json')):
    j = json.load(open(f)); w, h = j['cell']; a = np.asarray(Image.open(os.path.join(sys.argv[1], j['sheet'])).convert('RGBA')).astype(int); R, C = a.shape[0]//h, a.shape[1]//w
    soft = int(((a[..., 3] > 0) & (a[..., 3] < 255)).sum()); red = int(((a[..., 3] > 0) & (a[..., 0] > 170) & (a[..., 1] < 70) & (a[..., 2] < 80)).sum()); cut = []; feet = {}
    foot = round(h*(1-j['pivot'][1]))
    for r in range(R):
        for c in range(C):
            m = a[r*h:r*h+h, c*w:c*w+w, 3] > 0; ys, xs = np.where(m)
            if not len(ys): cut.append((r, c, 'empty')); continue
            if ys.min() == 0 or ys.max() == h-1 or xs.min() == 0 or xs.max() == w-1: cut.append((r, c, 'edge'))
            feet[j['rows'][r], c] = int(ys.max())+1-foot
    used = sorted({i for v in j['columns'].values() for i in v['cells']}); walk = {k: v for k, v in feet.items() if k[1] in j['columns']['walk']['cells'] and abs(v) > 1}
    f_ = soft > 0 or red > 0 or bool(cut) or used != list(range(C)) or bool(walk) or a.shape[0] % h or a.shape[1] % w; bad += bool(f_)
    print(os.path.basename(f), f'{C}x{R} cells {w}x{h}, soft {soft}, warning red {red}, cut {cut}, walking feet off {walk}, other feet off', {f'{k[0]} {k[1]}': v for k, v in feet.items() if k not in walk and abs(v) > 2})
print('FAULTS', bad)
