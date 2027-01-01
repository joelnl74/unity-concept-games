"""python props.py <folder with redrawn things> <game art> <out> : loose things, hard alpha, no red, exact old sizes."""
import os, sys; from PIL import Image; from kit import rgb; import colorsys
src, old, out = sys.argv[1:4]; os.makedirs(out, exist_ok=True)
def fix(im):
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a < 128: px[x, y] = (0, 0, 0, 0); continue
            h, l, s = colorsys.rgb_to_hls(r/255, g/255, b/255)
            if s > .2 and (h < .04 or h > .9): r, g, b = (round(v*255) for v in colorsys.hls_to_rgb(.06, l, s*.9))
            px[x, y] = (r, g, b, 255)
    return im
for n in 'Gravestone1 Gravestone2 Pillar1 Angel DoorClosed DoorOpen SignGraveyard SignChapel SignBoss'.split():
    o = Image.open(f'{old}/{n}.png'); im = Image.open(f'{src}/{n}.png').convert('RGBA').crop((0, 0)+o.size); im = fix(im)
    if n == 'Pillar1':                                                        # dark contour like the stones and the angel
        A = im.copy().load(); [im.putpixel((x, y), rgb('1a0c22')) for y in range(im.height) for x in range(im.width) if A[x, y][3] and any(not (0 <= x+a < im.width and 0 <= y+b < im.height) or not A[x+a, y+b][3] for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
    im.save(f'{out}/{n}.png')
def ramp(n, cols, keep=lambda p: False):
    """Small things keep their drawing and take the style's ramp, dark to light."""
    im = Image.open(f'{old}/{n}.png').convert('RGBA'); px = im.load(); c = [rgb(v) for v in cols.split()]
    for y in range(im.height):
        for x in range(im.width):
            p = px[x, y]
            if p[3] < 128: px[x, y] = (0, 0, 0, 0)
            elif not keep(p): px[x, y] = c[min(len(c)-1, int((.3*p[0]+.59*p[1]+.11*p[2])/256*len(c)*1.15))]
    im.save(f'{out}/{n}.png')
ramp('BoneDrop', '1a0c22 4e3c58 7c6672 b09888 dcc6ae'); ramp('FlyingArrow', '1a0c22 4e3c58 8a6a58 b09888 dcc6ae')
ramp('Dummy', '1a0c22 2e2238 4a3c58 6c5c7c 9488a4')
ramp('Torch', '1a0c22 2e2238 4a3c58 6c5c7c 9488a4', keep=lambda p: p[0] > p[2]+40)
