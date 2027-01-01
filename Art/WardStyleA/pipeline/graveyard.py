"""python graveyard.py <folder with gt.png, gl.png[, gc.png]> out.png : the graveyard, 960 x 704, floor x 192..768, y 160..544."""
import sys, os; from room import *
S = sys.argv[1]; L = halves(Image.open(f'{S}/gt.png'), Image.open(f'{S}/gl.png'), (960, 704), at=192, seam=300)
each(L, (0, 0, 480, 704), no_red); im = mirrored(L)
if os.path.exists(f'{S}/gc.png'): im.paste(Image.open(f'{S}/gc.png').convert('RGB').crop((40, 92, 472, 256)), (264, 540))
from floors import overgrow
f = overgrow(floor(576, 384, 'graveyard', 13), 13); im.paste(f.convert('RGB'), (192, 160)); inlay(im, 480, 280, 'round'); im.save(sys.argv[2])
