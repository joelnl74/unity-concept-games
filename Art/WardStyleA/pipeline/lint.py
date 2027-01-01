"""lint.py <sheet...>: enclosed transparent pinholes, loose islands, colour count, sole row. Exit 1 on any."""
import sys
from PIL import Image
from kit import CELL
bad = 0
for f in sys.argv[1:]:
    s = Image.open(f).convert('RGBA'); cols = len({p for p in s.get_flattened_data() if p[3]})
    for i in range(s.width//CELL):
        a = s.crop((i*CELL, 0, i*CELL+CELL, CELL)).getchannel('A').load()
        def fill(seeds, want, diag):
            seen = set(seeds); st = list(seeds); nb = [(1,0),(-1,0),(0,1),(0,-1)] + ([(1,1),(1,-1),(-1,1),(-1,-1)] if diag else [])
            while st:
                x, y = st.pop()
                for dx, dy in nb:
                    q = (x+dx, y+dy)
                    if 0 <= q[0] < CELL and 0 <= q[1] < CELL and q not in seen and bool(a[q]) == want: seen.add(q); st.append(q)
            return seen
        out = fill([(0, 0)], False, False); empty = {(x, y) for x in range(CELL) for y in range(CELL) if not a[x, y]}; full = {(x, y) for x in range(CELL) for y in range(CELL) if a[x, y]}
        holes = sorted(empty-out); isl = full - fill([min(full, key=lambda p: -p[1])], True, True); sole = max(y for _, y in full)
        if holes or isl or sole != 55: bad += 1; print(f, 'frame', i, 'holes', holes, 'islands', sorted(isl)[:6], 'sole row', sole)
    print(f, 'colours', cols)
sys.exit(int(bool(bad)))
