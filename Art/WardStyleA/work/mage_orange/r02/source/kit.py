"""Shared helpers: text grids to pixels, layers to frames, sheets, previews."""
from PIL import Image
CELL, FOOT = 64, (32, 56)
SHARED = dict(o='1a0c22', k='0c0712', b='4a2c34', B='754530', g='e8a33d', G='b87434', i='f6ecc8',
              s='33203a', S='654a66', w='c07a48', W='7a4a30', h='e0a888')
CLOTH = {'violet': dict(d='5c2782', m='8c38bc', l='b05ce4'), 'blue': dict(d='22357f', m='2f52c4', l='3f6ae6'),
         'green': dict(d='2f5a26', m='4c8a2c', l='70ac34'), 'orange': dict(d='8c3412', m='c85414', l='ea7416')}

def rgb(h): return tuple(int(h[j:j+2], 16) for j in (0, 2, 4)) + (255,)

# orange cloth swallows brown leather, so that mage gets the plum leather of the approved sheet
LEATHER = {'orange': dict(b='3e2436', B='5c3848', g='f6cf6a', G='c8963c', w='d8a868', W='9a6a3c')}
def pal(mage): return {c: rgb(v) for c, v in {**SHARED, **CLOTH[mage], **LEATHER.get(mage, {})}.items()}

def paint(im, grid, at, colours):
    """Draw a text grid. '.' leaves what is below, '_' erases."""
    px = im.load()
    for y, row in enumerate(grid):
        for x, c in enumerate(row):
            X, Y = at[0]+x, at[1]+y
            if c == '.' or not (0 <= X < im.width and 0 <= Y < im.height): continue
            px[X, Y] = (0, 0, 0, 0) if c == '_' else colours[c]

def frame(layers, colours):
    im = Image.new('RGBA', (CELL, CELL))
    for grid, at in layers: paint(im, grid, at, colours)
    return drop_crumbs(close_pinholes(im, colours['o']), {colours[c] for c in 'dml'}, colours['o'])

def drop_crumbs(im, cloth, ink):
    """A cloth pixel without any cloth beside it is a leftover of overlapping layers: give it to the contour."""
    px = im.load(); near = lambda x, y: [px[x+a, y+b] for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)) if 0 <= x+a < im.width and 0 <= y+b < im.height]
    for x, y in [(x, y) for y in range(im.height) for x in range(im.width) if px[x, y] in cloth and not cloth & set(near(x, y))]: px[x, y] = ink
    return im

def close_pinholes(im, ink, most=10):
    """Transparent specks of up to `most` pixels that the figure fully encloses would flicker over bright effects."""
    px = im.load(); seen = set()
    for y in range(im.height):
        for x in range(im.width):
            if px[x, y][3] or (x, y) in seen: continue
            area, st = {(x, y)}, [(x, y)]
            while st:
                a, b = st.pop()
                for q in ((a+1, b), (a-1, b), (a, b+1), (a, b-1)):
                    if 0 <= q[0] < im.width and 0 <= q[1] < im.height and q not in area and not px[q][3]: area.add(q); st.append(q)
            seen |= area
            if len(area) <= most:
                for q in area: px[q] = ink
    return im

def sheet(frames):
    out = Image.new('RGBA', (CELL*len(frames), CELL))
    for i, f in enumerate(frames): out.paste(f, (i*CELL, 0))
    return out

def rows(text):
    r = [l for l in text.strip('\n').split('\n')]
    w = max(map(len, r)); return [l.ljust(w, '.') for l in r]
