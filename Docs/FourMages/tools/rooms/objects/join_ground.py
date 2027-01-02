"""python join_ground.py base.png mine.png theirs.png out.png: joins two changed versions of one picture, for a merge conflict in Ground.png.
Get the three files with `git show :1:<path>`, `:2:` and `:3:` during the merge. It stops when both changed the same pixel."""
import sys
import numpy as np
from PIL import Image
base,mine,theirs=[np.array(Image.open(f).convert('RGBA')) for f in sys.argv[1:4]]
m,t=[(x!=base).any(2) for x in (mine,theirs)]; both=m&t&(mine!=theirs).any(2)
if both.any(): y,x=np.nonzero(both); raise SystemExit(f'both changed {both.sum()} pixels, x {x.min()}-{x.max()}, y {y.min()}-{y.max()}')
out=mine.copy(); out[t]=theirs[t]; Image.fromarray(out).save(sys.argv[4]); print(f'mine {m.sum()}, theirs {t.sum()}, joined')
