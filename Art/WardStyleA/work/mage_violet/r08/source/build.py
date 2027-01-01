"""build.py <mage> <out folder>: every clip for every facing as an untrimmed strip."""
import sys, os; from anim import *
if __name__ == '__main__':
    mage, out = sys.argv[1:3]; os.makedirs(out, exist_ok=True); p = pal(mage); dress(mage)
    for clip in CLIPS:
        for f in 'SENW': sheet(render(f, clip, p)).save(f'{out}/{clip}_{f}.png')
