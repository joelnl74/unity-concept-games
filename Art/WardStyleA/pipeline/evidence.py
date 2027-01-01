"""evidence.py <sheet> <out prefix> [x<scale>]: 1x and 6x on the dark floor, greyscale, white, slate, silhouette, and two loops side by side."""
import sys
from PIL import Image
from kit import CELL
s = Image.open(sys.argv[1]).convert('RGBA'); out = sys.argv[2]; n = s.width//CELL
def on(im, c): b = Image.new('RGBA', im.size, c); b.alpha_composite(im); return b.convert('RGB')
up = lambda im, k: im.resize((im.width*k, im.height*k), 0)
F = (42, 40, 56, 255); on(s, F).save(out+'_x1.png'); up(on(s, F), 6).save(out+'_x6.png')
f = s.crop((0, 0, CELL, CELL)); sil = Image.composite(Image.new('RGBA', f.size, (235, 235, 240, 255)), Image.new('RGBA', f.size), f.getchannel('A'))
W = Image.new('RGB', (CELL*8*5, CELL*8))
for i, v in enumerate([on(f, F), on(f, F).convert('L').convert('RGB'), on(sil, F), on(f, (255, 255, 255, 255)), on(f, (112, 120, 136, 255))]): W.paste(up(v, 8), (i*CELL*8, 0))
W.save(out+'_reads.png')
c = (14, 18, 50, 60)     # tight crop, same for every frame
L = Image.new('RGB', (36*6*n, 42*6*2+6), (90, 90, 100))
for i in range(2*n): L.paste(up(on(s.crop(((i % n)*CELL+c[0], c[1], (i % n)*CELL+c[2], c[3])), F), 6), ((i % n)*36*6, (i//n)*(42*6+6)))
L.save(out+'_loop.png')
