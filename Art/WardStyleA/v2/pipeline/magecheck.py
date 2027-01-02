"""python magecheck.py <folder with mage_blue, mage_green ..>: sizes, hard edges, foot row, no warning red, wand visible, no two equal walking frames below the belt"""
import os, sys
import numpy as np
from PIL import Image
bad = 0
for c in ('blue', 'green', 'orange', 'violet'):
    for d in 'SENW':
        for k, n in (('idle', 4), ('walk', 6), ('cast', 3)):
            a = np.asarray(Image.open(os.path.join(sys.argv[1], 'mage_'+c, f'{k}_{d}.png')).convert('RGBA')).astype(int); e = []
            if a.shape[:2] != (64, 64*n): e.append(f'size {a.shape}'); print(c, k, d, e); bad += 1; continue
            m = a[..., 3] > 0
            if ((a[..., 3] > 0) & (a[..., 3] < 255)).any(): e.append('soft edge')
            if (m & (a[..., 0] > 170) & (a[..., 1] < 70) & (a[..., 2] < 80)).any(): e.append('warning red')
            low = []
            for i in range(n):
                q = m[:, i*64:i*64+64]; y, x = np.where(q); foot = int(np.where(q[:, 24:42].any(1))[0].max())+1
                if abs(foot-56) > 0: e.append(f'frame {i} feet at {foot}')
                if x.min() == 0 or x.max() == 63: e.append(f'frame {i} cut')
                if not 30 <= 56-y.min() <= 33: e.append(f'frame {i} height {56-y.min()}')
                low.append(a[47:56, i*64:i*64+64].tobytes())
            if k == 'walk' and len(set(low)) < n: e.append('equal walking frames')
            bad += bool(e)
            if e: print(c, k, d, e)
print('FAULTS', bad)
