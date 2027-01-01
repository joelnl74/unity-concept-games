"""Shared helpers: text grids to pixels, layers to frames, sheets, previews."""
from PIL import Image
CELL, FOOT = 64, (32, 56)
SHARED = dict(o='1a0c22', k='0c0712', b='4a2c34', B='754530', g='e8a33d', G='b87434', i='f6ecc8',
              s='33203a', S='4e3650', w='c07a48', W='7a4a30', h='e0a888')
CLOTH = {'violet': dict(d='5c2782', m='8c38bc', l='b05ce4')}

def rgb(h): return tuple(int(h[j:j+2], 16) for j in (0, 2, 4)) + (255,)

def pal(mage): return {c: rgb(v) for c, v in {**SHARED, **CLOTH[mage]}.items()}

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
    return im

def sheet(frames):
    out = Image.new('RGBA', (CELL*len(frames), CELL))
    for i, f in enumerate(frames): out.paste(f, (i*CELL, 0))
    return out

def rows(text):
    r = [l for l in text.strip('\n').split('\n')]
    w = max(map(len, r)); return [l.ljust(w, '.') for l in r]
