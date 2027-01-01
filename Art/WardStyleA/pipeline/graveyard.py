"""python graveyard.py <folder with gt.png, gl.png[, gc.png]> out.png : the graveyard, 960 x 704, floor x 192..768, y 160..544."""
import sys, os; from room import *
S = sys.argv[1]; L = halves(Image.open(f'{S}/gt.png'), Image.open(f'{S}/gl.png'), (960, 704), at=192, seam=300)
each(L, (0, 0, 480, 704), no_red); im = mirrored(L)
if os.path.exists(f'{S}/gc.png'): im.paste(Image.open(f'{S}/gc.png').convert('RGB').crop((40, 92, 472, 256)), (264, 540))
box = Image.open(f'{S}/outBox.png').convert('RGB').crop((9, 9, 95, 52))
for y in (229, 392):
    im.paste(box, (105, y)); im.paste(box.transpose(Image.FLIP_LEFT_RIGHT), (960-105-86, y))
each(im, (430, 544, 530, 580), lambda x, y, p, c: hls(.45, c[1]*.9, .16) if .05 < c[0] < .17 and c[1] < .5 and p[0] < 190 and not (abs(x-448) < 5 or abs(x-512) < 5) else None)
from floors import overgrow
f = overgrow(floor(576, 384, 'graveyard', 13), 13); im.paste(f.convert('RGB'), (192, 160)); inlay(im, 480, 280, 'round', 1.1); im.save(sys.argv[2])
